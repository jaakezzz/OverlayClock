using System;
using System.Windows;
using System.Windows.Media;

namespace OverlayClock
{
    public partial class SettingsWindow : Window
    {
        // Holds the reference to our main clock window
        private MainWindow _mainWindow;

        public SettingsWindow(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;

            // Set the Size slider to perfectly match whatever the clock currently is
            SizeSlider.Value = _mainWindow.ClockText.FontSize;

            // Set the Opacity slider to match the current alpha value of the text
            var currentTextColor = ((SolidColorBrush)_mainWindow.ClockText.Foreground).Color;
            OpacitySlider.Value = currentTextColor.A / 255.0;

            // Set the Background Opacity slider to match the current alpha value of the background
            var currentBgColor = ((SolidColorBrush)_mainWindow.ClockBackground.Background).Color;
            BgOpacitySlider.Value = currentBgColor.A / 255.0;

            // Set the Font dropdown to match the clock's current font
            FontComboBox.SelectedItem = _mainWindow.ClockText.FontFamily;
        }

        // ------------------
        // TEXT SETTINGS
        // ------------------

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // Prevents crashes if the slider fires before the window is fully loaded
            if (_mainWindow == null) return;

            // Convert the 0.1 - 1.0 slider value into a 255-based Alpha byte
            byte alpha = (byte)(e.NewValue * 255);

            // Grab the current color so we don't accidentally turn it back to white
            var currentColor = ((SolidColorBrush)_mainWindow.ClockText.Foreground).Color;

            // Rebuild the Hex color (Alpha, Red, Green, Blue) and apply it to the text.
            // This leaves the drop shadow completely untouched
            _mainWindow.ClockText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, currentColor.R, currentColor.G, currentColor.B));
        }

        private void ColorButton_Click(object sender, RoutedEventArgs e)
        {
            // Spawn the classic Windows color palette
            using (var dialog = new System.Windows.Forms.ColorDialog())
            {
                dialog.AllowFullOpen = true;

                // Show the dialog and check if they clicked "OK"
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    // Grab the current alpha from our slider so the opacity doesn't reset
                    byte currentAlpha = (byte)(OpacitySlider.Value * 255);

                    // Combine our Slider Alpha with the Dialog's RGB
                    _mainWindow.ClockText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(currentAlpha, dialog.Color.R, dialog.Color.G, dialog.Color.B));
                }
            }
        }

        // ------------------
        // BACKGROUND SETTINGS
        // ------------------

        private void BgOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mainWindow == null) return;

            byte alpha = (byte)(e.NewValue * 255);
            var currentColor = ((SolidColorBrush)_mainWindow.ClockBackground.Background).Color;

            _mainWindow.ClockBackground.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, currentColor.R, currentColor.G, currentColor.B));
        }

        private void BgColorButton_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new System.Windows.Forms.ColorDialog())
            {
                dialog.AllowFullOpen = true;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    byte currentAlpha = (byte)(BgOpacitySlider.Value * 255);
                    _mainWindow.ClockBackground.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(currentAlpha, dialog.Color.R, dialog.Color.G, dialog.Color.B));
                }
            }
        }

        private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mainWindow == null) return;

            // Push the new font size to the clock
            _mainWindow.ClockText.FontSize = e.NewValue;

            // Push the new font size to the ghost text as well, so it matches
            _mainWindow.GhostText.FontSize = e.NewValue;

            // Trigger the main window to update its own layout
            _mainWindow.RefreshClockLayout();
        }

        private void FontComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_mainWindow == null || FontComboBox.SelectedItem == null) return;

            // Cast the selected item to a WPF FontFamily and apply it to both texts
            var newFont = (System.Windows.Media.FontFamily)FontComboBox.SelectedItem;
            _mainWindow.ClockText.FontFamily = newFont;
            _mainWindow.GhostText.FontFamily = newFont;

            // Trigger the main window to update its own layout
            _mainWindow.RefreshClockLayout();
        }
    }
}