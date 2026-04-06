using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReiMacroRunner.Data
{
    public class MacroLogger
    {
        public static event Action<string> LogInformationEvent;

        public static void LogInformation(string message) => LogInformationEvent.Invoke(message);
    }
}
