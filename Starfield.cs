using System;
using System.Collections.Generic;
using System.Drawing;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public class StarfieldForm : Form
{
    // --- Win32 Power Management API ---
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);

    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;

    private class Star
    {
        public double X, Y, Z;
    }

    private Timer timer;
    private List<Star> stars = new List<Star>();
    private Random rand = new Random();
    private Point lastMousePos = Point.Empty;

    // Adjustable Parameters
    private double warpSpeed = 1.5;
    private const double MIN_SPEED = 0.2;
    private const double MAX_SPEED = 60.0;
    
    private const int MIN_STARS = 100;
    private const int MAX_STARS = 1000000;

    // Stores original brightness level to restore upon exit
    private byte originalBrightness = 50; 

    public StarfieldForm()
    {
        // Prevent display turn-off & sleep while app is active
        SetThreadExecutionState(ES_CONTINUOUS | ES_DISPLAY_REQUIRED | ES_SYSTEM_REQUIRED);

        // === Full Screen, Dark Setup ===
        this.FormBorderStyle = FormBorderStyle.None;
        this.WindowState = FormWindowState.Maximized;
        this.TopMost = true;
        this.BackColor = Color.Black;
        this.Bounds = Screen.PrimaryScreen.Bounds;
        this.DoubleBuffered = true;
        this.ShowInTaskbar = false;

// Loads the embedded /win32icon into the Window and Taskbar automatically
try {
    this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
} catch { }

        Cursor.Hide();

        // Save original brightness and set screen to 0%
        originalBrightness = GetCurrentBrightness();
        SetBrightness(0);

        // Defaults: 2,500 stars
        SetStarCount(2500);

        // === Keyboard Navigation ===
        this.KeyDown += OnKeyDown;
        this.MouseDown += (s, e) => CloseApp();
        this.MouseMove += (s, e) => {
            if (!lastMousePos.IsEmpty && (Math.Abs(Cursor.Position.X - lastMousePos.X) > 10 || Math.Abs(Cursor.Position.Y - lastMousePos.Y) > 10))
                CloseApp();
            lastMousePos = Cursor.Position;
        };

        // === Animation Loop (~60 FPS) ===
        timer = new Timer();
        timer.Interval = 16;
        timer.Tick += (s, e) => {
            UpdateStars();
            this.Invalidate();
        };
        timer.Start();
    }

    // --- WMI Brightness Helper Methods ---
    private byte GetCurrentBrightness()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    return (byte)obj["CurrentBrightness"];
                }
            }
        }
        catch { /* Fallback if WMI brightness is unsupported on external monitors */ }
        return 50;
    }

    private void SetBrightness(byte targetBrightness)
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    obj.InvokeMethod("WmiSetBrightness", new object[] { 1, targetBrightness });
                }
            }
        }
        catch { /* WMI Brightness methods require laptop/built-in display drivers */ }
    }

    private void SetStarCount(int targetCount)
    {
        targetCount = Math.Max(MIN_STARS, Math.Min(MAX_STARS, targetCount));

        while (stars.Count < targetCount)
        {
            Star s = new Star();
            ResetStar(s, true);
            stars.Add(s);
        }
        while (stars.Count > targetCount)
        {
            stars.RemoveAt(stars.Count - 1);
        }
    }

    private void ResetStar(Star star, bool randomZ)
    {
        star.X = (rand.NextDouble() - 0.5) * 4000;
        star.Y = (rand.NextDouble() - 0.5) * 4000;
        star.Z = randomZ ? rand.NextDouble() * 1000 + 1 : 1000;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Up:
                warpSpeed = Math.Min(MAX_SPEED, warpSpeed + 0.5);
                break;
            case Keys.Down:
                warpSpeed = Math.Max(MIN_SPEED, warpSpeed - 0.5);
                break;
            case Keys.Right:
                int addStep = stars.Count >= 10000 ? 5000 : 500;
                SetStarCount(stars.Count + addStep);
                break;
            case Keys.Left:
                int removeStep = stars.Count > 10000 ? 5000 : 500;
                SetStarCount(stars.Count - removeStep);
                break;
            case Keys.Escape:
            case Keys.Space:
            case Keys.Enter:
                CloseApp();
                break;
        }
    }

    private void UpdateStars()
    {
        for (int i = 0; i < stars.Count; i++)
        {
            stars[i].Z -= warpSpeed;

            if (stars[i].Z <= 0)
            {
                ResetStar(stars[i], false);
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;

        int cx = this.Width / 2;
        int cy = this.Height / 2;

        using (SolidBrush brush = new SolidBrush(Color.Black))
        {
            for (int i = 0; i < stars.Count; i++)
            {
                Star s = stars[i];

                double k = 400.0 / s.Z;
                int px = (int)(s.X * k) + cx;
                int py = (int)(s.Y * k) + cy;

                if (px >= 0 && px < this.Width && py >= 0 && py < this.Height)
                {
                    int size = Math.Max(1, (int)((1000 - s.Z) / 250));

                    int brightness = Math.Min(160, Math.Max(40, (int)((1000 - s.Z) / 1000 * 160)));
                    brush.Color = Color.FromArgb(brightness, brightness, brightness);

                    g.FillRectangle(brush, px - size / 2, py - size / 2, size, size);
                }
            }
        }
    }

    private void CloseApp()
    {
        timer.Stop();
        timer.Dispose();

        // Restore original screen brightness before closing
        SetBrightness(originalBrightness);

        // Restore normal Windows power/screen-off behavior
        SetThreadExecutionState(ES_CONTINUOUS);

        Cursor.Show();
        Application.Exit();
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new StarfieldForm());
    }
}