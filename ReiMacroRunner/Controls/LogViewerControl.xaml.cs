using ReiMacroRunner.Data;
using System.Diagnostics;
using System.Windows.Controls;

namespace ReiMacroRunner.Controls
{
    public partial class LogViewerControl: UserControl
    {
        public LogViewerControl()
        {
            InitializeComponent();

            MacroLogger.LogInformationEvent += WriteLine;
        }

        public void Clear()
        {
            Dispatcher.InvokeAsync(() =>
            {
                Output.Inlines.Clear();
            });
        }

        public void WriteLine(string message)
        {
            Debug.WriteLine(message);

            Dispatcher.InvokeAsync(() => {
                Output.Inlines.Add(message + "\n");
                Scroller.ScrollToEnd();
            });
        }
    }
}
