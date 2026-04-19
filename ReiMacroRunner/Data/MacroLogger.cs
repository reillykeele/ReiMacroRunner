namespace ReiMacroRunner.Data
{
    public class MacroLogger
    {
        public static event Action<string> LogInformationEvent;

        public static void LogInformation(string message) => LogInformationEvent.Invoke(message);
    }
}
