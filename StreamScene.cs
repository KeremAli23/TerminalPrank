using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

internal sealed class StreamScene : IDisposable
{
    private struct Record
    {
        internal string address, cmd, value;
        internal int color, tag;
    }
    private readonly Record[] feed=new Record[320];
    private readonly Rain near, far;
    private readonly int w,h,x,width,line,top,bottom,barY,barH;
    private readonly float cell,em;
    private readonly Font normal,bold,small,status;
    private readonly bool upright;
    private readonly string prompt;

    internal StreamScene(int widthPx, int heightPx)
    {
        w=widthPx; h=heightPx; upright=w<h*1.1;
        double scale=Math.Max(.48,Math.Min(w/1610.0,h/1000.0));
        x=Ink.Round(Math.Min(w*.039,h*.077));
        width=Ink.Round(upright?w*.90:Math.Min(w*.552,h*1.19));
        em=Math.Max(8,Math.Min(width/(upright?26.5f:30.6f),h/35f));
        line=Ink.Round(em*1.32);
        normal=Ink.Mono(em,false);
        bold=Ink.Mono(em,true);
        small=Ink.Mono(em*.82f,false);
        status=Ink.Mono(em*1.24f,true);
        using(var b=new Bitmap(1,1))
        using(var g=Graphics.FromImage(b))
            cell=Ink.Width(g,normal,"0000000000")/10;
        prompt=upright ? @"C:\> relay.exe /stream 07AF" : @"C:\Windows\System32> relay.exe /stream 07AF";
        top=Ink.Round((upright?.24:.048)*h);
        bottom=h-Ink.Round(h*.065+em*4.35);
        barY=bottom+Ink.Round(em*2.00);
        barH=Ink.Round(em*.79);
        double edge=upright?.30*w:x+width*.58;
        double fade=upright?.96*w:Math.Min(w-edge,width*.615);
        near=new Rain(w,h,Math.Max(13,Ink.Round(scale*24)),edge,fade,false);
        far=new Rain(w,h,Math.Max(9,Ink.Round(scale*15)),edge,fade,true);
        MakeLog();
    }

    private void MakeLog()
    {
        Random r = new Random(180142);
        for(int i=0; i<feed.Length; ++i)
        {
            Record entry=new Record();
            entry.address=(0x7A00+i*16).ToString("X6");
            entry.color=0x3dfd89; entry.tag=0x92ffbb;
            int pos=i%17;
            if (pos==0 || pos==8 || pos==9 || pos==16)
            {
                entry.cmd="  ";
                entry.value=Ink.Dump(r,upright?10:13);
                entry.color=0x1aba61;
            }
            else if (pos==1 || pos==11)
            {
                entry.cmd="MAP";
                entry.value=Props.Apps[(i*7)%Props.Apps.Length].PadRight(21)+" @ 0x"+Ink.Hex(r,8);
                entry.color=0x74ffb0;
            }
            else if (pos==4 || pos==14)
            {
                entry.cmd=" TX";
                entry.tag=0xc1ffda; entry.color=0xbbffcf;
                entry.value="Blok 0x"+Ink.Hex(r,6)+"   "+r.Next(1000,9000)+" KB   [ OK ]";
            }
            else if (pos==6)
            {
                entry.cmd="SYS";
                entry.value=@"C:\Windows\System32\"+Props.Modules[i%Props.Modules.Length];
                entry.color=0x27da6a;
            }
            else if (pos==12)
            {
                entry.cmd="BUF";
                entry.value="stream["+r.Next(10,99)+"] -> "+Ink.Hex(r,8)+" : "+Ink.Hex(r,10);
                entry.color=0x29d878;
            }
            else
            {
                entry.cmd="GET";
                entry.value=@"..\"+Props.Files[(i*11)%Props.Files.Length];
            }
            feed[i]=entry;
        }
    }

    private void DrawLog(Graphics g, double time)
    {
        int y0=top+Ink.Round(2.10*em), y1=bottom-Ink.Round(.65*em);
        int count=(y1-y0)/line;
        double scroll=time*21.5+Math.Sin(time*5.3)*.87;
        int last=64+(int)scroll;
        int shift=(int)((scroll-(int)scroll)*line);
        for(int n=0;n<count+2;n++)
        {
            int y=y1-(n+1)*line-shift+line;
            double f=Math.Min(Ink.Limit((y-y0+line)/(line*2.6)),Ink.Limit((y1-y)/(double)line));
            if(f<=0) continue;
            Record a=feed[(last-n+feed.Length)%feed.Length];
            int col1=Ink.Mix(0x199753,f), col2=Ink.Mix(a.tag,f), col3=Ink.Mix(a.color,f);
            Ink.Print(g,normal,a.address,col1,x,y);
            if(a.cmd!="  ")
            {
                Ink.Print(g,bold,a.cmd,col2,x+cell*8,y);
                Ink.Print(g,normal,a.value,col3,x+cell*13,y);
            }
            else
                Ink.Print(g,normal,a.value,col3,x+cell*8,y);
        }
        Ink.Print(g,bold,prompt,0x94ffbe,x,top);
        if ((int)(time*4)%2==0)
            using (Brush cursor=new SolidBrush(Ink.ColorOf(0x70ffaa)))
                g.FillRectangle(cursor,x+Ink.Width(g,bold,prompt)+cell*.32f,top+.14f*em,.81f*cell,em*.88f);
    }

    internal void Draw(Canvas frame, double time)
    {
        Array.Clear(frame.Pixels,0,w*h);
        far.Draw(frame.Pixels,time);
        near.Draw(frame.Pixels,time);
        using (Graphics g=frame.Begin())
        {
            if (upright)
            {
                using(var b=new LinearGradientBrush(new Rectangle(0,0,w,h),Color.FromArgb(0,0,0,0),Color.FromArgb(210,0,0,0),90))
                {
                    b.Blend=new Blend { Factors=new float[]{0,0,.85f,.75f,1},Positions=new float[]{0,.12f,.24f,.84f,1} };
                    g.FillRectangle(b,0,0,w,h);
                }
            }
            DrawLog(g,time);
            double p=Ink.Limit((time+.035+.047*Math.Sin(time*4.48)+.017*Math.Sin(time*9.9))/5.87);
            string percent=(p*100).ToString("0.0",CultureInfo.InvariantCulture).Replace('.',',')+"%";
            Ink.Print(g,status,"VERİ AKTARIMI",0x64ffa1,x,bottom);
            Ink.Print(g,status,percent,0xc2ffe0,x+width-Ink.Width(g,status,percent),bottom);
            g.SmoothingMode=SmoothingMode.None;
            int units=(int)(width/(em*.57));
            int gap=Math.Max(1,Ink.Round(.095*em));
            using (var light=new SolidBrush(Ink.ColorOf(0x26ff78)))
            using (var head=new SolidBrush(Ink.ColorOf(0xcdffdc)))
            using (var dark=new SolidBrush(Ink.ColorOf(0x0a4225)))
            {
                for (int i=0; i<units; i++)
                {
                    int a=x+i*width/units, b=x+(i+1)*width/units;
                    g.FillRectangle(i+1>Math.Round(units*p)?dark:i+1==Math.Round(units*p)?head:light,a,barY,b-a-gap,barH);
                }
            }
            string files=Ink.Round(p*8192).ToString("0000")+" / 8192 DOSYA";
            string speed=Ink.Round(258+44*Math.Sin(time*4.48)+24*Math.Cos(time*9.9))+" MB/sn";
            if(p>=1) speed="TAMAMLANDI";
            Ink.Print(g,small,files,0x40ea85,x,barY+barH+em*.52f);
            Ink.Print(g,small,speed,0x69ffa3,x+width-Ink.Width(g,small,speed),barY+barH+em*.52f);
        }
    }
    public void Dispose() { normal.Dispose(); bold.Dispose(); small.Dispose(); status.Dispose(); }
}
