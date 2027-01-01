using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using TtsDeckApp;

class Tests {
    static void Check(bool ok,string message) {if(!ok) throw new Exception(message);}
    [STAThread] static int Main(string[] args) {
        try {
            string root=Path.GetFullPath(args[0]); Directory.CreateDirectory(root);
            Check(Engine.SafeExportName("Void: Deck / v2")=="TTS-Void_ Deck _ v2","Safe export filename");
            Check(Engine.SafeExportName("CON")=="TTS-CON","Reserved device filename");
            Check(Engine.SafeExportName("...")=="TTS-TTS Deck","Empty filename fallback");
            for(int count=1;count<=69;count++) {
                var g=Engine.ChooseGrid(count,744.0/1039);
                Check(g.Capacity>=count && g.Width<=4096 && g.Height<=4096,"Grid overflow");
                Check(Math.Abs((double)g.CellWidth/g.CellHeight-744.0/1039)<0.002,"Aspect ratio changed");
            }
            Check(Engine.ChooseGrid(69,0.714,10,7).Capacity==69,"Reserved slot missing");
            string red=Path.Combine(root,"red.png"), blue=Path.Combine(root,"blue.png"), sheet=Path.Combine(root,"colors.png");
            using(var im=new Bitmap(100,140)) {using(var g=Graphics.FromImage(im)) g.Clear(Color.Red); im.Save(red);}
            using(var im=new Bitmap(100,140)) {using(var g=Graphics.FromImage(im)) g.Clear(Color.Blue); im.Save(blue);}
            var grid=Engine.ChooseGrid(1,100.0/140,2,2); Engine.Sheet(new[]{red},blue,grid,sheet);
            using(var im=new Bitmap(sheet)) {
                Check(im.GetPixel(grid.CellWidth/2,grid.CellHeight/2).R==255,"Card placement");
                Check(im.GetPixel(grid.CellWidth+grid.CellWidth/2,grid.CellHeight/2).ToArgb()==Color.Black.ToArgb(),"Unused cell");
                Check(im.GetPixel(grid.CellWidth+grid.CellWidth/2,grid.CellHeight+grid.CellHeight/2).B==255,"Hidden back cell");
            }
            Console.WriteLine("PASS: all 69 auto-grid sizes, aspect ratios, card placement, empty cells, hidden back.");
            var example=new CardInfo {Name="Test \"quote\" \\ unicode Ω",Type="Basic Land — Island",Cmc="0",Rules="First line\nSecond line",ManaCost="",Power="",Toughness="",Loyalty="",Flavor=""};
            var creature=new CardInfo {Name="Void Reaver",Type="Creature — Crab Horror",ManaCost="2B",Cmc="3",Rules="Devoid (This card has no color.)\nKeep the original rules wording.",Power="4",Toughness="3",Flavor="Not exported"};
            Check(creature.Description.Replace("\r\n","\n")==creature.Rules+"\n[b]4/3[/b]","Archidekt creature description format");
            Check(example.Description==example.Rules,"Rules-only description");
            Check(new CardInfo {Rules="An ability.",Loyalty="5"}.Description.Replace("\r\n","\n")=="An ability.\n[b]5[/b]","Bold loyalty format");
            Check(new CardInfo {Power="*",Toughness="1+*"}.Description=="[b]*/1+*[/b]","Stats without rules");
            var decorated=new CardInfo {Name="「Voidling」",Type="Creature — Horror",Cmc="5",Rules="Whenever 「Voidling」 attacks, draw a card.",Power="*",Toughness="1+*"};
            Check(decorated.Nickname.StartsWith("「Voidling」") && decorated.Description.Contains("「Voidling」"),"Cleanup must be opt-in");
            decorated.RemoveDecorations=true;
            Check(decorated.Nickname=="Voidling\nCreature — Horror 5CMC","Clean name must retain table metadata");
            Check(decorated.Description.Replace("\r\n","\n")=="Whenever Voidling attacks, draw a card.\n[b]*/1+*[/b]","Clean self-reference and preserve BBCode/stats");
            Check(CardInfo.StripDecorations("★『Éowyn』★: {2/W}, {T}, −2, +1/+1 — ‘quoted’ [b]4/3[/b]")=="Éowyn: {2/W}, {T}, −2, +1/+1 — ‘quoted’ [b]4/3[/b]","Cleanup altered meaningful text");
            string json=Path.Combine(root,"metadata.json");
            var pages=new List<DeckPage> {new DeckPage {Grid=Engine.ChooseGrid(69,0.714),Face=sheet,Cards=Enumerable.Repeat(example,69).ToArray()},new DeckPage {Grid=grid,Face=sheet,Cards=new[]{example}}};
            DeckJson.Write(json,"Test",pages,blue);
            var decoded=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(json));
            var deck=(Dictionary<string,object>)((System.Collections.IList)decoded["ObjectStates"])[0];
            Check((string)deck["Nickname"]=="Test","Custom deck object name");
            var ids=(System.Collections.IList)deck["DeckIDs"]; var children=(System.Collections.IList)deck["ContainedObjects"];
            Check(ids.Count==70 && ids.Cast<object>().Distinct().Count()==70,"Card IDs lost across pages");
            var definitions=(Dictionary<string,object>)deck["CustomDeck"];
            Check(definitions.Count==2,"Page definitions missing");
            for(int i=0;i<70;i++) {
                var child=(Dictionary<string,object>)children[i]; int id=(int)child["CardID"];
                Check((int)ids[i]==id && definitions.ContainsKey((id/100).ToString()),"Card/page ID mismatch");
                Check(id%100<69,"Reserved slot used as a card");
                Check((string)child["Nickname"]==example.Nickname,"Nickname round-trip");
                Check(((string)child["Description"]).Contains("First line\nSecond line"),"Rules/newline loss");
                Check(((string)child["Nickname"]).Contains("Land") && ((string)child["Nickname"]).Contains("0CMC"),"Table type/CMC convention");
            }
            DeckJson.Write(json,"Single",new List<DeckPage>{pages[1]},blue);
            decoded=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(json));
            Check((string)((Dictionary<string,object>)((System.Collections.IList)decoded["ObjectStates"])[0])["Name"]=="CardCustom","Single card must not be a one-card deck");
            Console.WriteLine("PASS: 70-card metadata, page/card IDs, reserved slots, Unicode/quotes/newlines, table conventions and single-card JSON.");
            pages[0].AlternateFace=sheet;pages[0].Alternates=new CardInfo[69];pages[0].Alternates[68]=creature;
            DeckJson.Write(json,"States",pages,blue);
            decoded=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(json));
            deck=(Dictionary<string,object>)((System.Collections.IList)decoded["ObjectStates"])[0];
            children=(System.Collections.IList)deck["ContainedObjects"];
            var front=(Dictionary<string,object>)children[68];
            var reverse=(Dictionary<string,object>)((Dictionary<string,object>)front["States"])["2"];
            Check(children.Count==70 && (string)reverse["Nickname"]==creature.Nickname && (string)reverse["Description"]==creature.Description,"Linked state metadata/count");
            int reverseId=(int)reverse["CardID"];
            Check(reverseId!=(int)((Dictionary<string,object>)children[69])["CardID"] && reverseId%100==68,"Alternate ID collision/slot");
            Check(((Dictionary<string,object>)reverse["CustomDeck"]).ContainsKey((reverseId/100).ToString()),"Alternate texture definition");
            DeckJson.Write(json,"Single linked",new List<DeckPage>{new DeckPage{Grid=grid,Face=sheet,AlternateFace=sheet,Cards=new[]{example},Alternates=new[]{creature}}},blue);
            decoded=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(json));
            Check(((Dictionary<string,object>)((System.Collections.IList)decoded["ObjectStates"])[0]).ContainsKey("States"),"Single linked card lost reverse");
            Console.WriteLine("PASS: alternate-state metadata, multi-page IDs, slot alignment and single linked card.");
            NativeMpcTests.Run(root);
            AutofillTests.Run(root);
            Application.EnableVisualStyles();
            using(var form=new MainForm(null)) {
                form.Show(); Application.DoEvents();
                using(var im=new Bitmap(form.Width,form.Height)) {form.DrawToBitmap(im,new Rectangle(Point.Empty,form.Size)); im.Save(Path.Combine(root,"app-preview.png"));}
                form.Hide();
            }
            if(args.Length>=3) {
                string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Magic Set Editor","mse.config");
                string before=File.Exists(config)?Engine.Hash(config):null;
                string original=Engine.Hash(args[2]);
                var set=Engine.Inspect(args[1],args[2],CancellationToken.None,Console.WriteLine);
                Console.WriteLine("Loaded "+set.Names.Length+" cards: "+string.Join(", ",set.Names));
                string folder=Engine.Export(args[1],set,Enumerable.Range(0,set.Names.Length).ToArray(),root,blue,0,0,CancellationToken.None,Console.WriteLine);
                Check(Directory.GetFiles(Path.Combine(folder,"renders"),"card-*.png").Length==set.Names.Length,"Render count");
                Check(Directory.GetFiles(folder,"tts-sheet-*.png").Length==(set.Names.Length+68)/69,"Sheet count");
                Check(!File.Exists(Path.Combine(folder,"renders","input.mse-set")),"Snapshot was not cleaned");
                string exported=File.ReadAllText(Path.Combine(folder,"deck.json"));
                Check(exported.Contains("CMC") && exported.Contains("Description"),"Real card metadata missing");
                if(set.Names.Contains("Infest")) Check(exported.Contains("uninfested"),"Rules Reminder body missing");
                Check(Engine.Hash(args[2])==original,"Source changed");
                Check((File.Exists(config)?Engine.Hash(config):null)==before,"MSE config changed");
                using(var cts=new CancellationTokenSource()) using(var r=new Renderer(args[1],root,cts.Token)) {
                    cts.Cancel(); bool cancelled=false;
                    try {r.Command("1+1");} catch(OperationCanceledException) {cancelled=true;}
                    Check(cancelled,"Cancellation ignored");
                }
                Console.WriteLine("PASS: real set load, all-card rendering and sheets, cancellation, unchanged set and MSE config. Output: "+folder);
                {
                    string mpc=MpcExport.Export(args[1],set,Enumerable.Range(0,set.Names.Length).ToArray(),root,"","MPC integration",CancellationToken.None,Console.WriteLine);
                    var map=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(mpc,"MPC-images","face-map.json")));
                    var renderMap=new JavaScriptSerializer().Deserialize<MpcCard[]>(File.ReadAllText(Path.Combine(mpc,"render-map.json")));
                    Check(!File.Exists(Path.Combine(mpc,"order.xml")),"Image-only MPC export unexpectedly wrote an order");
                    Check(((System.Collections.IList)map["cards"]).Count==renderMap.Length && renderMap.Sum(c=>c.back_index>=0?2:1)==set.Names.Length,"MPC paired card map count");
                    foreach(string file in Directory.GetFiles(Path.Combine(mpc,"MPC-images"),"*.png")) using(var image=Image.FromFile(file)) {
                        Check(image.Width==822 && image.Height==1122,"MPC dimensions");
                        Check(Math.Abs(image.HorizontalResolution-300)<0.1,"MPC DPI");
                    }
                    Check(Engine.Hash(args[2])==original && (File.Exists(config)?Engine.Hash(config):null)==before,"MPC changed source or config");
                    Console.WriteLine("PASS: real native MPC export, face mapping, print dimensions/DPI and unchanged source/config. Output: "+mpc);
                }
                {
                    string autofill=MpcExport.Export(args[1],set,Enumerable.Range(0,set.Names.Length).ToArray(),root,blue,"Autofill integration",CancellationToken.None,Console.WriteLine,new MpcAutofillOptions(),600);
                    var renderMap=new JavaScriptSerializer().Deserialize<MpcCard[]>(File.ReadAllText(Path.Combine(autofill,"render-map.json")));
                    AutofillTests.Verify(autofill,renderMap.Length);
                    foreach(var card in renderMap) foreach(var face in new[]{card.front_render,card.back_render}.Where(f=>f!=null)) {
                        using(var raw=Image.FromFile(Path.Combine(autofill,"renders",face)))
                            Check(Math.Min(raw.Width,raw.Height)>=1500 && Math.Max(raw.Width,raw.Height)>=2100,"MSE did not render at 600 PPI: "+face);
                    }
                    string images=Path.Combine(autofill,"MPC-images");
                    var map=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(images,"face-map.json")));
                    Check((int)map["dpi"]==600 && (int)map["bleed_pixels"]==72 && (int)map["width"]==1644 && (int)map["height"]==2244,"Incorrect high resolution face map");
                    foreach(var file in Directory.GetFiles(images,"*.png"))using(var image=Image.FromFile(file))
                        Check(image.Width==1644 && image.Height==2244 && Math.Abs(image.HorizontalResolution-600)<0.1,"Wrong 600 PPI output: "+file);
                    Check(Engine.Hash(args[2])==original && (File.Exists(config)?Engine.Hash(config):null)==before,"Autofill changed source or config");
                    Console.WriteLine("PASS: real MPC Autofill export with linked backs and unchanged source/config. Output: "+autofill);
                }
            }
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
}
