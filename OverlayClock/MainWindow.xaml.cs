using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Media;
using System.Collections.Generic;

namespace OverlayClock
{
    public partial class MainWindow : Window
    {
        public int CurrentMonitorIndex { get; set; } = 0;
        public double HorizontalPaddingMultiplier { get; set; } = 0.375;
        public double VerticalPaddingMultiplier { get; set; } = 0.375;

        // Win32 API imports for making the window click-through
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        // Win32 API import for reading global keystrokes
        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;

        // Declare the system tray icon variable at the class level so the whole window can access it
        private System.Windows.Forms.NotifyIcon trayIcon;

        public MainWindow()
        {
            InitializeComponent();

            // Load saved user preferences before doing any math
            LoadSettings();

            // Run the layout math immediately so it looks perfect before settings are ever opened
            RefreshClockLayout();

            this.Loaded += (s, e) =>
            {
                // We use the new MoveToMonitor method to handle placement dynamically
                MoveToMonitor(CurrentMonitorIndex);
            };

            // Set up a timer to run every 100 milliseconds
            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.Tick += Timer_Tick;
            timer.Start();

            // -----------------
            // SYSTEM TRAY SETUP
            // -----------------

            trayIcon = new System.Windows.Forms.NotifyIcon();

            // Load the embedded icon
            var iconStream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Clock_128.ico")).Stream;
            
            trayIcon.Icon = new System.Drawing.Icon(iconStream);
            trayIcon.Text = "Overlay Clock";
            trayIcon.Visible = true;

            // Create the right-click menu
            trayIcon.ContextMenuStrip = new System.Windows.Forms.ContextMenuStrip();

            // Add a "Settings" button. When clicked, it fires the 'OpenSettings_Click' method
            trayIcon.ContextMenuStrip.Items.Add("Settings", null, OpenSettings_Click);

            // Add a "Quit" button. When clicked, it fires the 'Quit_Click' method
            trayIcon.ContextMenuStrip.Items.Add("Quit", null, Quit_Click);
        }

        // ----------------------
        // SAVE & LOAD SYSTEM
        // ----------------------
        public void SaveSettings()
        {
            try
            {
                // We now explicitly label every value so order doesn't matter
                var lines = new System.Collections.Generic.List<string>
                {
                    $"TextColor={((SolidColorBrush)ClockText.Foreground).Color}",
                    $"BgColor={((SolidColorBrush)ClockBackground.Background).Color}",
                    $"Font={ClockText.FontFamily.Source}",
                    $"Size={ClockText.FontSize}",
                    $"Monitor={CurrentMonitorIndex}",
                    $"HPad={HorizontalPaddingMultiplier}",
                    $"VPad={VerticalPaddingMultiplier}"
                };

                System.IO.File.WriteAllLines("settings.txt", lines);
            }
            catch { /* Silently ignore file locking issues during shutdown */ }
        }

        public void LoadSettings()
        {
            try
            {
                if (!System.IO.File.Exists("settings.txt")) return;

                string[] lines = System.IO.File.ReadAllLines("settings.txt");

                // 1. Parse the file into a searchable Dictionary
                var settingsDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (string line in lines)
                {
                    int equalsIndex = line.IndexOf('=');
                    if (equalsIndex > 0)
                    {
                        string key = line.Substring(0, equalsIndex).Trim();
                        string value = line.Substring(equalsIndex + 1).Trim();
                        settingsDict[key] = value;
                    }
                }

                // 2. Safely apply settings ONLY if the dictionary actually contains them

                if (settingsDict.TryGetValue("TextColor", out string tc))
                    ClockText.Foreground = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(tc));

                if (settingsDict.TryGetValue("BgColor", out string bg))
                    ClockBackground.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(bg));

                if (settingsDict.TryGetValue("Font", out string font))
                {
                    var savedFont = new System.Windows.Media.FontFamily(font);
                    ClockText.FontFamily = savedFont;
                    GhostText.FontFamily = savedFont;
                }

                if (settingsDict.TryGetValue("Size", out string sizeStr) && double.TryParse(sizeStr, out double size))
                {
                    ClockText.FontSize = size;
                    GhostText.FontSize = size;
                }

                if (settingsDict.TryGetValue("Monitor", out string monStr) && int.TryParse(monStr, out int monitor))
                    CurrentMonitorIndex = monitor;

                if (settingsDict.TryGetValue("HPad", out string hPadStr) && double.TryParse(hPadStr, out double hPad))
                    HorizontalPaddingMultiplier = hPad;

                if (settingsDict.TryGetValue("VPad", out string vPadStr) && double.TryParse(vPadStr, out double vPad))
                    VerticalPaddingMultiplier = vPad;
            }
            catch { /* If the file has garbage data, it fails gracefully to XAML defaults */ }
        }

        public void MoveToMonitor(int monitorIndex)
        {
            var screens = System.Windows.Forms.Screen.AllScreens;

            // Fallback to the primary monitor if their saved monitor is currently unplugged
            if (monitorIndex < 0 || monitorIndex >= screens.Length)
            {
                monitorIndex = 0;
            }

            var targetScreen = screens[monitorIndex];

            // Grab the active WPF DPI scaling multipliers
            PresentationSource source = PresentationSource.FromVisual(this);
            double dpiX = 1.0;
            double dpiY = 1.0;

            if (source != null && source.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformFromDevice.M11;
                dpiY = source.CompositionTarget.TransformFromDevice.M22;
            }

            double padding = 1;

            // Multiply the physical screen coordinates by the DPI multiplier to get exact WPF coordinates
            double dipRight = targetScreen.Bounds.Right * dpiX;
            double dipTop = targetScreen.Bounds.Top * dpiY;

            this.Left = dipRight - this.Width - padding;
            this.Top = dipTop + padding;
        }

        // ----------------------
        // DYNAMIC LAYOUT MATH
        // ----------------------
        public void RefreshClockLayout()
        {
            double size = ClockText.FontSize;
            var fontFamily = ClockText.FontFamily;
            var weight = ClockText.FontWeight;
            var style = ClockText.FontStyle;
            var stretch = ClockText.FontStretch;

            var typeface = new Typeface(fontFamily, style, weight, stretch);

            // Double-Crop Math
            double topPadding = (fontFamily.Baseline - typeface.CapsHeight) * size;
            double bottomPadding = (fontFamily.LineSpacing - fontFamily.Baseline) * size;

            Thickness skinTightMargin = new Thickness(0, -topPadding, 0, -bottomPadding);
            ClockText.Margin = skinTightMargin;
            GhostText.Margin = skinTightMargin;

            // Proportional Background Padding
            double hPad = size * HorizontalPaddingMultiplier;
            double vPad = size * VerticalPaddingMultiplier;
            ClockBackground.Padding = new Thickness(hPad, vPad, hPad, vPad);
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            // 1. Update the clock text
            ClockText.Text = DateTime.Now.ToString("h:mm tt");

            // 2. Listen for Settings Hotkey: Ctrl (0x11) + Alt (0x12) + S (0x79)
            if ((GetAsyncKeyState(0x11) & 0x8000) != 0 &&
                (GetAsyncKeyState(0x12) & 0x8000) != 0 &&
                (GetAsyncKeyState(0x79) & 0x8000) != 0)
            {
                // We pass 'null' because there is no physical button acting as the sender
                OpenSettings_Click(null, EventArgs.Empty);
            }

            // 3. Listen for Quit Hotkey: Ctrl (0x11) + Alt (0x12) + F12 (0x7B)
            if ((GetAsyncKeyState(0x11) & 0x8000) != 0 &&
                (GetAsyncKeyState(0x12) & 0x8000) != 0 &&
                (GetAsyncKeyState(0x7B) & 0x8000) != 0)
            {
                // This now safely routes through the tray icon cleanup before shutting down
                Quit_Click(null, EventArgs.Empty);
            }
        }

        // ----------------------
        // TRAY ICON CLICK EVENTS
        // ----------------------

        // A variable to track the settings window
        private SettingsWindow? settingsWindow;

        private void OpenSettings_Click(object? sender, EventArgs e)
        {
            // If the window doesn't exist, or the user closed it and it is no longer loaded, build a new one.
            if (settingsWindow == null || !settingsWindow.IsLoaded)
            {
                // We pass 'this' so the SettingsWindow knows exactly which MainWindow to manipulate
                settingsWindow = new SettingsWindow(this);
                settingsWindow.Show();
            }
            else
            {
                // If it is already open, just bring it to the front so they can see it
                settingsWindow.Activate();
            }
        }

        private void Quit_Click(object? sender, EventArgs e)
        {
            SaveSettings(); // Save user preferences before quitting

            // *A classic WinForms bug leaves "ghost" icons in the tray if you force-close the app*
            // Manually hide and destroy the icon memory before shutting down...
            trayIcon.Visible = false;
            trayIcon.Dispose();

            // Safely shut down the WPF application.
            System.Windows.Application.Current.Shutdown();
        }

        // This runs the moment the window renders
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            // Apply the click-through transparency styles
            var hwnd = new WindowInteropHelper(this).Handle;
            int extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TRANSPARENT);
        }
    }
}