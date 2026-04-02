using Newtonsoft.Json;
using ReiMacroRunner.Data;
using System.Diagnostics;
using System.IO;
using System.Security.Policy;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ReiMacroRunner
{
    public partial class MainWindow : Window
    {
        public static Thread? MacroThread;

        // Config
        private string ConfigFilePath { get; set; }
        private Config Config { get; set; }

        public MainWindow()
        {
            InitializeComponent();

            LoadConfig();
        }

        public void LoadConfig()
        {
            ConfigFilePath = Path.Combine(Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory), "config.json");
            if (File.Exists(ConfigFilePath))
            {
                // Read the config file
                var json = File.ReadAllText(ConfigFilePath);
                Config = JsonConvert.DeserializeObject<Config>(json);
            } 
            
            if (Config == null)
            { 
                // Create a new config file
                Config = new Config();
                UpdateConfig();
            }

            UpdateMacros();
        }

        public void UpdateConfig()
        {
            string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
            File.WriteAllText(ConfigFilePath, json);
        }

        public void UpdateMacros()
        {
            MacroList.Children.Clear();

            foreach (var macro in Config.BatchMacros)
            {
                var macroButton = new Button
                {
                    Content = macro.Name,
                    Margin = new Thickness(0,0,6,0),
                    DataContext = macro.FilePath
                };
                macroButton.Click += macro.Macro_OnClick;

                MacroList.Children.Add(macroButton);
            }

            foreach (var macro in Config.PythonMacros)
            {
                var macroButton = new Button
                {
                    Content = macro.Name,
                    Margin = new Thickness(0, 0, 6, 0),
                    DataContext = macro.FilePath
                };
                macroButton.Click += macro.Macro_OnClick;

                MacroList.Children.Add(macroButton);
            }
        }

        private void RunBatchScriptButton_Click(object sender, RoutedEventArgs e)
        {
            
        }

        private void RunPythonScriptButton_Click(object sender, RoutedEventArgs e)
        {
            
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
    }
}