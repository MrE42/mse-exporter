using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TtsDeckApp {
    public static class MpcExport {
        public static string Export(string exe,SetInfo set,int[] indices,string output,string back,string exportName,CancellationToken token,Action<string> report) {
            if(indices.Length==0 || indices.Distinct().Count()!=indices.Length || indices.Any(i=>i<0||i>=set.Names.Length)) throw new ArgumentException("Select at least one card.");
            string title=string.IsNullOrWhiteSpace(exportName)?Path.GetFileNameWithoutExtension(set.Path):exportName.Trim();
            string folder=Path.Combine(output,"MPC-"+Engine.SafeExportName(title).Substring(4)+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
            string renders=Path.Combine(folder,"renders"); Directory.CreateDirectory(renders);
            string snapshot=Path.Combine(renders,"input.mse-set");
            try {
                File.Copy(set.Path,snapshot);
                if(Engine.Hash(snapshot)!=set.Hash) throw new IOException("The set changed since loading. Reload it before exporting.");
                var manifest=indices.Select((index,n)=>new {file="card-"+n.ToString("D6")+".png",name=set.Names[index],index=index}).ToArray();
                using(var renderer=new Renderer(exe,renders,token)) {
                    renderer.Load(snapshot);
                    if(renderer.Count()!=set.Names.Length) throw new IOException("Card count changed. Reload the set.");
                    for(int n=0;n<indices.Length;n++) {
                        report("Rendering MPC card "+(n+1)+" / "+indices.Length+": "+set.Names[indices[n]]);
                        renderer.Render(indices[n],manifest[n].file);
                    }
                    if(renderer.Warnings.Count>0) File.WriteAllLines(Path.Combine(folder,"MSE-warnings.txt"),renderer.Warnings);
                }
                File.Delete(snapshot);
                string map=Path.Combine(folder,"render-map.json");
                File.WriteAllText(map,new JavaScriptSerializer().Serialize(manifest),new UTF8Encoding(false));
                report("Preparing MPC bleed, corners and card faces…");
                string images=Path.Combine(folder,"MPC-images");Directory.CreateDirectory(images);
                var mappings=new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string,object>>();
                for(int n=0;n<manifest.Length;n++) {
                    token.ThrowIfCancellationRequested();report("Preparing MPC card "+(n+1)+" / "+manifest.Length);
                    var faces=MpcImage.Load(Path.Combine(renders,manifest[n].file)).Faces();
                    var entry=new System.Collections.Generic.Dictionary<string,object>{{"slot",n+1},{"name",manifest[n].name},{"source_index",manifest[n].index},{"source_render",manifest[n].file}};
                    for(int f=0;f<faces.Length;f++) {
                        string side=f==0?"front":"back",filename="card-"+(n+1).ToString("D6")+"-"+side+".png";
                        faces[f].Prepare(token).Save(Path.Combine(images,filename));entry[side]=filename;
                    }
                    mappings.Add(entry);
                }
                if(!string.IsNullOrWhiteSpace(back)) {
                    MpcImage.Load(back).Prepare(token).Save(Path.Combine(images,"shared-back.png"));
                    foreach(var entry in mappings) if(!entry.ContainsKey("back")) entry["back"]="shared-back.png";
                }
                File.WriteAllText(Path.Combine(images,"face-map.json"),new JavaScriptSerializer().Serialize(new {width=822,height=1122,dpi=300,bleed_pixels=36,cards=mappings}),new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(images,"README.txt"),"MPC Traditional Poker: 822 x 1122 RGB PNGs, 300 dpi, 36 px bleed.\r\nUse face-map.json to pair fronts and backs. Linked composites split left/front and right/back.\r\nLandscape faces rotate counterclockwise with an extra inset.\r\nA shared back is used only when there is no linked back. Without one, single faces have no assigned back.\r\nInspect the printer preview before ordering. No order XML or upload is created.\r\n");
                return folder;
            } catch(Exception e) {
                File.WriteAllText(Path.Combine(folder,"INCOMPLETE.txt"),"MPC export did not finish. Do not use these images.\n"+e.Message); throw;
            } finally {if(File.Exists(snapshot)) File.Delete(snapshot);}
        }
    }
}
