using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace TtsDeckApp {
    public sealed class PrintSize {
        public readonly int Dpi, Scale, Width, Height, Bleed;
        public PrintSize(int dpi) {
            if(dpi!=300 && dpi!=600) throw new ArgumentOutOfRangeException("dpi","Choose 300 or 600 PPI.");
            Dpi=dpi; Scale=dpi/300; Bleed=36*Scale;
            Width=822*Scale; Height=1122*Scale;
        }
    }
    // Native port of the supplied prepare_mpc.py. Pixels are packed B,G,R,A.
    public sealed class MpcImage {
        public readonly int Width, Height;
        public readonly byte[] Pixels;
        public MpcImage(int width,int height) {Width=width;Height=height;Pixels=new byte[checked(width*height*4)];}
        public static MpcImage Load(string file) {
            using(var source=new Bitmap(file)) using(var bitmap=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb)) {
                using(var g=Graphics.FromImage(bitmap)) {g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;g.DrawImage(source,new Rectangle(0,0,source.Width,source.Height),0,0,source.Width,source.Height,GraphicsUnit.Pixel);}
                var result=new MpcImage(bitmap.Width,bitmap.Height);
                var bits=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try {for(int y=0;y<result.Height;y++) Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),result.Pixels,y*result.Width*4,result.Width*4);}
                finally {bitmap.UnlockBits(bits);} return result;
            }
        }
        public void Save(string file,int dpi=300) {
            using(var bitmap=new Bitmap(Width,Height,PixelFormat.Format24bppRgb)) {
                bitmap.SetResolution(dpi,dpi);
                var bits=bitmap.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);
                try {
                    byte[] row=new byte[Width*3];
                    for(int y=0;y<Height;y++) {for(int x=0;x<Width;x++) for(int c=0;c<3;c++) row[x*3+c]=Pixels[(y*Width+x)*4+c];Marshal.Copy(row,0,IntPtr.Add(bits.Scan0,y*bits.Stride),row.Length);}
                } finally {bitmap.UnlockBits(bits);}
                bitmap.Save(file,ImageFormat.Png);
            }
        }
        MpcImage Crop(int left,int top,int width,int height) {
            var result=new MpcImage(width,height);
            for(int y=0;y<height;y++) Buffer.BlockCopy(Pixels,((y+top)*Width+left)*4,result.Pixels,y*width*4,width*4);
            return result;
        }
        MpcImage TrimAlpha() {
            int left=Width,top=Height,right=-1,bottom=-1;
            for(int y=0;y<Height;y++) for(int x=0;x<Width;x++) if(Pixels[(y*Width+x)*4+3]!=0) {left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);}
            if(right<left) throw new ArgumentException("The card face is fully transparent.");
            return Crop(left,top,right-left+1,bottom-top+1);
        }
        public MpcImage[] Faces() {
            int previous=-1,start=-1,end=-1,gaps=0;
            for(int x=0;x<Width;x++) {
                bool visible=false;for(int y=0;y<Height && !visible;y++) visible=Pixels[(y*Width+x)*4+3]!=0;
                if(!visible)continue;
                if(previous>=0 && x>previous+1) {start=previous+1;end=x;gaps++;} previous=x;
            }
            if(gaps==1) return new[]{Crop(0,0,start,Height).TrimAlpha(),Crop(end,0,Width-end,Height).TrimAlpha()};
            return new[]{this};
        }
        public MpcImage RotateCounterclockwise() {
            var result=new MpcImage(Height,Width);
            for(int y=0;y<Height;y++) for(int x=0;x<Width;x++) Buffer.BlockCopy(Pixels,(y*Width+x)*4,result.Pixels,((Width-1-x)*Height+y)*4,4);
            return result;
        }
        void FlattenWhite() {
            for(int i=0;i<Pixels.Length;i+=4) {int a=Pixels[i+3];for(int c=0;c<3;c++) Pixels[i+c]=(byte)((Pixels[i+c]*a+255*(255-a)+127)/255);Pixels[i+3]=255;}
        }
        bool White(int x,int y) {int i=(y*Width+x)*4;return Pixels[i]>=250 && Pixels[i+1]>=250 && Pixels[i+2]>=250;}
        void FillCorners() {
            int limit=(int)Math.Round(Math.Min(Width,Height)*0.08),fringe=Math.Max(2,(int)Math.Round(Math.Min(Width,Height)*0.019));
            foreach(int xs in new[]{1,-1}) foreach(int ys in new[]{1,-1}) {
                int xo=xs==1?0:Width-1,yo=ys==1?0:Height-1;
                bool[,] matte=new bool[limit,limit];
                for(int y=0;y<limit-fringe;y++) {
                    if(!White(xo,yo+y*ys))break;
                    for(int x=0;x<limit-fringe;x++) {if(!White(xo+x*xs,yo+y*ys))break;matte[x,y]=true;}
                }
                int[,] sums=new int[limit+1,limit+1];
                for(int y=0;y<limit;y++) for(int x=0;x<limit;x++) sums[x+1,y+1]=(matte[x,y]?1:0)+sums[x,y+1]+sums[x+1,y]-sums[x,y];
                bool[,] mask=new bool[limit,limit];
                for(int y=0;y<limit;y++) for(int x=0;x<limit;x++) {
                    int l=Math.Max(0,x-fringe),r=Math.Min(limit,x+fringe+1),t=Math.Max(0,y-fringe),b=Math.Min(limit,y+fringe+1);
                    mask[x,y]=sums[r,b]-sums[l,b]-sums[r,t]+sums[l,t]>0;
                }
                for(int y=0;y<limit;y++) for(int x=0;x<limit;x++) if(mask[x,y]) {
                    int sx=x,sy=y;
                    if(x>=y) {while(sx<limit && mask[sx,y])sx++;} else {while(sy<limit && mask[x,sy])sy++;}
                    Buffer.BlockCopy(Pixels,((yo+sy*ys)*Width+xo+sx*xs)*4,Pixels,((yo+y*ys)*Width+xo+x*xs)*4,4);
                }
            }
        }
        sealed class Filter {public int First;public double[] Weights;}
        static Filter[] Filters(int source,int target) {
            double scale=(double)source/target,filterScale=Math.Max(1,scale),support=3*filterScale;
            var filters=new Filter[target];
            for(int i=0;i<target;i++) {
                double center=(i+0.5)*scale;int left=Math.Max(0,(int)(center-support+0.5)),right=Math.Min(source,(int)(center+support+0.5));
                var weights=new double[right-left];double sum=0;
                for(int j=left;j<right;j++) {double x=(j-center+0.5)/filterScale;double weight=Math.Abs(x)<1e-10?1:Math.Abs(x)>=3?0:Math.Sin(Math.PI*x)*Math.Sin(Math.PI*x/3)/(Math.PI*Math.PI*x*x/3);weights[j-left]=weight;sum+=weight;}
                for(int j=0;j<weights.Length;j++) weights[j]/=sum;
                filters[i]=new Filter{First=left,Weights=weights};
            } return filters;
        }
        static byte Clamp(double n) {return (byte)Math.Max(0,Math.Min(255,(int)Math.Floor(n+0.5)));}
        MpcImage Resize(int width,int height,CancellationToken token) {
            var horizontal=Filters(Width,width);var vertical=Filters(Height,height);var temp=new MpcImage(width,Height);var result=new MpcImage(width,height);
            for(int y=0;y<Height;y++) {token.ThrowIfCancellationRequested();for(int x=0;x<width;x++) {var f=horizontal[x];int p=(y*width+x)*4;for(int c=0;c<3;c++) {double v=0;for(int k=0;k<f.Weights.Length;k++) v+=Pixels[(y*Width+f.First+k)*4+c]*f.Weights[k];temp.Pixels[p+c]=Clamp(v);}temp.Pixels[p+3]=255;}}
            for(int y=0;y<height;y++) {token.ThrowIfCancellationRequested();var f=vertical[y];for(int x=0;x<width;x++) {int p=(y*width+x)*4;for(int c=0;c<3;c++) {double v=0;for(int k=0;k<f.Weights.Length;k++) v+=temp.Pixels[((f.First+k)*width+x)*4+c]*f.Weights[k];result.Pixels[p+c]=Clamp(v);}result.Pixels[p+3]=255;}}
            return result;
        }
        public MpcImage Prepare(CancellationToken token,PrintSize size=null) {
            if(size==null)size=new PrintSize(300);
            token.ThrowIfCancellationRequested(); bool landscape=Width>Height;
            var card=landscape?RotateCounterclockwise():Crop(0,0,Width,Height);
            if(Math.Abs((double)card.Width/card.Height-750.0/1050)>0.02) throw new ArgumentException("Unexpected card proportions: "+Width+" x "+Height);
            card.FlattenWhite();card.FillCorners();
            int ix=size.Bleed+(landscape?17*size.Scale:0),iy=size.Bleed+(landscape?24*size.Scale:0);
            card=card.Resize(size.Width-2*ix,size.Height-2*iy,token);var result=new MpcImage(size.Width,size.Height);
            for(int y=0;y<result.Height;y++) {token.ThrowIfCancellationRequested();for(int x=0;x<result.Width;x++) {
                int sx=Math.Max(0,Math.Min(card.Width-1,x-ix)),sy=Math.Max(0,Math.Min(card.Height-1,y-iy));
                Buffer.BlockCopy(card.Pixels,(sy*card.Width+sx)*4,result.Pixels,(y*result.Width+x)*4,4);
            }} return result;
        }
    }
}
