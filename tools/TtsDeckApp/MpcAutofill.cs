using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace TtsDeckApp {
    public sealed class MpcAutofillOptions {
        public static readonly string[] Stocks={"(S30) Standard Smooth","(S33) Superior Smooth","(M31) Linen","(P10) Plastic"};
        public string Stock=Stocks[0];
        public bool Foil;
        public void Validate() {
            if(!Stocks.Contains(Stock)) throw new ArgumentException("Choose a supported MPC cardstock.");
            if(Stock==Stocks[3] && Foil) throw new ArgumentException("Plastic cardstock is not available in foil.");
        }
    }
    public static class MpcAutofill {
        // Local File IDs are relative to Autofill's active directory, not to its executable.
        // Keep order.xml beside MPC-images so the entire export can be moved together.
        public static void Write(string folder,IList<Dictionary<string,object>> cards,MpcAutofillOptions options) {
            options.Validate();
            if(cards.Count==0) throw new ArgumentException("Select at least one card for MPC Autofill.");
            foreach(var card in cards) {
                if(!card.ContainsKey("back")) throw new InvalidOperationException("MPC Autofill needs a back for every card. Choose a shared back for cards without a linked reverse, or turn off Include MPC Autofill order to export images only.");
                foreach(string side in new[]{"front","back"}) {
                    string filename=(string)card[side];
                    if(string.IsNullOrWhiteSpace(filename) || Path.GetFileName(filename)!=filename || !File.Exists(Path.Combine(folder,"MPC-images",filename)))
                        throw new IOException("Missing MPC Autofill "+side+" image: "+filename);
                }
            }
            bool shared=cards.Any(c=>(string)c["back"]=="shared-back.png");
            using(var xml=XmlWriter.Create(Path.Combine(folder,"order.xml"),new XmlWriterSettings {Indent=true,Encoding=new UTF8Encoding(false)})) {
                xml.WriteStartDocument();xml.WriteStartElement("order");
                xml.WriteStartElement("details");
                xml.WriteElementString("quantity",cards.Count.ToString(CultureInfo.InvariantCulture));
                xml.WriteElementString("stock",options.Stock);
                xml.WriteElementString("foil",options.Foil?"true":"false");
                xml.WriteEndElement();
                foreach(string side in new[]{"front","back"}) {
                    xml.WriteStartElement(side+"s");
                    for(int slot=0;slot<cards.Count;slot++) {
                        var card=cards[slot];string filename=(string)card[side];
                        if(side=="back" && filename=="shared-back.png")continue;
                        xml.WriteStartElement("card");
                        xml.WriteElementString("id","./MPC-images/"+filename);
                        xml.WriteElementString("sourceType","Local File");
                        xml.WriteElementString("slots",slot.ToString(CultureInfo.InvariantCulture));
                        xml.WriteElementString("name",filename);
                        xml.WriteElementString("query",(string)card[side=="back" && card.ContainsKey("back_name")?"back_name":"name"]);
                        xml.WriteEndElement();
                    }
                    xml.WriteEndElement();
                }
                xml.WriteElementString("cardback",shared?"./MPC-images/shared-back.png":"");
                xml.WriteEndElement();xml.WriteEndDocument();
            }
            File.WriteAllText(Path.Combine(folder,"MPC-Autofill.txt"),
                "MPC Autofill order\r\n\r\n"+
                "One copy per selected physical card. Linked fronts and backs occupy the same slot.\r\n"+
                "Cardstock: "+options.Stock+". Foil: "+(options.Foil?"yes":"no")+".\r\n\r\n"+
                "1. Download the Windows desktop tool from https://github.com/chilli-axe/mpc-autofill/releases\r\n"+
                "2. Put its executable beside order.xml and run it from this folder.\r\n"+
                "   Alternatively, launch the tool with --directory pointing to this folder.\r\n"+
                "3. Follow Autofill's prompts and review the printer preview before saving or purchasing.\r\n\r\n"+
                "Keep order.xml and MPC-images together when moving or sharing this export.\r\n"+
                "The XML uses local images; use the desktop tool, not the community image-search website.\r\n"+
                "All backs are assigned. If every card has its own back, Autofill may report that no common back is specified; this is expected.\r\n"+
                "The exporter has not uploaded images, launched Autofill, or placed an order.\r\n",new UTF8Encoding(false));
        }
    }
}
