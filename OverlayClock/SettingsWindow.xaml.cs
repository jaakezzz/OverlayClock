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
        }

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // Prevents crashes if the slider fires before the window is fully loaded
            if (_mainWindow == null) return;

            // Convert the 0.1 - 1.0 slider value into a 255-based Alpha byte
            byte alpha = (byte)(e.NewValue * 255);

            // Rebuild the Hex color (Alpha, Red, Green, Blue) and apply it to the text.
            // This leaves the drop shadow completely untouched
            _mainWindow.ClockText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, 255, 255, 255));
        }

        private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_mainWindow == null) return;

            // 1. Push the new font size to the clock
            _mainWindow.ClockText.FontSize = e.NewValue;

            // 2. Dynamically calculate a negative top margin to counter the font's internal padding.
            double topOffset = (e.NewValue * -0.35) + 5.6;

            // 3. Apply the dynamic margin (Left, Top, Right, Bottom)
            _mainWindow.ClockText.Margin = new Thickness(0, topOffset, 0, 0);
        }
    }
}