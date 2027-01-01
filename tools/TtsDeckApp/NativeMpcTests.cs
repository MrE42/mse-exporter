using System;
using System.Drawing;
using System.IO;
using System.Threading;
using TtsDeckApp;
static class NativeMpcTests {
 static void Check(bool ok,string msg) {if(!ok)throw new Exception(msg);}
 static MpcImage Solid(int w,int h,byte r,byte g,byte b) {
  var im=new MpcImage(w,h);for(int i=0;i<im.Pixels.Length;i+=4){im.Pixels[i]=b;im.Pixels[i+1]=g;im.Pixels[i+2]=r;im.Pixels[i+3]=255;}return im;
 }
 public static void Run(string root) {
  var set=new SetInfo{Names=new[]{"Front","Back","Front"}};
  Func<int,bool,int> links=(i,f)=>f?(i==1?0:-1):(i==0?1:-1);
  var plan=MpcExport.Plan(set,new[]{1,2,0},links);
  Check(plan.Length==2 && plan[0].index==0 && plan[0].back_index==1 && plan[1].index==2,"Pair deduplication/order with duplicate names");
  Check(MpcExport.Plan(set,new[]{0},links)[0].back_index==1,"Front-only selection includes back");
  Check(MpcExport.Plan(set,new[]{1},links)[0].index==0,"Back-only selection includes front");
  bool invalid=false;try{MpcExport.Plan(set,new[]{0},(i,f)=>f?-1:1);}catch(IOException){invalid=true;}Check(invalid,"Reject inconsistent links");
  var card=Solid(150,210,90,40,120);
  for(int y=0;y<5;y++)for(int x=0;x<5-y;x++)for(int c=0;c<3;c++)card.Pixels[(y*150+x)*4+c]=255;
  card.Save(Path.Combine(root,"native-source.png"));
  var prepared=card.Prepare(CancellationToken.None);prepared.Save(Path.Combine(root,"native-mpc.png"));
  Check(prepared.Width==822 && prepared.Height==1122,"MPC size");
  Check(prepared.Pixels[2]==90 && prepared.Pixels[0]==120,"White corner removal / RGB order");
  for(int y=0;y<1122;y++)for(int x=0;x<36;x++)for(int c=0;c<3;c++)Check(prepared.Pixels[(y*822+x)*4+c]==prepared.Pixels[(y*822+36)*4+c],"Replicated bleed");
  using(var bitmap=new Bitmap(Path.Combine(root,"native-mpc.png")))Check(Math.Abs(bitmap.HorizontalResolution-300)<0.1,"300 DPI");
  // A one-pixel stripe next to the trim edge would disappear in a 300 PPI intermediate.
  var fine=Solid(1500,2100,90,40,120);
  for(int y=0;y<2100;y++)fine.Pixels[(y*1500+1)*4]=255;
  var hi=fine.Prepare(CancellationToken.None,new PrintSize(600));
  Check(hi.Width==1644 && hi.Height==2244,"600 PPI size");
  int mid=1122*1644;
  for(int x=0;x<=72;x++)Check(hi.Pixels[(mid+x)*4]==120,"600 PPI bleed extends to the trim edge");
  Check(hi.Pixels[(mid+73)*4]==255 && hi.Pixels[(mid+74)*4]==120,"Native one-pixel detail lost at 600 PPI");
  string highFile=Path.Combine(root,"native-mpc-600.png");hi.Save(highFile,600);
  using(var bitmap=new Bitmap(highFile))Check(Math.Abs(bitmap.HorizontalResolution-600)<0.1 && Math.Abs(bitmap.VerticalResolution-600)<0.1,"600 PPI PNG metadata");
  Console.WriteLine("PASS: 600 PPI print dimensions, bleed, single-pixel detail and resolution metadata.");
  var land=Solid(210,150,255,0,0);for(int y=0;y<150;y++)for(int x=105;x<210;x++){int p=(y*210+x)*4;land.Pixels[p]=255;land.Pixels[p+2]=0;}
  string landscapeFile=Path.Combine(root,"landscape.png"),portraitFile=Path.Combine(root,"portrait.png");land.Save(landscapeFile);
  Check(Engine.NormalizeFace(landscapeFile,portraitFile),"Landscape classification");
  var portrait=MpcImage.Load(portraitFile);Check(portrait.Width==150 && portrait.Height==210 && portrait.Pixels[0]==255 && portrait.Pixels[(209*150)*4+2]==255,"TTS full-bleed CCW rotation");
  land=land.Prepare(CancellationToken.None);Check(land.Pixels[(100*822+400)*4]==255 && land.Pixels[(1000*822+400)*4+2]==255,"Landscape CCW rotation");
  var pair=new MpcImage(310,210);var left=Solid(150,210,255,0,0);var right=Solid(150,210,0,0,255);
  for(int y=0;y<210;y++){Buffer.BlockCopy(left.Pixels,y*600,pair.Pixels,y*1240,600);Buffer.BlockCopy(right.Pixels,y*600,pair.Pixels,y*1240+640,600);}
  var faces=pair.Faces();Check(faces.Length==2 && faces[0].Width==150 && faces[1].Pixels[0]==255,"Linked alpha faces");
  bool bad=false;try{Solid(100,100,0,0,0).Prepare(CancellationToken.None);}catch(ArgumentException){bad=true;}Check(bad,"Aspect ratio rejection");
  bool cancelled=false;try{card.Prepare(new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}Check(cancelled,"MPC cancellation");
  Console.WriteLine("PASS: native MPC corner removal, RGB, bleed, dimensions/DPI, landscape rotation, linked faces, invalid aspect and cancellation.");
 }
}
