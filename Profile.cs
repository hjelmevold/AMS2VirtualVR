using System;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Xml;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Profile {
    // Native DISPLAYCONFIG_PATH_INFO and DISPLAYCONFIG_MODE_INFO, including unions.
    [StructLayout(LayoutKind.Explicit, Size=72)]
    struct ActivePath {
        [FieldOffset(12)] public uint source;
        [FieldOffset(32)] public uint target;
        [FieldOffset(48)] public uint numerator;
        [FieldOffset(52)] public uint denominator;
    }
    [StructLayout(LayoutKind.Explicit, Size=64)]
    struct ActiveMode {
        [FieldOffset(0)] public uint kind;
        [FieldOffset(16)] public int width;
        [FieldOffset(20)] public int height;
        [FieldOffset(28)] public int x;
        [FieldOffset(32)] public int y;
        [FieldOffset(32)] public uint vNum;
        [FieldOffset(36)] public uint vDen;
    }
    [DllImport("user32.dll")]
    static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
    [DllImport("user32.dll")]
    static extern int QueryDisplayConfig(uint flags,ref uint count,[Out] ActivePath[] paths,
        ref uint modeCount,[Out] ActiveMode[] modes,IntPtr topology);

    public class Display {
        public int Width, Height;
        public double Hz;
        public override string ToString() {
            return String.Format("{0} x {1} at {2:0.###} Hz",Width,Height,Hz);
        }
    }
    static Display Detect() {
        const uint active=2;
        for(int i=0;i<3;i++) {
            uint n,m;
            if(GetDisplayConfigBufferSizes(active,out n,out m)!=0) break;
            var paths=new ActivePath[n];
            var modes=new ActiveMode[m];
            if(QueryDisplayConfig(active,ref n,paths,ref m,modes,IntPtr.Zero)!=0) continue;
            foreach(var path in paths) {
                if(path.source>=m) continue;
                var mode=modes[path.source];
                if(mode.kind!=1 || mode.x!=0 || mode.y!=0) continue;
                double hz=path.denominator==0?0:(double)path.numerator/path.denominator;
                if(hz<1 && path.target<m) {
                    var t=modes[path.target];
                    if(t.vDen!=0) hz=(double)t.vNum/t.vDen;
                }
                if(hz>1 && mode.width>0 && mode.height>0)
                    return new Display{Width=mode.width,Height=mode.height,Hz=hz};
            }
        }
        return null;
    }
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    public sealed class Installation {
        public readonly string Folder,Camera,Backup,LaunchUri,TripleFile;
        public Installation(string folder,string id){
            Folder=folder;
            LaunchUri="steam://launch/"+id+"/vr";
            Camera=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                id=="1066890"?"Automobilista 2":"Automobilista 2 Beta","openvrsettings.xml");
            TripleFile=Path.Combine(Path.GetDirectoryName(Camera),"triplescreensettings.xml");
            Backup=Camera+".ams2virtualvr.bak";
        }
    }
    static Installation Resolve(string steam,string selection){
        bool automatic=String.IsNullOrWhiteSpace(selection);
        string requested=automatic?null:Path.GetFullPath(selection.Trim().Trim('"')).TrimEnd('\\','/');
        if(!automatic && File.Exists(requested) &&
            Regex.IsMatch(Path.GetFileName(requested),@"^AMS2(AVX)?\.exe$",RegexOptions.IgnoreCase))
            requested=Path.GetDirectoryName(requested);
        foreach(var library in Libraries(steam)){
            var apps=Path.Combine(library,"steamapps");
            foreach(var id in new[]{"1066890","1066880"}){
                if(automatic && id!="1066890")continue;
                string manifest=Path.Combine(apps,"appmanifest_"+id+".acf");
                if(!File.Exists(manifest))continue;
                string data=File.ReadAllText(manifest);
                if(!Regex.IsMatch(data,"\"appid\"\\s*\""+id+"\"",RegexOptions.IgnoreCase))continue;
                var match=Regex.Match(data,"\"installdir\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase);
                var name=match.Groups[1].Value;
                if(!match.Success || name=="." || name==".." || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)continue;
                string folder=Path.GetFullPath(Path.Combine(apps,"common",name));
                if(!automatic && !String.Equals(requested,folder,StringComparison.OrdinalIgnoreCase))continue;
                if(File.Exists(Path.Combine(folder,"AMS2AVX.exe")) && File.Exists(Path.Combine(folder,"AMS2.exe")))
                    return new Installation(folder,id);
            }
        }
        throw new InvalidOperationException("Select the installed AMS2 folder in your Steam library (steamapps\\common).");
    }
    public static Installation SelectGame(string path){return Resolve(Steam(),path);}
    static readonly Dictionary<string,string> Values = new Dictionary<string,string>{
        {"WorldMovement","0"},{"HeadMovement","1"},{"UseLegacyWorldMovement","1"},
        {"GForce","0"},{"GForceLat","0"},{"GForceLong","0"},{"GForceVert","0"}
    };
    static bool Running(params string[] names) {
        foreach(var name in names) {
            var found=Process.GetProcessesByName(name);
            foreach(var process in found)process.Dispose();
            if(found.Length>0)return true;
        }
        return false;
    }
    static IEnumerable<string> Libraries(string steam) {
        yield return steam;
        var file=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
        if(!File.Exists(file)) yield break;
        foreach(var line in File.ReadLines(file)) {
            var match=Regex.Match(line,"^\\s*\"path\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase);
            if(match.Success) yield return match.Groups[1].Value.Replace(@"\\",@"\");
        }
    }
    static string Find(string steam,string relative) {
        foreach(var dir in Libraries(steam)) {
            var file=Path.Combine(dir,"steamapps","common",relative);
            if(File.Exists(file)) return file;
        }
        return null;
    }
    static string Steam() {
        var steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(String.IsNullOrEmpty(steam)) {
            foreach(var p in Process.GetProcessesByName("steam")) return Path.GetDirectoryName(p.MainModule.FileName);
            throw new Exception("Start Steam, sign in and try again.");
        }
        return Path.GetFullPath(steam);
    }
    static bool Has(string file,string text) {
        try {
            using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(stream)) return reader.ReadToEnd().IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0;
        } catch(IOException) {return false;}
    }
    static XmlDocument ReadCamera(string path) {
        var doc=new XmlDocument { PreserveWhitespace=true, XmlResolver=null };
        doc.Load(path);
        return doc;
    }
    static XmlAttribute Field(XmlDocument doc,string key) {
        var attr=doc.SelectSingleNode("/Reflection/data/prop[@name='"+key+"']/@data") as XmlAttribute;
        if(attr==null) throw new Exception("Unrecognized AMS2 camera profile. No changes made.");
        return attr;
    }
    static bool Matches(XmlDocument doc) {
        foreach(var v in Values) if(Field(doc,v.Key).Value!=v.Value) return false;
        return true;
    }
    static void UpdateCamera(string file,string backup,bool restore) {
        var doc=ReadCamera(file);
        var original=restore?ReadCamera(backup):null;
        foreach(var v in Values) Field(doc,v.Key).Value=restore?Field(original,v.Key).Value:v.Value;
        var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            doc.Save(tmp);
            ReadCamera(tmp);
            if(Running("AMS2","AMS2AVX")) throw new Exception("Close AMS2 before changing camera settings.");
            File.Replace(tmp,file,restore?null:backup);
        } finally {if(File.Exists(tmp)) File.Delete(tmp);}
    }

    public const string Title="AMS2VirtualVR";
    public static readonly string App=AppDomain.CurrentDomain.BaseDirectory;
    public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Title);
    public static readonly string Driver=Path.Combine(App,"ams2virtualvr");
    public static readonly string Logs=Path.Combine(Root,"logs");
    public static readonly string Settings=Path.Combine(Root,"display.json");
    public static readonly Display Monitor=Detect();
    public class Options {
        public decimal Inches=24, Distance=60, Rate=60;
        public int Width=1920,Height=1200,Pixels=1920;
        public bool Manual=false;
        public enum Layout { Auto, Flat, Curved, Triple }
        public Layout Mode=Layout.Auto;
        public int RadiusMm=1800;
        public Binding Left,Right;
        public int LookAngle=45;
        [ScriptIgnore] public string LookMap="";
        [ScriptIgnore] public Span Triple;
        public string GameFolder="";
    }
    public static Options Load(){
        return File.Exists(Settings)?Json.Deserialize<Options>(File.ReadAllText(Settings)):new Options();
    }
    public static void Save(Options o){
        Directory.CreateDirectory(Root);
        var tmp=Settings+".tmp";
        File.WriteAllText(tmp,Json.Serialize(o));
        if(File.Exists(Settings)) File.Replace(tmp,Settings,null); else File.Move(tmp,Settings);
    }
    // A single mirror can preserve center pixel scale across a symmetric span.
    public sealed class Span {
        public int Width,Height;
        public double CenterWidth,Distance;
        public double Tangent {get{return CenterWidth*1.5/Distance;}}
    }
    static double Measure(XmlElement panel,string key){
        double value;
        if(panel==null || !Double.TryParse(panel.GetAttribute(key),NumberStyles.Float,
            CultureInfo.InvariantCulture,out value) || !(value>0 && value<100000))
            throw new InvalidDataException("Invalid triple-screen "+key+".");
        return value;
    }
    static int Pixels(XmlElement panel,string key){
        double n=Measure(panel,key);
        if(n!=Math.Truncate(n) || n>32768)throw new InvalidDataException("Invalid triple-screen resolution.");
        return (int)n;
    }
    static bool Flag(XmlElement data,string name){
        var node=data.SelectSingleNode("prop[@name='"+name+"']/@data");
        return node!=null && (node.Value=="1" || String.Equals(node.Value,"true",StringComparison.OrdinalIgnoreCase));
    }
    public static Span ReadSpan(string path,Options.Layout mode,out string note){
        note="Single display";
        if(mode==Options.Layout.Flat || mode==Options.Layout.Curved)return null;
        bool required=mode==Options.Layout.Triple;
        if(!File.Exists(path)){
            note="No triplescreensettings.xml";
            return null;
        }
        try{
            var xml=new XmlDocument{XmlResolver=null};
            using(var reader=XmlReader.Create(path,new XmlReaderSettings{
                DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1048576}))
                xml.Load(reader);
            var data=xml.SelectSingleNode("/Reflection/data[@class='TripleScreenConfigData']") as XmlElement;
            if(data==null)throw new InvalidDataException("Unknown triple-screen format.");
            if(!required && !Flag(data,"AllowTripleScreen") && !Flag(data,"ForceTripleScreen")){
                note="Triples off in AMS2";
                return null;
            }
            var center=data.SelectSingleNode("prop[@name='CentreScreen']") as XmlElement;
            int w=Pixels(center,"pixelWidth"),h=Pixels(center,"pixelHeight");
            if(w<h)throw new InvalidDataException("Use landscape panels.");
            foreach(string side in new[]{"LeftScreen","RightScreen"}){
                var panel=data.SelectSingleNode("prop[@name='"+side+"']") as XmlElement;
                if(Pixels(panel,"pixelWidth")!=w || Pixels(panel,"pixelHeight")!=h)
                    throw new InvalidDataException("Use three matching resolutions.");
            }
            var span=new Span{Width=3*w,Height=h,CenterWidth=Measure(center,"physicalWidth"),
                Distance=Measure(center,"distanceToEye")};
            if(!ValidTangent(span.Tangent))throw new InvalidDataException("Triple FOV outside driver range.");
            note=String.Format("{0} × {1} mirror · center {2:0.##} cm wide at {3:0.##} cm",span.Width,h,span.CenterWidth,span.Distance);
            return span;
        }catch(InvalidDataException e){note=e.Message;}
        catch(XmlException){note="Malformed triplescreensettings.xml";}
        catch(IOException){note="Cannot read triplescreensettings.xml";}
        catch(UnauthorizedAccessException){note="Cannot access triplescreensettings.xml";}
        return null;
    }
    static bool ValidTangent(double t){return (float)t>0.04f && (float)t<6;}
    public static double Projection(Options o,out double hf,out double vf){
        double w=o.Width,h=o.Height;
        double side=(double)o.Inches*2.54/(2*(double)o.Distance*Math.Sqrt(w*w+h*h));
        if(o.Mode==Options.Layout.Triple && o.Triple==null)
            throw new InvalidDataException("Check triplescreensettings.xml or select a single display.");
        if(o.Triple!=null){
            w=o.Triple.Width;h=o.Triple.Height;
            side=o.Triple.Tangent/w;
        }else if(o.Mode==Options.Layout.Curved){
            // Nominal panel width is arc length. Match the rays to the two edges.
            double radius=o.RadiusMm/10.0, distance=(double)o.Distance;
            double arcHalf=side*w*distance/radius;
            double depth=distance-radius*(1-Math.Cos(arcHalf));
            if(!(radius>0 && arcHalf<Math.PI/2 && depth>0))
                throw new InvalidDataException("Check radius and eye distance. Screen edges must be ahead of you.");
            side=radius*Math.Sin(arcHalf)/(depth*w);
        }
        if(!ValidTangent(side*Math.Max(w,h)))
            throw new InvalidDataException("FOV outside driver range. Check screen size and distance.");
        hf=360*Math.Atan(side*w)/Math.PI;
        vf=360*Math.Atan(side*h)/Math.PI;
        return side*Math.Max(w,h);
    }
    public static bool Busy(){return Running("vrserver","vrmonitor","vrcompositor","vrstartup","AMS2","AMS2AVX","steamvr_room_setup");}
    public static string CameraState(Installation game){
        if(!File.Exists(game.Camera))return "Run AMS2 in VR once to create its camera profile.";
        try{return Matches(ReadCamera(game.Camera))?"Horizon lock preset matches your VR camera.":"Your current VR camera settings differ from the preset.";}
        catch{return "Cannot read the AMS2 VR camera profile.";}
    }
    public static void ChangeCamera(Installation game,bool restore){
        string Camera=game.Camera,Backup=game.Backup;
        if(Busy())throw new Exception("Close AMS2 and SteamVR before changing the camera.");
        if(!File.Exists(Camera))throw new Exception("Run AMS2 in Steam VR mode once, then exit and retry.");
        if(!restore && Matches(ReadCamera(Camera)))return;
        if(restore && !File.Exists(Backup))throw new Exception("No original camera backup found.");
        UpdateCamera(Camera,restore || !File.Exists(Backup) ? Backup : Backup+"."+DateTime.UtcNow.Ticks,restore);
        if(restore)File.Move(Backup,Backup+"."+DateTime.UtcNow.Ticks);
    }
    public static string Runtime(){
        var steam=Steam();
        var vr=Find(steam,@"SteamVR\bin\win64\vrstartup.exe");
        return vr==null?null:Path.GetFullPath(Path.Combine(Path.GetDirectoryName(vr),@"..\.."));
    }
    public static void Prepare(Options o,string runtime,string root){
        double h,v; double t=Projection(o,out h,out v);
        if(o.Rate<24 || o.Rate>360 || o.Pixels<640 || o.Pixels>8192)
            throw new Exception("Check the viewing distance, screen size and rendering settings.");
        string config=Directory.CreateDirectory(Path.Combine(root,"config")).FullName;
        string logs=Directory.CreateDirectory(Path.Combine(root,"logs")).FullName;
        foreach(var file in new[]{"vrserver.txt","vrmonitor.txt","vrcompositor.txt"}){
            string path=Path.Combine(logs,file);
            if(File.Exists(path)){File.Copy(path,path+".previous",true);File.Delete(path);}
        }
        var registry=new {jsonid="vrpathreg",version=1,external_drivers=new[]{Driver},runtime=new[]{runtime},config=new[]{config},log=new[]{logs}};
        double halfAngle=Math.Min(180,Math.Max(1,o.LookAngle))*Math.PI/360;
        var settings=new {
            steamvr=new {forcedDriver="ams2virtualvr",requireHmd=false,activateMultipleDrivers=false,pauseCompositorOnStandby=false,
                supersampleManualOverride=true,supersampleScale=1.0,motionSmoothing=false,enableHomeApp=false},
            driver_ams2virtualvr=new {enable=true,lookMap=o.LookMap,lookSin=Math.Sin(halfAngle),lookCos=Math.Cos(halfAngle),
                tanHalfX=t,tanHalfY=t,frequency=o.Rate,pixels=o.Pixels}
        };
        File.WriteAllText(Path.Combine(root,"paths.vrpath"),Json.Serialize(registry));
        File.WriteAllText(Path.Combine(config,"steamvr.vrsettings"),Json.Serialize(settings));
        File.Copy(Path.Combine(App,"chaperone_info.vrchap"),Path.Combine(config,"chaperone_info.vrchap"),true);
    }
    public static void Start(Options o,string runtime){
        if(Busy())throw new Exception("Exit AMS2 and SteamVR before starting a new session.");
        if(!File.Exists(Path.Combine(Driver,@"bin\win64\driver_ams2virtualvr.dll")) ||
           !File.Exists(Path.Combine(Driver,"driver.vrdrivermanifest")) ||
           !File.Exists(Path.Combine(App,"chaperone_info.vrchap")))
           throw new Exception("Extract the full ZIP into one directory before launching.");
        if(!Running("steam"))throw new Exception("Open Steam, sign in, then try again.");
        Prepare(o,runtime,Root);
        var info=new ProcessStartInfo(Path.Combine(runtime,@"bin\win64\vrstartup.exe")){
            UseShellExecute=false,WorkingDirectory=Path.Combine(runtime,@"bin\win64"),WindowStyle=ProcessWindowStyle.Hidden};
        info.EnvironmentVariables["VR_PATHREG_OVERRIDE"]=Path.Combine(Root,"paths.vrpath");
        info.EnvironmentVariables["VR_CONFIG_PATH"]=Path.Combine(Root,"config");
        info.EnvironmentVariables["VR_LOG_PATH"]=Logs;
        Process.Start(info);
    }
    public static bool Logged(string file,string text){return Has(Path.Combine(Logs,file+".txt"),text);}
    public static bool Ready(){
        if(Logged("vrmonitor","Headset Error (-202)"))throw new Exception("SteamVR reported -202. Exit SteamVR and inspect the session logs.");
        return Running("vrserver") && Running("vrcompositor") && Logged("vrserver","AMS2VirtualVR fixed pose active")
            && Logged("vrcompositor","Headset display is virtual") && Logged("vrmonitor","to 'SteamVRSystemState_Ready'");
    }
    public static bool SessionActive(){return Running("AMS2AVX","AMS2") && Running("vrserver");}
    public static bool Connected(Installation game){
        foreach(var p in Process.GetProcessesByName("AMS2AVX"))using(p)
            if(Logged("vrcompositor",Path.Combine(game.Folder,"AMS2AVX.exe")+" "+p.Id))return true;
        return false;
    }
}
