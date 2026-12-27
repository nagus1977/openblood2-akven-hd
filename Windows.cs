// Path discovery and compilation of launch arguments. No shell is involved.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace BloodHD
{
    internal static class Discovery
    {
        public static string Combine(string folder,string name) { return String.IsNullOrWhiteSpace(folder)?"":Path.Combine(folder,name); }
        public static bool Has(string folder,params string[] files)
        {
            return !String.IsNullOrWhiteSpace(folder) && files.All(f=>File.Exists(Path.Combine(folder,f)));
        }
        public static bool Game(string folder) { return Has(folder,"BLOOD2.REZ","BLOOD2P.REZ","BLOOD2P2.REZ"); }
        public static bool Port(string folder) { return Has(folder,"blood2.exe","BUILD.txt") && !Has(folder,"Client.exe"); }
        public static bool Pack(string folder) { return Has(folder,"HD-TEX.REZ","HD-SKINS.REZ"); }
        public static IEnumerable<string> SteamLibraries(string steam)
        {
            if(String.IsNullOrWhiteSpace(steam)) yield break;
            yield return Path.Combine(steam,"steamapps","common");
            var list=Path.Combine(steam,"steamapps","libraryfolders.vdf");
            if(!File.Exists(list) || new FileInfo(list).Length>4*Util.MiB) yield break;
            foreach(string line in File.ReadLines(list))
            {
                var m=Regex.Match(line,"^\\s*\"(?:path|[0-9]+)\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase);
                if(!m.Success)continue;
                string path=m.Groups[1].Value.Replace(@"\\",@"\");
                if(Local(path))yield return Path.Combine(path,"steamapps","common");
            }
        }
        public static bool Local(string path)
        {
            return !String.IsNullOrWhiteSpace(path) && Regex.IsMatch(path,@"^[a-zA-Z]:[\\/]");
        }
        static string ReadReg(string path,string valueName)
        {
            try { return Registry.GetValue(path,valueName,"") as string; } catch(Exception) { return ""; }
        }
        static IEnumerable<string> GogGames()
        {
            var list=new List<string>();
            foreach(string parent in new[]{@"SOFTWARE\WOW6432Node\GOG.com\Games",@"SOFTWARE\GOG.com\Games"})
            {
                try
                {
                    using(var root=Registry.LocalMachine.OpenSubKey(parent))
                    {
                        if(root==null)continue;
                        foreach(var key in root.GetSubKeyNames())
                        using(var game=root.OpenSubKey(key))
                        {
                            if(game==null)continue;
                            string name=game.GetValue("gameName","") as string, folder=game.GetValue("path","") as string;
                            if(Local(folder) && Regex.IsMatch(name??"","blood[ _-]*(ii|2)",RegexOptions.IgnoreCase))list.Add(folder);
                        }
                    }
                }
                catch(Exception) { /* A manual path is always available. */ }
            }
            return list;
        }
        public static string ConfigGame(string port)
        {
            string file=Combine(port,"blood2.local.ini");
            if (!File.Exists(file) || new FileInfo(file).Length>1048576)return "";
            foreach(string line in File.ReadLines(file))
            {
                var match=Regex.Match(line,@"^\s*data_dir\s*=\s*(.+?)\s*$",RegexOptions.IgnoreCase);
                if(!match.Success)continue;
                var folder=match.Groups[1].Value.Trim('"');
                if(!Path.IsPathRooted(folder))folder=Path.GetFullPath(Path.Combine(port,folder));
                if(Local(folder) && Game(folder))return Util.Full(folder);
            }
            return "";
        }
        public static string PackFor(string game,string location)
        {
            foreach(string candidate in new[]{Combine(game,"Custom"),location,Combine(location,"Custom"),
                Combine(location,"Akven"),Combine(location,"Akven 1.4"),Combine(location,"HD")})
                if(Pack(candidate))return candidate;
            return Combine(game,"Custom");
        }
        public static string ProfileFor(string output)
        {
            string de=Combine(output,"Profil"),en=Combine(output,"Profile");
            if(Directory.Exists(de) && Directory.Exists(en))return "";
            if(Directory.Exists(en))return en;
            return de;
        }
        public static Settings Detect(string location)
        {
            var s=new Settings();
            var common=new List<string>();
            var ports=new List<string>{location,Combine(location,"OpenBlood2")};
            var games=new List<string>{location,Combine(location,"Blood II")};
            string apps=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var steam=new List<string>{
                ReadReg(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath"),
                ReadReg(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath"),
                Combine(apps,"Steam")};
            foreach(var drive in DriveInfo.GetDrives())
            {
                if(drive.DriveType!=DriveType.Fixed || !drive.IsReady)continue;
                string d=drive.RootDirectory.FullName;
                steam.Add(Combine(d,"Steam"));steam.Add(Combine(d,"SteamLibrary"));
                foreach(string root in new[]{@"Games",@"GOG Games",@"GOG Galaxy\Games",@"Program Files (x86)\GOG Galaxy\Games"})
                    common.Add(Combine(d,root));
            }
            foreach(string path in steam.Where(Local).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try { common.AddRange(SteamLibraries(path)); } catch(IOException){} catch(UnauthorizedAccessException){}
            }
            games.AddRange(GogGames());
            foreach(string folder in common.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                ports.Add(Combine(folder,"OpenBlood2"));
                foreach(string name in new[]{"Blood II","Blood 2","Blood II - The Chosen","Blood 2 The Chosen",
                    "Blood II The Chosen","Blood II The Chosen + Expansion","Blood 2 - The Chosen"})
                    games.Add(Combine(folder,name));
            }
            foreach(var f in games.Where(Game))
            {
                ports.Add(Combine(f,"OpenBlood2"));
                var parent=Directory.GetParent(f);
                if(parent!=null)ports.Add(Combine(parent.FullName,"OpenBlood2"));
            }
            s.Port=ports.FirstOrDefault(Port)??"";
            string specified=ConfigGame(s.Port);
            s.Game=specified.Length>0?specified:games.FirstOrDefault(Game)??"";
            s.Pack=PackFor(s.Game,location);
            s.Output=Combine(s.Port,"HD");
            if(!Has(s.Output,Known.Base.Name))
                foreach(string guess in new[]{location,Combine(location,"OpenBlood2-HD"),Combine(location,"HD"),Combine(s.Port,"OpenBlood2-HD")})
                    if(Has(guess,Known.Base.Name)) { s.Output=guess;break; }
            s.Profile=ProfileFor(s.Output);
            s.ExtraMaps=Has(s.Game,"BLOOD2NM.REZ");
            s.Menu=Has(s.Output,Known.MenuOut.Name);
            s.Detail=Has(s.Output,Known.Detail.Name);
            return s;
        }
    }

    internal enum Edition { HD, Stock, Classic, ClassicStock }
    internal static class Launch
    {
        public const string PortSha="19ac6e1121e8d1569442a198c5bc76ca18e2b4679b6bad7860840e2eef5c1700";
        public const string ClassicSha="a0ce2a08ee22d5c3cc0aec77d3d1eca985c01f55805d0d6a44160d3bb34f0e14";
        public const string WideSha="cb91cab5cfedefbcd3154504d97d76c2a9ca3220001529c0dce1e76835438da5";
        public const string WideNmSha="fbbb282daf808520c27d9fe867f9c95b204eb65df401fc83ad822eb04bf71d6a";
        static string Quote(string path)
        {
            string p=LocalFolder.FullDrivePath(path);
            Util.Check(p.IndexOfAny(new[]{'"','\r','\n','\0'})<0,"Local folder required");
            return "\""+p+(p.EndsWith("\\",StringComparison.Ordinal)?"\\":"")+"\"";
        }
        internal static LocalFolder ValidateProfile(Settings s)
        {
            Util.Check(!String.IsNullOrEmpty(s.Profile),
                Util.T("Profil und Profile gefunden. Bitte den gewünschten Ordner wählen.","Both Profil and Profile exist. Choose your profile."));
            var profile=new LocalFolder(s.Profile);
            Util.Check(!Util.Same(profile.Root,s.Output) && !Util.Same(profile.Root,s.Game) && !Util.Same(profile.Root,s.Port) &&
                !Util.Same(profile.Root,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"OpenBlood2","Blood2")),
                Util.T("Einen separaten Ordner für das HD-Profil wählen.","Choose a separate HD profile folder."));
            return profile;
        }
        public static bool IsClassic(Edition mode){return mode==Edition.Classic || mode==Edition.ClassicStock;}
        public static ProcessStartInfo Plan(Settings s,Edition mode,bool nightmare,int width,int height)
        {
            bool classic=IsClassic(mode);
            string folder=LocalFolder.FullDrivePath(classic?s.Game:s.Port);
            var psi=new ProcessStartInfo { UseShellExecute=false, WorkingDirectory=folder,
                FileName=Path.Combine(folder,classic?"Client.exe":"blood2.exe") };
            psi.EnvironmentVariables.Remove("BLOOD2_USER_DIR");
            if(classic)
            {
                Util.Check(width>=640 && height>=480 && width<=16384 && height<=16384,"Screen size");
                psi.Arguments=@"-rez BLOOD2.REZ -rez BLOOD2P.REZ -rez BLOOD2P2.REZ -rez SOUND.REZ "+
                    (nightmare?"-rez BLOOD2NM.REZ ":"")+
                    (mode==Edition.Classic?@"-rez Custom\HD-MENU.REZ -rez Custom\HD-SKINS.REZ -rez Custom\HD-TEX.REZ ":"")+
                    @"-rez Custom\WidescreenPatch"+
                    (nightmare?"Nm":"")+".REZ +multiplayer 0 +RenderDll d3d.ren +ScreenWidth "+width+
                    " +ScreenHeight "+height+" +ScreenDepth 16";
            }
            else
            {
                psi.Arguments="--data-dir "+Quote(s.Game)+(nightmare?" --nightmares":"");
                if(mode==Edition.HD)
                {
                    var output=new LocalFolder(s.Output);
                    var profile=ValidateProfile(s);
                    var needed=s.Copy();needed.ExtraMaps=nightmare;
                    psi.EnvironmentVariables["BLOOD2_USER_DIR"]=profile.Root;
                    foreach(var f in needed.Expected())psi.Arguments+=" --rez "+Quote(output.FilePath(f.Name));
                }
            }
            return psi;
        }
        public static bool Running()
        {
            foreach(string n in new[]{"blood2","client"})
            {
                var procs=Process.GetProcessesByName(n);
                foreach(var proc in procs)proc.Dispose();
                if(procs.Length>0)return true;
            }
            return false;
        }
        public static void Check(Settings s,Edition mode,bool nm,Action<int,string> report,System.Threading.CancellationToken token)
        {
            Util.Check(Discovery.Game(s.Game) && Discovery.Has(s.Game,"SOUND.REZ"),
                Util.T("Blood II 2.1 mit SOUND.REZ auswählen.","Select Blood II 2.1 including SOUND.REZ."));
            if(nm)Util.Check(Discovery.Has(s.Game,"BLOOD2NM.REZ"),Util.T("Die Erweiterung fehlt.","Expansion data is missing."));
            report(1,Util.T("Prüfe Spielversion","Checking game version"));
            if(IsClassic(mode))
            {
                string custom=Path.Combine(s.Game,"Custom");
                if(mode==Edition.Classic)foreach(var f in new[]{Known.Menu,Known.Textures,Known.Skins})
                {
                    using(var stream=Util.Open(Path.Combine(custom,f.Name)))f.Verify(stream,n=>token.ThrowIfCancellationRequested());
                }
                string wide=Path.Combine(custom,nm?"WidescreenPatchNm.REZ":"WidescreenPatch.REZ");
                Util.Check(Util.HashFile(wide)==(nm?WideNmSha:WideSha),
                    Util.T("Die geprüfte Breitbild-Version fehlt.","The tested widescreen patch is required."));
                Util.Check(Discovery.Has(s.Game,"d3d.ren","dgVoodoo.conf","DDraw.dll","D3DImm.dll") &&
                    Util.HashFile(Path.Combine(s.Game,"DDraw.dll"))==ClassicSetup.Draw &&
                    Util.HashFile(Path.Combine(s.Game,"D3DImm.dll"))==ClassicSetup.Imm &&
                    Util.HashFile(Path.Combine(s.Game,"d3d.ren"))==ClassicSetup.Renderer,
                    Util.T("Unter Windows 11 die lokalen Grafikdateien prüfen.","Check local graphics files on the Windows 11 tab."));
            }
            else
            {
                Util.Check(Discovery.Port(s.Port),Util.T("OpenBlood2-Ordner mit blood2.exe und BUILD.txt auswählen.",
                    "Select the OpenBlood2 folder containing blood2.exe and BUILD.txt."));
                if(mode==Edition.HD)
                {
                    ValidateProfile(s);
                    var needed=s.Copy();needed.ExtraMaps=nm;
                    new Installer(needed,report,token).Run(false,true);
                }
            }
            string exe=IsClassic(mode)?Path.Combine(s.Game,"Client.exe"):Path.Combine(s.Port,"blood2.exe");
            Util.Check(Util.HashFile(exe)==(IsClassic(mode)?ClassicSha:PortSha),
                Util.T("Unbekannte Programmversion. Nur die geprüften Windows-Builds starten.",
                       "Unknown executable. Only the tested Windows builds can launch."));
            token.ThrowIfCancellationRequested();
        }
        public static void Start(ProcessStartInfo info,bool classic)
        {
            Util.Check(!Running(), Util.T("Spiel zuerst beenden.","Close the game first."));
            using(var file=Util.Open(info.FileName))
            {
                Util.Check(Util.Hash(file,null)==(classic?ClassicSha:PortSha),"Executable changed");
                using(var process=Process.Start(info)) { Util.Check(process!=null,"Launch failed"); }
            }
        }
    }

    // A trusted folder selection permits individual children, never arbitrary relative paths.
    internal sealed class LocalFolder
    {
        internal readonly string Root;

        static InvalidDataException InvalidPath()
        {
            return new InvalidDataException(Util.T("Ungültiger lokaler Pfad.","Invalid local path."));
        }

        static void CheckName(string name)
        {
            if(String.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
               name.EndsWith(".",StringComparison.Ordinal) || name.EndsWith(" ",StringComparison.Ordinal))
                throw InvalidPath();
            // DOS device names also apply when followed by an extension.
            string stem=name.Split('.')[0].TrimEnd(' ');
            if(Regex.IsMatch(stem,@"\A(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[1-9¹²³])\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))throw InvalidPath();
        }

        // Check the original components before GetFullPath can collapse relative segments.
        internal static string FullDrivePath(string path)
        {
            if(!Discovery.Local(path))throw InvalidPath();
            string raw=path.Replace('/','\\').TrimEnd('\\');
            if(raw.Length<=3)throw InvalidPath();
            foreach(string part in raw.Substring(3).Split('\\'))CheckName(part);

            string full=Path.GetFullPath(raw);
            if(!full.StartsWith(raw.Substring(0,3),StringComparison.OrdinalIgnoreCase) || full.Length<=3)
                throw InvalidPath();
            return full;
        }

        internal LocalFolder(string folder)
        {
            Root=FullDrivePath(folder);
            Util.SafeFolder(Root);
        }

        string ChildPath(string name)
        {
            CheckName(name);
            string path=Path.GetFullPath(Path.Combine(Root,name));
            if(!path.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw InvalidPath();
            if(!String.Equals(Path.GetDirectoryName(path),Root,StringComparison.OrdinalIgnoreCase) ||
               !String.Equals(Path.GetFileName(path),name,StringComparison.OrdinalIgnoreCase))
                throw InvalidPath();
            return path;
        }

        internal LocalFolder Subfolder(string name)
        {
            return new LocalFolder(ChildPath(name));
        }

        internal void Create()
        {
            Util.SafeFolder(Root);
            Directory.CreateDirectory(Root);
            Util.SafeFolder(Root);
        }

        internal string FilePath(string name)
        {
            string path=ChildPath(name);
            Util.SafeFolder(Root);
            FileAttributes attributes;
            try { attributes=File.GetAttributes(path); }
            catch(FileNotFoundException) { return path; }
            catch(DirectoryNotFoundException) { return path; }
            if((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint))!=0)
                throw InvalidPath();
            return path;
        }
    }

    internal sealed class UserChoices
    {
        public Settings Paths = new Settings();
        public bool German=Util.German, CheckUpdates, Expansion;
        public int Mode;
        public long LastChecked;
        const string FileName="settings-v2.json";
        internal static LocalFolder Store
        {
            get
            {
                var parent=new LocalFolder(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
                return parent.Subfolder("OpenBlood2-HD");
            }
        }
        internal static UserChoices Read(LocalFolder store)
        {
            string file=store.FilePath(FileName);
            if(!File.Exists(file))return null;
            Util.Check(new FileInfo(file).Length<=65536,"Settings size");
            var c=new JavaScriptSerializer {MaxJsonLength=65536,RecursionLimit=6}.Deserialize<UserChoices>(File.ReadAllText(file));
            Util.Check(c!=null && c.Paths!=null && c.Mode>=0 && c.Mode<=3,"Settings");
            foreach(string path in new[]{c.Paths.Port,c.Paths.Game,c.Paths.Pack,c.Paths.Output,c.Paths.Profile})
                Util.Check(path!=null && (path=="" || Discovery.Local(path)),"Settings folder");
            return c;
        }
        internal void Save(LocalFolder store)
        {
            byte[] content=new UTF8Encoding(false,true).GetBytes(new JavaScriptSerializer().Serialize(this));
            Util.Check(content.Length<=65536,"Settings size");
            store.Create();
            string tempName=Guid.NewGuid().ToString("N")+".tmp";
            bool staged=false;
            try
            {
                using(var stream=new FileStream(store.FilePath(tempName),FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    staged=true;
                    stream.Write(content,0,content.Length);
                }
                string file=store.FilePath(FileName),temp=store.FilePath(tempName);
                if(File.Exists(file))File.Replace(temp,file,null);
                else File.Move(temp,file);
                staged=false;
            }
            finally { if(staged)File.Delete(store.FilePath(tempName)); }
        }
    }

    internal static class Updates
    {
        public const string ReleasePage="https://github.com/nagus1977/openblood2-akven-hd/releases/latest";
        public const string VersionText="2.0.0";
        public static string Parse(string json)
        {
            var release=new JavaScriptSerializer{MaxJsonLength=524288,RecursionLimit=32}.Deserialize<Dictionary<string,object>>(json);
            string tag=release["tag_name"] as string;
            Util.Check(tag!=null && Regex.IsMatch(tag,@"^v[0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6}$"),"Release tag");
            return new Version(tag.Substring(1)) > new Version(VersionText) ?
                Util.T("Neue Version verfügbar · ","Update available · ")+tag:Util.T("Version aktuell · ","Up to date · ")+VersionText;
        }
        public static string Query()
        {
            // Opt-in only. No local paths, hashes or hardware details leave the machine.
            var request=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/nagus1977/openblood2-akven-hd/releases/latest");
            request.UserAgent="OpenBlood2-HD/"+VersionText;
            request.AllowAutoRedirect=false;request.Timeout=7500;request.ReadWriteTimeout=7500;
            using(var response=(HttpWebResponse)request.GetResponse())
            using(var stream=response.GetResponseStream())
            using(var output=new MemoryStream())
            {
                Util.Check(response.StatusCode==HttpStatusCode.OK,"Release lookup");
                byte[] buffer=new byte[8192];
                int n;
                while((n=stream.Read(buffer,0,buffer.Length))>0)
                {
                    Util.Check(output.Length+n<=524288,"Release metadata too large");output.Write(buffer,0,n);
                }
                return Parse(Encoding.UTF8.GetString(output.ToArray()));
            }
        }
    }
}
