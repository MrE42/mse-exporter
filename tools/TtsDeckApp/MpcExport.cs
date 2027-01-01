using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TtsDeckApp {
    public sealed class MpcCard {
        public int index, back_index;
        public string name, back_name, file, front_render, back_render;
    }
    public static class MpcExport {
        // Either selected face includes the complete physical card. Use only explicit
        // Front Face / Back Face links; token, showcase and other links are unrelated.
        public static MpcCard[] Plan(SetInfo set,int[] indices,Func<int,bool,int> link) {
            var result=new List<MpcCard>();var seen=new HashSet<int>();
            foreach(int selected in indices) {
                int front=link(selected,true);if(front<0)front=selected;
                if(front>=set.Names.Length)throw new IOException("Linked front is outside this set.");
                int back=link(front,false);
                if(back>=set.Names.Length || back==front || (front!=selected && back!=selected) || (back>=0 && link(back,true)!=front))
                    throw new IOException("Inconsistent front/back links for "+set.Names[selected]+". Repair the links in MSE before exporting.");
                if(!seen.Add(front))continue;
                string stem="card-"+result.Count.ToString("D6");
                result.Add(new MpcCard {index=front,back_index=back,name=set.Names[front],back_name=back<0?null:set.Names[back],file=stem+".png",front_render=stem+(back<0?"":"-front")+".png",back_render=back<0?null:stem+"-back.png"});
            }
            return result.ToArray();
        }
        static void Composite(string front,string back,string destination) {
            using(var a=Image.FromFile(front))using(var b=Image.FromFile(back))using(var canvas=new Bitmap(a.Width+b.Width+2,Math.Max(a.Height,b.Height),PixelFormat.Format32bppArgb)) {
                using(var g=Graphics.FromImage(canvas)) {g.Clear(Color.Transparent);g.DrawImage(a,new Rectangle(0,0,a.Width,a.Height),0,0,a.Width,a.Height,GraphicsUnit.Pixel);g.DrawImage(b,new Rectangle(a.Width+2,0,b.Width,b.Height),0,0,b.Width,b.Height,GraphicsUnit.Pixel);}
                canvas.Save(destination,ImageFormat.Png);
            }
        }
        public static string Export(string exe,SetInfo set,int[] indices,string output,string back,string exportName,CancellationToken token,Action<string> report,MpcAutofillOptions autofill=null,int dpi=300) {
            var size=new PrintSize(dpi);
            if(indices.Length==0 || indices.Distinct().Count()!=indices.Length || indices.Any(i=>i<0||i>=set.Names.Length)) throw new ArgumentException("Select at least one card.");
            if(autofill!=null)autofill.Validate();
            string title=string.IsNullOrWhiteSpace(exportName)?Path.GetFileNameWithoutExtension(set.Path):exportName.Trim();
            string folder=Path.Combine(output,"MPC-"+Engine.SafeExportName(title).Substring(4)+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
            string renders=Path.Combine(folder,"renders"); Directory.CreateDirectory(renders);
            string snapshot=Path.Combine(renders,"input.mse-set");
            try {
                File.Copy(set.Path,snapshot);
                if(Engine.Hash(snapshot)!=set.Hash) throw new IOException("The set changed since loading. Reload it before exporting.");
                MpcCard[] manifest;
                using(var renderer=new Renderer(exe,renders,token)) {
                    renderer.Load(snapshot);
                    if(renderer.Count()!=set.Names.Length) throw new IOException("Card count changed. Reload the set.");
                    manifest=Plan(set,indices,renderer.LinkedFace);
                    for(int n=0;n<manifest.Length;n++) {
                        var card=manifest[n];report("Rendering MPC card "+(n+1)+" / "+manifest.Length+": "+card.name);
                        renderer.Render(card.index,card.front_render,dpi==600);
                        if(card.back_index>=0) {
                            renderer.Render(card.back_index,card.back_render,dpi==600);
                            Composite(Path.Combine(renders,card.front_render),Path.Combine(renders,card.back_render),Path.Combine(renders,card.file));
                        }
                    }
                    if(renderer.Warnings.Count>0) File.WriteAllLines(Path.Combine(folder,"MSE-warnings.txt"),renderer.Warnings);
                }
                File.Delete(snapshot);
                File.WriteAllText(Path.Combine(folder,"render-map.json"),new JavaScriptSerializer().Serialize(manifest),new UTF8Encoding(false));
                string images=Path.Combine(folder,"MPC-images");Directory.CreateDirectory(images);
                var mappings=new List<Dictionary<string,object>>();
                for(int n=0;n<manifest.Length;n++) {
                    token.ThrowIfCancellationRequested();report("Preparing MPC card "+(n+1)+" / "+manifest.Length);
                    var card=manifest[n];
                    var faces=card.back_index>=0?new[]{MpcImage.Load(Path.Combine(renders,card.front_render)),MpcImage.Load(Path.Combine(renders,card.back_render))}:MpcImage.Load(Path.Combine(renders,card.file)).Faces();
                    var entry=new Dictionary<string,object>{{"slot",n+1},{"name",card.name},{"source_index",card.index},{"source_render",card.file}};
                    if(card.back_index>=0){entry["back_source_index"]=card.back_index;entry["back_name"]=card.back_name;}
                    for(int f=0;f<faces.Length;f++) {
                        string side=f==0?"front":"back",filename="card-"+(n+1).ToString("D6")+"-"+side+".png";
                        var face=faces[f];
                        if(dpi==600 && (Math.Min(face.Width,face.Height)<1500 || Math.Max(face.Width,face.Height)<2100))
                            throw new IOException("MSE rendered "+card.name+" ("+side+") at "+face.Width+" × "+face.Height+". This template needs at least 1500 × 2100 pixels for 600 PPI. Try 300 PPI.");
                        face.Prepare(token,size).Save(Path.Combine(images,filename),dpi);entry[side]=filename;
                    }
                    mappings.Add(entry);
                }
                if(!string.IsNullOrWhiteSpace(back)) {
                    MpcImage.Load(back).Prepare(token,size).Save(Path.Combine(images,"shared-back.png"),dpi);
                    foreach(var entry in mappings) if(!entry.ContainsKey("back")) entry["back"]="shared-back.png";
                }
                File.WriteAllText(Path.Combine(images,"face-map.json"),new JavaScriptSerializer().Serialize(new {width=size.Width,height=size.Height,dpi=dpi,bleed_pixels=size.Bleed,cards=mappings}),new UTF8Encoding(false));
                token.ThrowIfCancellationRequested();
                if(autofill!=null)MpcAutofill.Write(folder,mappings,autofill);
                File.WriteAllText(Path.Combine(images,"README.txt"),"MPC Traditional Poker — "+size.Width+" x "+size.Height+" RGB PNGs, "+dpi+" PPI, "+size.Bleed+" px bleed per edge.\r\n"+
                    "Finished size is 2.5 x 3.5 inches. For home printing, open Sticker-Sheets.html from the exporter folder and select these numbered PNGs. Print the PDF at actual size.\r\n"+
                    "Use face-map.json to pair fronts and backs. Selecting either linked face exports the pair once.\r\nOriginal faces and a side-by-side composite are retained in renders. "+
                    (dpi==600?"MSE rendered each face at high resolution. Raster artwork and shared backs retain their original level of detail.":"MSE export scale is respected.")+
                    "\r\nLandscape faces rotate counterclockwise with an extra inset.\r\nA shared back is used only when there is no linked back. Without one, single faces have no assigned back.\r\nInspect the printer preview before ordering. No upload is performed.\r\n"+(autofill==null?"No order XML was requested.\r\n":"See order.xml and MPC-Autofill.txt in the parent folder for desktop Autofill import.\r\n"));
                return folder;
            } catch(Exception e) {
                File.WriteAllText(Path.Combine(folder,"INCOMPLETE.txt"),"MPC export did not finish. Do not use these images.\n"+e.Message); throw;
            } finally {if(File.Exists(snapshot)) File.Delete(snapshot);}
        }
    }
}
