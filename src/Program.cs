using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DeskCalendar {
    static class Program {
        [STAThread] static int Main(string[] args) {
            // Run the offline test before initializing any network or desktop state.
            if(args.Contains("--self-test")) return RunSelfTest();
            ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
            bool first;using(var mutex=new Mutex(true,"Local\\NotionDeskCalendar.SingleInstance",out first)){if(!first)return 0;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new DeskContext());}
            return 0;
        }
        static int RunSelfTest() {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"selftest.txt");
            try {
                GoogleApi.SelfTest();
                EventPresentation.SelfTest();
                RefreshSchedule.SelfTest();
                File.WriteAllText(path,"PASS"+Environment.NewLine);
                return 0;
            } catch(Exception e) {
                try { File.WriteAllText(path,"FAIL"+Environment.NewLine+e.ToString()+Environment.NewLine); } catch { }
                return 1;
            }
        }
    }
    internal static class Desktop {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string name);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
        delegate bool EnumProc(IntPtr h,IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p,IntPtr l);
        [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
        [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetParent(IntPtr h,IntPtr parent);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll",SetLastError=true)] static extern int SetWindowLong(IntPtr h,int index,int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h,ref POINT p);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT r);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left,Top,Right,Bottom; }
        public static Rectangle WindowBounds(IntPtr h,Rectangle fallback){RECT r;return GetWindowRect(h,out r)?Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom):fallback;}
        public static bool LeftDown(){return (GetAsyncKeyState(1)&0x8000)!=0;}
        public static void MoveFree(IntPtr h,Point p){SetWindowPos(h,IntPtr.Zero,p.X,p.Y,0,0,0x0001|0x0004|0x0010|0x0200);}

        [StructLayout(LayoutKind.Sequential)] struct POINT{public int X,Y;}
        const int GWL_STYLE=-16,WS_CHILD=0x40000000; const int WS_POPUP=unchecked((int)0x80000000);const uint NOACTIVATE=0x10,SHOW=0x40,FRAME=0x20,NOOWNERZORDER=0x200;
        static readonly IntPtr Bottom=new IntPtr(1);
        static IntPtr LocateHost(IntPtr prog){
            if(prog==IntPtr.Zero)return IntPtr.Zero;
            IntPtr nested=FindWindowEx(prog,IntPtr.Zero,"WorkerW",null);
            if(nested!=IntPtr.Zero&&FindWindowEx(nested,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero&&IsWindowVisible(nested))return nested;
            IntPtr host=IntPtr.Zero;
            EnumWindows(delegate(IntPtr h,IntPtr l){if(FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero){IntPtr w=FindWindowEx(IntPtr.Zero,h,"WorkerW",null);if(w!=IntPtr.Zero&&FindWindowEx(w,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero&&IsWindowVisible(w)){host=w;return false;}}return true;},IntPtr.Zero);
            return host;
        }
        public static IntPtr ExplorerWindow(){return FindWindow("Progman",null);}
        public static IntPtr FindHost(bool request){
            IntPtr prog=ExplorerWindow(),host=LocateHost(prog);
            // Asking Explorer to create WorkerW can redraw the wallpaper. Only do it
            // on initial attachment, a mode change, or an Explorer restart.
            if(host==IntPtr.Zero&&request&&prog!=IntPtr.Zero){IntPtr result;SendMessageTimeout(prog,0x052C,new IntPtr(0xD),new IntPtr(1),2,500,out result);host=LocateHost(prog);}
            return host;
        }
        public static bool Valid(IntPtr host){return host!=IntPtr.Zero&&IsWindow(host);}
        public static bool Place(IntPtr h,IntPtr host,Rectangle r,bool initial){
            bool attach=Valid(host);IntPtr parent=GetParent(h);int style=GetWindowLong(h,GWL_STYLE);
            bool transition=parent!=(attach?host:IntPtr.Zero)||((style&WS_CHILD)!=0)!=attach;
            if(transition){
                if(attach){SetWindowLong(h,GWL_STYLE,(style|WS_CHILD)&~WS_POPUP);SetParent(h,host);}
                else {if(parent!=IntPtr.Zero)SetParent(h,IntPtr.Zero);SetWindowLong(h,GWL_STYLE,(style|WS_POPUP)&~WS_CHILD);}
            }
            if(attach&&GetParent(h)!=host){
                attach=false;transition=true;if(GetParent(h)!=IntPtr.Zero)SetParent(h,IntPtr.Zero);
                SetWindowLong(h,GWL_STYLE,(GetWindowLong(h,GWL_STYLE)|WS_POPUP)&~WS_CHILD);
            }
            var p=new POINT{X=r.X,Y=r.Y};if(attach)ScreenToClient(host,ref p);
            // No SWP_SHOWWINDOW or SWP_FRAMECHANGED during normal updates. Keep
            // the existing z-order unless a real mode transition is happening.
            uint flags=NOACTIVATE|NOOWNERZORDER|(transition?FRAME:0u)|((transition||initial)?0u:0x0004u);
            if(initial||transition||WindowBounds(h,Rectangle.Empty)!=r)
                SetWindowPos(h,attach?IntPtr.Zero:Bottom,p.X,p.Y,r.Width,r.Height,flags);
            return attach;
        }
    }
    internal sealed class Widget : Form {
        readonly CultureInfo En=CultureInfo.GetCultureInfo("en-US");
        public Config Settings;public List<CalendarEvent> CalendarItems=new List<CalendarEvent>();public string Status="Connect your calendar in tray settings."; public string Warning="";
        public DateTime? LastSync;public float ScaleFactor=1;public int LogicalHeight=360;
        static readonly Color Bg=Color.FromArgb(24,25,28), Fg=Color.FromArgb(241,242,245), Muted=Color.FromArgb(151,158,174), Line=Color.FromArgb(51,54,60);
        public Widget(Config c){Settings=c;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;BackColor=Bg;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Opaque,true);using(var g=CreateGraphics())ScaleFactor=g.DpiX/96f;}
        // Poll only during a drag: a non-activating window cannot reliably capture the mouse.
        public bool DragEnabled,Dragging;
        public event Action<Rectangle> DragFinished;
        System.Windows.Forms.Timer dragTimer;
        Point dragMouse,dragOrigin;
        bool IsHeader(Point p){return p.Y>=0&&p.Y<77*ScaleFactor;}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);Cursor=DragEnabled&&(Dragging||IsHeader(e.Location))?Cursors.SizeAll:Cursors.Default;}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(!Dragging)Cursor=Cursors.Default;}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(!DragEnabled||Dragging||e.Button!=MouseButtons.Left||!IsHeader(e.Location))return;
            Dragging=true;dragMouse=System.Windows.Forms.Cursor.Position;dragOrigin=Desktop.WindowBounds(Handle,Bounds).Location;
            if(dragTimer==null){dragTimer=new System.Windows.Forms.Timer{Interval=16};dragTimer.Tick+=DragTick;}
            dragTimer.Start();Cursor=Cursors.SizeAll;
        }
        void DragTick(object sender,EventArgs e){if(!Dragging||IsDisposed){dragTimer.Stop();return;}var pos=System.Windows.Forms.Cursor.Position;
            Desktop.MoveFree(Handle,new Point(dragOrigin.X+pos.X-dragMouse.X,dragOrigin.Y+pos.Y-dragMouse.Y));
            if(!Desktop.LeftDown())FinishDrag();
        }
        void FinishDrag(){if(!Dragging)return;dragTimer.Stop();Dragging=false;Cursor=Cursors.Default;var callback=DragFinished;if(callback!=null)callback(Desktop.WindowBounds(Handle,Bounds));}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left&&Dragging)DragTick(this,EventArgs.Empty);}
        protected override void Dispose(bool disposing){if(disposing&&dragTimer!=null){dragTimer.Stop();dragTimer.Dispose();dragTimer=null;}base.Dispose(disposing);}
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80|0x08000000;cp.ExStyle&=~0x40000;return cp;}}
        Size regionSize;
        protected override void OnPaintBackground(PaintEventArgs e){ /* OnPaint fills the complete double buffer. */ }
        protected override void OnResize(EventArgs e){base.OnResize(e);if(Width<4||Height<4||regionSize==Size)return;regionSize=Size;var radius=14*ScaleFactor;using(var path=Round(new RectangleF(0,0,Width,Height),radius)){var old=Region;Region=new Region(path);if(old!=null)old.Dispose();}}
        static GraphicsPath Round(RectangleF r,float radius){var path=new GraphicsPath();float d=radius*2;path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;}
        public int VisibleCount=8; public List<CalendarEvent> Upcoming(){return EventPresentation.Upcoming(CalendarItems,DateTimeOffset.Now,Math.Min(Settings.Count,VisibleCount));}
        public string RenderKey(){
            var b=new System.Text.StringBuilder();
            Action<string> add=value=>{value=value??"";b.Append(value.Length).Append(':').Append(value);};
            add(DateTime.Now.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
            add(Status);add(Warning);add(LastSync.HasValue?LastSync.Value.ToString("o",CultureInfo.InvariantCulture):"");
            add(ClientSize.Width.ToString());add(ClientSize.Height.ToString());
            foreach(var item in Upcoming()){add(item.Title);add(item.Location);add(item.AccentHex);add(item.Start.ToString("o"));add(item.End.ToString("o"));add(item.AllDay?"1":"0");}
            return b.ToString();
        }
        public Size DesiredSize(){LogicalHeight=158+Math.Max(1,Upcoming().Count)*67+(Warning.Length>0?22:0);return new Size((int)(Settings.Width*ScaleFactor),(int)(LogicalHeight*ScaleFactor));}
        void TextAt(Graphics g,string value,float x,float y,float width,float height,float px,Color color,bool bold=false,StringAlignment align=StringAlignment.Near){using(var f=new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))using(var b=new SolidBrush(color))using(var sf=new StringFormat(StringFormat.GenericDefault){Alignment=align,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(value??"",f,b,new RectangleF(x,y,Math.Max(1,width),height),sf);}
        static void Rule(Graphics g,float x,float y,float w){using(var p=new Pen(Line))g.DrawLine(p,x,y,x+w,y);}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Bg);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.ScaleTransform(ScaleFactor,ScaleFactor);float w=ClientSize.Width/ScaleFactor,h=ClientSize.Height/ScaleFactor;float m=19;var now=DateTime.Now;
            TextAt(g,now.ToString("MMMM yyyy",En).ToUpperInvariant(),m,14,w-55,20,13,Muted);TextAt(g,now.ToString("dd"),m,33,45,34,27,Fg,true);TextAt(g,now.ToString("dddd",En).ToUpperInvariant(),m+44,44,w-m-79,20,14,Muted,true);
            using(var p=new Pen(Muted,1.7f)){float x=w-33;g.DrawRectangle(p,x,31,16,15);g.DrawLine(p,x,36,x+16,36);g.DrawLine(p,x+4,28,x+4,34);g.DrawLine(p,x+12,28,x+12,34);g.DrawLine(p,x+4,40,x+6,40);g.DrawLine(p,x+10,40,x+12,40);}
            Rule(g,m,77,w-2*m);TextAt(g,"UPCOMING",m,87,w-2*m,22,13,Muted);float y=111;var upcoming=Upcoming();if(upcoming.Count==0){TextAt(g,Status.StartsWith("Connect")?"Connect your calendar from the tray.":"No upcoming events",m,y+4,w-2*m,30,15,Fg,true);TextAt(g,"Right-click the tray icon for settings.",m,y+33,w-2*m,21,12,Muted);}else foreach(var ev in upcoming){using(var p=new Pen(EventPresentation.Accent(ev),3)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawLine(p,m+1,y+7,m+1,y+53);}float x=m+14;TextAt(g,EventPresentation.TimeLabel(ev),x,y,w-x-m,19,12,Muted);TextAt(g,EventPresentation.Title(ev),x,y+19,w-x-m,24,17,Fg,true);string loc=EventPresentation.Location(ev);if(!String.IsNullOrWhiteSpace(loc))TextAt(g,loc.Replace('\n',' '),x,y+43,w-x-m,18,12,Muted);y+=67;}
            Rule(g,m,h-44-(Warning.Length>0?22:0),w-2*m);if(Warning.Length>0)TextAt(g,Warning,m,h-41-22,w-2*m,20,11,Color.FromArgb(244,181,96));string source="Google Calendar · API";TextAt(g,"↻  "+source,m,h-40,w*0.57f,32,12,Muted);string right=LastSync.HasValue?"Synced "+LastSync.Value.ToString("HH:mm"):Status; if(Status.StartsWith("Offline")||Status.StartsWith("Connect"))right=Status;TextAt(g,right,w*0.49f,h-40,w*0.51f-m,32,11,Muted,false,StringAlignment.Far);
        }
    }
    internal static class RefreshSchedule {
        // Local Windows time. The 18:00 slot has a one-minute timer tolerance.
        public static bool InWindow(DateTime now){return now.TimeOfDay>=TimeSpan.FromHours(8)&&now.TimeOfDay<TimeSpan.FromHours(18).Add(TimeSpan.FromMinutes(1));}
        public static DateTime Slot(DateTime now){return now.Date.AddHours(now.Hour);}
        public static DateTime Next(DateTime now){
            if(now.Hour<8)return now.Date.AddHours(8);
            if(now.Hour>=18)return now.Date.AddDays(1).AddHours(8);
            return Slot(now).AddHours(1);
        }
        public static bool StartupDue(DateTime now,DateTime? cachedAt){return InWindow(now)&&(!cachedAt.HasValue||cachedAt.Value<Slot(now));}
        public static void SelfTest(){
            var day=new DateTime(2030,7,12);
            if(Next(day.AddHours(7))!=day.AddHours(8)||Next(day.AddHours(8))!=day.AddHours(9)||Next(day.AddHours(17).AddMinutes(59))!=day.AddHours(18)||Next(day.AddHours(18))!=day.AddDays(1).AddHours(8)||Next(day.AddHours(23))!=day.AddDays(1).AddHours(8))throw new InvalidOperationException("Hourly schedule boundary test failed.");
            if(InWindow(day.AddHours(7).AddMinutes(59))||!InWindow(day.AddHours(8))||!InWindow(day.AddHours(18).AddSeconds(30))||InWindow(day.AddHours(18).AddMinutes(1))||InWindow(day.AddHours(22)))throw new InvalidOperationException("Automatic refresh window test failed.");
            if(!StartupDue(day.AddHours(10).AddMinutes(20),null)||StartupDue(day.AddHours(10).AddMinutes(20),day.AddHours(10))||StartupDue(day.AddHours(20),null))throw new InvalidOperationException("Startup refresh schedule test failed.");
        }
    }
    internal sealed class DeskContext:ApplicationContext {
        Config config;Widget widget;NotifyIcon tray;ContextMenuStrip menu;System.Windows.Forms.Timer clock;IntPtr host;bool exiting,busy,visible=true;DateTime nextSync=DateTime.MinValue,nextHost=DateTime.MinValue;IntPtr explorer;bool lastWantEmbed,hostRequested,placementKnown;Rectangle lastPlacement;IntPtr lastPlacedHost;string renderKey="";DateTime? lastSync;List<CalendarEvent> events;string status="",warning="";int generation;bool embedded,positioning; ToolStripMenuItem moveItem; SynchronizationContext ui;
        public DeskContext(){ui=new WindowsFormsSynchronizationContext();config=Store.Load();MigrateSource();Normalize();events=Configured?Store.LoadCache(config):new List<CalendarEvent>();status=Configured?"Cached calendar":"Connect calendar";lastSync=Configured?Store.CacheTime(config):null;tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),Text="Notion Desk Calendar",Visible=true};menu=new ContextMenuStrip();menu.Items.Add("Settings…",null,(s,e)=>Settings());menu.Items.Add("Refresh now",null,(s,e)=>Refresh());moveItem=new ToolStripMenuItem("Move widget (drag header)");moveItem.Click+=(s,e)=>TogglePositioning();menu.Items.Add(moveItem);menu.Items.Add("Open Notion Calendar",null,(s,e)=>Open("https://calendar.notion.so/"));menu.Items.Add("Open Google Calendar",null,(s,e)=>Open("https://calendar.google.com/"));menu.Items.Add(new ToolStripSeparator());var hide=new ToolStripMenuItem("Show / hide widget");hide.Click+=(s,e)=>{visible=!visible;if(visible)Layout(true);else if(widget!=null&&!widget.IsDisposed)widget.Hide();};menu.Items.Add(hide);var auto=new ToolStripMenuItem("Start with Windows"){Checked=IsStartup(),CheckOnClick=true};auto.Click+=(s,e)=>{try{SetStartup(auto.Checked);}catch{auto.Checked=IsStartup();MessageBox.Show("Could not change startup setting.");}};menu.Items.Add(auto);menu.Items.Add("Exit",null,(s,e)=>ExitThread());tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Settings();clock=new System.Windows.Forms.Timer{Interval=30000};clock.Tick+=(s,e)=>Tick();var now=DateTime.Now;nextSync=RefreshSchedule.Next(now);clock.Start();Layout(true);if(Configured&&RefreshSchedule.StartupDue(now,lastSync))Refresh();if(!Configured)widget.BeginInvoke((Action)(()=>Settings()));}
        bool Configured{get{return !String.IsNullOrEmpty(config.OAuth);}}
        void MigrateSource(){if(config.Mode!="api"||!String.IsNullOrEmpty(config.Secret)){if(config.Mode!="api")config.OAuth="";config.Mode="api";config.Secret="";Store.ClearCache();try{Store.Save(config);}catch{}}}
        void Normalize(){if(String.IsNullOrWhiteSpace(config.CalendarId))config.CalendarId="primary";config.Width=Math.Max(300,Math.Min(620,config.Width));config.Count=Math.Max(1,Math.Min(8,config.Count));config.RefreshMinutes=60;}
        static void Open(string url){try{System.Diagnostics.Process.Start(url);}catch{}}
        public static bool IsStartup(){try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return key!=null&&key.GetValue("NotionDeskCalendar")!=null;}catch{return false;}}
        public static void SetStartup(bool enable){using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(enable)key.SetValue("NotionDeskCalendar","\""+Application.ExecutablePath+"\"");else key.DeleteValue("NotionDeskCalendar",false);}}
        void Tick(){
            if(exiting)return;Layout(false);var now=DateTime.Now;
            // Recompute on a backward clock adjustment; coalesce missed slots after sleep.
            var expected=RefreshSchedule.Next(now);
            if(nextSync>expected)nextSync=expected;
            if(now>=nextSync){nextSync=expected;if(Configured&&RefreshSchedule.InWindow(now))Refresh();}
        }
        void Layout(bool force){
            if(!visible||exiting)return;if(widget!=null&&!widget.IsDisposed&&widget.Dragging)return;
            bool created=widget==null||widget.IsDisposed;
            if(created){widget=new Widget(config);widget.DragFinished+=SavePosition;placementKnown=false;renderKey="";host=IntPtr.Zero;hostRequested=false;}
            widget.Settings=config;widget.CalendarItems=events;widget.Status=status;widget.Warning=warning;widget.LastSync=lastSync;
            var screen=Screen.AllScreens.FirstOrDefault(display=>display.DeviceName==config.Monitor)??Screen.PrimaryScreen;var area=screen.WorkingArea;
            widget.VisibleCount=Math.Max(1,Math.Min(8,(int)((area.Height-24)/widget.ScaleFactor-158-(warning.Length>0?22:0))/67));
            var size=widget.DesiredSize();size.Width=Math.Min(size.Width,Math.Max(250,area.Width-24));size.Height=Math.Min(size.Height,Math.Max(220,area.Height-24));
            int m=(int)(22*widget.ScaleFactor);int x=config.Corner.Contains("right")?area.Right-size.Width-m:area.Left+m;int y=config.Corner.Contains("Bottom")?area.Bottom-size.Height-m:area.Top+m;
            x=Math.Max(area.Left,Math.Min(area.Right-size.Width,x+config.OffsetX));y=Math.Max(area.Top,Math.Min(area.Bottom-size.Height,y+config.OffsetY));
            var target=new Rectangle(x,y,size.Width,size.Height);
            bool wantEmbed=config.Embed&&!positioning;
            if(wantEmbed!=lastWantEmbed){hostRequested=false;nextHost=DateTime.MinValue;lastWantEmbed=wantEmbed;}
            if(wantEmbed){
                if(DateTime.Now>=nextHost){
                    var shell=Desktop.ExplorerWindow();if(shell!=explorer){explorer=shell;host=IntPtr.Zero;hostRequested=false;}
                    if(!Desktop.Valid(host)){host=Desktop.FindHost(!hostRequested);hostRequested=shell!=IntPtr.Zero;}
                    nextHost=DateTime.Now.AddSeconds(30);
                }
                if(!Desktop.Valid(host))host=IntPtr.Zero;
            }else host=IntPtr.Zero;
            bool initial=!placementKnown;
            bool changed=initial||target!=lastPlacement||host!=lastPlacedHost;
            if(created){widget.Bounds=target;widget.Show();}
            else if(force&&!widget.Visible)widget.Show();
            if(changed){embedded=Desktop.Place(widget.Handle,host,target,initial);lastPlacement=target;lastPlacedHost=host;placementKnown=true;}
            widget.DragEnabled=!embedded;
            string key=widget.RenderKey();if(key!=renderKey){renderKey=key;widget.Invalidate();}
            string trayText=positioning?"Notion Desk Calendar - Move mode":embedded?"Notion Desk Calendar · Desktop":"Notion Desk Calendar · Compatibility mode";if(tray.Text!=trayText)tray.Text=trayText;
        }
        void TogglePositioning(){positioning=!positioning;visible=true;nextHost=DateTime.MinValue;moveItem.Text=positioning?"Finish moving widget":"Move widget (drag header)";Layout(true);}
        void SavePosition(Rectangle r){var screen=Screen.FromRectangle(r);var area=screen.WorkingArea;int margin=(int)(22*widget.ScaleFactor);
            // Store offsets relative to the selected monitor's upper left corner.
            int px=Math.Max(area.Left,Math.Min(Math.Max(area.Left,area.Right-r.Width),r.Left));
            int py=Math.Max(area.Top,Math.Min(Math.Max(area.Top,area.Bottom-r.Height),r.Top));
            config.Monitor=screen.DeviceName;config.Corner="Top left";config.OffsetX=px-area.Left-margin;config.OffsetY=py-area.Top-margin;
            try{Store.Save(config);}catch(Exception ex){MessageBox.Show("Could not save widget position: "+ex.Message);}
            // Keep positioning mode active until the user explicitly finishes, so multiple adjustments work.
            placementKnown=false;Layout(true);
        }
        void Refresh(){if(busy||exiting)return;if(!Configured){status="Connect calendar";Layout(false);return;}busy=true;int id=generation;var snapshot=config;Task.Factory.StartNew(()=>{try{string w;var data=CalendarSource.Fetch(snapshot,out w);return new Result{Events=data,Warning=w};}catch(Exception e){return new Result{Error=e.Message};}}).ContinueWith(t=>{if(exiting)return;try{ui.Post(_=>{busy=false;if(exiting)return;if(id!=generation){Refresh();return;}var r=t.Result;if(r.Error==null){events=r.Events;warning=r.Warning;status="Synced";lastSync=DateTime.Now;Store.SaveCache(config,events);}else{status="Offline · cached";warning=r.Error.Length>170?r.Error.Substring(0,170):r.Error;}Layout(false);},null);}catch{busy=false;}},TaskScheduler.Default);}
        sealed class Result{public List<CalendarEvent> Events;public string Warning,Error;}
        void Settings(){using(var dialog=new SettingsDialog(config)){if(dialog.ShowDialog()!=DialogResult.OK)return;bool sourceChanged=dialog.Value.CalendarId!=config.CalendarId||dialog.Value.OAuth!=config.OAuth;config=dialog.Value;Normalize();Store.Save(config);if(sourceChanged){generation++;events=new List<CalendarEvent>();Store.ClearCache();lastSync=null;warning="";status=Configured?"Connecting…":"Connect calendar";}nextHost=DateTime.MinValue;Layout(true);if(sourceChanged)Refresh();}}
        protected override void ExitThreadCore(){exiting=true;if(clock!=null)clock.Dispose();if(tray!=null){tray.Visible=false;tray.Dispose();}if(menu!=null)menu.Dispose();if(widget!=null&&!widget.IsDisposed)widget.Dispose();base.ExitThreadCore();}
    }
}
