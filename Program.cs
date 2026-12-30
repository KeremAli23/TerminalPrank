using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

internal sealed class MainForm : Form
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer timer = new();
    private readonly WindowShow windows;
    private readonly StreamScene stream;
    private readonly Alert alert;
    private Canvas? frame;

    public MainForm()
    {
        Text = "Terminal Simulation";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        TopMost = true;
        BackColor = Color.Black;
        DoubleBuffered = true;
        KeyPreview = true;

        windows = new WindowShow(Screen.PrimaryScreen!.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
        stream = new StreamScene(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
        alert = new Alert(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);

        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        timer.Interval = 16;
        timer.Tick += (_, _) =>
        {
            if (clock.Elapsed.TotalSeconds >= 15) { Close(); return; }
            Invalidate();
        };
        timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        double t = clock.Elapsed.TotalSeconds;
        int w = ClientSize.Width, h = ClientSize.Height;

        if (t < 6)
        {
            e.Graphics.Clear(Color.FromArgb(18, 18, 18));
            windows.Update(t);
            windows.Draw(e.Graphics, t);
        }
        else
        {
            frame ??= new Canvas(w, h);
            if (frame.W != w || frame.H != h)
            {
                frame.Dispose();
                frame = new Canvas(w, h);
            }

            if (t < 12)
            {
                stream.Draw(frame, t - 6);
                e.Graphics.DrawImageUnscaled(frame.Image, 0, 0);
            }
            else
            {
                alert.Draw(frame, t - 12);
                e.Graphics.DrawImageUnscaled(frame.Image, 0, 0);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Stop();
            timer.Dispose();
            windows.Dispose();
            stream.Dispose();
            alert.Dispose();
            frame?.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
