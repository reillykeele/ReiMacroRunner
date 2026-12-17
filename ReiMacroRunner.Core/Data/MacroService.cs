using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Newtonsoft.Json;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ReiMacroRunner.Data
{
    /// <summary>
    /// Macro engine. Compiles the scripts folder into an assembly, exposes the discovered macros, and runs them.
    /// </summary>
    public class MacroService
    {
        /// <summary>Triggered when <see cref="Macros"/> changes, or a macro starts/finishes.</summary>
        public event Action? MacrosChanged;

        /// <summary>Triggered when <see cref="Queue"/> changes. May fire from the macro thread.</summary>
        public event Action? QueueChanged;

        public string ConfigFilePath { get; }
        public Config Config { get; private set; } = new();

        private readonly List<Macro> _macros = [];
        public IReadOnlyList<Macro> Macros => _macros;

        private Assembly? _macroAssembly;
        private MacroAssemblyLoadContext? _macroAssemblyContext;

        private readonly Lock _queueLock = new();
        private readonly List<QueueItem> _queue = [];
        private bool _workerActive;

        /// <summary>True while a queued macro is running or pending.</summary>
        public bool IsRunning
        {
            get { lock (_queueLock) return _workerActive; }
        }

        public Macro? RunningMacro { get; private set; }

        /// <summary>Every item in the current run: finished, running and pending.</summary>
        public IReadOnlyList<QueueItem> Queue
        {
            get { lock (_queueLock) return _queue.ToArray(); }
        }

        public Macro? FindMacro(string id) => _macros.FirstOrDefault(m => m.Id == id);

        public MacroService()
        {
            var baseDir = Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory)
                ?? throw new Exception("Could not find base directory.");

            ConfigFilePath = Path.Combine(baseDir, "config.json");
        }

        private bool _configLoaded;

        public void EnsureLoaded()
        {
            if (_configLoaded)
                return;

            LoadConfig();
        }

        /// <summary>
        /// Reads config.json and compiles the scripts folder. If no config file exists, one is created. 
        /// </summary>
        public void LoadConfig()
        {
            _configLoaded = true;

            if (File.Exists(ConfigFilePath))
            {
                var json = File.ReadAllText(ConfigFilePath);
                Config = JsonConvert.DeserializeObject<Config>(json) ?? throw new Exception("Config JSON is invalid.");
            }
            else
            {
                Config = new Config();
                SaveConfig();
            }

            if (!string.IsNullOrEmpty(Config.ScriptsFolderPath))
            {
                LoadScripts();
            }
            else
            {
                MacroLogger.LogInformation("No scripts folder is set. Set \"ScriptsFolderPath\" in config.json:");
                MacroLogger.LogInformation($"  {ConfigFilePath}");
            }
        }

        public void SaveConfig()
        {
            var json = JsonConvert.SerializeObject(Config, Formatting.Indented);
            File.WriteAllText(ConfigFilePath, json);
        }

        /// <summary>
        /// Unloads the previous script assembly, recompiles the scripts folder and
        /// rediscovers every <see cref="MacroAttribute"/> method.
        /// </summary>
        public void LoadScripts()
        {
            // Can't unload the assembly a macro is running from.
            if (IsRunning)
            {
                MacroLogger.LogInformation("Can't reload scripts while macros are running.");
                return;
            }

            var scriptsPath = Config.ScriptsFolderPath;

            if (string.IsNullOrEmpty(scriptsPath))
            {
                MacroLogger.LogInformation("Scripts folder isn't defined in the config.json!");
                return;
            }

            if (!Directory.Exists(scriptsPath))
            {
                MacroLogger.LogInformation($"Scripts folder does not exist: {scriptsPath}");
                return;
            }

            MacroLogger.LogInformation($"Loading scripts from {scriptsPath}");

            // Make sure the previous assembly is unloaded before we overwrite the dll on disk
            _macroAssembly = null;
            _macroAssemblyContext?.Unload();

            var alcWeakRef = new WeakReference(_macroAssemblyContext, trackResurrection: true);
            _macroAssemblyContext = null;
            for (int i = 0; alcWeakRef.IsAlive && (i < 10); i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            var assemblyPath = CompileScriptAssembly(scriptsPath);
            if (assemblyPath == string.Empty)
            {
                _macros.Clear();
                MacrosChanged?.Invoke();
                return;
            }

            // Load the assembly from a stream so the file on disk stays writable for the next compile
            _macroAssemblyContext = new MacroAssemblyLoadContext();
            using (var fs = new FileStream(assemblyPath, FileMode.Open, FileAccess.Read))
            {
                _macroAssembly = _macroAssemblyContext.LoadFromStream(fs);
            }

            // Grab all of the macro
            var methods = _macroAssembly.GetTypes()
                .SelectMany(t => t.GetMethods())
                .Where(m => m.GetCustomAttributes(typeof(MacroAttribute), false).Length > 0)
                .ToArray();

            _macros.Clear();

            if (methods.Length == 0)
            {
                MacroLogger.LogInformation("No [Macro] methods found.");
                MacrosChanged?.Invoke();
                return;
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (var method in methods)
            {
                var attribute = method.GetCustomAttribute<MacroAttribute>()!;
                var id = attribute.Id ?? $"{method.DeclaringType?.FullName}.{method.Name}";

                if (!seenIds.Add(id))
                {
                    MacroLogger.LogInformation($"Skipping \"{method.Name}\": another macro already has the ID \"{id}\".");
                    continue;
                }

                _macros.Add(new Macro
                {
                    Id = id,
                    Name = Regex.Replace(method.Name, "(\\B[A-Z])", " $1"), // Camel-case to sentence
                    Description = "Macro",
                    Method = method
                });
            }

            MacroLogger.LogInformation($"Scripts compiled successfully! Found {_macros.Count} macro(s).");

            MacrosChanged?.Invoke();
        }

        /// <summary>
        /// Compiles every .cs file in our scripts folder into scripts.dll.
        /// </summary>
        public static string CompileScriptAssembly(string scriptsPath)
        {
            var assemblyPath = Path.Combine(scriptsPath, "scripts.dll");

            // Get all the C# files in the scripts folder
            var dirInfo = new DirectoryInfo(scriptsPath);
            var sourceFiles = dirInfo.EnumerateFiles("*.cs", SearchOption.AllDirectories)
                .Select(f => f.FullName).ToArray();

            if (sourceFiles.Length == 0)
            {
                MacroLogger.LogInformation($"No .cs files found in {scriptsPath}");
                return string.Empty;
            }

            // Build a syntax tree of all the code in all the files
            var trees = new List<SyntaxTree>();
            foreach (var file in sourceFiles)
            {
                var code = File.ReadAllText(file);
                var tree = CSharpSyntaxTree.ParseText(code, path: file);
                trees.Add(tree);
            }

            var compilation = CSharpCompilation.Create("scripts.dll",
                   trees,
                   GatherReferences(),
                   new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var result = compilation.Emit(assemblyPath);

            if (!result.Success)
            {
                var errors = result.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Select(d => $"  [{d.Id}] {d.GetMessage()} ({d.Location.GetLineSpan()})");

                MacroLogger.LogInformation("Script compilation failed:");
                foreach (var error in errors)
                {
                    MacroLogger.LogInformation(error);
                }

                return string.Empty;
            }

            return assemblyPath;
        }

        private static MetadataReference[] GatherReferences()
        {
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
            {
                foreach (var path in tpa.Split(Path.PathSeparator))
                {
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        paths.Add(path);
                }
            }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location) && File.Exists(assembly.Location))
                    paths.Add(assembly.Location);
            }

            return paths
                .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
                .ToArray();
        }

        /// <summary>Runs a macro only if nothing is running.</summary>
        public void ExecuteMacro(Macro macro)
        {
            if (IsRunning)
            {
                MacroLogger.LogInformation($"\"{RunningMacro?.Name}\" is still running.");
                return;
            }

            Enqueue(macro);
        }

        /// <summary>Adds a macro to the queue. If idle, clears the previous run and starts a new one.</summary>
        public void Enqueue(Macro macro)
        {
            bool startWorker;
            lock (_queueLock)
            {
                startWorker = !_workerActive;
                if (startWorker)
                    _queue.Clear();

                _queue.Add(QueueItem.For(macro));
                _workerActive = true;
            }

            QueueChanged?.Invoke();

            if (startWorker)
            {
                var thread = new Thread(RunQueue) { IsBackground = true };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }
        }

        /// <summary>Removes a pending item.</summary>
        public void RemoveFromQueue(Guid itemId)
        {
            lock (_queueLock)
            {
                _queue.RemoveAll(i => i.ItemId == itemId && i.Status == QueueItemStatus.Pending);
            }

            QueueChanged?.Invoke();
        }

        /// <summary>Removes all pending items.</summary>
        public void ClearQueue()
        {
            lock (_queueLock)
            {
                _queue.RemoveAll(i => i.Status == QueueItemStatus.Pending);
            }

            QueueChanged?.Invoke();
        }

        private void RunQueue()
        {
            while (true)
            {
                QueueItem item;
                lock (_queueLock)
                {
                    var index = _queue.FindIndex(i => i.Status == QueueItemStatus.Pending);
                    if (index < 0)
                    {
                        // Same lock as Enqueue, so a new item either runs here or starts a new worker.
                        _workerActive = false;
                        break;
                    }

                    item = _queue[index] = _queue[index] with { Status = QueueItemStatus.Running };
                }

                QueueChanged?.Invoke();

                var macro = FindMacro(item.MacroId);
                bool succeeded;
                if (macro == null)
                {
                    MacroLogger.LogInformation($"Skipping \"{item.DisplayName}\": macro \"{item.MacroId}\" is no longer loaded.");
                    succeeded = false;
                }
                else
                {
                    succeeded = RunMacro(macro);
                }

                SetStatus(item.ItemId, succeeded ? QueueItemStatus.Succeeded : QueueItemStatus.Failed);
            }

            RunningMacro = null;
            MacrosChanged?.Invoke();
            QueueChanged?.Invoke();
        }

        private void SetStatus(Guid itemId, QueueItemStatus status)
        {
            lock (_queueLock)
            {
                var index = _queue.FindIndex(i => i.ItemId == itemId);
                if (index >= 0)
                    _queue[index] = _queue[index] with { Status = status };
            }

            QueueChanged?.Invoke();
        }

        /// <summary>Runs a macro, logging any exception. Returns false if it failed.</summary>
        private bool RunMacro(Macro macro)
        {
            var declaringType = macro.Method.DeclaringType;
            if (declaringType == null)
            {
                MacroLogger.LogInformation($"Could not resolve the declaring type for \"{macro.Name}\".");
                return false;
            }

            RunningMacro = macro;
            MacrosChanged?.Invoke();

            MacroLogger.LogInformation($"── {macro.Name} ──");

            try
            {
                var instance = macro.Method.IsStatic ? null : Activator.CreateInstance(declaringType);
                macro.Method.Invoke(instance, null);
                return true;
            }
            catch (TargetInvocationException ex)
            {
                MacroLogger.LogInformation($"Macro threw: {ex.InnerException?.Message ?? ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                MacroLogger.LogInformation($"Macro failed to run: {ex.Message}");
                return false;
            }
        }
    }
}
