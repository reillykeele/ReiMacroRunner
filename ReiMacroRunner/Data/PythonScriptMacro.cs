using Newtonsoft.Json;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace ReiMacroRunner.Data
{
    [JsonObject(MemberSerialization.OptIn)]
    public class PythonScriptMacro : BaseMacro
    {
        [JsonProperty]
        public string FilePath { get; set; }

        [JsonProperty]
        public string[] Args { get; set; }

        public override void Macro_OnClick(object sender, RoutedEventArgs e)
        {
            if (MainWindow.MacroThread?.IsAlive == true)
                return;

            var button = sender as Button;
            if (button == null)
                return;

            var filePath = button.DataContext as string;
            if (filePath == null)
                return;

            MainWindow.MacroThread = new Thread(() =>
            {
                Run();
            });
            MainWindow.MacroThread.Start();
        }

        public override void Run()
        {
            var processInfo = new ProcessStartInfo()
            {
                FileName = "python",
                Arguments = $"{FilePath}",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            var process = Process.Start(processInfo);
            if (process == null)
                return;

            //var logViewer = (LogViewer) 
            //LogViewer.Clear();

            // Pipe the process output
            process.OutputDataReceived += (sender, e) => LogViewer.WriteLine(e.Data);
            process.BeginOutputReadLine();

            process.ErrorDataReceived += (sender, e) => LogViewer.WriteLine(e.Data);
            process.BeginErrorReadLine();

            process.WaitForExit();

            Debug.WriteLine("ExitCode: {0}", process.ExitCode);
            process.Close();
        }
    }
}
