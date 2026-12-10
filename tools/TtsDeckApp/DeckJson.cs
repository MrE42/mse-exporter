using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace TtsDeckApp {
    public sealed class CardInfo {
        public string Name, Type, ManaCost, Cmc, Rules, Power, Toughness, Loyalty, Flavor;
        public bool RemoveDecorations, Landscape;
        // Deliberately retain ordinary quotes, rules punctuation, math, mana braces,
        // Unicode letters and TTS BBCode. An ASCII-only filter would change rules.
        public static string StripDecorations(string text) {
            return Regex.Replace(text ?? "", "[「」『』【】〔〕〖〗〘〙〚〛《》〈〉«»‹›❮❯❰❱❲❳❴❵★☆✦✧✩✪✫✬✭✮✯✰✶✷✸✹✺✻✼✽❀❁❂❃❇❈❉❊❋◆◇◈◊●○◎◉♠♣♥♦♤♧♡♢]", "").Trim();
        }
        public static string Clean(string value) { return Regex.Replace(value ?? "", "<[^>]*>", "").Replace("\u200b", "").Trim(); }
        public static CardInfo Read(Renderer r,int i) {
            var result=new CardInfo {Name=Clean(r.Field(i,"name")),Type=Clean(r.Field(i,"type")),
                ManaCost=Clean(r.Field(i,"casting_cost")),Cmc=Clean(r.Field(i,"cmc")),
                Rules=Clean(r.Field(i,"rule_text")),Power=Clean(r.Field(i,"power")),Toughness=Clean(r.Field(i,"toughness")),
                Loyalty=Clean(r.Field(i,"loyalty")),Flavor=Clean(r.Field(i,"flavor_text"))};
            // MSE's Rules Reminder style stores its visible body in level_1_text.
            if(string.IsNullOrWhiteSpace(result.Rules)) result.Rules=Clean(r.Field(i,"level_1_text"));
            return result;
        }
        public string Nickname { get { return (RemoveDecorations ? StripDecorations(Name) : Name)+"\n"+Type+" "+Cmc+"CMC"; } }
        public string Description {
            get {
                var text=new StringBuilder();
                if(!string.IsNullOrEmpty(Rules)) text.AppendLine(Rules);
                if(!string.IsNullOrEmpty(Power)||!string.IsNullOrEmpty(Toughness)) text.AppendLine("[b]"+Power+"/"+Toughness+"[/b]");
                if(!string.IsNullOrEmpty(Loyalty)) text.AppendLine("[b]"+Loyalty+"[/b]");
                return RemoveDecorations ? StripDecorations(text.ToString()) : text.ToString().Trim();
            }
        }
    }
    public sealed class DeckPage {public Grid Grid; public string Face, AlternateFace; public CardInfo[] Cards, Alternates;}
    public static class DeckJson {
        static Dictionary<string,object> Obj(string kind,string name,string description) {
            return new Dictionary<string,object> {
                {"Name",kind},{"Nickname",name},{"Description",description},
                {"Transform",new {posX=0,posY=3,posZ=0,rotX=0,rotY=180,rotZ=180,scaleX=1,scaleY=1,scaleZ=1}},
                {"ColorDiffuse",new {r=1,g=1,b=1}}, {"Locked",false},{"Grid",true},{"Snap",true},
                {"Autoraise",true},{"Sticky",true},{"Tooltip",true},{"Hands",true}, {"HideWhenFaceDown",true},
                {"SidewaysCard",false},{"LuaScript",""},{"LuaScriptState",""}
            };
        }
        public static void Write(string filename,string name,List<DeckPage> pages,string back) {
            var definitions=new Dictionary<string,object>(); var cards=new List<Dictionary<string,object>>(); var ids=new List<int>();
            int group=new Random().Next(1000,100000);
            foreach(var page in pages) {
                var definition=new {FaceURL=Path.GetFullPath(page.Face).Replace('\\','/'),BackURL=Path.GetFullPath(back).Replace('\\','/'),
                    NumWidth=page.Grid.Columns,NumHeight=page.Grid.Rows,BackIsHidden=true,UniqueBack=false,Type=0};
                string key=group.ToString(); definitions.Add(key,definition);
                string alternateKey=(group+1).ToString();
                object alternateDefinition=null;
                if(page.AlternateFace!=null) {
                    alternateDefinition=new {FaceURL=Path.GetFullPath(page.AlternateFace).Replace('\\','/'),BackURL=Path.GetFullPath(back).Replace('\\','/'),NumWidth=page.Grid.Columns,NumHeight=page.Grid.Rows,BackIsHidden=true,UniqueBack=false,Type=0};
                    definitions.Add(alternateKey,alternateDefinition);
                }
                for(int i=0;i<page.Cards.Length;i++) {
                    int id=group*100+i; ids.Add(id);
                    var card=Obj("CardCustom",page.Cards[i].Nickname,page.Cards[i].Description);
                    card.Add("CardID",id); card.Add("CustomDeck",new Dictionary<string,object>{{key,definition}});                     if(page.Alternates!=null && page.Alternates[i]!=null) {
                        var reverse=Obj("CardCustom",page.Alternates[i].Nickname,page.Alternates[i].Description);
                        reverse.Add("CardID",(group+1)*100+i);
                        reverse.Add("CustomDeck",new Dictionary<string,object>{{alternateKey,alternateDefinition}});
                        card.Add("States",new Dictionary<string,object>{{"2",reverse}});
                    }
                    cards.Add(card);
                }
                group+=2;
            }
            if(cards.Count==0) throw new ArgumentException("Empty deck.");
            Dictionary<string,object> result;
            if(cards.Count==1) result=cards[0];
            else {
                result=Obj("DeckCustom",name,"Exported from Magic Set Editor. Card details are on each card.");
                result.Add("DeckIDs",ids);result.Add("CustomDeck",definitions);result.Add("ContainedObjects",cards);
            }
            var serializer=new JavaScriptSerializer {MaxJsonLength=int.MaxValue};
            File.WriteAllText(filename,serializer.Serialize(new {ObjectStates=new[]{result}}),new UTF8Encoding(false));
        }
    }
}
