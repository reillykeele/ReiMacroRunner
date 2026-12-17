using ReiMacroRunner.Data;
using System.Windows;
using System.Windows.Controls;

namespace ReiMacroRunner
{
    public partial class MainWindow : Window
    {
        private readonly MacroService MacroService = new();

        public MainWindow()
        {
            InitializeComponent();

            MacroService.MacrosChanged += OnMacrosChanged;
            MacroService.LoadConfig();
        }

        public void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            LogViewer.Clear();
        }

        public void AddMacro_Click(object sender, RoutedEventArgs e)
        {
            // TODO
            MessageBox.Show(
                "Title",
                "Caption",
                MessageBoxButton.OK,
                MessageBoxImage.Question
                );
        }

        public void LoadScripts_Click(object sender, RoutedEventArgs e)
        {
            MacroService.LoadScripts();
        }

        private void OnMacrosChanged()
        {
            // MacrosChanged can fire from the macro thread
            Dispatcher.InvokeAsync(UpdateMacros);
        }

        void UpdateMacros()
        {
            MacroList.Children.Clear();

            foreach (var macro in MacroService.Macros)
            {
                var macroButton = new Button
                {
                    Content = macro.Name,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 0, 6, 0),
                    DataContext = macro,
                    IsEnabled = !MacroService.IsRunning
                };
                macroButton.Click += MacroMacro_OnClick;

                MacroList.Children.Add(macroButton);
            }
        }

        public void MacroMacro_OnClick(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: Macro macro })
                return;

            LogViewer.Clear();
            MacroService.ExecuteMacro(macro);
        }
    }
}
