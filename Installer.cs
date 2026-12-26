// Read-only compatibility checks and staged, non-destructive installation.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Text;

namespace BloodHD
{
    internal sealed class Settings
    {
        public string Game="", Pack="", Port="", Output="", Profile="";
        public bool ExtraMaps, Menu, Detail;
        public Settings Copy() { return (Settings)MemberwiseClone(); }
        public List<Fingerprint> Expected()
        {
            var r=new List<Fingerprint>{Known.Base};
            if(ExtraMaps)r.Add(Known.Nightmares);
            if(Detail)r.Add(Known.Detail);
            if(Detail && ExtraMaps)r.Add(Known.DetailNM);
            if(Menu)r.Add(Known.MenuOut);
            return r;
        }
    }

    internal sealed class Installer
    {
        readonly Settings config;
        readonly Action<int,string> message;
        readonly CancellationToken cancel;
        readonly List<FileStream> open=new List<FileStream>();
        readonly List<string> pending=new List<string>();
        public int Created, Reused, Recovered;
        public long Required;
        public bool Equivalent;
        public Action<string> BeforeCommit { get; set; }
        public Installer(Settings options, Action<int,string> report, CancellationToken token)
        {
            config=options.Copy();
            message=report??delegate{};
            cancel=token;
        }
        void Tick() { cancel.ThrowIfCancellationRequested(); }
        void Note(int percent,string line) { Tick();message(percent,line); }
        Action<long> During(int start,int span,Fingerprint f,string prefix)
        {
            int last=-1;
            return n=>{
                Tick();
                int pct=start+(int)Math.Min(span,n*span/Math.Max(f.Size,1));
                if(pct!=last) {last=pct;message(pct,prefix+f.Name);}
            };
        }
        Index Input(string dir,Fingerprint item,int start,int span)
        {
            Note(start,Util.T("Prüfe ","Checking ")+item.Name);
            FileStream f=Util.Open(Path.Combine(dir,item.Name));
            open.Add(f);
            Util.Check(f.Length>=168 && f.Length<=Math.Max((long)item.Size*2,16*Util.MiB),
                item.Name+Util.T(" hat eine unerwartete Größe. Archiv und Version prüfen."," has an unexpected size. Check the extraction and release."));
            bool same=f.Length==item.Size && Util.Hash(f,During(start,span,item,Util.T("Prüfe ","Checking ")))==item.Sha;
            Util.Check(same || item.Data!=null,item.Name+Util.T(" passt nicht zu Akven 1.4. Den Ordner mit den entpackten REZ-Dateien wählen.",
                " does not match Akven 1.4. Select the folder with the extracted REZ files."));
            var idx=new Index(f);
            if(!same)
            {
                Note(start+span,Util.T("Vergleiche Spielressourcen in ","Comparing game resources in ")+item.Name);
                idx.CheckEquivalent(item,Tick);
                Equivalent=true;
            }
            if(item==Known.Textures)
                Util.Check(idx.Duplicates.Count==2 && idx.Duplicates.Contains("textures/reds/mural4b.dtx") &&
                    idx.Duplicates.Contains("textures/reds/mural4.dtx"),"Unexpected HD-TEX duplicates");
            else if(item==Known.Skins)
                Util.Check(idx.Duplicates.SequenceEqual(new[]{"skins_ao/worldobjects_ao/picture08.dtx"}),"Unexpected HD-SKINS duplicates");
            else Util.Check(idx.Duplicates.Count==0,"Duplicate resource in "+item.Name);
            return idx;
        }
        public static void CheckFile(string path,Fingerprint item,Action<long> progress=null)
        {
            Util.Check((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,
                Util.T("Verknüpfte Archivdatei. ","Linked archive. ")+item.Name);
            using(var f=Util.Open(path))
            {
                item.Verify(f,progress);
                var index=new Index(f);
                Util.Check(index.Files.Count==item.Count && index.Duplicates.Count==0,"Directory mismatch "+item.Name);
            }
        }
        static void Space(string output, long bytes)
        {
            var root=Path.GetPathRoot(output);
            Util.Check(root.Length==3 && !root.StartsWith("\\",StringComparison.Ordinal),
                Util.T("Lokales Laufwerk mit Laufwerksbuchstaben wählen.","Select a local drive with a drive letter."));
            var drive=new DriveInfo(root);
            Util.Check(drive.IsReady && drive.AvailableFreeSpace>=bytes+8*Util.MiB,
                Util.T("Zu wenig Speicher. Benötigt werden ","Insufficient space. Required ")+
                ((bytes+9*Util.MiB-1)/Util.MiB).ToString(Util.Inv)+" MiB.");
        }
        public void Run(bool checkOnly, bool verifyOnly)
        {
            string target=Util.Full(config.Output);
            Util.SafeFolder(target);
            Util.Check(!File.Exists(target) && target.Length>Path.GetPathRoot(target).Length,
                Util.T("Eigenen HD-Unterordner auswählen.","Choose a dedicated HD subfolder."));
            foreach(string original in new[]{config.Game,config.Pack,config.Port,config.Profile})
                if(!String.IsNullOrWhiteSpace(original))
                    Util.Check(!Util.Same(target,original),Util.T("Ausgabe, Spiel, Profil und Modordner trennen.","Use a separate output folder."));
            var expected=config.Expected();
            var missing=new List<Fingerprint>();
            var ready=new Dictionary<Fingerprint,string>();
            int i=0;
            foreach(var item in expected)
            {
                string dest=Path.Combine(target,item.Name);
                int start=(verifyOnly?90:18)*i++/expected.Count;
                Note(start,Util.T("Suche ","Looking for ")+item.Name);
                Util.Check(!Directory.Exists(dest),item.Name+Util.T(" ist ein Ordner."," is a directory."));
                if(File.Exists(dest))
                {
                    try { CheckFile(dest,item,During(start,(verifyOnly?90:18)/expected.Count,item,Util.T("Prüfe ","Checking "))); }
                    catch(InvalidDataException ex)
                    {
                        throw new InvalidDataException(item.Name+Util.T(" im Zielordner weicht ab. Die Datei bleibt erhalten. Einen anderen HD-Ordner wählen.",
                            " differs in the destination. It will be kept. Choose another HD folder."),ex);
                    }
                    Reused++;continue;
                }
                Util.Check(!verifyOnly,Util.T("Fehlendes Archiv. ","Missing archive. ")+dest);
                // A validated file from a power loss can be promoted. Invalid
                // fragments are left untouched and will never be mounted.
                var resume=Directory.Exists(target)?Directory.EnumerateFiles(target,".ob2-*-"+item.Name+".partial").Take(32):Enumerable.Empty<string>();
                foreach(string file in resume)
                {
                    Guid id;
                    string leaf=Path.GetFileName(file);
                    if (leaf.Length!=5+32+1+item.Name.Length+8 || !Guid.TryParseExact(leaf.Substring(5,32),"N",out id) ||
                        !leaf.EndsWith("-"+item.Name+".partial",StringComparison.Ordinal))continue;
                    try {CheckFile(file,item,n=>Tick()); ready.Add(item,file);break;}
                    catch(InvalidDataException) {}
                    catch(IOException) {}
                }
                if(!ready.ContainsKey(item))missing.Add(item);
            }
            Required=missing.Sum(e=>(long)e.Size);
            if(verifyOnly || (missing.Count==0 && ready.Count==0 && !checkOnly))
            {
                Note(100,Util.T("Alle gewählten HD-Archive sind vollständig und geprüft.","All selected HD archives are complete and verified."));return;
            }
            if(Required>0)Space(target,Required);
            try
            {
                var files=new Dictionary<Fingerprint,List<Part>>();
                if(checkOnly || missing.Any(x=>x!=Known.MenuOut))
                {
                    var games=new List<Index>();
                    for(int j=0;j<(config.ExtraMaps?4:3);j++)games.Add(Input(config.Game,Known.Stock[j],18+j*2,2));
                    var tex=Input(config.Pack,Known.Textures,26,8);
                    var skins=Input(config.Pack,Known.Skins,34,6);
                    int n=config.ExtraMaps?41:34;
                    var converter=new Converter(games,tex,skins,config.Detail,k=>{
                        Note(40+k*12/n,k==0?Util.T("Texturen und Skins","Textures and skins"):
                           Util.T("Karten ","Maps ")+k+" / "+n);
                    });
                    converter.Plan();
                    files=converter.Files;
                }
                if(config.Menu && (checkOnly || missing.Contains(Known.MenuOut)))
                    files.Add(Known.MenuOut,MenuArt.Plan(Input(config.Pack,Known.Menu,52,2)));
                if(checkOnly)
                {
                    Note(100,Util.T("Prüfung abgeschlossen. Neu zu erstellen ","Checks complete. New output ")+
                        ((Required+Util.MiB-1)/Util.MiB)+" MiB · "+Reused+Util.T(" vorhanden"," reusable"));return;
                }
                Tick();Directory.CreateDirectory(target);
                Util.SafeFolder(target);
                if(Required>0)Space(target,Required);
                long done=0;
                foreach(var f in missing)
                {
                    string tmp=Path.Combine(target,".ob2-"+Guid.NewGuid().ToString("N")+"-"+f.Name+".partial");
                    int before=54+(int)(done*42/Required), after=54+(int)((done+f.Size)*42/Required),mid=(before+after)/2;
                    Note(before,Util.T("Erstelle ","Building ")+f.Name);
                    using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536))
                    {
                        pending.Add(tmp);
                        using(var writer=new BinaryWriter(stream,Encoding.ASCII,true))
                        {
                            var progress=During(before,mid-before,f,Util.T("Erstelle ","Building "));
                            new RezWriter(writer).Write(files[f],pos=>progress(pos));
                        }
                        stream.Flush(true);
                    }
                    CheckFile(tmp,f,During(mid,after-mid,f,Util.T("Prüfe ","Verifying ")));
                    ready.Add(f,tmp);done+=f.Size;
                }
                Note(97,Util.T("Übernehme geprüfte Archive","Activating verified archives"));
                if(BeforeCommit!=null)BeforeCommit(target);
                Tick(); Util.SafeFolder(target);
                // Same-volume, no-replace renames. A partial set after power loss
                // is safe to retry. Completed archives are always verified first.
                foreach(var f in expected)
                {
                    string path;
                    if(!ready.TryGetValue(f,out path))continue;
                    if(!pending.Contains(path)) { CheckFile(path,f); Recovered++; }
                    File.Move(path,Path.Combine(target,f.Name));
                    pending.Remove(path);Created++;
                }
                message(100,Util.T("Fertig. Neu ","Ready. Created ")+Created+Util.T(" · Wiederverwendet "," · Reused ")+Reused);
            }
            finally
            {
                foreach(var f in open)f.Dispose();
                foreach(string p in pending)
                {
                    try{Util.SafeFolder(target);if(File.Exists(p) && (File.GetAttributes(p)&FileAttributes.ReparsePoint)==0)File.Delete(p);}
                    catch(IOException){} catch(UnauthorizedAccessException){}
                }
            }
        }
    }
}
