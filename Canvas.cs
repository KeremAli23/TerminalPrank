using System;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Each surface is a private, in-memory RGB pixel array. No screen capture.
internal sealed class Canvas : IDisposable
{
    internal readonly int W, H;
    internal readonly int[] Pixels;
    internal readonly Bitmap Image;
    private GCHandle stable;

    internal Canvas(int w, int h)
    {
        W = w;
        H = h;
        Pixels = new int[checked(w * h)];
        stable = GCHandle.Alloc(Pixels, GCHandleType.Pinned);
        Image = new Bitmap(w, h, w * 4, PixelFormat.Format32bppRgb, stable.AddrOfPinnedObject());
    }

    internal Graphics Begin()
    {
        Graphics g = Graphics.FromImage(Image);
        g.PageUnit = GraphicsUnit.Pixel;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        return g;
    }

    internal void DisposePixels()
    {
        if (stable.IsAllocated) stable.Free();
    }

    public void Dispose()
    {
        Image.Dispose();
        DisposePixels();
    }
}

internal static class Ink
{
    internal static readonly StringFormat Text = MakeFormat();

    private static StringFormat MakeFormat()
    {
        StringFormat fmt = (StringFormat)StringFormat.GenericTypographic.Clone();
        fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        return fmt;
    }

    internal static int Round(double n) { return (int)Math.Round(n); }
    internal static double Limit(double n) { return Math.Max(0, Math.Min(1, n)); }
    internal static int Mix(int rgb, double k)
    {
        int v = (int)(Limit(k) * 256);
        return (int)((((uint)(rgb & 0xff00ff) * v >> 8) & 0xff00ff) | (((rgb & 0xff00) * v >> 8) & 0xff00));
    }

    internal static Color ColorOf(int rgb) { return Color.FromArgb(unchecked((int)0xff000000) | rgb); }
    internal static void Print(Graphics g, Font font, string value, int rgb, float x, float y)
    {
        using (var brush = new SolidBrush(ColorOf(rgb)))
            g.DrawString(value, font, brush, x, y, Text);
    }

    internal static float Width(Graphics g, Font f, string value)
    {
        return g.MeasureString(value, f, 20000, Text).Width;
    }

    internal static Font Mono(float size, bool bold)
    {
        return new Font("Consolas", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    }

    // A separable box blur for the light spilling from the phosphor glyphs.
    internal static byte[] Blur(byte[] src, int w, int h, int radius, int passes)
    {
        byte[] tmp = new byte[w*h], dst = new byte[w*h];
        int len = radius * 2 + 1;
        for (int pass = 0; pass < passes; ++pass)
        {
            for (int y = 0; y < h; y++)
            {
                int o = y * w, sum = 0;
                for (int x = -radius; x < w; x++)
                {
                    if (x + radius < w) sum += src[o + x + radius];
                    if (x - radius > 0) sum -= src[o + x - radius - 1];
                    if (x >= 0) tmp[o + x] = (byte)((sum + len/2) / len);
                }
            }
            for (int x = 0; x < w; x++)
            {
                int sum = 0;
                for (int y = -radius; y < h; y++)
                {
                    if (y + radius < h) sum += tmp[(y + radius)*w+x];
                    if (y - radius > 0) sum -= tmp[(y - radius - 1)*w+x];
                    if (y >= 0) dst[y*w+x] = (byte)((sum + len/2) / len);
                }
            }
            src = dst;
        }
        return dst;
    }

    internal static string Hex(Random rng, int digits)
    {
        const string hex = "0123456789ABCDEF";
        char[] a = new char[digits];
        for (int i=0; i<digits; i++) a[i] = hex[rng.Next(16)];
        return new string(a);
    }

    internal static string Dump(Random rng, int n)
    {
        char[] line = new char[n*3];
        const string hex = "0123456789ABCDEF";
        for (int i=0; i<n; ++i)
        {
            line[i*3] = hex[rng.Next(16)];
            line[i*3+1] = hex[rng.Next(16)];
            line[i*3+2] = ' ';
        }
        return new string(line);
    }
}

// All strings that resemble a local path, application, address or log entry
// are stage props. They are never passed to the OS or used for I/O.
internal static class Props
{
    internal static readonly string[] Files = {
        @"Belgeler\Proje\Sunum.pptx", @"Resimler\Kamera\IMG_0482.jpg",
        @"Masaüstü\Rapor.xlsx", @"Belgeler\Notlar.txt",
        @"Belgeler\Arşiv\Plan.pdf", @"Resimler\Tatil\DSC_0231.jpg",
        @"Masaüstü\Takvim.pdf", @"İndirilenler\Belge_01.pdf",
        @"Videolar\Klip_003.mp4", @"Belgeler\Taslak.docx",
        @"Masaüstü\Yedek.zip", @"İndirilenler\liste.csv",
        @"Belgeler\Çalışma.xlsx", @"Resimler\Ekran Alıntısı.png",
        @"Masaüstü\Proje\index.html", @"Belgeler\Tasarım\Kapak.psd",
        @"Resimler\2025\IMG_6743.jpg", @"Masaüstü\Arşiv\Tablo.xlsx",
        @"Belgeler\Toplantı.docx", @"İndirilenler\CV.pdf",
        @"Müzik\Kayıt_04.wav", @"Resimler\DCIM\IMG_4195.jpg",
        @"Belgeler\Liste_02.xlsx", @"Masaüstü\Okul\Ödev.docx",
        @"Belgeler\Etkinlik.ics", @"Videolar\Kayıt_2025.mp4",
        @"Belgeler\Projeler\logo.svg", @"Masaüstü\Yedek_02.rar",
        @"İndirilenler\Katalog.pdf", @"Belgeler\Özet.docx"
    };
    internal static readonly string[] Apps = {
        "explorer.exe", "notepad.exe", "msedge.exe", "chrome.exe", "Discord.exe",
        "RuntimeBroker.exe", "WINWORD.EXE", "OneDrive.exe", "mspaint.exe",
        "CalculatorApp.exe", "SearchApp.exe", "msedgewebview2.exe", "Photos.exe",
        "Spotify.exe", "GameBar.exe", "steam.exe", "ShellExperienceHost.exe",
        "Code.exe", "EXCEL.EXE", "SnippingTool.exe", "Teams.exe", "firefox.exe"
    };
    internal static readonly string[] Modules = {
        "ntdll.dll", "kernel32.dll", "kernelbase.dll", "user32.dll", "dwmapi.dll",
        "comctl32.dll", "uxtheme.dll", "gdi32.dll", "sechost.dll", "ole32.dll",
        "winmm.dll", "msvcrt.dll", "shell32.dll", "shlwapi.dll", "advapi32.dll",
        "dwrite.dll", "imm32.dll", "win32u.dll", "setupapi.dll", "d2d1.dll"
    };
}
