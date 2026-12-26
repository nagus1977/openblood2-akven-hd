// Tests for the Windows application. No network, registry writes or gameplay.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;

namespace BloodHD
{
    internal static class Tests
    {
        static int passed;
        static void Is(bool ok,string what) { if(!ok)throw new Exception(what);Console.WriteLine("OK "+what);passed++; }
        static void Reject(Action action,string what)
        {
            try{action();}catch(InvalidDataException){Is(true,what);return;}
            catch(IOException){Is(true,what);return;}
            throw new Exception("Was accepted: "+what);
        }
        static void Touch(string file,string contents="")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write))
            using(var w=new StreamWriter(f,new UTF8Encoding(false)))w.Write(contents);
        }
        static Settings Sample(string tmp)
        {
            var port=Path.Combine(tmp,"OpenBlood2");
            var output=Path.Combine(port,"HD");
            return new Settings{Port=port,Pack=Path.Combine(tmp,"Mod & Pack"),Game=Path.Combine(tmp,"Blood II"),
                Output=output,Profile=Path.Combine(output,"Profil"),ExtraMaps=true};
        }
        static void Synthetic(string tmp)
        {
            var s=Sample(tmp);
            string prefs=Path.Combine(s.Profile,"preferences.cfg");
            Touch(prefs,"version=bad");
            Is(Discovery.ProfileFor(s.Output)==s.Profile,"existing Profil");
            var english=Path.Combine(s.Output,"Profile");
            Directory.CreateDirectory(english);
            Is(Discovery.ProfileFor(s.Output)=="","ambiguous profile is not guessed");
            string enOnly=Path.Combine(tmp,"Other","Profile");
            Directory.CreateDirectory(enOnly);
            Is(Discovery.ProfileFor(Path.GetDirectoryName(enOnly))==enOnly,"existing Profile");
            Touch(Path.Combine(s.Game,"BLOOD2.REZ"));
            Touch(Path.Combine(s.Game,"BLOOD2P.REZ"));
            Touch(Path.Combine(s.Game,"BLOOD2P2.REZ"));
            Touch(Path.Combine(s.Port,"blood2.local.ini"),"data_dir = "+s.Game.Replace('\\','/'));
            Is(Discovery.ConfigGame(s.Port)==s.Game,"read local installation hint");
            Touch(Path.Combine(tmp,"steamapps","libraryfolders.vdf"),"\"path\" \""+s.Game.Replace("\\","\\\\")+"\"");
            Is(Discovery.SteamLibraries(tmp).Last()==Path.Combine(s.Game,"steamapps","common"),"additional Steam library");
            var opts=new UserChoices {Paths=s,German=true,Mode=1,CheckUpdates=false,Expansion=true,LastChecked=321};
            string file=Path.Combine(tmp,"settings.json");opts.Save(file);opts.Save(file);
            var reload=UserChoices.Read(file);
            Is(reload.German && reload.Mode==1 && reload.Paths.Pack==s.Pack && reload.Expansion && !reload.CheckUpdates,"saved folder preferences");
            foreach(Edition edition in Enum.GetValues(typeof(Edition)))
            foreach(bool nm in new[]{false,true})
            {
                var x=Launch.Plan(s,edition,nm,2560,1440);
                bool classic=Launch.IsClassic(edition),hd=edition==Edition.HD;
                Is(!x.UseShellExecute && x.WorkingDirectory==(classic?s.Game:s.Port) &&
                   x.Arguments.Contains(classic?"BLOOD2NM.REZ":"--nightmares")==nm &&
                   x.Arguments.Contains("Akven-NM.REZ")==(hd && nm) &&
                   x.Arguments.Contains("Akven-OB2.REZ")==hd &&
                   x.Arguments.Contains(@"Custom\HD-MENU.REZ")== (edition==Edition.Classic) &&
                   (x.EnvironmentVariables["BLOOD2_USER_DIR"]==s.Profile)==hd,
                   "launch plan "+edition+(nm?" expansion":" base"));
            }
            s.Detail=s.Menu=true;
            var order=Launch.Plan(s,Edition.HD,true,1920,1080).Arguments;
            int last=-1;
            foreach(var k in s.Expected()){int at=order.IndexOf(k.Name,StringComparison.Ordinal);if(at<=last)throw new Exception("layer order");last=at;}
            Is(last>=0 && s.Expected().Count==5,"full overlay order");
            var bad=s.Copy();bad.Profile=bad.Game;
            Reject(()=>Launch.ValidateProfile(bad),"game folder cannot become HD profile");
            Reject(()=>Presets.Apply(s,3,120,true,true),"unknown profile untouched");
            Is(File.ReadAllText(prefs)=="version=bad","old settings preserved");
            s.Profile=Path.Combine(s.Output,"HD Profile");
            var save=Path.Combine(s.Profile,"saves","retail","keep.dat");Touch(save,"unrelated data");
            Presets.Apply(s,3,120,true,true);
            prefs=Path.Combine(s.Profile,"preferences.cfg");
            var original=File.ReadAllText(prefs);
            Is(original.Contains("antialiasing=3\n") && original.Contains("fps_limit=120\n") &&
               original.Contains("invert_y=1\n") && File.ReadAllText(Path.Combine(s.Profile,"controls.cfg")).Contains("bind=jump key 224"),"modern controls and High preset");
            Presets.Apply(s,1,60,false,false);
            var backup=Directory.GetFiles(Path.Combine(s.Profile,"Backups"),"preferences.cfg",SearchOption.AllDirectories).Single();
            Is(File.ReadAllText(backup)==original && File.ReadAllText(prefs).Contains("antialiasing=1\n") &&
                File.ReadAllText(prefs).Contains("invert_y=1\n") && File.ReadAllText(save)=="unrelated data","backup and save isolation");
            Is(Presets.Patch(original,2,false,false,90).Contains("antialiasing=2\n"),"balanced preset");
            string newer=Updates.Parse("{\"tag_name\":\"v2.1.0\"}");
            Is(newer.Contains("2.1.0"),"opt-in update parser");
            Reject(()=>Updates.Parse("{\"tag_name\":\"file:///bad\"}"),"update metadata is not executable");
            Reject(()=>MenuArt.Convert(new byte[129]),"truncated PCX");
            Reject(()=>new Geometry(new byte[24]),"invalid DAT header");
            Is(Geometry.Pan("8 -4",4).Trim()=="2 -1","texture scrolling rate");
            string fake=Path.Combine(s.Output,Known.Base.Name);
            Touch(fake,"personal data");
            Reject(()=>new Installer(s,null,CancellationToken.None).Run(false,false),"never overwrite a conflicting archive");
            Is(File.ReadAllText(fake)=="personal data","archive remains untouched");
            var wrong=s.Copy();wrong.Output=Path.Combine(tmp,"new");
            Reject(()=>new Installer(wrong,null,CancellationToken.None).Run(false,false),"reject bogus inputs");
            Is(!Directory.Exists(wrong.Output),"reject before writing");
            try{new Installer(s,null,new CancellationToken(true)).Run(false,false);throw new Exception("no cancellation");}
            catch(OperationCanceledException){Is(true,"cancellation");}
            string rez=Path.Combine(tmp,"fixture.rez");
            using(var stream=new FileStream(rez,FileMode.CreateNew,FileAccess.Write))
            using(var w=new BinaryWriter(stream))
            {
                new RezWriter(w).Write(new List<Part>{new Part("screens/sample.pcx",()=>new byte[]{1,2,3})},delegate{});
            }
            using(var f=Util.Open(rez))Is(new Index(f).Files["screens/sample.pcx"].Read().SequenceEqual(new byte[]{1,2,3}),"REZ round trip");
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream))
                Reject(()=>new RezWriter(w).Write(new List<Part>{new Part("test.dll",()=>new byte[1])},delegate{}),"reject executable resources");
        }
        static void ReferenceTests(string tmp)
        {
            var k=ClassicProfile.Keys.Split(' ').Select(key=>key.Split('=')[1])
                .Concat(new[]{"Axis1","Axis2","Fire","AltFire","PrevWeapon","NextWeapon"});
            var ini="\"Player\" \"local fixture\"\r\n\"RunLock\" \"1\"\r\n\"InputRate\" \"30\"\r\n"+
                String.Join("\r\n",k.Select((key,index)=>"AddAction "+key+" "+index))+
                "\r\nenabledevice \"##keyboard\"\r\nenabledevice \"##mouse\"\r\nModelAdd 10 10 10\r\nMod\r\n";
            var edited=ClassicProfile.Autoexec(ini,true,2560,1440);
            Is(edited.Contains("\"Player\" \"local fixture\"") && edited.Contains("\"InputRate\" \"16.000000\"") &&
                edited.Contains("\"ScreenWidth\" \"2560\"") && edited.Contains("\"RunLock\" \"0\""),"classic profile preserves unrelated settings");
            Is(edited.Contains("\"Taste 0\"") && edited.Contains("\"Taste 1\"") && edited.Contains("\"Rad\"") &&
                edited.Contains("\"##Y-axis\" 0.004625") && edited.Contains("\"MouseInvertYAxis\" \"1.000000\""),"German DirectInput names and mouse axes");
            Is(edited.Contains("ModelDirAdd 0.000000") && edited.Split('\n').Count(l=>l.StartsWith("rangebind "))==46,
                "complete classic bindings and truncated footer repair");
            Is(edited==ClassicProfile.Autoexec(edited,true,2560,1440),"classic reapply is stable");
            var english=ClassicProfile.Autoexec(edited,false,1920,1080);
            Is(english.Contains("\"Button 0\"") && english.Contains("\"Wheel\"") && !english.Contains("Taste") &&
                english.Contains("\"ScreenHeight\" \"1080\""),"English mouse names and alternate display");
            Reject(()=>ClassicProfile.Autoexec("broken",false,2560,1440),"reject unrecognized autoexec");
            Reject(()=>ClassicProfile.Autoexec("\"InputRate\" \"18\"\n"+ini,false,2560,1440),"reject duplicate classic options");
            string cfg="Version = 0x287\n[Glide]\nResolution = keep\n";
            foreach(var group in ClassicProfile.WrapperValues(false,2560,1440).Keys.GroupBy(key=>key.Split('.')[0]))
                cfg+="["+group.Key+"]\n"+String.Join("\n",group.Select(key=>key.Split('.')[1]+" = fixture"))+"\n";
            var normal=ClassicProfile.Wrapper(cfg,false,2560,1440);
            var extreme=ClassicProfile.Wrapper(normal,true,2560,1440);
            Is(normal.Contains("Filtering = 16") && normal.Contains("Antialiasing = 8x") && normal.Contains("FPSLimit = 60") &&
                normal.Contains("Resolution = keep") && normal.Contains("OutputAPI = d3d12_fl11_0"),"DirectX settings preserve Glide");
            Is(extreme.Contains("Resolution = 2x") && extreme.Contains("Antialiasing = off") &&
                ClassicProfile.Wrapper(extreme,false,2560,1440)==normal,"supersampling and rollback");
            Reject(()=>ClassicProfile.Wrapper(cfg.Replace("0x287","0x100"),false,2560,1440),"reject other wrapper format");
            Reject(()=>ClassicProfile.Wrapper(cfg.Replace("Filtering = fixture",""),false,2560,1440),"reject incomplete wrapper");
            var de=Presets.Reference(null,2560,1440,true);
            Is(de.Contains("sensitivity=150\n") && de.Contains("resolution_width=2560\n") &&
                de.Contains("fps_limit=120\n") && de.Contains("language=de\n") && de.Contains("vsync=0\n") &&
                de.Contains("invert_y=1\n") && de.Contains("antialiasing=3\n"),"OpenBlood2 Windows 11 preset");
            var en=Presets.Reference(de.Replace("vr_turn=45","vr_turn=30"),1280,720,false);
            Is(en.Contains("vr_turn=30\n") && en.Contains("language=en\n") && en.Contains("resolution_height=720\n"),
                "preserve unrelated VR settings");
            var opt=Sample(Path.Combine(tmp,"test-profile"));
            Touch(Path.Combine(opt.Port,"blood2.exe"),"invalid");
            Touch(Path.Combine(opt.Port,"BUILD.txt"));
            Reject(()=>Presets.ApplyReference(opt,false,true,2560,1440),"reject unverified port before writing");
            Is(!Directory.Exists(opt.Profile),"unverified target untouched");
            var setup=new ClassicSetup(opt,"",false,true,false,2560,1440);
            Reject(()=>setup.Apply(delegate{},CancellationToken.None),"classic changes require successful preflight");
        }
        static void Integration(string tmp,string game,string port,string pack,string existing)
        {
            var s=new Settings { Game=game,Port=port,Pack=pack,Output=existing,
                Profile=Discovery.ProfileFor(existing),ExtraMaps=true,Detail=true,Menu=true };
            var readOnly=new Installer(s,null,CancellationToken.None);
            readOnly.Run(true,false);
            Is(readOnly.Reused==5 && readOnly.Required==0,"full preflight and local archives");
            var same=new Installer(s,null,CancellationToken.None);
            same.Run(false,false);Is(same.Reused==5 && same.Created==0,"idempotent five-file build");
            foreach(Edition edition in Enum.GetValues(typeof(Edition)))
            foreach(bool nm in new[]{false,true}) {
                Launch.Check(s,edition,nm,delegate{},CancellationToken.None);
                Is(true,"verified targets "+edition+(nm?" expansion":" base"));
            }
            var detected=Discovery.Detect(AppDomain.CurrentDomain.BaseDirectory);
            Is(Util.Same(detected.Port,port) && Util.Same(detected.Game,game) && Util.Same(detected.Pack,pack) &&
                Directory.Exists(detected.Profile),"installed Steam and existing profile detection");
            // Interrupted commits and cancelled builds use a private synthetic destination.
            s.Output=Path.Combine(tmp,"clean");s.Profile=Path.Combine(s.Output,"Profil");
            var fail=new Installer(s,null,CancellationToken.None);
            fail.BeforeCommit=delegate{throw new IOException("injected");};
            Reject(()=>fail.Run(false,false),"failure before publishing");
            Is(!Directory.EnumerateFileSystemEntries(s.Output).Any(),"partial files cleaned");
            var saved=Path.Combine(s.Output,".ob2-"+Guid.NewGuid().ToString("N")+"-"+Known.MenuOut.Name+".partial");
            File.Copy(Path.Combine(existing,Known.MenuOut.Name),saved);
            s.ExtraMaps=false;
            var baseOnly=new Installer(s,null,CancellationToken.None);
            baseOnly.Run(false,false);
            Is(baseOnly.Created==3 && baseOnly.Recovered==1 && !File.Exists(Path.Combine(s.Output,Known.Nightmares.Name)),"retail only and interrupted archive recovery");
            s.ExtraMaps=true;
            var upgrade=new Installer(s,null,CancellationToken.None);
            upgrade.Run(false,false);
            Is(upgrade.Created==2 && upgrade.Reused==3,"add expansion without replacing base");
            // Simulate a repack that changes only the 126-byte REZ title.
            string repack=Path.Combine(tmp,Known.Stock[2].Name);
            File.Copy(Path.Combine(game,Known.Stock[2].Name),repack);
            using(var w=new FileStream(repack,FileMode.Open,FileAccess.Write)){w.Position=22;w.WriteByte(42);}
            int pos;
            using(var f=Util.Open(repack)){
                var idx=new Index(f);idx.CheckEquivalent(Known.Stock[2],delegate{});
                pos=idx.Ordered.First(k=>k.Name.EndsWith(".dtx",StringComparison.Ordinal)).Pos;
            }
            Is(true,"edition with changed metadata");
            using(var w=new FileStream(repack,FileMode.Open,FileAccess.ReadWrite)){
                w.Position=pos;int b=w.ReadByte();w.Position=pos;w.WriteByte((byte)(b^1));}
            using(var f=Util.Open(repack))Reject(()=>new Index(f).CheckEquivalent(Known.Stock[2],delegate{}),"edition with changed content");
        }
        [STAThread]
        public static int Main(string[] args)
        {
            string root=Path.Combine(Path.GetTempPath(),"OB2-fixture-"+Guid.NewGuid().ToString("N"));
            Util.SafeFolder(root);Directory.CreateDirectory(root);
            try
            {
                Synthetic(root);
                ReferenceTests(root);
                if(args.Length==5 && args[0]=="--local")Integration(root,args[1],args[2],args[3],args[4]);
                else if(args.Length>0)throw new Exception("Expected --local GAME PORT PACK EXISTING");
                Console.WriteLine(passed+" checks passed.");return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
            finally
            {
                // A fresh test-owned directory. Never traverse reparse points.
                Clean(root);
            }
        }
        static void Clean(string dir)
        {
            Util.SafeFolder(dir);
            foreach(string d in Directory.EnumerateDirectories(dir))Clean(d);
            foreach(string p in Directory.EnumerateFiles(dir))File.Delete(p);
            Directory.Delete(dir,false);
        }
    }
}
