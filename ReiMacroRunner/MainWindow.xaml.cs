using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Win32;
using Newtonsoft.Json;
using ReiMacroRunner.Data;
using System.Data;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace ReiMacroRunner
{
    public partial class MainWindow : Window
    {
        public static Thread? MacroThread;

        // Config
        private string ConfigFilePath { get; set; }
        private Config Config { get; set; }

        private Assembly MacroAssembly { get; set; }
        private MacroAssemblyLoadContext MacroAssemblyContext { get; set; }
        private List<Macro> Macros { get; set; } = [];

        public MainWindow()
        {
            InitializeComponent();

            LoadConfig();
        }

        public void LoadConfig()
        {
            var baseDir = Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory) ?? throw new Exception("Could not find base directory.");

            ConfigFilePath = Path.Combine(baseDir, "config.json");
            if (File.Exists(ConfigFilePath))
            {
                // Read the config file
                var json = File.ReadAllText(ConfigFilePath);
                Config = JsonConvert.DeserializeObject<Config>(json) ?? throw new Exception("Config JSON is invalid.");
            } 
            
            if (Config == null)
            { 
                // Create a new config file
                Config = new Config();
                UpdateConfig();
            }

            // If the config has a scripts folder initialized, load the scripts
            if (Config.ScriptsFolderPath != null)
            {
                LoadScripts();
            }
        }

        public void UpdateConfig()
        {
            string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
            File.WriteAllText(ConfigFilePath, json);
        }

        public void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            LogViewer.Clear();
        }

        public void AddMacro_Click(object sender, RoutedEventArgs e)
        {
            // TODO
            MessageBoxResult result = MessageBox.Show(
                "Title",
                "Caption",
                MessageBoxButton.OK,
                MessageBoxImage.Question
                );
        }

        public void LoadScripts_Click(object sender, RoutedEventArgs e)
        {
            LoadScripts();   
        }

        public void LoadScripts()
        {
            LogViewer.Clear();

            string scriptsPath = Config.ScriptsFolderPath;

            if (scriptsPath == string.Empty)
            {
                MacroLogger.LogInformation("Scripts folder isn't defined in the config.json!");
                return;
            }

            MacroLogger.LogInformation($"Loading scripts from {scriptsPath}");

            // Make sure the assembly is unloaded
            MacroAssemblyContext?.Unload();

            var alcWeakRef = new WeakReference(MacroAssemblyContext, trackResurrection: true);
            for (int i = 0; alcWeakRef.IsAlive && (i < 10); i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            string? assemblyPath = null;
            try
            {
                assemblyPath = CompileScriptAssembly(scriptsPath);

                if (string.IsNullOrEmpty(assemblyPath))
                    return;
            }
            catch (Exception e)
            {
                MacroLogger.LogInformation($"{e.Message}");
                return;
            }

            // Load the assembly
            MacroAssemblyContext = new MacroAssemblyLoadContext();
            using (var fs = new FileStream(assemblyPath, FileMode.Open, FileAccess.Read))
            {
                MacroAssembly = MacroAssemblyContext.LoadFromStream(fs);
            }

            // Grab all of the attributed methods
            var methods = MacroAssembly.GetTypes()
                .SelectMany(t => t.GetMethods())
                .Where(m => m.GetCustomAttributes(typeof(MacroAttribute), false).Length > 0)
                .ToArray();

            if (methods == null || methods.Length == 0)
            {
                MacroLogger.LogInformation("No methods found");
                return;
            }

            // Create macros for each 
            Macros.Clear();
            foreach (var method in methods)
            {
                Macros.Add(new Macro
                {
                    Name = Regex.Replace(method.Name, "(\\B[A-Z])", " $1"), // Camel-case to sentance
                    Description = "Macro",
                    Method = method
                });
            }

            MacroLogger.LogInformation($"Scripts compiled successfully!");

            UpdateMacros();
        }

        public static string CompileScriptAssembly(string scriptsPath)
        {
            var assemblyPath = Path.Combine(scriptsPath, "scripts.dll");

            // Get all the C# files in the scripts folder
            var dirInfo = new DirectoryInfo(scriptsPath);
            var sourceFiles = dirInfo.EnumerateFiles("*.cs", SearchOption.AllDirectories)
                .Select(f => f.FullName).ToArray();

            // Build a syntax tree of all the code in all the files 
            var trees = new List<SyntaxTree>();
            foreach (var file in sourceFiles)
            {
                var code = File.ReadAllText(file);
                var tree = CSharpSyntaxTree.ParseText(code);
                trees.Add(tree);
            }

            // Gather the currently loaded assemblies
            var references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                .Select(a => MetadataReference.CreateFromFile(a.Location))
                .Cast<MetadataReference>()
                .ToArray();

            // Compile as a DLL and output it to disk
            var compilation = CSharpCompilation.Create("scripts.dll",
                   trees,
                   references,
                   new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var result = compilation.Emit(assemblyPath);

            if (result?.Success != true)
            {
                var errors = result.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Select(d => $"  [{d.Id}] {d.GetMessage()} ({d.Location.GetLineSpan()})");

                foreach (var error in errors)
                {
                    MacroLogger.LogInformation(error);
                }

                return string.Empty;
            }

            return assemblyPath;
        }

        void ClearMacros()
        {
            MacroList.Children.Clear();
        }
        
        void UpdateMacros()
        {
            ClearMacros();

            foreach (var macro in Macros)
            {
                var macroButton = new Button
                {
                    Content = macro.Name,
                    Margin = new Thickness(0, 0, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    DataContext = macro
                };
                macroButton.Click += MacroMacro_OnClick;

                MacroList.Children.Add(macroButton);
            }
        }

        public void MacroMacro_OnClick(object sender, RoutedEventArgs e)
        {
            if (MacroThread?.IsAlive == true)
                return;

            var button = sender as Button;
            if (button == null)
                return;

            var macro = button.DataContext as Macro;
            if (macro == null)
                return;

            ExecuteMacro(macro);
        }

        void ExecuteMacro(Macro macro)
        {
            LogViewer.Clear();

            var commandInstance = Activator.CreateInstance(macro.Method.DeclaringType);

            MacroThread = new Thread(() =>
            {
                macro.Method.Invoke(commandInstance, null);
            });
            MacroThread.Start();
        }

        private void OpenScriptsFolder_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFolderDialog()
            {
                Title = "Select scripts folder"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string filePath = openFileDialog.FolderName;

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return;
                }

                Config.ScriptsFolderPath = filePath;

                UpdateConfig();
                ClearMacros();
                LoadScripts();
            }
        }
    }
}