using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using TtsDeckApp;

static class AutofillTests {
    static void Check(bool ok,string message) {if(!ok)throw new Exception(message);}
    static Dictionary<string,object> Card(string name,string front,string back=null) {
        var card=new Dictionary<string,object>{{"name",name},{"front",front}};
        if(back!=null)card["back"]=back;
        return card;
    }
    // Resolve every slot like Autofill: explicit backs take precedence over cardback.
    public static void Verify(string folder,int quantity) {
        var xml=new XmlDocument();xml.Load(Path.Combine(folder,"order.xml"));
        Check(xml.SelectSingleNode("/order/details/quantity").InnerText==quantity.ToString(),"Autofill physical card count");
        foreach(string face in new[]{"fronts","backs"}) {
            var slots=new HashSet<int>();
            foreach(XmlNode node in xml.SelectNodes("/order/"+face+"/card")) {
                Check(node["sourceType"].InnerText=="Local File","Autofill source type");
                string path=node["id"].InnerText;
                Check(!Path.IsPathRooted(path) && File.Exists(Path.Combine(folder,path)),"Portable Autofill image path");
                foreach(string raw in node["slots"].InnerText.Split(',')) {
                    int slot=int.Parse(raw);Check(slot>=0 && slot<quantity && slots.Add(slot),"Autofill slot collision or out of range");
                }
            }
            string common=xml.SelectSingleNode("/order/cardback").InnerText;
            if(face=="backs" && common.Length>0) {
                Check(!Path.IsPathRooted(common) && File.Exists(Path.Combine(folder,common)),"Portable shared back path");
                for(int i=0;i<quantity;i++)slots.Add(i);
            }
            Check(slots.Count==quantity,"Autofill missing face slots");
        }
    }
    public static void Run(string root) {
        string folder=Path.Combine(root,"autofill-"+Guid.NewGuid().ToString("N")),images=Path.Combine(folder,"MPC-images");
        Directory.CreateDirectory(images);
        foreach(string name in new[]{"front-1.png","front-2.png","back-2.png","front-3.png","shared-back.png"})
            File.Copy(Path.Combine(root,"native-mpc.png"),Path.Combine(images,name));
        var cards=new List<Dictionary<string,object>> {
            Card("Éowyn & <Echo> \"Ω\"","front-1.png","shared-back.png"),
            Card("Battle","front-2.png","back-2.png"),
            Card("Éowyn & <Echo> \"Ω\"","front-3.png","shared-back.png")
        };
        cards[1]["back_name"]="Reverse & Ω";
        MpcAutofill.Write(folder,cards,new MpcAutofillOptions {Stock=MpcAutofillOptions.Stocks[1],Foil=true});
        Verify(folder,3);
        var xml=new XmlDocument();xml.Load(Path.Combine(folder,"order.xml"));
        Check(xml.SelectSingleNode("/order/details/stock").InnerText=="(S33) Superior Smooth" && xml.SelectSingleNode("/order/details/foil").InnerText=="true","Autofill print settings");
        Check(xml.SelectSingleNode("/order/fronts/card/query").InnerText==(string)cards[0]["name"],"Autofill XML escaping and Unicode");
        Check(xml.SelectNodes("/order/backs/card").Count==1 && xml.SelectSingleNode("/order/backs/card/slots").InnerText=="1" && xml.SelectSingleNode("/order/backs/card/id").InnerText.EndsWith("back-2.png"),"Linked reverse overrides shared back");
        // Copying the package elsewhere must not retain dependencies on the original directory.
        string moved=folder+" moved Ω";Directory.Move(folder,moved);Verify(moved,3);
        string order=Path.Combine(moved,"order.xml");File.Delete(order);
        MpcAutofill.Write(moved,new[]{cards[1]},new MpcAutofillOptions());Verify(moved,1);
        xml.Load(order);Check(xml.SelectSingleNode("/order/cardback").InnerText=="" && xml.SelectSingleNode("/order/backs/card/slots").InnerText=="0","All-linked order without shared back");
        File.Delete(order);
        bool failed=false;try{MpcAutofill.Write(moved,new[]{Card("Unassigned","front-1.png")},new MpcAutofillOptions());}catch(InvalidOperationException){failed=true;}
        Check(failed && !File.Exists(order),"Missing backs must not create a misleading order");
        failed=false;try{MpcAutofill.Write(moved,new[]{Card("Missing","missing.png","back-2.png")},new MpcAutofillOptions());}catch(IOException){failed=true;}
        Check(failed && !File.Exists(order),"Missing image detection");
        failed=false;try{new MpcAutofillOptions {Stock=MpcAutofillOptions.Stocks[3],Foil=true}.Validate();}catch(ArgumentException){failed=true;}
        Check(failed,"Reject plastic foil");
        failed=false;try{new MpcAutofillOptions {Stock="invalid"}.Validate();}catch(ArgumentException){failed=true;}
        Check(failed,"Reject unsupported cardstock");
        failed=false;try{MpcAutofill.Write(moved,new Dictionary<string,object>[0],new MpcAutofillOptions());}catch(ArgumentException){failed=true;}
        Check(failed,"Reject empty order");
        Console.WriteLine("PASS: Autofill XML, physical slots, linked/shared backs, Unicode, portable paths, settings and invalid orders.");
    }
}
