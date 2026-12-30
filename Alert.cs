using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

internal sealed class Alert : IDisposable
{
    private readonly int w,h;
    private readonly byte[] mask;
    private readonly byte[] backdrop;
    private readonly int[] colors = new int[256];
    private readonly int[] ambient = new int[256];

    internal Alert(int width, int height)
    {
        w=width; h=height;
        mask=new byte[w*h]; backdrop=new byte[w*h];
        using (var surface=new Canvas(w,h))
        {
            using (Graphics g=surface.Begin()) DrawType(g);
            for(int j=0;j<w*h;j++) mask[j]=(byte)(surface.Pixels[j]&255);
            byte[] halo=Spread(surface, Math.Max(2,h/224),2);
            byte[] wide=Spread(surface, Math.Max(5,h/84),4);
            using (Graphics g=surface.Begin())
            {
                g.Clear(Color.Black);
                DrawLogs(g);
            }
            double[] horiz=new double[w];
            for(int x=0;x<w;++x) horiz[x]=Math.Pow((x-w*.5)/w*2,2);
            for(int y=0;y<h;++y)
            {
                double dy=Math.Abs(y/(double)h-.5)*2;
                double amount=.11*Ink.Limit((dy-.305)*2.5)*(.93-dy*dy*.55);
                for(int x=0;x<w;x++)
                {
                    int j=y*w+x;
                    double dx=horiz[x];
                    double vignette=Ink.Limit(1-dy*dy*.77-dx*.58);
                    double b=(surface.Pixels[j]&255)*amount;
                    b+=halo[j]*.53+wide[j]*.39+vignette*vignette*13;
                    backdrop[j]=(byte)Math.Min(255,b);
                }
            }
        }
    }

    private byte[] Spread(Canvas src, int step, int r)
    {
        int sw=Math.Max(1,w/step), sh=Math.Max(1,h/step);
        using(var small=new Canvas(sw,sh))
        {
            using(Graphics g=small.Begin())
            {
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(src.Image,new Rectangle(0,0,sw,sh),0,0,w,h,GraphicsUnit.Pixel);
            }
            byte[] a=new byte[sw*sh];
            for(int j=0;j<a.Length;j++) a[j]=(byte)(small.Pixels[j]&255);
            a=Ink.Blur(a,sw,sh,r,2);
            byte[] b=new byte[w*h];
            for (int y=0; y<h; y++)
            {
                int off=y*w, row=Math.Min(sh-1,y/step)*sw;
                for (int x=0; x<w; x++)
                    b[off+x]=a[row+Math.Min(sw-1,x/step)];
            }
            return b;
        }
    }

    private static void AddTitle(Graphics g, FontFamily face, string value, float target, float cy, float maxHeight)
    {
        using(GraphicsPath gp=new GraphicsPath())
        using(Matrix m=new Matrix())
        {
            gp.AddString(value,face,(int)FontStyle.Bold,150f,PointF.Empty,Ink.Text);
            RectangleF b=gp.GetBounds();
            float scale=Math.Min(target/b.Width,maxHeight/b.Height);
            m.Translate(g.VisibleClipBounds.Width*.50f,cy);
            m.Scale(scale,scale);
            m.Translate(-b.X-b.Width/2,-b.Y-b.Height/2);
            gp.Transform(m);
            g.FillPath(Brushes.White,gp);
        }
    }

    private void DrawType(Graphics g)
    {
        bool split=w<h*1.14;
        float size=Math.Min(w*.083f,h*.132f);
        float cx=w*.50f, cy=h*.295f;
        using(var f=new Font("Segoe UI",100,FontStyle.Bold,GraphicsUnit.Pixel))
        using(FontFamily face=f.FontFamily)
        {
            if(!split)
                AddTitle(g,face,"BİLGİLER AKTARILDI",w*.82f,h*.50f,h*.178f);
            else
            {
                float gap=Math.Min(w*.093f,h*.089f);
                AddTitle(g,face,"BİLGİLER",w*.765f,h*.50f-gap,h*.118f);
                AddTitle(g,face,"AKTARILDI",w*.89f,h*.50f+gap,h*.118f);
                size=Math.Min(w*.158f,h*.104f);
                cy=h*.25f;
            }
        }
        using(var outline=new Pen(Color.White,size*.063f))
        using(var stem=new Pen(Color.White,size*.076f))
        {
            outline.LineJoin=LineJoin.Round;
            g.DrawPolygon(outline,new PointF[]{
                new PointF(cx,cy-size*.47f),new PointF(cx+size*.506f,cy+size*.401f),
                new PointF(cx-size*.506f,cy+size*.401f)});
            stem.StartCap=LineCap.Round; stem.EndCap=LineCap.Round;
            g.DrawLine(stem,cx,cy-size*.132f,cx,cy+size*.093f);
            float r=size*.044f;
            g.FillEllipse(Brushes.White,cx-r,cy+size*.24f-r,2*r,2*r);
        }
    }

    private void DrawLogs(Graphics g)
    {
        Random r=new Random(7914);
        float em=Math.Max(9f,Math.Min(w*.0117f,h*.021f));
        int line=Ink.Round(em*1.22);
        using (var font=Ink.Mono(em,false))
        {
            for(int y=-line/2; y<h; y+=line)
            {
                int v=110+r.Next(145);
                int rgb=v*0x010101;
                string addr="0x"+Ink.Hex(r,8);
                string txt=addr+"  "+Ink.Dump(r,15)+"  "+Ink.Hex(r,14);
                if (r.Next(3)==0)
                    txt="["+Ink.Hex(r,6)+"]   STREAM "+r.Next(10,96)+"   >   BUFFER "+Ink.Hex(r,8)+"   [ OK ]";
                Ink.Print(g,font,txt,rgb,em*.56f,y);
                if (w>h*1.15)
                {
                    string right=Ink.Hex(r,8)+"  "+Ink.Dump(r,13)+" "+Ink.Hex(r,10);
                    Ink.Print(g,font,right,rgb,w-Ink.Width(g,font,right)-em*.45f,y);
                }
            }
        }
    }

    internal void Draw(Canvas frame,double t)
    {
        double amplitude=.82+.23*Math.Cos(t*6.6)+.26*Math.Exp(-4.2*t);
        int[] pixels=frame.Pixels;
        for(int i=0;i<256;i++)
        {
            int red=Math.Min(254,(int)(i*amplitude));
            ambient[i]=(red<<16)+((red/48)<<8)+(red/22);
            colors[i]=(i<<16)+((i*31/255)<<8)+(i*45/255);
        }
        for (int y=0; y<h; ++y)
        {
            int move=0;
            // Brief tears during the cuts, with no full-screen strobe.
            if(t<.132 || (t>1.645 && t<1.715))
            {
                int seed=unchecked((y/Math.Max(1,h/98)*16133+(int)(t*34)*1733)*127);
                if(seed%13<2) move=Ink.Round(w*.0037*Math.Sin(seed));
            }
            int at=y*w,end=at+w;
            for(int n=at; n<end; n++)
            {
                int other=n+move;
                if(other<at||other>=end) other=n;
                int m=mask[other],v=backdrop[n];
                pixels[n]=(m==0?ambient[v]:m==255?0xff1f2d:colors[m]+ambient[(v*(255-m))>>8]);
            }
        }
    }

    public void Dispose() { }
}
