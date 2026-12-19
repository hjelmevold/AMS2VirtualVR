using System;
using System.Drawing;
using System.Windows.Forms;

sealed class LookWindow:Form {
    public Binding LeftButton,RightButton;
    public int Angle {get{return (int)angle.Value;}}
    readonly NumericUpDown angle;
    readonly Button left,right,clear,done;
    readonly Label hint;
    readonly Timer timer=new Timer{Interval=10};
    Controllers input;
    bool captureLeft;
    DateTime deadline;

    Button ActionButton(string title,int x,int y,int width,Action action){
        var b=new Button{Text=title,Bounds=new Rectangle(x,y,width,38),FlatStyle=FlatStyle.Flat,
            BackColor=Color.FromArgb(226,241,239),ForeColor=Color.FromArgb(0,110,101),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.Click+=(s,e)=>action();Controls.Add(b);return b;
    }
    Label Caption(string text,int x,int y,int width,int height){
        var label=new Label{Text=text,Bounds=new Rectangle(x,y,width,height),AutoEllipsis=true,
            TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
        Controls.Add(label);return label;
    }
    readonly Label leftText,rightText;
    public LookWindow(Binding l,Binding r,int degrees){
        LeftButton=l;RightButton=r;
        Text="Instant look left / right";ClientSize=new Size(540,350);
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
        BackColor=Color.White;ForeColor=Color.FromArgb(20,37,52);Font=new Font("Segoe UI",10);
        Caption("Hold a controller button to look. Release to center. Remove any matching look bindings in AMS2 to avoid double movement.",20,10,500,54);
        left=ActionButton("Bind left",20,74,130,()=>BeginCapture(true));
        right=ActionButton("Bind right",20,124,130,()=>BeginCapture(false));
        leftText=Caption("",166,74,354,38);
        rightText=Caption("",166,124,354,38);
        Caption("Angle per side (°)",20,178,140,32);
        angle=new NumericUpDown{Minimum=1,Maximum=180,Value=Math.Max(1,Math.Min(180,degrees)),
            Bounds=new Rectangle(166,182,92,32),AccessibleName="Look angle in degrees"};
        Controls.Add(angle);
        clear=ActionButton("Clear bindings",370,176,150,()=>{LeftButton=RightButton=null;RefreshLabels();});
        hint=Caption("Choose Done, then Save settings or launch to remember changes.",20,222,500,54);
        CancelButton=ActionButton("Cancel",264,290,120,()=>DialogResult=DialogResult.Cancel);
        done=ActionButton("Done",396,290,124,()=>DialogResult=DialogResult.OK);
        done.BackColor=Color.FromArgb(0,110,101);done.ForeColor=Color.White;
        timer.Tick+=(s,e)=>ReadPress();
        RefreshLabels();
    }
    void RefreshLabels(){
        leftText.Text=LeftButton==null?"Unbound":LeftButton.ToString();
        rightText.Text=RightButton==null?"Unbound":RightButton.ToString();
        clear.Enabled=input==null && (LeftButton!=null || RightButton!=null);
    }
    void BeginCapture(bool isLeft){
        if(input!=null){EndCapture("Binding canceled.");return;}
        try{
            input=new Controllers(Handle);
            if(input.Count==0){EndCapture("No DirectInput controllers found. Connect a wheel or button box and try again.");return;}
            captureLeft=isLeft;
            input.Capture();
            deadline=DateTime.UtcNow.AddSeconds(15);
            done.Enabled=clear.Enabled=false;
            left.Enabled=isLeft;right.Enabled=!isLeft;
            (isLeft?left:right).Text="Stop listening";
            hint.Text="Press a DirectInput button for look "+(isLeft?"left":"right")+" within 15 seconds.";
            timer.Start();
        }catch(Exception e){EndCapture(e.Message);}
    }
    void ReadPress(){
        if(DateTime.UtcNow>=deadline){EndCapture("No new button press detected. Try again.");return;}
        var button=input.Capture();
        if(button==null)return;
        if(button.Matches(captureLeft?RightButton:LeftButton)){
            EndCapture("That button is already assigned to the opposite direction.");return;
        }
        if(captureLeft)LeftButton=button;else RightButton=button;
        EndCapture("Choose Done, then Save settings or launch to remember changes.");
    }
    void EndCapture(string message){
        timer.Stop();
        if(input!=null){input.Dispose();input=null;}
        left.Text="Bind left";right.Text="Bind right";
        left.Enabled=right.Enabled=done.Enabled=true;
        RefreshLabels();hint.Text=message;
    }
    protected override void Dispose(bool disposing){
        if(disposing){timer.Dispose();if(input!=null){input.Dispose();input=null;}}
        base.Dispose(disposing);
    }
}
