using System;
using System.Diagnostics;
using System.Windows;
using ReiMacroRunner.Data;

public class Macro
{
    [Macro]
    public void PrintHelloWorld()
    {
        MessageBox.Show("Hello world!");
    }

    [Macro]
    public void PrintYourMom()
    {
        MessageBox.Show("Your Mom");
    }

    [Macro]
    public void GenerateProjects()
    {
        var filePath = @"C:\Users\Reilly\source\repos\ReiEngine\generateprojects.bat";

        var processInfo = new ProcessStartInfo($"{filePath}")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        var process = Process.Start(processInfo);
        if (process == null)
            return;

        // Pipe the process output
        process.OutputDataReceived += (sender, e) => MacroLogger.LogInformation(e.Data);
        process.BeginOutputReadLine();

        process.ErrorDataReceived += (sender, e) => MacroLogger.LogInformation(e.Data);
        process.BeginErrorReadLine();

        process.WaitForExit();

        Debug.WriteLine("ExitCode: {0}", process.ExitCode);
        process.Close();
    }
}
