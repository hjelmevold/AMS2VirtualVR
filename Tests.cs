using System;
using System.IO;
using System.Xml;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Collections.Generic;
partial class Profile {
    static void Check(bool good,string description){
        if(!good)throw new Exception(description);
        Console.WriteLine("PASS  "+description);
    }
    public static void Main(){
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("nb-NO");
        var o=new Options();
        double h,v,t=Projection(o,out h,out v);
        Check(Math.Abs(h-46.611125)<.00001 && Math.Abs(v-30.137905)<.00001 && Math.Abs(t-.430783138)<1e-8,"24 inch 16:10 reference");
        o.Width=2560;o.Height=1600;o.Rate=59.95m;o.Pixels=2304;
        Check(Math.Abs(Projection(o,out h,out v)-t)<1e-10,"Independent of pixel density");
        o.Width=3440;o.Height=1440;
        Check(Projection(o,out h,out v)>t && h>46.62 && v<30.13,"Wide aspect geometry");
        o.Mode=Options.Layout.Curved;o.Inches=34;o.RadiusMm=1000;o.Distance=100;
        double arcWidth=34*2.54*3440/Math.Sqrt(3440*3440+1440*1440);
        Projection(o,out h,out v);
        Check(Math.Abs(h-arcWidth/100*180/Math.PI)<1e-8,"At curvature center FOV equals arc angle");
        o.Inches=100;o.Distance=10;
        bool badCurve=false;
        try{Projection(o,out h,out v);}catch(InvalidDataException){badCurve=true;}
        Check(badCurve,"Reject impossible curved geometry");
        o=new Options{Rate=59.95m,Pixels=2304};
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"AMS2 test "+Guid.NewGuid())).FullName;
        string exe=Path.Combine(dir,@"steamapps\common\SteamVR\bin\win64\vrstartup.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(exe));
        File.WriteAllText(exe,"");
        Check(Find(dir,@"SteamVR\bin\win64\vrstartup.exe")==exe,"Steam folder with spaces");
        var second=Path.Combine(dir,"Other Drive");
        var apps=Path.Combine(dir,"steamapps");
        File.WriteAllText(Path.Combine(apps,"libraryfolders.vdf"),"\"path\" \""+second.Replace(@"\",@"\\")+"\"");
        foreach(var id in new[]{"1066880","1066890"}){
            string library=id=="1066890"?second:dir;
            string name=id=="1066890"?"Automobilista 2":"Automobilista 2 Beta";
            var gameDir=Directory.CreateDirectory(Path.Combine(library,"steamapps","common",name)).FullName;
            foreach(var binary in new[]{"AMS2.exe","AMS2AVX.exe"})File.WriteAllText(Path.Combine(gameDir,binary),"");
            File.WriteAllText(Path.Combine(library,"steamapps","appmanifest_"+id+".acf"),
                "\"appid\" \""+id+"\"\n\"installdir\" \""+name+"\"");
            var selection=Resolve(dir,gameDir+@"\");
            Check(selection.TripleFile.EndsWith(name+@"\triplescreensettings.xml"),"Triple profile path "+id);
            Check(selection.LaunchUri=="steam://launch/"+id+"/vr" && selection.Camera.EndsWith(name+@"\openvrsettings.xml"),"Correct launch and camera "+id);
            Check(Resolve(dir,Path.Combine(gameDir,"AMS2AVX.exe")).Folder==gameDir,"Pasted executable path");
            if(id=="1066880"){
                bool rejected=false;
                try{Resolve(dir,"");}catch(InvalidOperationException){rejected=true;}
                Check(rejected,"No implicit alternate installation");
            }
        }
        var alt=Path.Combine(apps,"common","Automobilista 2 Beta");
        var selected=Resolve(dir,alt);
        Check(Resolve(dir,"").LaunchUri=="steam://launch/1066890/vr" && Resolve(dir,"").Backup!=selected.Backup,"Public default and separate backups");
        Check(Resolve(dir,Json.Deserialize<Options>("{}").GameFolder).LaunchUri=="steam://launch/1066890/vr","RC1 settings migration");
        var prefs=new Options{GameFolder=alt};
        Check(Resolve(dir,Json.Deserialize<Options>(Json.Serialize(prefs)).GameFolder).LaunchUri==selected.LaunchUri,"Remember explicit selection");
        bool invalid=false;
        try{Resolve(dir,alt+" - Copy");}catch(InvalidOperationException){invalid=true;}
        Check(invalid,"Reject unregistered path");
        Prepare(o,dir,dir);
        var settings=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(dir,@"config\steamvr.vrsettings")));
        var d=(Dictionary<string,object>)settings["driver_ams2virtualvr"];
        Check(Math.Abs(Convert.ToDouble(d["tanHalfX"])-t)<1e-7 && d["tanHalfY"].Equals(d["tanHalfX"]) &&
          Convert.ToDouble(d["frequency"])==59.95 && (int)d["pixels"]==2304,"Generated square projection, refresh and render override under nb-NO");
        string triples=Path.Combine(dir,"triplescreensettings.xml"),note;
        Check(ReadSpan(triples,Options.Layout.Auto,out note)==null,"Missing XML defaults to flat");
        string config="<Reflection><data class='TripleScreenConfigData'><prop name='AllowTripleScreen' data='false'/><prop name='ForceTripleScreen' data='false'/>";
        foreach(string panel in new[]{"LeftScreen","CentreScreen","RightScreen"})
            config+="<prop name='"+panel+"' physicalWidth='47.000000' distanceToEye='90.000000' pixelWidth='1920' pixelHeight='1080'/>";
        config+="</data></Reflection>";
        File.WriteAllText(triples,config);
        Check(ReadSpan(triples,Options.Layout.Auto,out note)==null,"Disabled sample stays flat");
        o.Triple=ReadSpan(triples,Options.Layout.Triple,out note);
        Check(o.Triple.Width==5760 && o.Triple.Height==1080 &&
            Math.Abs(Projection(o,out h,out v)-47.0/60)<1e-9 &&
            Math.Abs(Math.Tan(v*Math.PI/360)-47.0/180*1080/1920)<1e-9,"Explicit triple preserves center scale");
        Prepare(o,dir,dir);
        settings=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(dir,@"config\steamvr.vrsettings")));
        d=(Dictionary<string,object>)settings["driver_ams2virtualvr"];
        Check(Math.Abs(Convert.ToDouble(d["tanHalfX"])-47.0/60)<1e-7 && d["tanHalfY"].Equals(d["tanHalfX"]),"Triple driver projection");
        Check(Json.Deserialize<Options>(Json.Serialize(o)).Triple==null,"Never persist imported geometry");
        foreach(string flag in new[]{"AllowTripleScreen","ForceTripleScreen"}){
            string enabled=config.Replace(flag+"' data='false",flag+"' data='true");
            File.WriteAllText(triples,enabled);
            Check(ReadSpan(triples,Options.Layout.Auto,out note)!=null &&
                ReadSpan(triples,Options.Layout.Flat,out note)==null && File.ReadAllText(triples)==enabled,"Read-only auto and flat override "+flag);
        }
        foreach(string broken in new[]{"<broken",config.Replace("47.000000","NaN"),config.Replace("90.000000","0"),
            config.Replace("LeftScreen","Missing"),config.Replace("RightScreen' physicalWidth='47.000000' distanceToEye='90.000000' pixelWidth='1920","RightScreen' pixelWidth='1280")}){
            File.WriteAllText(triples,broken);
            Check(ReadSpan(triples,Options.Layout.Triple,out note)==null,"Reject malformed or unsupported layout: "+note);
        }
        var xml="<Reflection><data><prop name='Unrelated' data='keep'/>";
        foreach(var k in Values.Keys)xml+="<prop name='"+k+"' data='0.5'/>";
        xml+="</data></Reflection>";
        var file=Path.Combine(dir,"camera.xml");
        File.WriteAllText(file,xml);
        var original=ReadCamera(file);
        UpdateCamera(file,file+".bak",false);
        Check(Matches(ReadCamera(file)) && Field(ReadCamera(file),"Unrelated").Value=="keep","Camera preset on synthetic XML");
        UpdateCamera(file,file+".bak",true);
        Check(original.DocumentElement.OuterXml==ReadCamera(file).DocumentElement.OuterXml,"Camera restore");
        Directory.Delete(dir,true);
    }
}
