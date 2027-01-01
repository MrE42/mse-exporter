using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TtsDeckApp {
    public class MainForm : Form {
        readonly TextBox mse=new TextBox(), set=new TextBox(), output=new TextBox(), back=new TextBox();
        readonly TextBox deckName=new TextBox {Dock=DockStyle.Fill};

        readonly Button mpc=new Button {Text="Export MPC images",AutoSize=true};
        readonly ComboBox resolution=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=200};
        readonly CheckBox autofill=new CheckBox {Text="Include MPC Autofill order",AutoSize=true};
        readonly ComboBox stock=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=210,Enabled=false};
        readonly CheckBox foil=new CheckBox {Text="Foil",AutoSize=true,Enabled=false};
        readonly CheckedListBox cards=new CheckedListBox {Dock=DockStyle.Fill,CheckOnClick=true,HorizontalScrollbar=true};
        readonly ComboBox grid=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=230};
        readonly CheckBox cleanSymbols=new CheckBox {Text="Remove decorative symbols from exported names and descriptions",AutoSize=true,Checked=false};
        readonly Button load=new Button {Text="Load set",AutoSize=true}, export=new Button {Text="Export sheets",AutoSize=true}, cancel=new Button {Text="Cancel",Enabled=false,AutoSize=true};
        readonly Label status=new Label {Text="Choose your MSE executable and saved set, then load the cards.",Dock=DockStyle.Fill,AutoSize=true};
        readonly TableLayoutPanel layout=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,Padding=new Padding(16)};
        CancellationTokenSource cancellation;
        SetInfo info;
        string loadedExe;
        bool busy;
        string exportedFolder;
        readonly Button install=new Button {Text="Add deck to TTS",AutoSize=true,Enabled=false};
        public MainForm(string initialSet) {
            Text="MSE Exporter — TTS and MPC"; Size=new Size(960,820); MinimumSize=new Size(760,700);
            Font=new Font("Segoe UI",10); StartPosition=FormStartPosition.CenterScreen;
            Controls.Add(layout);
            layout.Controls.Add(new Label {Text="Open a set. Pick cards. Export to TTS or MPC.",AutoSize=true,Font=new Font(Font,FontStyle.Bold)});
            AddPicker("MSE executable",mse,"MSE executable|*.exe",false);
            AddPicker("Saved set",set,"MSE set|*.mse-set",false);
            AddPicker("Output folder",output,null,true);
            var nameRow=new TableLayoutPanel {Dock=DockStyle.Fill,AutoSize=true,ColumnCount=2};
            nameRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175)); nameRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            nameRow.Controls.Add(new Label {Text="Export / deck name",AutoSize=true,Anchor=AnchorStyles.Left}); nameRow.Controls.Add(deckName); layout.Controls.Add(nameRow);
            AddPicker("Shared back (optional)",back,"Images|*.png;*.jpg;*.jpeg;*.bmp",false);
            var actions=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Fill};
            actions.Controls.Add(load);
            var all=new Button {Text="Select all",AutoSize=true}; var none=new Button {Text="Select none",AutoSize=true};
            actions.Controls.Add(all); actions.Controls.Add(none); layout.Controls.Add(actions);
            layout.Controls.Add(cards); int cardRow=layout.Controls.Count-1;
            layout.Controls.Add(cleanSymbols);
            stock.Items.AddRange(MpcAutofillOptions.Stocks);stock.SelectedIndex=0;
            var mpcOptions=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Fill};
            resolution.Items.AddRange(new object[]{"300 PPI · 822 × 1122","600 PPI · 1644 × 2244"});resolution.SelectedIndex=0;
            mpcOptions.Controls.Add(new Label {Text="MPC resolution",AutoSize=true,Anchor=AnchorStyles.Left});
            mpcOptions.Controls.Add(resolution);
            mpcOptions.Controls.Add(autofill);mpcOptions.Controls.Add(stock);mpcOptions.Controls.Add(foil);layout.Controls.Add(mpcOptions);
            autofill.CheckedChanged+=(s,e)=> {stock.Enabled=autofill.Checked && !busy;foil.Enabled=stock.Enabled && stock.SelectedIndex!=3;};
            stock.SelectedIndexChanged+=(s,e)=> {if(stock.SelectedIndex==3)foil.Checked=false;foil.Enabled=autofill.Checked && !busy && stock.SelectedIndex!=3;};
            grid.Items.AddRange(new object[]{"Automatic — best fit per sheet","10 columns × 7 rows","3 columns × 3 rows"}); grid.SelectedIndex=0;
            export.Text="Export TTS sheets";
            var footer=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Fill}; footer.Controls.Add(grid); footer.Controls.Add(export); footer.Controls.Add(mpc); footer.Controls.Add(cancel); footer.Controls.Add(install); layout.Controls.Add(footer);
            layout.Controls.Add(new Label {AutoSize=true,Dock=DockStyle.Fill,Text="TTS uses linked states. Grid and symbol cleanup apply to TTS only.\nMPC prints at 2.5 × 3.5 in plus bleed. Choose 600 PPI for finer text. Use Sticker-Sheets.html for home printing.\nFor Autofill, choose a shared back for cards without a linked reverse."});
            layout.Controls.Add(status);
            for(int i=0;i<layout.Controls.Count;i++) layout.RowStyles.Add(new RowStyle(i==cardRow ? SizeType.Percent : SizeType.AutoSize,i==cardRow ? 100 : 0));
            output.Text=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            set.Text=initialSet ?? "";
            string nearby=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","..","mse.exe"));
            if(File.Exists(nearby)) mse.Text=nearby;
            string preferredPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"mse-path.txt");
            if(File.Exists(preferredPath)) {
                try {
                    string preferred=File.ReadAllText(preferredPath).Trim();
                    if(File.Exists(preferred)) mse.Text=preferred;
                } catch(IOException) { } catch(UnauthorizedAccessException) { }
            }
            all.Click+=(s,e)=> {if(!busy) for(int i=0;i<cards.Items.Count;i++) cards.SetItemChecked(i,true);};
            none.Click+=(s,e)=> {if(!busy) for(int i=0;i<cards.Items.Count;i++) cards.SetItemChecked(i,false);};
            cancel.Click+=(s,e)=> {if(cancellation!=null) cancellation.Cancel();};
            install.Click+=(s,e)=> {
                if(busy || exportedFolder==null)return;
                try {
                    string saved=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","Tabletop Simulator","Saves","Saved Objects");
                    Directory.CreateDirectory(saved);
                    string target=Path.Combine(saved,Path.GetFileName(exportedFolder)+".json");
                    File.Copy(Path.Combine(exportedFolder,"deck.json"),target,true);
                    MessageBox.Show(this,"Added to TTS Saved Objects.\n\nIn TTS: Objects > Saved Objects, then spawn the new deck. Reopen that menu if needed.\n\nKeep the export folder. Before multiplayer, use Cloud Manager > Upload All and save the deck/table again.","Deck ready");
                } catch(Exception error) {MessageBox.Show(this,error.Message,"Could not add deck");}
            };
            load.Click+=async(s,e)=> await Run(async token=> {
                string exe=ValidateExe(); string path=Path.GetFullPath(set.Text);
                var found=await Task.Run(()=>Engine.Inspect(exe,path,token,Report),token);
                info=found; loadedExe=exe; cards.Items.Clear();
                if(string.IsNullOrWhiteSpace(deckName.Text)) deckName.Text=Path.GetFileNameWithoutExtension(info.Path);
                foreach(string name in info.Names) cards.Items.Add(System.Text.RegularExpressions.Regex.Replace(name,"<[^>]+>",""),true);
                status.Text="Loaded " + info.Names.Length + " cards. Select the cards to export.";
            });
            export.Click+=async(s,e)=> await Run(async token=> {
                string exe=ValidateExe();
                if(info==null || Path.GetFullPath(set.Text)!=info.Path || exe!=loadedExe) throw new InvalidOperationException("Load the set with the selected MSE executable first.");
                var indices=cards.CheckedIndices.Cast<int>().ToArray();
                string destination=Path.GetFullPath(output.Text), backPath=back.Text.Trim();
                int columns=grid.SelectedIndex==1?10:grid.SelectedIndex==2?3:0, rows=grid.SelectedIndex==1?7:grid.SelectedIndex==2?3:0;
                bool removeDecorations=cleanSymbols.Checked;
                string exportName=deckName.Text.Trim();
                string folder=await Task.Run(()=>Engine.Export(exe,info,indices,destination,backPath,columns,rows,token,Report,removeDecorations,exportName),token);
                exportedFolder=folder; install.Enabled=true;
                status.Text="Export complete: "+folder;
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder) {UseShellExecute=true});
            });
            mpc.Click+=async(s,e)=> await Run(async token=> {
                string exe=ValidateExe();
                if(info==null || Path.GetFullPath(set.Text)!=info.Path || exe!=loadedExe) throw new InvalidOperationException("Load the set with the selected MSE executable first.");
                int[] indices=cards.CheckedIndices.Cast<int>().ToArray();
                string destination=Path.GetFullPath(output.Text), backPath=back.Text.Trim(), title=deckName.Text.Trim();

                var order=autofill.Checked?new MpcAutofillOptions {Stock=(string)stock.SelectedItem,Foil=foil.Checked}:null;
                int dpi=resolution.SelectedIndex==1?600:300;
                string folder=await Task.Run(()=>MpcExport.Export(exe,info,indices,destination,backPath,title,token,Report,order,dpi),token);
                exportedFolder=null; install.Enabled=false;
                status.Text=(order==null?"MPC export complete: ":"MPC images and Autofill order ready: ")+folder;
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder) {UseShellExecute=true});
            });
            FormClosing+=(s,e)=> {if(busy) {e.Cancel=true; cancellation.Cancel(); status.Text="Cancelling; close again once finished.";}};
        }
        string ValidateExe() {
            string path=Path.GetFullPath(mse.Text);
            if(!File.Exists(path) || !path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose mse.exe or magicseteditor.exe from your installed MSE folder.");
            return path;
        }
        void AddPicker(string caption,TextBox field,string filter,bool folder) {
            var row=new TableLayoutPanel {Dock=DockStyle.Fill,AutoSize=true,ColumnCount=3};
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(new Label {Text=caption,AutoSize=true,Anchor=AnchorStyles.Left}); field.Dock=DockStyle.Fill; row.Controls.Add(field);
            var button=new Button {Text="Browse…",AutoSize=true}; row.Controls.Add(button); layout.Controls.Add(row);
            button.Click+=(s,e)=> {if(busy)return; if(folder) {using(var dialog=new FolderBrowserDialog()) if(dialog.ShowDialog()==DialogResult.OK) field.Text=dialog.SelectedPath;} else {using(var dialog=new OpenFileDialog {Filter=filter}) if(dialog.ShowDialog()==DialogResult.OK) field.Text=dialog.FileName;}};
        }
        void Report(string text) { if(!IsDisposed) BeginInvoke(new Action(()=>status.Text=text)); }
        async Task Run(Func<CancellationToken,Task> action) {
            if(busy)return;
            busy=true; load.Enabled=export.Enabled=mpc.Enabled=cards.Enabled=grid.Enabled=install.Enabled=cleanSymbols.Enabled=false; cancel.Enabled=true;
            resolution.Enabled=autofill.Enabled=stock.Enabled=foil.Enabled=false;
            mse.ReadOnly=set.ReadOnly=output.ReadOnly=back.ReadOnly=deckName.ReadOnly=true;
            cancellation=new CancellationTokenSource();
            try {await action(cancellation.Token);}
            catch(OperationCanceledException) {status.Text="Cancelled. Any partial export is marked INCOMPLETE.";}
            catch(Exception e) {status.Text="Could not finish: "+e.Message; MessageBox.Show(this,e.Message,"Deck sheets",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            finally {cancellation.Dispose(); cancellation=null; busy=false; load.Enabled=export.Enabled=mpc.Enabled=cards.Enabled=grid.Enabled=cleanSymbols.Enabled=resolution.Enabled=autofill.Enabled=true; stock.Enabled=autofill.Checked;foil.Enabled=autofill.Checked && stock.SelectedIndex!=3; install.Enabled=exportedFolder!=null; cancel.Enabled=false; mse.ReadOnly=set.ReadOnly=output.ReadOnly=back.ReadOnly=deckName.ReadOnly=false;}
        }
    }
    static class Program {
        [STAThread] static void Main(string[] args) {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args.Length>0 ? args[0] : null));
        }
    }
}
