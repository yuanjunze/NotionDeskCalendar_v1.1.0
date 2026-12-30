using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DeskCalendar {
    internal sealed class SettingsDialog:Form {
        public Config Value; TextBox calendarId;ComboBox monitor,corner;NumericUpDown width,count,ox,oy;CheckBox embed;Label apiStatus;Button apiButton,save;bool authorizing;
        string oauth; string authorizedCalendar;
        public SettingsDialog(Config c){oauth=c.OAuth;authorizedCalendar=c.CalendarId;Text="Notion Desk Calendar — Settings";StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=true;Font=new Font("Segoe UI",9);ClientSize=new Size(570,475);AutoScaleMode=AutoScaleMode.Font;BackColor=Color.White;
            var table=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(17),ColumnCount=2,RowCount=0,AutoScroll=true};table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,142));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(table);
            AddWide(table,new Label{Text="Calendar connection",Font=new Font("Segoe UI",13,FontStyle.Bold),AutoSize=true,Margin=new Padding(3,0,3,9)},32);
            calendarId=new TextBox{Text=c.CalendarId,Dock=DockStyle.Fill};Add(table,"Google Calendar ID",calendarId,32);
            var links=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false};var open=new LinkLabel{Text="Open Google Cloud Console",AutoSize=true,Margin=new Padding(0,4,0,0)};open.LinkClicked+=(s,e)=>System.Diagnostics.Process.Start("https://console.cloud.google.com/");links.Controls.Add(open);Add(table,"",links,26);
            apiButton=new Button{Text="Select OAuth JSON and sign in…",AutoSize=true,Anchor=AnchorStyles.Left};apiButton.Click+=Authorize;Add(table,"API sign-in",apiButton,34);
            apiStatus=new Label{Text=String.IsNullOrEmpty(oauth)?"Not signed in":"Saved OAuth credentials",Dock=DockStyle.Fill,ForeColor=Color.DimGray};Add(table,"",apiStatus,28);
            AddWide(table,new Label{Text="Use primary for your main calendar. Read-only access.",AutoSize=true,ForeColor=Color.DimGray},26);
            AddWide(table,new Label{Text="Desktop layout",Font=new Font("Segoe UI",13,FontStyle.Bold),AutoSize=true,Margin=new Padding(3,5,3,5)},35);
            monitor=Combo(new[]{"Primary monitor"}.Concat(Screen.AllScreens.Select(x=>x.DeviceName)).ToArray());monitor.SelectedItem=c.Monitor;if(monitor.SelectedIndex<0)monitor.SelectedIndex=0;Add(table,"Monitor",monitor,31);
            corner=Combo("Top right","Top left","Bottom right","Bottom left");corner.SelectedItem=c.Corner;if(corner.SelectedIndex<0)corner.SelectedIndex=0;Add(table,"Position",corner,31);
            width=Number(300,620,c.Width,10);count=Number(1,8,c.Count,1);ox=Number(-32000,32000,c.OffsetX,10);oy=Number(-32000,32000,c.OffsetY,10);
            Add(table,"Width / events",Pair(width,count),31);Add(table,"Auto refresh",new Label{Text="08:00–18:00 · hourly (local time)",AutoSize=true,Anchor=AnchorStyles.Left},31);Add(table,"Offset X / Y (px)",Pair(ox,oy),31);
            embed=new CheckBox{Text="Embed behind desktop icons (recommended)",Checked=c.Embed,AutoSize=true,Anchor=AnchorStyles.Left};Add(table,"Desktop mode",embed,31);
            var buttons=new FlowLayoutPanel{FlowDirection=FlowDirection.RightToLeft,Dock=DockStyle.Fill,WrapContents=false};save=new Button{Text="Save",Width=90};save.Click+=Save;var cancel=new Button{Text="Cancel",Width=90,DialogResult=DialogResult.Cancel};buttons.Controls.Add(save);buttons.Controls.Add(cancel);AddWide(table,buttons,38);AcceptButton=save;CancelButton=cancel;
            calendarId.TextChanged+=(s,e)=>{if(!String.Equals(calendarId.Text.Trim(),authorizedCalendar,StringComparison.OrdinalIgnoreCase))apiStatus.Text="Calendar changed: sign in again";else apiStatus.Text=String.IsNullOrEmpty(oauth)?"Not signed in":"Saved OAuth credentials";};FormClosing+=(s,e)=>{if(authorizing){e.Cancel=true;MessageBox.Show(this,"Finish or decline the Google sign-in in your browser first.");}};
        }
        static ComboBox Combo(params string[] values){var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};c.Items.AddRange(values);return c;}
        static NumericUpDown Number(int min,int max,int val,int step){return new NumericUpDown{Minimum=min,Maximum=max,Value=Math.Max(min,Math.Min(max,val)),Increment=step,Width=110,Anchor=AnchorStyles.Left};}
        static FlowLayoutPanel Pair(Control a,Control b){var f=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};f.Controls.Add(a);f.Controls.Add(b);return f;}
        static void Add(TableLayoutPanel t,string label,Control c,int height){int row=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.Absolute,height));t.Controls.Add(new Label{Text=label,Anchor=AnchorStyles.Left,AutoSize=true},0,row);t.Controls.Add(c,1,row);}
        static void AddWide(TableLayoutPanel t,Control c,int height){int row=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.Absolute,height));t.Controls.Add(c,0,row);t.SetColumnSpan(c,2);}
        async void Authorize(object s,EventArgs e){
            string target=calendarId.Text.Trim();if(target.Length==0){MessageBox.Show(this,"Enter your Google Calendar ID first.");return;}
            using(var d=new OpenFileDialog{Filter="Google OAuth client JSON (*.json)|*.json",Title="Choose Google Desktop OAuth client JSON"}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;authorizing=true;apiButton.Enabled=false;save.Enabled=false;calendarId.Enabled=false;apiStatus.Text="Complete sign-in in your browser…";
                try{string path=d.FileName;string credentials=await Task.Factory.StartNew(()=>GoogleApi.Authorize(path,target));oauth=credentials;authorizedCalendar=target;apiStatus.Text="Signed in — calendar access verified";}
                catch(Exception ex){apiStatus.Text="Sign-in failed";MessageBox.Show(this,ex.Message,"Google sign-in",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                finally{authorizing=false;save.Enabled=true;calendarId.Enabled=true;apiButton.Enabled=true;}
            }
        }
        void Save(object s,EventArgs e){
            string target=calendarId.Text.Trim();if(target.Length==0){MessageBox.Show(this,"Enter a calendar ID.");return;}
            if(!String.Equals(target,authorizedCalendar,StringComparison.OrdinalIgnoreCase)){MessageBox.Show(this,"Sign in again to verify access to the selected calendar.");return;}
            Value=new Config{Mode="api",Secret="",OAuth=oauth,CalendarId=target,Monitor=monitor.SelectedIndex==0?"":(string)monitor.SelectedItem,Corner=(string)corner.SelectedItem,Width=(int)width.Value,Count=(int)count.Value,RefreshMinutes=60,OffsetX=(int)ox.Value,OffsetY=(int)oy.Value,Embed=embed.Checked};DialogResult=DialogResult.OK;Close();}
    }
}
