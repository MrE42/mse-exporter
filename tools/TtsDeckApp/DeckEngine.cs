using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace TtsDeckApp {
    // MSE's documented raw CLI protocol. Never send user-authored script or :quit.
    // The owned render worker is stopped after the final acknowledged command so
    // MSE's OnExit cannot rewrite the user's shared mse.config.
    public sealed class Renderer : IDisposable {
        readonly Process process;
        readonly CancellationToken token;
        readonly StringBuilder stderr = new StringBuilder();
        public readonly List<string> Warnings = new List<string>();
        public Renderer(string executable, string directory, CancellationToken token) {
            this.token = token;
            process = new Process { StartInfo = new ProcessStartInfo(executable, "--cli --raw") {
                WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            }};
            process.ErrorDataReceived += (s,e) => { if(e.Data != null) lock(stderr) stderr.AppendLine(e.Data); };
            process.Start();
            process.BeginErrorReadLine();
        }
        string Line() {
            var task = process.StandardOutput.ReadLineAsync();
            if (!task.Wait(120000, token)) throw new TimeoutException("MSE did not respond within two minutes. Check the selected MSE installation and its templates.");
            if (task.Result == null) throw new IOException("MSE stopped unexpectedly. " + stderr);
            return task.Result.TrimStart('\uFEFF');
        }
        public string Command(string command) {
            token.ThrowIfCancellationRequested();
            if(command.IndexOfAny(new[]{'\r','\n'}) >= 0) throw new ArgumentException("Commands must be a single line.");
            // StreamWriter defaults to UTF-8 without a BOM on .NET Framework.
            process.StandardInput.WriteLine(command);
            process.StandardInput.Flush();
            int status, count;
            if(!int.TryParse(Line(), out status) || !int.TryParse(Line(), out count) || count < 0 || count > 100000)
                throw new IOException("Unexpected MSE response. Select an MSE executable that supports --cli --raw.");
            var lines = new List<string>();
            for(int i=0;i<count;i++) lines.Add(Line());
            string result=string.Join("\n", lines);
            if(status >= 2) throw new IOException("MSE command failed ("+command+"):\n" + result);
            if(status == 1) Warnings.Add(result);
            return result;
        }
        public void Load(string set) { Command(":load " + Path.GetFullPath(set)); }
        public int Count() { return int.Parse(Command("length(set.cards)").Trim()); }
        public string Name(int index) {
            return Field(index,"name");
        }
        public string Field(int index, string field) {
            if(!System.Text.RegularExpressions.Regex.IsMatch(field,@"^[a-z_0-9]+$")) throw new ArgumentException("Invalid field.");
            string text=Command("to_text(set.cards." + index + "." + field + ")").Trim();
            try { return new JavaScriptSerializer().Deserialize<string>(text); }
            catch { return text.Trim('"'); }
        }
        public int LinkedFace(int index, bool front) {
            string function=front?"get_front_face":"get_back_face";
            string value=Command("linked := "+function+"(set.cards."+index+"); if linked == nil then -1 else position(of: linked, in: set.cards)").Trim();
            return int.Parse(value);
        }
        public void Render(int index, string filename, bool highResolution=false) {
            // Only an internally generated basename is interpolated into MSE script.
            if(filename != Path.GetFileName(filename) || filename.Any(c => !char.IsLetterOrDigit(c) && c!='-' && c!='.'))
                throw new ArgumentException("Invalid render filename.");
            string card="set.cards."+index,settings="use_user_settings: true";
            if(highResolution) {
                // Templates can have different native dimensions even within one linked pair.
                // Round zoom up so neither side will need enlarging after MSE rasterizes text.
                string style="get_card_stylesheet("+card+").";
                double width=double.Parse(Command(style+"card_width"),CultureInfo.InvariantCulture);
                double height=double.Parse(Command(style+"card_height"),CultureInfo.InvariantCulture);
                double zoom=Math.Ceiling(100*Math.Max(1500/Math.Min(width,height),2100/Math.Max(width,height)));
                if(!(width>0 && height>0 && zoom>0) || double.IsInfinity(zoom))
                    throw new IOException("MSE reported invalid template dimensions for the 600 PPI render.");
                settings="zoom: "+zoom.ToString(CultureInfo.InvariantCulture)+", angle: 0, bleed: 0, dfc: false";
            }
            Command("write_image_file("+card+", file: \""+filename+"\", "+settings+")");
        }
        public void Dispose() {
            try { if(!process.HasExited) { process.Kill(); process.WaitForExit(5000); } }
            finally { process.Dispose(); }
        }
    }
    public sealed class SetInfo {
        public string Path, Hash;
        public string[] Names;
    }
    public sealed class Grid {
        public int Columns, Rows, CellWidth, CellHeight;
        public int Width { get { return Columns*CellWidth; } }
        public int Height { get { return Rows*CellHeight; } }
        public int Capacity { get { return Columns*Rows-1; } }
    }
    public static class Engine {
        public static string Hash(string path) {
            using(var f=File.OpenRead(path)) using(var hash=SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(f));
        }
        public static SetInfo Inspect(string exe, string path, CancellationToken token, Action<string> report) {
            path=Path.GetFullPath(path);
            string hash=Hash(path);
            using(var r=new Renderer(exe, Path.GetTempPath(), token)) {
                r.Load(path);
                int count=r.Count();
                if(count == 0) throw new InvalidOperationException("This set has no cards.");
                string[] names=new string[count];
                for(int i=0;i<count;i++) { names[i]=r.Name(i); report("Reading card " + (i+1) + " of " + count); }
                if(Hash(path)!=hash) throw new IOException("The set changed while loading. Save it in MSE and load it again.");
                return new SetInfo {Path=path,Hash=hash,Names=names};
            }
        }
        public static Grid ChooseGrid(int count, double ratio, int columns=0, int rows=0) {
            if(count<1 || count>69 || ratio<=0 || double.IsInfinity(ratio) || double.IsNaN(ratio)) throw new ArgumentException("Invalid sheet size.");
            Grid best=null;
            for(int c=2;c<=10;c++) for(int r=2;r<=7;r++) {
                if(columns!=0 && (c!=columns || r!=rows)) continue;
                if(c*r-1<count) continue;
                int w=Math.Min(4096/c,(int)Math.Floor(4096.0/r*ratio));
                int h=(int)Math.Floor(w/ratio);
                if(w<1 || h<1) continue;
                var g=new Grid {Columns=c,Rows=r,CellWidth=w,CellHeight=h};
                if(best==null || (long)w*h>(long)best.CellWidth*best.CellHeight ||
                    ((long)w*h==(long)best.CellWidth*best.CellHeight && c*r<best.Columns*best.Rows)) best=g;
            }
            if(best==null) throw new ArgumentException("Cards do not fit the chosen grid.");
            return best;
        }
        public static bool NormalizeFace(string source,string destination) {
            var image=MpcImage.Load(source);
            if(image.Width>image.Height) { image.RotateCounterclockwise().Save(destination); return true; }
            File.Copy(source,destination);return false;
        }
        static void Draw(Graphics g, Image image, Rectangle cell) {
            double scale=Math.Min((double)cell.Width/image.Width,(double)cell.Height/image.Height);
            int w=Math.Max(1,(int)Math.Round(image.Width*scale)), h=Math.Max(1,(int)Math.Round(image.Height*scale));
            using(var attributes=new ImageAttributes()) {
                attributes.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(image,new Rectangle(cell.X+(cell.Width-w)/2,cell.Y+(cell.Height-h)/2,w,h),0,0,image.Width,image.Height,GraphicsUnit.Pixel,attributes);
            }
        }
        public static void Sheet(string[] images, string back, Grid grid, string destination) {
            if(images.Length>grid.Capacity || images.Length<1) throw new ArgumentException("Invalid card count.");
            using(var canvas=new Bitmap(grid.Width,grid.Height,PixelFormat.Format24bppRgb)) using(var g=Graphics.FromImage(canvas)) {
                g.Clear(Color.Black); g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                for(int i=0;i<images.Length;i++) using(var im=Image.FromFile(images[i]))
                    Draw(g,im,new Rectangle(i%grid.Columns*grid.CellWidth,i/grid.Columns*grid.CellHeight,grid.CellWidth,grid.CellHeight));
                if(!string.IsNullOrEmpty(back)) using(var im=Image.FromFile(back))
                    Draw(g,im,new Rectangle((grid.Columns-1)*grid.CellWidth,(grid.Rows-1)*grid.CellHeight,grid.CellWidth,grid.CellHeight));
                canvas.Save(destination,ImageFormat.Png);
            }
        }
        public static string SafeExportName(string name) {
            var invalid=Path.GetInvalidFileNameChars();
            string safe=new string(name.Select(c=>invalid.Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
            if(safe.Length>80) safe=safe.Substring(0,80).TrimEnd(' ','.');
            if(string.IsNullOrWhiteSpace(safe)) safe="TTS Deck";
            // A prefix also prevents Windows reserved device names (CON, NUL, etc.).
            return "TTS-"+safe;
        }
        public static string Export(string exe, SetInfo set, int[] indices, string output, string back, int columns, int rows, CancellationToken token, Action<string> report, bool removeDecorations=false, string exportName=null) {
            if(indices.Length==0 || indices.Distinct().Count()!=indices.Length || indices.Any(i=>i<0||i>=set.Names.Length)) throw new ArgumentException("Select at least one card.");
            Directory.CreateDirectory(output);
            string title=string.IsNullOrWhiteSpace(exportName) ? Path.GetFileNameWithoutExtension(set.Path) : exportName.Trim();
            string folder=Path.Combine(output,SafeExportName(title)+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
            Directory.CreateDirectory(folder);
            string work=Path.Combine(folder,"renders"); Directory.CreateDirectory(work);
            string snapshot=Path.Combine(work,"input.mse-set");
            try {
                File.Copy(set.Path,snapshot);
                if(Hash(snapshot)!=set.Hash) throw new IOException("The set changed since loading. Load it again before exporting.");
                var files=new List<string>(); var alternateFiles=new List<string>(); var alternates=new List<CardInfo>(); var warnings=new List<string>(); var metadata=new List<CardInfo>(); MpcCard[] plan;
                using(var renderer=new Renderer(exe,work,token)) {
                    renderer.Load(snapshot);
                    if(renderer.Count()!=set.Names.Length) throw new IOException("Card count changed. Reload the set.");
                    plan=MpcExport.Plan(set,indices,renderer.LinkedFace);
                    for(int n=0;n<plan.Length;n++) {
                        var item=plan[n];report("Rendering " + (n+1) + " / " + plan.Length + ": " + item.name);
                        string filename="card-"+n.ToString("D6")+".png";
                        renderer.Render(item.index,filename);
                        var cardInfo=CardInfo.Read(renderer,item.index);cardInfo.RemoveDecorations=removeDecorations;
                        string path=Path.Combine(work,filename),normalized=Path.Combine(work,"sheet-"+filename);
                        cardInfo.Landscape=NormalizeFace(path,normalized);metadata.Add(cardInfo);files.Add(normalized);
                        CardInfo alternate=null;string alternatePath=null;
                        if(item.back_index>=0) {
                            string alt="card-"+n.ToString("D6")+"-back.png";renderer.Render(item.back_index,alt);
                            alternate=CardInfo.Read(renderer,item.back_index);alternate.RemoveDecorations=removeDecorations;
                            alternatePath=Path.Combine(work,"sheet-"+alt);
                            alternate.Landscape=NormalizeFace(Path.Combine(work,alt),alternatePath);
                        }
                        alternates.Add(alternate);alternateFiles.Add(alternatePath);
                    }
                    warnings.AddRange(renderer.Warnings);
                }
                // The acknowledged renders are closed; the worker no longer holds the snapshot.
                File.Delete(snapshot);
                string sharedBack=Path.Combine(folder,"shared-back.png");
                if(!string.IsNullOrEmpty(back)) {
                    using(var im=Image.FromFile(back)) im.Save(sharedBack,ImageFormat.Png);
                } else {
                    using(var im=new Bitmap(512,716)) { using(var g=Graphics.FromImage(im)) g.Clear(Color.Black); im.Save(sharedBack,ImageFormat.Png); }
                }
                int capacity=columns==0 ? 69 : columns*rows-1;
                var settings=new StringBuilder("TTS Custom Deck import\r\nUnique Backs: OFF\r\nBack is Hidden: ON\r\nBack: " + (sharedBack==null ? "Choose your own shared card-back image" : "shared-back.png") + "\r\nUpload to Cloud for multiplayer.\r\nWidth/Height below are grid cells, not pixels.\r\n\r\n");
                var pages=new List<DeckPage>();
                for(int start=0,page=1;start<files.Count;start+=capacity,page++) {
                    token.ThrowIfCancellationRequested(); report("Building sheet " + page);
                    string[] part=files.Skip(start).Take(capacity).ToArray();
                    double ratio; using(var im=Image.FromFile(part[0])) ratio=(double)im.Width/im.Height;
                    Grid grid=ChooseGrid(part.Length,ratio,columns,rows);
                    string filename="tts-sheet-"+page.ToString("D3")+".png";
                    Sheet(part,sharedBack,grid,Path.Combine(folder,filename));
                                        string alternateSheet=null;
                    var alternateCards=alternates.Skip(start).Take(part.Length).ToArray();
                    if(alternateCards.Any(c=>c!=null)) {
                        alternateSheet=Path.Combine(folder,"tts-states-"+page.ToString("D3")+".png");
                        Sheet(alternateFiles.Skip(start).Take(part.Length).Select(p=>p??sharedBack).ToArray(),sharedBack,grid,alternateSheet);
                    }
                    pages.Add(new DeckPage {Grid=grid,Face=Path.Combine(folder,filename),Cards=metadata.Skip(start).Take(part.Length).ToArray(),AlternateFace=alternateSheet,Alternates=alternateCards});
                    settings.AppendLine(filename+": Width "+grid.Columns+", Height "+grid.Rows+", Number "+part.Length+" ("+grid.Width+" x "+grid.Height+" px)");
                    for(int i=0;i<part.Length;i++) settings.AppendLine("  "+(i+1)+". "+metadata[start+i].Name);
                    settings.AppendLine();
                }
                DeckJson.Write(Path.Combine(folder,"deck.json"),title,pages,sharedBack);
                settings.Insert(0,"IMPORT WITH CARD INFORMATION\r\nUse the app's Add deck to TTS button, then Objects > Saved Objects in TTS.\r\nThis imports deck.json, including card names and descriptions.\r\nKeep this export folder: the deck references its images.\r\nBefore multiplayer, use Cloud Manager > Upload All, then save the deck/table again.\r\nLinked cards use state 1/front and state 2/reverse, with the same shared card back. Select either face to include the pair once. Landscape images rotate counterclockwise to fill portrait cells; rotate the card on the table to read them. A plain Custom Deck image import cannot carry descriptions or alternate states.\r\n\r\n");
                if(warnings.Count>0) { settings.AppendLine("MSE warnings (review before using the sheets):"); foreach(string warning in warnings) settings.AppendLine(warning); }
                File.WriteAllText(Path.Combine(folder,"TTS-import-settings.txt"),settings.ToString());
                return folder;
            } catch(Exception e) {
                File.WriteAllText(Path.Combine(folder,"INCOMPLETE.txt"),"Export did not finish. Do not import these sheets.\r\n"+e.Message);
                throw;
            } finally { if(File.Exists(snapshot)) File.Delete(snapshot); }
        }
    }
}
