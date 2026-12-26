// Optional, explicitly confirmed Windows 11 profiles. No network access.
// Only the exact known local patch files may be imported. Never process saves.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace BloodHD
{
    internal static class ClassicProfile
    {
        internal const string Keys =
            "17=Forward 31=Backward 30=StrafeLeft 32=StrafeRight 42=Run 29=Jump 46=Duck 18=Open "+
            "33=UseInventory 34=Grab 16=InventoryLeft 45=InventoryRight 35=HolsterWeapon 63=QuickSave "+
            "67=QuickLoad 68=Respawn 57=Jump 56=Strafe 201=LookUp 209=LookDown 23=Crosshair "+
            "12=ScreenShrink 13=ScreenEnlarge 211=DropWeapon 25=Proximities 19=Remotes 48=Time "+
            "20=Message 21=Taunt 59=LevelInfo 15=Frag_Bar 2=Weapon_0 3=Weapon_1 4=Weapon_2 "+
            "5=Weapon_3 6=Weapon_4 7=Weapon_5 8=Weapon_6 9=Weapon_7 10=Weapon_8 11=Weapon_9";
        internal const string Options =
            "MipmapOffset=0.000000 MouseInvertYAxis=1.000000 ExplosionsDetail=2 MaxModelShadows=1 "+
            "UseWheel=1.000000 RunLock=0 LightMap=1 ScreenDepth=16 MouseSensitivity=3.000000 "+
            "Saturate=1 sound16bit=1.000000 CrosshairNum=1 RenderDLL=d3d.ren MasterPaletteMode=2 "+
            "ModelDist1=150.000000 Gamma=1.000000 ModelDist2=250.000000 BulletHoles=300 "+
            "ModelDist3=350.000000 KeyboardTurnRate=1.0 UseJoystick=0 EnvMapEnable=1 Crosshair=1 "+
            "MusicVolume=35.0 SoundVolume=50.0 InputRate=16.000000 MouseLook=1.000000 GlobalDetail=2 "+
            "PVWeapons=2 CloudMapLight=0 ObjectParticles=2 MusicEnable=1 DynamicLight=1 SoundEnable=1 "+
            "Lookspring=0.000000 MipmapDist=375.000000 ShadowZRange=17.000000 ShadowLodOffset=100.000000";
        internal static string[] Bindings(bool de)
        {
            var result=new List<string>{"enabledevice \"##keyboard\""};
            foreach(string item in Keys.Split(' '))
            {
                var kv=item.Split('=');
                result.Add("rangebind \"##keyboard\" \"##"+kv[0]+"\" 0.000000 0.000000 \""+kv[1]+"\" ");
            }
            result.Add("enabledevice \"##mouse\"");
            string mouse="rangebind \"##mouse\" \"";
            string button=de?"Taste ":"Button ";
            result.Add(mouse+button+"0\" 0.000000 0.000000 \"Fire\" ");
            result.Add(mouse+button+"1\" 0.000000 0.000000 \"AltFire\" ");
            result.Add(mouse+(de?"Rad":"Wheel")+"\" -10000.000000 -0.100000 \"PrevWeapon\" 0.100000 10000.000000 \"NextWeapon\" ");
            foreach(string axis in new[]{"X","Y"})
            {
                result.Add(mouse+"##"+axis+"-axis\" 0.000000 0.000000 \"Axis"+(axis=="X"?"1":"2")+"\" ");
                result.Add("scale \"##mouse\" \"##"+axis+"-axis\" 0.004625");
            }
            return result.ToArray();
        }
        internal static string Autoexec(string source,bool de,int width,int height)
        {
            string reason=Util.T("autoexec.cfg unbekannt. Erst die Originaldatei prüfen.","Unknown autoexec.cfg. Check the original file.");
            Util.Check(source!=null && source.Length>0 && source.Length<262144 && source.IndexOf('\0')<0 &&
                width>=640 && height>=480 && width<=16384 && height<=16384,reason);
            string options=Options+" ScreenWidth="+width.ToString(Util.Inv)+" ScreenHeight="+height.ToString(Util.Inv);
            var changes=options.Split(' ').Select(s=>s.Split('=')).ToDictionary(a=>a[0],a=>a[1],StringComparer.OrdinalIgnoreCase);
            var found=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var lines=new List<string>();
            var actions=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int pos=-1,insert=-1;
            foreach(string line in source.Replace("\r","").TrimEnd('\n').Split('\n'))
            {
                var action=Regex.Match(line,@"^\s*AddAction\s+(\w+)\s+-?\d+\s*$",RegexOptions.IgnoreCase);
                if(action.Success)
                {
                    actions.Add(action.Groups[1].Value);
                    if(pos<0)pos=lines.Count;
                }
                var field=Regex.Match(line,"^\\s*\"([a-zA-Z0-9_]+)\"\\s+\"([^\"\\r\\n]*)\"\\s*$");
                string key=field.Groups[1].Value;
                if(field.Success && changes.ContainsKey(key))
                {
                    Util.Check(found.Add(key),reason+" "+key);
                    lines.Add("\""+key+"\" \""+changes[key]+"\"");
                    continue;
                }
                if(Regex.IsMatch(line,"^\\s*(enabledevice|rangebind|scale)\\s+\"##(keyboard|mouse)\"(?:\\s|$)",RegexOptions.IgnoreCase))
                {
                    if(insert<0)insert=lines.Count;
                    continue;
                }
                lines.Add(line);
            }
            Util.Check(pos>=0 && insert>pos && Keys.Split(' ').Select(k=>k.Split('=')[1])
                .Concat(new[]{"Axis1","Axis2","Fire","AltFire","PrevWeapon","NextWeapon"}).All(actions.Contains),reason);
            lines.InsertRange(insert,Bindings(de));
            lines.InsertRange(pos,changes.Where(k=>!found.Contains(k.Key)).OrderBy(k=>k.Key,StringComparer.Ordinal)
                .Select(k=>"\""+k.Key+"\" \""+k.Value+"\""));
            // Some 2.1 copies end with a truncated ModelDirAdd line.
            if(lines.Count>1 && lines.Last()=="Mod" && lines[lines.Count-2].StartsWith("ModelAdd ",StringComparison.Ordinal)
                && !lines.Any(l=>l.StartsWith("ModelDirAdd ",StringComparison.Ordinal)))
                lines[lines.Count-1]="ModelDirAdd 0.000000 0.000000 0.000000";
            return String.Join("\r\n",lines)+"\r\n";
        }

        internal static Dictionary<string,string> WrapperValues(bool highRes,int width,int height)
        {
            string resolutions="1280x720, 1920x1080, 2560x1440";
            string native=width.ToString(Util.Inv)+"x"+height.ToString(Util.Inv);
            if(!resolutions.Split(',').Select(x=>x.Trim()).Contains(native))resolutions+=", "+native;
            return new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
                {"General.OutputAPI","d3d12_fl11_0"},{"General.ScalingMode","stretched_ar"},
                {"General.FullScreenMode","true"},{"General.KeepWindowAspectRatio","true"},{"General.CaptureMouse","true"},
                {"GeneralExt.Resampling","bicubic"},{"GeneralExt.FullscreenAttributes","fake"},
                {"GeneralExt.FPSLimit","60"},{"GeneralExt.FreeMouse","false"},
                {"DirectX.VideoCard","internal3D"},{"DirectX.VRAM","1024"},{"DirectX.Filtering","16"},
                {"DirectX.Mipmapping","appdriven"},{"DirectX.Resolution",highRes?"2x":"unforced"},
                {"DirectX.Antialiasing",highRes?"off":"8x"},{"DirectX.DisableAltEnterToToggleScreenMode","false"},
                {"DirectX.ForceVerticalSync","false"},{"DirectX.dgVoodooWatermark","false"},
                {"DirectXExt.ExtraEnumeratedResolutions",resolutions},{"DirectXExt.Dithering","disabled"},
                {"DirectXExt.RTTexturesForceScaleAndMSAA","true"},{"DirectXExt.SmoothedDepthSampling","true"}
            };
        }
        internal static string Wrapper(string source,bool highRes,int width,int height)
        {
            string reason=Util.T("dgVoodoo.conf für 2.87.8 erforderlich.","A dgVoodoo 2.87.8 configuration is required.");
            Util.Check(source!=null && source.Length<262144 && source.IndexOf('\0')<0 &&
                Regex.IsMatch(source,@"(?im)^Version[ \t]*=[ \t]*0x287[ \t]*\r?$"),reason);
            var changes=WrapperValues(highRes,width,height);
            var found=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string section="";
            var lines=source.Replace("\r","").Split('\n');
            for(int i=0;i<lines.Length;i++)
            {
                var line=lines[i].Trim();
                if(line.StartsWith("[") && line.EndsWith("]")){section=line.Substring(1,line.Length-2);continue;}
                int eq=lines[i].IndexOf('=');
                if(eq<=0 || line.StartsWith(";") || line.StartsWith("#"))continue;
                string key=section+"."+lines[i].Substring(0,eq).Trim(),value;
                if(!changes.TryGetValue(key,out value))continue;
                Util.Check(found.Add(key),reason+" "+key);
                lines[i]=lines[i].Substring(0,eq+1)+" "+value;
            }
            Util.Check(found.Count==changes.Count,reason+" "+String.Join(", ",changes.Keys.Where(k=>!found.Contains(k))));
            return String.Join("\r\n",lines);
        }
    }

    // Only fixed destination names are accepted. Imports are opt-in. The original
    // Steam client is the sole binary which may be replaced, after confirmation.
    internal sealed class ClassicSetup
    {
        internal const string Original="edf7442f26dcbef72c3b69b4560d0fa41d6c9dafa45e603fb12bd32fe6eb2dd7";
        internal const string Draw="3ca5e2ea7cbcb9565d9d6a4bb4030c83c06170052a9b4f3552274c5360024ab7";
        internal const string Imm="930e9061f3a476b9a7b33ed80df44ae8a9a9a712d05a3e3e2f07a4b22e9c8b74";
        internal const string DefaultConf="45cc0eb8e6ed4f067aca1b2e4ac1268dfbd164bbbd06d264c53e8a60642c4dbf";
        internal const string Renderer="7aae288739ea01d20697ef81b3aba0b496a40764b4b49276bcbdb693320d9510";
        readonly Settings config;
        readonly string local;
        readonly bool extra,hd,de,high;
        readonly int width,height;
        sealed class Change
        {
            public string Name,Source,Before,After;
            public byte[] Bytes;
            public long Size;
        }
        readonly List<Change> plan=new List<Change>();
        bool prepared;
        public ClassicSetup(Settings settings,string folder,bool includePack,bool german,bool highRes,int w,int h)
        {
            config=settings.Copy();
            config.Game=Util.Full(config.Game);
            Util.Check(Discovery.Local(config.Game) && w>=640 && h>=480 && w<=16384 && h<=16384,"Game path / screen size");
            local=String.IsNullOrWhiteSpace(folder)?"":Util.Full(folder);
            Util.Check(local=="" || Discovery.Local(local),"Local patch folder");
            extra=Discovery.Has(config.Game,"BLOOD2NM.REZ");
            hd=includePack;de=german;high=highRes;width=w;height=h;
        }
        public string[] Files { get {return plan.Select(c=>c.Name).ToArray();} }
        public string Target {get{return config.Game;}}
        string Dest(string name) {return Path.Combine(Target,name);}
        static void Regular(string path)
        {
            Util.SafeFolder(Path.GetDirectoryName(path));
            Util.Check(!Directory.Exists(path) && (!File.Exists(path) ||
                (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0),"Linked or invalid file "+Path.GetFileName(path));
        }
        static string Hash(string path,CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();Regular(path);
            if(!File.Exists(path))return null;
            using(var f=Util.Open(path))return Util.Hash(f,n=>cancel.ThrowIfCancellationRequested());
        }
        static string LocalFile(string directory,string name)
        {
            Util.Check(!String.IsNullOrWhiteSpace(directory) && Discovery.Local(directory),
                Util.T("Geprüfte lokale Datei auswählen. ","Select a verified local copy of ")+name);
            return Path.Combine(directory,name);
        }
        void Need(string name,long size,string sha,string directory,bool client,CancellationToken cancel)
        {
            string destination=Dest(name),leaf=Path.GetFileName(name);
            Regular(destination);
            if(File.Exists(destination))Util.Check(new FileInfo(destination).Length==size,"Unexpected size "+name);
            string before=Hash(destination,cancel);
            if(before==sha)return;
            Util.Check(client?before==Original:before==null,
                Util.T("Unbekannte oder fehlende Originaldatei. Keine Änderung. ","Unknown or missing original file. No change. ")+name);
            string from=LocalFile(directory,leaf);
            Regular(from);
            Util.Check(File.Exists(from) && new FileInfo(from).Length==size && Hash(from,cancel)==sha,
                Util.T("Datei fehlt oder Prüfsumme falsch. ","Missing file or hash mismatch. ")+leaf);
            plan.Add(new Change{Name=name,Source=from,Before=before,After=sha,Size=size});
        }
        void Config(string name,Func<string,string> patch,CancellationToken cancel)
        {
            string path=Dest(name);
            Regular(path);
            if(!File.Exists(path) && name=="dgVoodoo.conf")path=LocalFile(local,name);
            Regular(path);
            Util.Check(File.Exists(path) && new FileInfo(path).Length<262144,"Missing or invalid "+name);
            byte[] data=File.ReadAllBytes(path);
            bool original=Util.Same(path,Dest(name));
            string hash=Util.Hash(data);
            if(!original)Util.Check(hash==DefaultConf,"dgVoodoo 2.87.8 "+name);
            byte[] next=Util.Latin.GetBytes(patch(Util.Latin.GetString(data)));
            var after=Util.Hash(next);
            if(original && hash==after)return;
            cancel.ThrowIfCancellationRequested();
            plan.Add(new Change{Name=name,Bytes=next,Before=original?hash:null,After=after,Size=next.Length});
        }
        internal void Check(Action<int,string> report,CancellationToken cancel)
        {
            prepared=false;plan.Clear();Util.SafeFolder(Target);Util.SafeFolder(Dest("Custom"));
            Util.Check(Discovery.Game(Target) && Discovery.Has(Target,"SOUND.REZ","autoexec.cfg") &&
                Hash(Dest("d3d.ren"),cancel)==Renderer,Util.T("Blood II 2.1 und d3d.ren prüfen.","Check Blood II 2.1 and d3d.ren."));
            report(5,"Dege · Client.exe");
            Need("Client.exe",602624,Launch.ClassicSha,local,true,cancel);
            report(10,"dgVoodoo2 · x86");
            Need("DDraw.dll",258560,Draw,local,false,cancel);
            Need("D3DImm.dll",209408,Imm,local,false,cancel);
            report(15,"Wobak · Widescreen");
            Need(@"Custom\WidescreenPatch.REZ",794828,Launch.WideSha,local,false,cancel);
            if(extra)Need(@"Custom\WidescreenPatchNm.REZ",815308,Launch.WideNmSha,local,false,cancel);
            Config("autoexec.cfg",x=>ClassicProfile.Autoexec(x,de,width,height),cancel);
            Config("dgVoodoo.conf",x=>ClassicProfile.Wrapper(x,high,width,height),cancel);
            if(hd)
            {
                int i=0;
                foreach(var f in new[]{Known.Menu,Known.Skins,Known.Textures}){
                    report(25+23*i++,f.Name);
                    Need(Path.Combine("Custom",f.Name),f.Size,f.Sha,config.Pack,false,cancel);
                }
            }
            long required=plan.Sum(c=>c.Size)+8*Util.MiB;
            Util.Check(new DriveInfo(Path.GetPathRoot(Target)).AvailableFreeSpace>=required,
                Util.T("Zu wenig Speicherplatz für die Sicherung.","Insufficient space for staging."));
            cancel.ThrowIfCancellationRequested();prepared=true;
            report(100,plan.Count==0?Util.T("Das Profil ist bereits aktiv.","Profile already active."):
                Util.T("Geprüft. Geplante Änderungen ","Checked. Planned changes ")+plan.Count);
        }
        internal Action<int> CommitTest {get;set;}
        public string Apply(Action<int,string> report,CancellationToken cancel)
        {
            Util.Check(prepared && plan.Count>0 && !Launch.Running(),Util.T("Spiel beenden und zuerst prüfen.","Close the game and check first."));
            prepared=false;
            string suffix=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",Util.Inv)+"-"+Guid.NewGuid().ToString("N").Substring(0,10);
            string backup=Dest(Path.Combine("Blood2-HD-Backups",suffix));
            Util.SafeFolder(backup);Util.Check(!Directory.Exists(backup),"Backup exists");
            Directory.CreateDirectory(backup);Util.SafeFolder(backup);
            var temps=new List<string>();
            var applied=new List<Change>();
            try
            {
                int i=0;
                foreach(var c in plan)
                {
                    report(80*i++/plan.Count,c.Name);
                    cancel.ThrowIfCancellationRequested();
                    string tmp=Path.Combine(backup,Path.GetFileName(c.Name)+".new");
                    using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        temps.Add(tmp);
                        if(c.Bytes!=null)output.Write(c.Bytes,0,c.Bytes.Length);
                        else using(var f=Util.Open(c.Source)){
                            Util.Check(f.Length==c.Size,"Source changed "+c.Name);
                            var buf=new byte[Util.MiB];int n;
                            while((n=f.Read(buf,0,buf.Length))>0){cancel.ThrowIfCancellationRequested();output.Write(buf,0,n);}
                        }
                        output.Flush(true);
                    }
                    Util.Check(Hash(tmp,cancel)==c.After,"Staging check "+c.Name);
                }
                foreach(var c in plan)Util.Check(Hash(Dest(c.Name),cancel)==c.Before,"Destination changed "+c.Name);
                var record=plan.Select(c=>(c.Before==null?"ADD ":"REPLACE ")+c.Name+"  "+c.After);
                using(var f=new FileStream(Path.Combine(backup,"changes.txt"),FileMode.CreateNew,FileAccess.Write))
                using(var w=new StreamWriter(f,new UTF8Encoding(false)))foreach(var line in record)w.WriteLine(line);
                Util.Check(!Launch.Running(),Util.T("Spiel zuerst beenden.","Close the game first."));
                cancel.ThrowIfCancellationRequested();
                // Once publishing starts, finish or roll back the fixed set together.
                report(90,Util.T("Übernehme Profil","Applying profile"));
                foreach(var c in plan)
                {
                    string tmp=Path.Combine(backup,Path.GetFileName(c.Name)+".new"),path=Dest(c.Name);
                    Regular(path);Directory.CreateDirectory(Path.GetDirectoryName(path));Regular(path);
                    if(c.Before==null)File.Move(tmp,path);
                    else{
                        Util.Check(Hash(path,CancellationToken.None)==c.Before,"Destination changed "+c.Name);
                        File.Replace(tmp,path,Path.Combine(backup,c.Name));
                    }
                    applied.Add(c);temps.Remove(tmp);
                    if(CommitTest!=null)CommitTest(applied.Count);
                }
                return backup;
            }
            catch
            {
                applied.Reverse();
                foreach(var c in applied)
                {
                    string dest=Dest(c.Name),old=Path.Combine(backup,c.Name);
                    if(Hash(dest,CancellationToken.None)!=c.After)continue;
                    if(c.Before==null)File.Move(dest,Path.Combine(backup,Path.GetFileName(c.Name)+".rolled-back"));
                    else if(Hash(old,CancellationToken.None)==c.Before)File.Replace(old,dest,null);
                }
                throw;
            }
            finally
            {
                foreach(string f in temps)try{Regular(f);if(File.Exists(f))File.Delete(f);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
