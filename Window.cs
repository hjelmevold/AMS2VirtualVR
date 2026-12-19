using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Globalization;

[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.1-beta.2")]
[assembly: System.Reflection.AssemblyProduct("AMS2VirtualVR")]

sealed class SetupWindow:Form {
    static readonly Color Ink=Color.FromArgb(20,37,52),Paper=Color.FromArgb(241,245,248),
        Accent=Color.FromArgb(0,110,101),Mint=Color.FromArgb(102,230,199),Muted=Color.FromArgb(71,94,110);
    readonly NumericUpDown inches,distance,width,height,pixels,rate;
    readonly CheckBox manual;
    readonly ComboBox layout;
    readonly NumericUpDown radius;
    readonly Label layoutInfo,spanInfo;
    Profile.Span span;
    double previewAngle;
    Profile.Options.Layout Mode {get{return (Profile.Options.Layout)layout.SelectedIndex;}}
    readonly Label fovH,fovV,summary,status,camera;
    readonly Button run,restore,apply,save,look;
    Binding lookLeft,lookRight;
    int lookAngle;
    LookSession session;
    bool driving;
    readonly TextBox folder;
    Profile.Installation game;
    bool defaultPath,temporary;
    readonly Panel body,diagram,single;
    readonly System.Windows.Forms.Timer poll=new System.Windows.Forms.Timer{Interval=500};
    readonly Stopwatch elapsed=new Stopwatch();
    bool launching,startedGame,quitOnSuccess;
    static Font Face(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    static Label TextAt(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold=false){
        var l=new Label{Text=text,Left=x,Top=y,Width=w,Height=h,ForeColor=color,Font=Face(size,bold),BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft};
        parent.Controls.Add(l);return l;
    }
    static Panel Area(Control parent,int x,int y,int w,int h,Color color){
        var p=new Panel{Bounds=new Rectangle(x,y,w,h),BackColor=color};parent.Controls.Add(p);return p;
    }
    static Button ActionButton(Control p,string text,int x,int y,int w,int h,Action click,bool primary=false){
        var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,h),Font=Face(primary?16:14,true),FlatStyle=FlatStyle.Flat,
            ForeColor=primary?Color.White:Accent,BackColor=primary?Accent:Color.FromArgb(226,241,239),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>click();p.Controls.Add(b);return b;
    }
    static NumericUpDown Number(Control p,string name,int x,int y,int w,decimal min,decimal max,decimal initial,int digits=0,decimal step=1){
        TextAt(p,name,x,y,w,22,14,Muted,true);
        var n=new NumericUpDown{AccessibleName=name,Minimum=min,Maximum=max,DecimalPlaces=digits,Increment=step,
            Value=Math.Max(min,Math.Min(max,initial)),Bounds=new Rectangle(x,y+27,w,32),Font=Face(18),ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle};
        n.Enter+=(s,e)=>n.Select(0,n.Text.Length);p.Controls.Add(n);return n;
    }
    public SetupWindow(){
        Text=Profile.Title+"  |  Monitor setup";StartPosition=FormStartPosition.CenterScreen;
        BackColor=Paper;AutoScaleMode=AutoScaleMode.None;AutoScroll=true;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedSingle;
        ClientSize=new Size(744,908);
        if(Screen.PrimaryScreen.WorkingArea.Height<958)ClientSize=new Size(766,Math.Max(440,Screen.PrimaryScreen.WorkingArea.Height-60));
        Profile.Options o;string info="Ready. Start with Steam open and SteamVR closed.";
        try{o=Profile.Load()??new Profile.Options();}catch{o=new Profile.Options();info="Could not read saved settings. Check the defaults below.";}
        var screen=Profile.Monitor;
        if(screen==null){o.Manual=true;info="Display detection unavailable. Enter the game resolution below.";}
        else if(!File.Exists(Profile.Settings)){o.Pixels=Math.Max(640,Math.Min(8192,Math.Max(screen.Width,screen.Height)));o.Rate=(decimal)Math.Round(screen.Hz,2);}
        body=Area(this,0,0,744,784,Paper);
        var top=Area(body,0,0,744,86,Ink);
        TextAt(top,"AMS2VirtualVR",24,9,410,40,28,Color.White,true);
        TextAt(top,"Cockpit horizon lock for your monitor",26,48,440,24,15,Color.FromArgb(204,218,226));
        TextAt(top,"STEAMVR    /    1.1 BETA 2",544,29,182,24,14,Mint,true);
        var displays=Area(body,20,100,704,80,Color.White);
        TextAt(displays,"Display mode",18,6,245,22,14,Muted,true);
        layout=new ComboBox{AccessibleName="Display mode",DropDownStyle=ComboBoxStyle.DropDownList,
            Bounds=new Rectangle(18,34,242,32),Font=Face(16),ForeColor=Ink};
        layout.Items.AddRange(new[]{"Auto (AMS2 settings)","Single flat","Curved · experimental","Triple · experimental"});
        layout.SelectedIndex=Enum.IsDefined(typeof(Profile.Options.Layout),o.Mode)?(int)o.Mode:0;
        displays.Controls.Add(layout);
        radius=Number(displays,"Radius (mm)",274,6,124,300,10000,o.RadiusMm,0,100);
        layoutInfo=TextAt(displays,"",414,4,276,71,14,Muted);
        var setup=Area(body,20,194,396,252,Color.White);
        TextAt(setup,"Your driving position",18,10,340,32,20,Ink,true);
        single=Area(setup,0,44,396,208,Color.White);
        inches=Number(single,"Diagonal (inches)",18,6,168,5,200,o.Inches,2,0.5m);
        distance=Number(single,"Eye distance (cm)",204,6,172,10,500,o.Distance,1,0.5m);
        manual=new CheckBox{Text="Override display resolution",Checked=o.Manual,Enabled=screen!=null,
            Left=18,Top=75,Width=350,Height=25,Font=Face(14),ForeColor=Ink};
        single.Controls.Add(manual);
        width=Number(single,"Width (px)",18,104,168,320,16384,o.Width);
        height=Number(single,"Height (px)",204,104,172,200,16384,o.Height);
        TextAt(single,screen==null?"Use the active monitor aspect ratio.":"Primary display   "+screen,18,171,365,26,14,Muted);
        spanInfo=TextAt(setup,"",18,48,360,186,16,Ink);
        spanInfo.BackColor=Color.White;spanInfo.BringToFront();spanInfo.Visible=false;
        var preview=Area(body,430,194,294,252,Ink);
        TextAt(preview,"Target field of view",17,10,250,32,20,Color.White,true);
        diagram=Area(preview,16,46,262,104,Ink);
        diagram.Paint+=DrawView;
        fovH=TextAt(preview,"",16,152,134,42,26,Mint,true);
        fovV=TextAt(preview,"",155,152,135,42,26,Mint,true);
        TextAt(preview,"Horizontal",18,194,127,28,15,Color.White);
        TextAt(preview,"Vertical",157,194,127,28,15,Color.White);
        var render=Area(body,20,460,704,112,Color.White);
        TextAt(render,"Virtual headset",18,10,280,29,19,Ink,true);
        summary=TextAt(render,"",18,40,320,60,14,Muted);
        pixels=Number(render,"Pixels per side",350,22,153,640,8192,o.Pixels,0,64);
        rate=Number(render,"Refresh rate (Hz)",520,22,165,24,360,o.Rate,2);
        var location=Area(body,20,586,704,82,Color.White);
        TextAt(location,"AMS2 installation folder",18,5,400,28,17,Ink,true);
        folder=new TextBox{AccessibleName="AMS2 installation folder",Bounds=new Rectangle(18,40,461,30),
            Font=Face(15),ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle};
        location.Controls.Add(folder);
        ActionButton(location,"Browse…",490,32,96,38,Browse);
        ActionButton(location,"Default",596,32,89,38,()=>SetGame(""));
        var cam=Area(body,20,682,704,98,Color.White);
        TextAt(cam,"VR camera",18,9,300,28,19,Ink,true);
        camera=TextAt(cam,"",18,39,390,47,14,Muted);
        apply=ActionButton(cam,"Apply preset",424,29,136,40,()=>Camera(false));
        restore=ActionButton(cam,"Restore",570,29,115,40,()=>Camera(true));
        status=TextAt(this,"",24,786,698,50,14,Ink,true);
        ActionButton(this,"Open logs",20,841,122,46,ShowLogs);
        save=ActionButton(this,"Save settings",154,841,152,46,SaveOnly);
        lookLeft=o.Left;lookRight=o.Right;lookAngle=o.LookAngle;
        look=ActionButton(this,"Instant look…",318,841,148,46,ConfigureLook);
        run=ActionButton(this,"Launch AMS2",478,841,246,46,StartRun,true);
        foreach(var n in new[]{width,height,inches,distance,pixels,rate,radius})n.ValueChanged+=(s,e)=>Preview();
        layout.SelectedIndexChanged+=(s,e)=>RefreshLayout();
        manual.CheckedChanged+=(s,e)=>DetectMode();
        poll.Tick+=(s,e)=>MonitorSession();
        DetectMode();
        folder.TextChanged+=(s,e)=>{defaultPath=false;game=null;CameraInfo();RefreshLayout();};
        folder.Leave+=(s,e)=>{if(game==null)SetGame(folder.Text);};
        folder.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;SetGame(folder.Text);}};
        SetGame(o.GameFolder);if(game!=null)Status(info);
    }
    void ConfigureLook(){
        using(var dialog=new LookWindow(lookLeft,lookRight,lookAngle)){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            lookLeft=dialog.LeftButton;lookRight=dialog.RightButton;lookAngle=dialog.Angle;
            Status("Instant look updated. Save settings or launch to remember changes.");
        }
    }
    void StopLook(){
        if(session!=null){session.Dispose();session=null;}
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        poll.Stop();StopLook();base.OnFormClosed(e);
    }
    void DrawView(object sender,PaintEventArgs e){
        if(previewAngle<=0)return;
        float half=(float)(Math.Tan(previewAngle*Math.PI/360)*64);
        float scale=Math.Min(1,114/half);half*=scale;
        float y=84-64*scale;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var rays=new Pen(Mint,1.6f))
        using(var display=new Pen(Color.White,5))
        using(var area=new SolidBrush(Color.FromArgb(36,208,252,237)))
        using(var dot=new SolidBrush(Mint)){
            var pts=new[]{new PointF(131-half,y),new PointF(131,84),new PointF(131+half,y)};
            g.FillPolygon(area,pts);g.DrawLines(rays,pts);g.DrawLine(display,pts[0],pts[2]);g.FillEllipse(dot,126,79,10,10);
        }
    }
    void RefreshLayout(){
        string spanNote="Select an AMS2 installation.";
        span=game==null?null:Profile.ReadSpan(game.TripleFile,Mode,out spanNote);
        radius.Enabled=Mode==Profile.Options.Layout.Curved;
        bool triple=span!=null || Mode==Profile.Options.Layout.Triple;
        spanInfo.Visible=triple;
        single.Visible=!triple;
        spanInfo.Text=span==null?spanNote+"\n\nCheck the selected game's Documents folder or choose Single flat.":
            spanNote+"\n\nSpan the AMS2 mirror across all three panels. Side angles and bezels are not corrected.";
        layoutInfo.Text=triple?"Experimental triples · one flat view\n"+(span==null?"Configuration unavailable":"Loaded triplescreensettings.xml"):
            radius.Enabled?"Experimental edge FOV estimate.\nEnter 1000 for 1000R. Center scale may change.":
            Mode==Profile.Options.Layout.Flat?"Single flat projection.":"Auto · single flat\n"+spanNote;
        Preview();
    }
    void DetectMode(){
        width.Enabled=height.Enabled=manual.Checked;
        if(!manual.Checked && Profile.Monitor!=null){width.Value=Profile.Monitor.Width;height.Value=Profile.Monitor.Height;}
        Preview();
    }
    Profile.Options Current(){return new Profile.Options{Width=(int)width.Value,Height=(int)height.Value,Distance=distance.Value,
        Inches=inches.Value,Pixels=(int)pixels.Value,Rate=rate.Value,Manual=manual.Checked,
        Left=lookLeft,Right=lookRight,LookAngle=lookAngle,Mode=Mode,RadiusMm=(int)radius.Value,Triple=span,
        GameFolder=defaultPath?"":folder.Text};}
    void Preview(){
        double h,v;
        try{Profile.Projection(Current(),out h,out v);}
        catch(InvalidDataException e){
            previewAngle=0;fovH.Text=fovV.Text="—";summary.Text=e.Message;diagram.Invalidate();return;
        }
        previewAngle=h;
        fovH.Text=h.ToString("F2")+"°";fovV.Text=v.ToString("F2")+"°";
        summary.Text=String.Format("{0} × {0} per eye at {1:0.##} Hz\nHigher values increase GPU load.",pixels.Value,rate.Value);
        diagram.Invalidate();
    }
    void CameraInfo(){
        camera.Text=game==null?"Select an installed AMS2 folder to check its camera.":Profile.CameraState(game);
        apply.Enabled=game!=null && File.Exists(game.Camera);
        restore.Enabled=apply.Enabled && File.Exists(game.Backup);
    }
    void SetGame(string path){
        try{
            var selected=Profile.SelectGame(path);
            folder.Text=selected.Folder;
            defaultPath=String.IsNullOrWhiteSpace(path);game=selected;
            folder.SelectionStart=folder.TextLength;folder.ScrollToCaret();
            Status("Ready. Start with Steam open and SteamVR closed.");
        }catch(Exception e){
            folder.Text=path??"";game=null;defaultPath=false;Status(e.Message,true);
        }
        CameraInfo();RefreshLayout();
    }
    void Browse(){
        using(var dialog=new FolderBrowserDialog{Description="Select the Steam game folder containing AMS2AVX.exe",ShowNewFolderButton=false}){
            if(Directory.Exists(folder.Text))dialog.SelectedPath=folder.Text;
            if(dialog.ShowDialog(this)==DialogResult.OK)SetGame(dialog.SelectedPath);
        }
    }
    void Status(string s,bool bad=false){status.Text=s;status.ForeColor=bad?Color.DarkRed:Ink;}
    void Camera(bool undo){
        string text=undo?"Restore the seven original camera movement values from the backup?":
          "Apply horizon lock and turn off G-force movement in AMS2? This also affects physical SteamVR headsets. The original VR profile will be backed up beside openvrsettings.xml.";
        if(MessageBox.Show(this,text,Profile.Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{Profile.ChangeCamera(game,undo);CameraInfo();Status(undo?"Camera settings restored.":"Camera preset applied.");}catch(Exception e){Status(e.Message,true);}
    }
    void ShowLogs(){try{Directory.CreateDirectory(Profile.Logs);Process.Start("explorer.exe","\""+Profile.Logs+"\"");}catch(Exception e){Status(e.Message,true);}}
    void SaveOnly(){try{SetGame(Current().GameFolder);if(game==null)return;double h,v;Profile.Projection(Current(),out h,out v);Profile.Save(Current());Status("Display and game folder settings saved.");}catch(Exception e){Status(e.Message,true);}}
    void StartRun(){
        if(launching)return;
        try{
            if(Profile.Busy())throw new Exception("Close AMS2 and SteamVR before starting a new session.");
            SetGame(Current().GameFolder);
            if(game==null)throw new Exception("Select a valid AMS2 installation folder before launching.");
            double h,v;Profile.Projection(Current(),out h,out v);
            var runtime=Profile.Runtime();
            if(runtime==null){
                if(MessageBox.Show(this,"Open the SteamVR installer? When installation finishes, return here and choose Launch AMS2.",Text,MessageBoxButtons.YesNo)==DialogResult.Yes)
                    Process.Start("steam://install/250820");
                return;
            }
            var options=Current();
            if(lookLeft!=null || lookRight!=null){
                using(var pads=new Controllers(Handle,lookLeft,lookRight)){
                    int expected=lookLeft!=null && lookRight!=null && lookLeft.Device!=lookRight.Device?2:1;
                    if(pads.Count<expected && MessageBox.Show(this,"A bound DirectInput controller is unavailable. Launch with only the connected buttons?",Text,
                        MessageBoxButtons.YesNo)==DialogResult.No)return;
                }
                session=new LookSession();
                options.LookMap=session.Name;
            }
            if(!temporary)Profile.Save(options);
            Profile.Start(options,runtime);
            launching=true;startedGame=false;body.Enabled=look.Enabled=run.Enabled=save.Enabled=false;
            run.Text="Starting SteamVR…";Status("Waiting for the virtual display to become ready.");elapsed.Restart();poll.Start();
        }catch(Exception e){Failed(e.Message);}
    }
    void Failed(string message){
        poll.Stop();StopLook();
        if(driving){driving=false;Show();}
        launching=false;body.Enabled=look.Enabled=run.Enabled=save.Enabled=true;run.Text="Launch AMS2";Status(message,true);
        if(quitOnSuccess){Console.WriteLine(message);Environment.ExitCode=1;Close();}
    }
    void MonitorSession(){
        try {
            if(driving){
                if(session.Error!=null)throw new Exception(session.Error);
                if(!Profile.SessionActive())Close();
                return;
            }
            if(!startedGame){
                if(elapsed.Elapsed.TotalSeconds>65)throw new Exception("SteamVR did not report Ready. Check logs, close SteamVR and retry.");
                if(elapsed.Elapsed.TotalSeconds<5||!Profile.Ready())return;
                if(Process.GetProcessesByName("steamvr_room_setup").Length>0){Status("Close SteamVR Room Setup to continue.");return;}
                if(session!=null && !Profile.Logged("vrserver","Instant look connected"))
                    throw new Exception("SteamVR could not connect instant look. Check the driver version and restart.");
                Process.Start(game.LaunchUri);startedGame=true;
                elapsed.Restart();run.Text="Waiting for AMS2…";Status("SteamVR is ready. Select Steam VR mode in Steam if prompted.");
            }else if(Profile.Connected(game)){
                if(session==null){poll.Stop();Close();return;}
                session.Start(Handle,lookLeft,lookRight);
                driving=true;Hide();
            }else if(elapsed.Elapsed.TotalSeconds>150)throw new Exception("No AMS2 VR connection. Check Steam launch options for -novr or -vrnomirror.");
        }catch(Exception ex){Failed(ex.Message);}
    }
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        bool owner;
        using(var mutex=new Mutex(true,@"Local\AMS2VirtualVR.Setup",out owner)){
            if(!owner)return 2;
            try{
                using(var form=new SetupWindow()){
                    if(args.Length==1 && args[0]=="--preview"){
                        using(var bmp=new Bitmap(form.Width,form.Height)){
                            form.Show();form.Update();form.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                            bmp.Save(Path.Combine(Environment.CurrentDirectory,"preview.png"));
                        }return 0;
                    }
                    if(args.Length==2 && args[0]=="--launch"){
                        form.temporary=true;form.SetGame(args[1]);
                        if(form.game==null)return 3;
                    }
                    if((args.Length==1||args.Length==2) && args[0]=="--launch"){form.quitOnSuccess=true;form.Shown+=(s,e)=>form.StartRun();}
                    Application.Run(form);
                }
            }catch(Exception e){MessageBox.Show(e.Message,Profile.Title);return 1;}
        }
        return Environment.ExitCode;
    }
}
