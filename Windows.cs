using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal sealed class WindowShow : IDisposable
{
    private sealed class Pane
    {
        internal Rectangle Box;
        internal double Start, End, Speed;
        internal int Sheet, Offset;
    }
    private readonly List<Pane> track = new List<Pane>();
    private readonly List<Pane> live = new List<Pane>();
    private readonly List<Bitmap> sheets = new List<Bitmap>();
    private readonly Random rng = new Random(124803);
    private readonly Font caption, console;
    private readonly double scale;
    private readonly int w, h, bar, line, rail;
    private int signature = -1;
    private const int Rows = 88;
    private const string Title = @"C:\Windows\System32\cmd.exe";
    private static readonly string[] tasks = { "relay", "viewdir", "imageinfo", "modules", "stream", "tracebuf", "router", "sync" };
    private static readonly string[] events = { "READ", "LINK", "SEND", "JOIN", "PUSH", "SYNC", "STAT" };

    internal WindowShow(int width, int height)
    {
        w=width; h=height;
        scale = Math.Max(.68, Math.Min(w / 1740.0, h / 1000.0));
        bar=S(29); rail=S(16); line=S(18);
        caption = new Font("Segoe UI", S(12), FontStyle.Regular, GraphicsUnit.Pixel);
        console = Ink.Mono(S(16), false);
        Schedule();
        for (int i=0; i<tasks.Length; ++i) sheets.Add(CreateSheet(i));
    }
    private int S(double x) { return Math.Max(1, Ink.Round(scale*x)); }
    private void Schedule()
    {
        int previous = -1;
        double t = 0;
        for (int i=0; t<6; ++i)
        {
            int q = rng.Next(4);
            if (q==previous) q = (q + 1 + rng.Next(3)) % 4;
            previous = q;
            double pw=.30+.255*rng.NextDouble(), ph=.3+.31*rng.NextDouble();
            double x=(1-pw)*((q%2)*.53+.47*rng.NextDouble());
            double y=(1-ph)*((q/2)*.53+.47*rng.NextDouble());
            if (i==0) { x=.10; y=.095; pw=.49; ph=.51; }
            if (i==1) { x=.47; y=.33; pw=.48; ph=.53; }
            if (i==2) { x=.22; y=.55; pw=.49; ph=.4; }
            if (i==3) { x=.31; y=.035; pw=.44; ph=.45; }
            if (i>4 && i%4==0) x=(q%2==0 ? .001 : .998-pw);
            if (i>4 && i%5==0) y=(q<2 ? 0 : 1-ph);
            if (w<h) { pw=Math.Min(.96, pw*1.65); x=(1-pw)*rng.NextDouble(); ph*=.75; y=(1-ph)*rng.NextDouble(); }

            int kind = i==0 ? 0 : (i*3+i/8)%8;
            Add(t, t+.54+rng.NextDouble()*1.22, x,y,pw,ph,kind, false);
            t += (.84+.32*rng.NextDouble())*(.045+.137*Math.Exp(-i*.059));
        }
        // These drawn windows reach the four corners before the hard cut.
        Add(2.45, 6, 0,0,.525,.56, 5, true);
        Add(2.7,  6, .515,.44,.485,.56, 1, true);
        Add(3.06, 6, 0,.51,.544,.49, 2, true);
        Add(3.33, 6, .511,0,.489,.515, 4, true);
        track.Sort(delegate(Pane a, Pane b) { return a.Start.CompareTo(b.Start); });
    }

    private void Add(double t, double end, double x, double y, double width, double height, int kind, bool anchor)
    {
        Pane p = new Pane();
        p.Start=t; p.End=end; p.Sheet=kind;
        p.Box = Rectangle.FromLTRB(Ink.Round(x*w), Ink.Round(y*h), Ink.Round((x+width)*w), Ink.Round((y+height)*h));
        p.Speed=anchor ? 22 : 16 + rng.Next(47);
        p.Offset=t==0 ? 5 : rng.Next(3)==0 || anchor ? rng.Next(15,36) : rng.Next(2,10);
        track.Add(p);
    }

    internal bool Update(double t)
    {
        int key = 0;
        live.Clear();
        for (int i=0; i<track.Count; ++i)
        {
            Pane p = track[i];
            if (p.Start<=t && p.End>t) { live.Add(p); key = unchecked(key*71+i+1); }
        }
        bool changed=key!=signature;
        signature=key;
        return changed;
    }

    internal Region Outline()
    {
        Region r=new Region();
        r.MakeEmpty();
        foreach (Pane p in live) r.Union(p.Box);
        return r;
    }

    private string Output(int kind, int n, ref int color)
    {
        string id = (n*37+1232).ToString("X4");
        string at = (n*16+0x41F270).ToString("X8");
        string count = rng.Next(1800,98450).ToString().PadLeft(7);
        string app = Props.Apps[n%Props.Apps.Length];
        string file = Props.Files[(n*7+3)%Props.Files.Length];
        string dll = Props.Modules[n%Props.Modules.Length];
        string tag=events[rng.Next(events.Length)];
        switch (kind)
        {
            case 0:
                if (n%8==0) {color=0x86eaaa; return "[ OK ]  channel_"+id+"     link established      buffer: 4096"; }
                return "  "+at+"  "+tag.PadRight(6)+"  queue 0x"+Ink.Hex(rng,4)+"   "+count+" bytes   "+Ink.Hex(rng,8);
            case 1:
                if (n%16==0) return @" Directory of C:\Users\Public\"+file.Split('\\')[0];
                return "  "+(n%27+1).ToString("00")+"."+(n%12+1).ToString("00")+".2025  1"+(n%9)+":"+(n*13%60).ToString("00")+"   "+count+"  "+file;
            case 2:
                if (n==0) return "Image Name                  PID   Session        Mem Usage";
                if (n==1) return "========================= ======= ============ ============";
                return app.PadRight(25)+(1220+n*64).ToString().PadLeft(7)+"   Console      "+count+" K";
            case 3:
                if (n%9==8) { color=0xe5e5e5; return "    -> Mapped "+(n+1)+" modules in "+(12+n*6)+" ms"; }
                return "0x00007FF"+Ink.Hex(rng,5)+"   "+count+@"   C:\Windows\System32\"+dll;
            case 4:
                if (n%6==0) {color=0x99ffb3; return " [ "+id+" ] STREAM  >>>  "+Ink.Hex(rng,12)+"    0x"+at; }
                color=0x6dc48a;
                return " "+at+"  "+Ink.Dump(rng,16)+"   "+Ink.Hex(rng,14);
            case 5:
                if (n%4==3) color=0x989898;
                return at+"  "+Ink.Dump(rng,8)+" "+Ink.Dump(rng,8)+"  |"+Ink.Hex(rng,14)+"|";
            case 6:
                if (n%13==0) { color=0xffcb65; return "[!]  Rebuilding route table  ::  entry 0x"+id; }
                return "  TCP    192.0.2."+(40+n%5)+":"+(49152+n*3)+"      198.51.100."+(n%40+10)+":443     ESTABLISHED";
            default:
                if (n%5==0) {color=0xdedede; return " [##########] 100%     "+count+" bytes   "+Ink.Hex(rng,8)+"    OK"; }
                return "  "+tag.PadRight(5)+"  "+count+@"  C:\Users\Public\"+file;
        }
    }

    private Bitmap CreateSheet(int kind)
    {
        int sw=Math.Min(w, S(980)), sh=(Rows+5)*line;
        Bitmap b = new Bitmap(sw, sh, PixelFormat.Format32bppRgb);
        using (Graphics g=Graphics.FromImage(b))
        {
            g.Clear(Color.Black);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Ink.Print(g, console, "Microsoft Windows [Version 10.0.19045.4046]",0xc9c9c9,0,0);
            Ink.Print(g, console, "(c) Microsoft Corporation. Tüm hakları saklıdır.",0xc9c9c9,0,line);
            Ink.Print(g, console, @"C:\Windows\System32>"+tasks[kind]+".exe",0xe0e0e0,0,3*line);
            for (int i=0; i<Rows; i++)
            {
                int rgb=0xc7c7c7;
                string txt=Output(kind,i,ref rgb);
                Ink.Print(g,console,txt,rgb,0,(4+i)*line);
            }
        }
        return b;
    }

    internal void Draw(Graphics g, double t)
    {
        g.SmoothingMode = SmoothingMode.None;
        // Draw front to back and clip covered areas.
        GraphicsState saved=g.Save();
        for (int i=live.Count-1; i>=0; --i)
        {
            Pane p=live[i];
            if (!g.IsVisible(p.Box)) continue;
            DrawOne(g,p,t,i==live.Count-1);
            g.ExcludeClip(p.Box);
        }
        g.Restore(saved);
    }

    private void DrawOne(Graphics g, Pane p, double time, bool active)
    {
        Rectangle b=p.Box;
        int x=b.X,y=b.Y,r=b.Right,bt=b.Bottom,top=y+bar;
        g.FillRectangle(Brushes.Black,b);
        g.FillRectangle(active?Brushes.White:Brushes.WhiteSmoke,x,y,b.Width,bar);
        g.DrawRectangle(active?Pens.DimGray:Pens.Gray,x,y,b.Width-1,b.Height-1);

        GraphicsState state = g.Save();
        g.SetClip(new Rectangle(x+1,top,Math.Max(1,b.Width-rail-1),Math.Max(1,b.Height-bar-1)),CombineMode.Intersect);
        int maxLines=Math.Max(1,(b.Height-bar-2)/line);
        int n=p.Offset+(int)((time-p.Start)*p.Speed);
        if (n>=Rows+3) n=Rows-22+n%24;
        int first=Math.Max(0,n-maxLines+1);
        int show=(n-first)*line;
        if (show>0)
        {
            GraphicsState part = g.Save();
            g.SetClip(new Rectangle(x,top,b.Width,show),CombineMode.Intersect);
            g.DrawImageUnscaled(sheets[p.Sheet],x+S(3),top-first*line);
            g.Restore(part);
        }
        if (n>3 && ((int)(time*6)%3!=0 || active))
            g.FillRectangle(Brushes.LightGray,x+S(3),top+show+line-S(3),S(8),S(2));
        g.Restore(state);

        int left=r-rail;
        g.FillRectangle(Brushes.WhiteSmoke,left,top,rail-1,bt-top-1);
        int thumb=Math.Min(bt-top-2*rail,S(26));
        if (thumb>0)
            g.FillRectangle(Brushes.Silver,left+1,top+rail+Math.Min(n/3,Math.Max(0,bt-top-2*rail-thumb)),rail-3,thumb);
        int mid=left+rail/2;
        for(int k=0;k<2;k++)
        {
            int yy=k==0?top+rail/2:bt-rail/2;
            int sign=k==0?1:-1;
            g.FillPolygon(Brushes.DimGray, new Point[] {
                new Point(mid-S(4), yy+sign*S(2)), new Point(mid+S(4), yy+sign*S(2)), new Point(mid,yy-sign*S(2)) });
        }
        int cy=y+bar/2;
        g.FillRectangle(Brushes.DimGray,x+S(7),cy-S(6),S(16),S(13));
        g.FillRectangle(Brushes.Black,x+S(8),cy-S(4),S(14),S(10));
        g.DrawLine(Pens.White,x+S(10),cy-S(2),x+S(12),cy);
        g.DrawLine(Pens.White,x+S(10),cy+S(2),x+S(12),cy);
        g.DrawLine(Pens.White,x+S(13),cy+S(2),x+S(16),cy+S(2));
        int step=Math.Min(S(46),b.Width/6);
        state=g.Save();
        g.SetClip(new Rectangle(x+S(26), y+1,Math.Max(1,b.Width-S(30)-3*step),bar-1),CombineMode.Intersect);
        Ink.Print(g,caption,Title,active?0x101010:0x565656,x+S(28),cy-S(8));
        g.Restore(state);
        int cx=r-step/2, d=S(5);
        using (Pen pen=new Pen(active?Color.Black:Color.DimGray,S(1)))
        {
            g.DrawLine(pen,cx-d,cy-d,cx+d,cy+d);
            g.DrawLine(pen,cx-d,cy+d,cx+d,cy-d);
            cx-=step;
            g.DrawRectangle(pen,cx-d,cy-d,2*d,2*d);
            cx-=step;
            g.DrawLine(pen,cx-d,cy,cx+d,cy);
        }
    }

    public void Dispose()
    {
        foreach(Bitmap s in sheets) s.Dispose();
        caption.Dispose();
        console.Dispose();
    }
}
