using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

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

        public MainWindow()
        {
            InitializeComponent();

            // Calculate exact top-right placement on load
            this.Loaded += (s, e) =>
            {
                // 20 pixels of padding from the top and right edges
                double padding = 5;

                this.Top = padding;
                // PrimaryScreenWidth automatically accounts for Windows Display Scaling/Zoom!
                this.Left = SystemParameters.PrimaryScreenWidth - this.Width - padding;
            };

            // Set up a timer to run every 100 milliseconds
            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            // 1. Update the clock text
            ClockText.Text = DateTime.Now.ToString("h:mm tt");

            // 2. Listen for Ctrl (0x11) + Alt (0x12) + F12 (0x7B) to quit
            if ((GetAsyncKeyState(0x11) & 0x8000) != 0 &&
                (GetAsyncKeyState(0x12) & 0x8000) != 0 &&
                (GetAsyncKeyState(0x7B) & 0x8000) != 0)
            {
                Application.Current.Shutdown();
            }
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