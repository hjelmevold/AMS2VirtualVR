using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;

public sealed class Binding {
    public Guid Device;
    public string Name;
    public int Button;
    public override string ToString(){return String.Format("B{0} · {1}",Button+1,Name);}
    public bool Matches(Binding other){
        return other!=null && Device==other.Device && Button==other.Button;
    }
    public bool Down(Guid device,byte[] state){
        return Device==device && Button>=0 && Button<128 && (state[Button]&128)!=0;
    }
}

sealed class Controllers:IDisposable {
    const string Library="LookInput.dll";
    delegate void Visitor(ref Guid id,[MarshalAs(UnmanagedType.LPWStr)] string name);
    [DllImport(Library,EntryPoint="Controllers")] static extern bool Enumerate(Visitor callback);
    [DllImport(Library)] static extern IntPtr OpenController(IntPtr window,ref Guid id);
    [DllImport(Library)] static extern bool ReadButtons(IntPtr device,[Out] byte[] buttons);
    [DllImport(Library)] static extern void CloseController(IntPtr device);
    [DllImport(Library)] static extern void CloseInput();

    sealed class Pad {
        public IntPtr Handle;
        public Guid Id;
        public string Name;
        public readonly byte[] State=new byte[128],Previous=new byte[128];
        public bool Ready;
    }
    readonly List<Pad> pads=new List<Pad>();
    public int Count {get{return pads.Count;}}
    public Controllers(IntPtr window,Binding left=null,Binding right=null){
        try{
            if(!Enumerate(delegate(ref Guid id,string name){
                if(left==null && right==null || left!=null && left.Device==id || right!=null && right.Device==id)
                    pads.Add(new Pad{Id=id,Name=name});
            }))throw new InvalidOperationException("Could not enumerate DirectInput game controllers.");
            foreach(var pad in pads)pad.Handle=OpenController(window,ref pad.Id);
            pads.RemoveAll(p=>p.Handle==IntPtr.Zero);
        }catch{Dispose();throw;}
    }
    public static int Pressed(byte[] current,byte[] previous){
        for(int i=0;i<128;i++)if((current[i]&128)!=0 && (previous[i]&128)==0)return i;
        return -1;
    }
    public Binding Capture(){
        foreach(var pad in pads){
            if(!ReadButtons(pad.Handle,pad.State)){pad.Ready=false;continue;}
            int button=pad.Ready?Pressed(pad.State,pad.Previous):-1;
            Array.Copy(pad.State,pad.Previous,128);
            pad.Ready=true;
            if(button>=0)return new Binding{Device=pad.Id,Name=pad.Name,Button=button};
        }
        return null;
    }
    public static int Direction(bool left,bool right){return left==right?0:left?1:-1;}
    public int Sample(Binding left,Binding right){
        bool l=false,r=false;
        foreach(var pad in pads){
            if(!ReadButtons(pad.Handle,pad.State))continue;
            l|=left!=null && left.Down(pad.Id,pad.State);
            r|=right!=null && right.Down(pad.Id,pad.State);
        }
        return Direction(l,r);
    }
    public void Dispose(){
        foreach(var pad in pads)if(pad.Handle!=IntPtr.Zero)CloseController(pad.Handle);
        pads.Clear();
        CloseInput();
    }
}

// Publish one aligned sample (Windows tick count and direction) per poll.
// The driver ignores old samples if polling stops unexpectedly.
sealed class LookSession:IDisposable {
    public readonly string Name=@"Local\AMS2VirtualVR.Look."+Guid.NewGuid().ToString("N");
    readonly MemoryMappedFile map;
    readonly MemoryMappedViewAccessor view;
    readonly ManualResetEvent stop=new ManualResetEvent(false);
    Thread worker;
    public volatile string Error;
    public LookSession(){
        map=MemoryMappedFile.CreateNew(Name,8);
        view=map.CreateViewAccessor(0,8);
    }
    public static long Sample(int tick,int direction){return ((long)(uint)tick<<8)|(byte)direction;}
    public void Start(IntPtr window,Binding left,Binding right){
        worker=new Thread(delegate(){
            try{
                using(var input=new Controllers(window,left,right)){
                    do{
                        int direction=input.Sample(left,right);
                        view.Write(0,Sample(Environment.TickCount,direction));
                    }while(!stop.WaitOne(4));
                }
            }catch(Exception e){
                Error="Instant look stopped. "+e.Message;
            }finally{view.Write(0,0L);}
        }){IsBackground=true,Name="Instant look"};
        worker.Start();
    }
    public void Dispose(){
        stop.Set();
        if(worker!=null)worker.Join();
        view.Dispose();map.Dispose();stop.Dispose();
    }
}
