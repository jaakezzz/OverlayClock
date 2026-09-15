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

            // Set the Horizontal and Vertical Padding sliders to match the clock's current padding multipliers
            HPadSlider.Value = _mainWindow.HorizontalPaddingMultiplier;
            VPadSlider.Value = _mainWindow.VerticalPaddingMultiplier;

            // Find all connected monitors and add them to the dropdown
            var screens = System.Windows.Forms.Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                // Label the primary monitor clearly for the user
                string label = screens[i].Primary ? $"Display {i + 1} (Primary)" : $"Display {i + 1}";
                MonitorComboBox.Items.Add(label);
            }

            // Set the dropdown to match the clock's current monitor
            MonitorComboBox.SelectedIndex = _mainWindow.CurrentMonitorIndex < screens.Length ? _mainWindow.CurrentMonitorIndex : 0;
        }

        // Trigger a save to the text file automatically when the user closes the settings window
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _mainWindow?.SaveSettings();
        }

        // ----------------
        // DISPLAY SETTINGS
        // ----------------

        private void MonitorComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_mainWindow == null || MonitorComboBox.SelectedIndex == -1) return;

            // Update the main window's tracker and command it to jump to the new screen
            _mainWindow.CurrentMonitorIndex = MonitorComboBox.SelectedIndex;
            _mainWindow.MoveToMonitor(_mainWindow.CurrentMonitorIndex);
        }

        // -------------
        // TEXT SETTINGS
        // -------------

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

        // -------------------
        // BACKGROUND SETTINGS
        // -------------------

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

        private void HPadSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mainWindow == null) return;
            _mainWindow.HorizontalPaddingMultiplier = e.NewValue;
            _mainWindow.RefreshClockLayout();
        }

        private void VPadSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mainWindow == null) return;
            _mainWindow.VerticalPaddingMultiplier = e.NewValue;
            _mainWindow.RefreshClockLayout();
        }

        // ----------------
        // RESTORE DEFAULTS
        // ----------------

        private void DefaultsButton_Click(object sender, RoutedEventArgs e)
        {
            if (_mainWindow == null) return;

            // 1. Reset the Main Window to your original XAML values
            _mainWindow.ClockText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(128, 255, 255, 255)); // #80FFFFFF
            _mainWindow.ClockBackground.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0, 0, 0, 0)); // #00000000

            var defaultFont = new System.Windows.Media.FontFamily("Segoe UI");
            _mainWindow.ClockText.FontFamily = defaultFont;
            _mainWindow.GhostText.FontFamily = defaultFont;

            _mainWindow.ClockText.FontSize = 16;
            _mainWindow.GhostText.FontSize = 16;

            _mainWindow.HorizontalPaddingMultiplier = 0.375;
            _mainWindow.VerticalPaddingMultiplier = 0.375;

            _mainWindow.RefreshClockLayout();

            // 2. Update the UI sliders in this window to match the reset
            SizeSlider.Value = 16;
            OpacitySlider.Value = 0.5;
            BgOpacitySlider.Value = 0;
            HPadSlider.Value = 0.375;
            VPadSlider.Value = 0.375;

            // 3. Scan the combobox to re-select the default font visually
            foreach (System.Windows.Media.FontFamily font in FontComboBox.Items)
            {
                if (font.Source == "Segoe UI")
                {
                    FontComboBox.SelectedItem = font;
                    break;
                }
            }
        }
    }
}