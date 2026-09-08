using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Media;

namespace OverlayClock
{
    public partial class MainWindow : Window
    {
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

            // Calculate exact top-right placement on load
            this.Loaded += (s, e) =>
            {
                // 20 pixels of padding from the top and right edges
                double padding = 1;

                this.Top = padding;
                // PrimaryScreenWidth automatically accounts for Windows Display Scaling/Zoom
                this.Left = SystemParameters.PrimaryScreenWidth - this.Width - padding;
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
 
            trayIcon.Icon = System.Drawing.SystemIcons.Application;     // For now, use a default built-in Windows icon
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
                // Convert colors and fonts to standard string formats
                string textColor = ((SolidColorBrush)ClockText.Foreground).Color.ToString();
                string bgColor = ((SolidColorBrush)ClockBackground.Background).Color.ToString();
                string font = ClockText.FontFamily.Source;
                string size = ClockText.FontSize.ToString();

                string[] lines = { textColor, bgColor, font, size };
                System.IO.File.WriteAllLines("settings.txt", lines);
            }
            catch { /* Silently ignore file locking issues during shutdown */ }
        }

        public void LoadSettings()
        {
            try
            {
                if (System.IO.File.Exists("settings.txt"))
                {
                    string[] lines = System.IO.File.ReadAllLines("settings.txt");
                    if (lines.Length >= 4)
                    {
                        // Convert strings back to WPF objects
                        ClockText.Foreground = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(lines[0]));
                        ClockBackground.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(lines[1]));

                        var savedFont = new System.Windows.Media.FontFamily(lines[2]);
                        ClockText.FontFamily = savedFont;
                        GhostText.FontFamily = savedFont;

                        if (double.TryParse(lines[3], out double size))
                        {
                            ClockText.FontSize = size;
                            GhostText.FontSize = size;
                        }
                    }
                }
            }
            catch { /* If the file is corrupted, the app will just fall back to the XAML defaults */ }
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
            // Multipliers: 0.375 yields exactly 6px at size 16.
            double hPad = size * 0.375;
            double vPad = size * 0.375;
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