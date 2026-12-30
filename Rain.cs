using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// A compact, hand-drawn set of angular kana for machines without Japanese fonts.
internal sealed class Rain
{
    private static readonly string[] Strokes = {
        "018163 447326", "8115 4439", "4102 134084857728", "1171 4148 0888",
        "1181 813718 5478", "0383 4149 7337", "11818768 424607",
        "11817868 424527", "1350 144248 0584", "411242 414906",
        "811110 11817657 6628", "3036 61816547 0282", "1021 1324 1883",
        "11816608 5478", "21265788 038173", "2133 817606",
        "4124 217163237 6254", "8102 0383 424716", "1123 4153 81764718",
        "0383 414608", "1171 0888", "11815408 4478", "5071 12824405 4449 5476",
        "714607", "3381 30376788", "11817628", "021347 4286", "0282 45417868 2406 6376",
        "118152 3478", "1013 3172 3464 1678", "209 2464 4087",
        "0383 338847 6174", "12827818", "11817818 1474",
        "2161 03837628", "2125 71754728", "303717 515884", "1117 71538618",
        "1122 087481", "2105 0778 5589", "1114 11817628",
        "5183 437524 254668", "3104 4185 1161 0575 4149",
        "11817414 1448 5388", "12827818 1575 4149",
        "0282 4641 0585 2228 7278 0888", "4173 4104 1363 2464 4449 0575 2608 6688",
        "1016 8186 1464 4149 0878"
    };
    private const string Digits = "01234567890123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ<>:/+*=#$%";
    private const int Levels=32;
    private readonly int w,h,cw,ch;
    private readonly int[][] atlas;
    private readonly Drop[] drops;
    private readonly int symbols=Digits.Length+Strokes.Length;
    private readonly bool back;
    private struct Drop
    {
        internal double origin, velocity, light;
        internal int length, period, phase, code;
    }

    internal Rain(int width, int height, int size, double edge, double fade, bool distant)
    {
        w=width; h=height; ch=size; cw=Math.Max(7,Ink.Round(size*.798)); back=distant;
        atlas=MakeAtlas();
        drops=new Drop[1+w/cw];
        Random r=new Random(back?23413:623961);
        for (int i=0; i<drops.Length; i++)
        {
            Drop d=new Drop();
            double x=(i+.5)*cw;
            double m=Ink.Limit((x-edge)/fade);
            m=m*m*(3-2*m);
            d.light=(.058+.942*m)*(.44+.56*r.NextDouble());
            if (back) d.light*=.44;
            d.origin=r.NextDouble()*90;
            d.velocity=back?5+r.NextDouble()*19:13+r.NextDouble()*37;
            d.phase=r.Next(10000);
            d.length=r.Next(9,36);
            d.period=d.length+r.Next(4,back?24:33);
            d.code=r.Next();
            drops[i]=d;
        }
    }

    private int[][] MakeAtlas()
    {
        int len=cw*ch;
        int[][] a=new int[symbols][];
        using (var c=new Canvas(cw,ch))
        using (var f=Ink.Mono(ch*.865f,true))
        using (var pen=new Pen(Color.White,Math.Max(1,ch*.074f)))
        {
            pen.LineJoin=LineJoin.Bevel;
            pen.StartCap=LineCap.Square; pen.EndCap=LineCap.Square;
            for (int i=0; i<symbols; ++i)
            {
                using (Graphics g=c.Begin())
                {
                    g.Clear(Color.Black);
                    if (i<Digits.Length)
                    {
                        string letter=Digits[i].ToString();
                        g.DrawString(letter,f,Brushes.White,(cw-Ink.Width(g,f,letter))/2f,(ch-f.GetHeight(g))/2f,Ink.Text);
                    }
                    else
                    {
                        foreach(string s in Strokes[i-Digits.Length].Split(' '))
                        {
                            if(s.Length<4) continue;
                            PointF[] points=new PointF[s.Length/2];
                            for(int p=0; p<points.Length; ++p)
                                points[p]=new PointF(cw*(.775f-(s[p*2]-'0')*.072f),ch*(.155f+(s[p*2+1]-'0')*.073f));
                            g.DrawLines(pen,points);
                        }
                    }
                }
                byte[] mask=new byte[len];
                for(int j=0;j<len;j++) mask[j]=(byte)(c.Pixels[j]&255);
                byte[] glow=Ink.Blur(mask,cw,ch,Math.Max(1,ch/11),2);
                a[i]=new int[len*Levels];
                for(int v=1;v<Levels;++v)
                {
                    double bright=v/24.0;
                    double core=Math.Pow(Ink.Limit((v-20)/11.0),2);
                    for (int j=0;j<len;j++)
                    {
                        double stroke=mask[j]/255.0;
                        double aura=glow[j]/255.0;
                        double light=stroke+1.12*aura;
                        int gr=Math.Min(255,(int)(241*light*bright));
                        int red=Math.Min(255,(int)(255*core*(stroke+.52*aura)+29*light*bright*bright));
                        int blue=Math.Min(255,(int)(170*core*stroke+104*bright*stroke+65*bright*aura));
                        a[i][v*len+j]=red<<16|gr<<8|blue;
                    }
                }
            }
        }
        return a;
    }
    internal void Draw(int[] pixels, double t)
    {
        int n=h/ch+2;
        for(int col=0; col<drops.Length; ++col)
        {
            Drop d=drops[col];
            int x=col*cw;
            int span=Math.Min(cw,w-x);
            if(span<1) continue;
            double head=d.origin+t*d.velocity;
            int row=(int)head;
            int inc=(int)(t*(back?6:13));
            int offset=-(int)(ch*(1-head+row)*.37);
            for(int y=0; y<n; ++y)
            {
                int dist=(row-y+d.period*(n+1))%d.period;
                if(dist>=d.length) continue;
                uint seed=unchecked((uint)(d.code+y*10182829+((row-y+n*d.period)/d.period)*142873));
                seed=unchecked((seed^(seed>>13))*1664525u+1013904223u);
                int k=(int)((seed>>16)&7);
                double b=dist==0?36:dist==1?26: (1.0-dist/(double)d.length)*(13+.039*(seed&255));
                int level=Math.Min(Levels-1,Ink.Round(b*d.light));
                if (level==0) continue;
                int change=(inc+d.phase)/(2+k);
                int index=(int)((seed+(uint)(change*37))%symbols);
                int[] src=atlas[index];
                int yy=y*ch+offset;
                int low=Math.Max(0,-yy), high=Math.Min(ch,h-yy);
                int from=level*cw*ch+low*cw, to=(yy+low)*w+x;
                for(int j=low;j<high;j++,from+=cw,to+=w)
                {
                    if(back)
                        Array.Copy(src,from,pixels,to,span);
                    else
                        for(int a=0;a<span;a++)
                        {
                            int v=src[from+a];
                            if(v>pixels[to+a]) pixels[to+a]=v;
                        }
                }
            }
        }
    }
}
