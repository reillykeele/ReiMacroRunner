using ReiMacroRunner.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ReiMacroRunner.Controls
{
    public partial class CreateMacroDialogWindow: Window
    {
        private string MacroName = string.Empty;
        private string MacroFilePath = string.Empty;

        private TextBox input1TextBox;
        private TextBox input2TextBox;

        public CreateMacroDialogWindow()
        {
            //InitializeComponent();

            Title = "Create macro";
            Width = 400;
            Height = 220;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;

            // Create Grid
            Grid grid = new Grid();
            grid.Margin = new Thickness(15);

            // Define rows
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // First label
            TextBlock label1Block = new TextBlock
            {
                Text = "Name",
                Margin = new Thickness(0, 0, 0, 5)
            };
            Grid.SetRow(label1Block, 0);
            grid.Children.Add(label1Block);

            // First input
            input1TextBox = new TextBox
            {
                Text = string.Empty,
                Margin = new Thickness(0, 0, 0, 15)
            };
            Grid.SetRow(input1TextBox, 1);
            grid.Children.Add(input1TextBox);

            // Second label
            TextBlock label2Block = new TextBlock
            {
                Text = "Path",
                Margin = new Thickness(0, 0, 0, 5)
            };
            Grid.SetRow(label2Block, 2);
            grid.Children.Add(label2Block);

            // Second input
            input2TextBox = new TextBox
            {
                Text = AppDomain.CurrentDomain.BaseDirectory,
                Margin = new Thickness(0, 0, 0, 15)
            };
            Grid.SetRow(input2TextBox, 3);
            grid.Children.Add(input2TextBox);

            // Buttons
            StackPanel buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            Grid.SetRow(buttonPanel, 5);

            Button okButton = new Button
            {
                Content = "OK",
                Width = 80,
                Margin = new Thickness(0, 0, 10, 0),
                IsDefault = true
            };
            okButton.Click += OkButton_Click;
            buttonPanel.Children.Add(okButton);

            Button cancelButton = new Button
            {
                Content = "Cancel",
                Width = 80,
                IsCancel = true
            };
            cancelButton.Click += CancelButton_Click;
            buttonPanel.Children.Add(cancelButton);

            grid.Children.Add(buttonPanel);

            Content = grid;

            input1TextBox.Focus();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            MacroName = input1TextBox.Text;
            MacroFilePath = input2TextBox.Text;

            DialogResult = true;
        }

        private void CancelButton_Click(object snder, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        public static new BatchMacro? Show()
        {
            var dialog = new CreateMacroDialogWindow
            {
                Owner = Application.Current.MainWindow
            };

            if (dialog.ShowDialog() == true)
                return new BatchMacro { Name = dialog.MacroName, FilePath = dialog.MacroFilePath };

            return null;
        }
    }
}
