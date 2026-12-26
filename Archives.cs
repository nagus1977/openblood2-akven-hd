// OpenBlood2 HD 2.0.0. Independent data converter, MIT license.
// Only resource names and fingerprints are embedded. Game data stays local.
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading;

namespace BloodHD
{
    internal static class Util
    {
        public const int MiB = 1048576;
        public static readonly Encoding Latin = Encoding.GetEncoding(28591);
        public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static bool German = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
        public static string T(string de, string en) { return German ? de : en; }
        public static void Check(bool ok, string error) { if (!ok) throw new InvalidDataException(error); }
        public static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
        public static string Hash(byte[] bytes)
        {
            using (var h = SHA256.Create()) return Hex(h.ComputeHash(bytes));
        }
        public static string Hash(FileStream stream, Action<long> position)
        {
            stream.Position = 0;
            byte[] buf = new byte[MiB];
            using (var h = SHA256.Create())
            {
                int n;
                while ((n = stream.Read(buf, 0, buf.Length)) > 0) {
                    h.TransformBlock(buf, 0, n, null, 0);
                    if (position != null) position(stream.Position);
                }
                h.TransformFinalBlock(buf, 0, 0);
                return Hex(h.Hash);
            }
        }
        public static string HashFile(string name)
        {
            using (var s = Open(name)) return Hash(s, null);
        }
        public static FileStream Open(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(
                T("Datei fehlt. Ordner prüfen. ", "Missing file. Check the folder. ") + path);
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        }
        public static byte[] Read(FileStream f, long at, int n)
        {
            Check(n >= 0 && n <= 128 * MiB && at >= 0 && at + n <= f.Length, "REZ range");
            byte[] bytes = new byte[n];
            f.Position = at;
            int done = 0;
            while (done < n)
            {
                int count = f.Read(bytes, done, n - done);
                if (count < 1) throw new EndOfStreamException();
                done += count;
            }
            return bytes;
        }
        public static int U16(byte[] b, int p) { return BitConverter.ToUInt16(b, p); }
        public static int Int(byte[] b, int p) { return BitConverter.ToInt32(b, p); }
        public static void Put(byte[] b, int p, int value) { Buffer.BlockCopy(BitConverter.GetBytes(value), 0, b, p, 4); }
        public static void Short(byte[] b, int p, int value) { Buffer.BlockCopy(BitConverter.GetBytes(checked((ushort)value)), 0, b, p, 2); }
        public static string Key(string name)
        {
            var a = name.Replace('\\','/').ToCharArray();
            for (int i = 0; i < a.Length; ++i) if (a[i] >= 'A' && a[i] <= 'Z') a[i] = (char)(a[i] + 32);
            return new string(a);
        }
        public static string Full(string path)
        {
            Check(!String.IsNullOrWhiteSpace(path), T("Ordner auswählen.", "Select a folder."));
            var p = Path.GetFullPath(path.Trim());
            if (p.Length > Path.GetPathRoot(p).Length) p = p.TrimEnd('\\','/');
            return p;
        }
        public static bool Same(string a, string b) { return String.Equals(Full(a), Full(b), StringComparison.OrdinalIgnoreCase); }
        public static void SafeFolder(string path)
        {
            // Do not write through links or junctions, including parent components.
            var dir = new DirectoryInfo(Full(path));
            while (dir != null)
            {
                if (dir.Exists) Check((dir.Attributes & FileAttributes.ReparsePoint) == 0,
                    T("Umgeleiteter Zielordner. Anderen Ordner auswählen. ", "Linked output folder. Choose another location. ") + dir.FullName);
                dir = dir.Parent;
            }
        }
    }

    internal sealed class Fingerprint
    {
        public readonly string Name, Sha, Data;
        public readonly int Size, Count;
        public Fingerprint(string name, int size, string sha, int count = 0, string data = null)
        {
            Name = name; Size = size; Sha = sha; Count = count; Data = data;
        }
        public void Verify(FileStream f, Action<long> progress)
        {
            Util.Check(f.Length == Size && Util.Hash(f,progress) == Sha,
                Name + Util.T(" passt nicht. Version und entpackte Datei prüfen. Erwartet ",
                              " does not match. Check edition and extraction. Expected ") + Sha);
        }
    }

    internal static class Known
    {
        public static readonly Fingerprint[] Stock = {
            new Fingerprint("BLOOD2.REZ",267758913,"774f87fe0dc17ab51a5e0f0b2e520ecbac0b834d2dd2d4a7081f0bebf02f944c",4076,"759e348bcf5ea0a6724494d6cb843af6630da8e02a2f88cd76898eb1f51dabfe"),
            new Fingerprint("BLOOD2P.REZ",24133434,"4bc1449e0de606cc719e4f8354f0bd6c27ade84fd16f8c9892956d24fa32c53b",54,"9faad6aa2cc0194f3fb5394ed879148378d5de52401e332a43cf2d0c62b8ecc3"),
            new Fingerprint("BLOOD2P2.REZ",2337176,"16e75c9e096c17c5df8518cc5f7297cb494a1e6258ae22cba8c79a8aa69c19ba",4,"ac188e5cc1f26610e36037b65c5ebda564ae19ab5eea589d1e2507e7db105bb8"),
            new Fingerprint("BLOOD2NM.REZ",108939094,"1cea55af99bac88fed18bbcad0e10d01f0b420443980033c7cb899ef9b7429f8",445,"9ddfae4eb39f653804f2b00dae32bba32392ecfdf555db16adb727fd842cd4d2")
        };
        public static readonly Fingerprint Textures = new Fingerprint("HD-TEX.REZ",820120027,"905b5dc28aba0f1f0da95e62796363e3235abee7ac160775daea519b3d7dedf4");
        public static readonly Fingerprint Skins = new Fingerprint("HD-SKINS.REZ",529187760,"26bc4c864c7f3718bbc3276422c5e64be3de92ffac5ec7d8915b017e44deb307");
        public static readonly Fingerprint Menu = new Fingerprint("HD-MENU.REZ",64427906,"e8eaa03bfb7528eb6a83f7f4fb6d3de160fb41b419487c7507c640b4beb79054");
        public static readonly Fingerprint Base = new Fingerprint("Akven-OB2.REZ",1012252269,"84beeef14d298143275fcff24685f862bc47dcc68a5a8df0218efdfb3f86014a",3437);
        public static readonly Fingerprint Nightmares = new Fingerprint("Akven-NM.REZ",118456529,"7e880c221337c381d1ad8658c671ba3103dcea904ce6211054e45e5351d04c79",449);
        // Additional layers are optional. Never change the existing v1 archives.
        public static readonly Fingerprint MenuOut = new Fingerprint("Akven-Menu.REZ",8972401,"b366b921b74f09784128c5ef443af459d7fed895967a7ab23a94a509b3064c38",13);
        public static readonly Fingerprint Detail = new Fingerprint("Akven-Detail.REZ",63318884,"7039a7238c9869dca9d714747a5e165ce79c426b8afe5a7b15fa5bfa1f7d1b30",16);
        public static readonly Fingerprint DetailNM = new Fingerprint("Akven-Detail-NM.REZ",14517735,"36d18bedf636654d66390e7aa93548c12bdaf1706bdd011de9d2088d2c3e46b2",3);
    }

    internal sealed class Entry
    {
        public FileStream Stream;
        public string Name;
        public int Pos, Size;
        public byte[] Read() { return Util.Read(Stream, Pos, Size); }
        public byte[] Head(int n) { return Util.Read(Stream, Pos, Math.Min(Size, n)); }
    }

    // Resource names remain in memory. An archive can never select a host path.
    internal sealed class Index
    {
        public readonly Dictionary<string,Entry> Files = new Dictionary<string,Entry>(StringComparer.Ordinal);
        public readonly List<Entry> Ordered = new List<Entry>();
        public readonly List<string> Duplicates = new List<string>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly FileStream data;
        int meta;
        public Index(FileStream f)
        {
            data = f;
            byte[] h = Util.Read(f, 0, 168);
            Util.Check(Util.Int(h,127) == 1, "REZ v1");
            DirectoryAt(Util.Int(h,131),Util.Int(h,135),"",0);
        }
        static string ReadName(byte[] b, ref int p)
        {
            int q = Array.IndexOf(b,(byte)0,p,Math.Min(4096,b.Length-p));
            Util.Check(q >= p, "Invalid REZ name");
            string name = Util.Latin.GetString(b,p,q-p);
            p = q+1;
            return name;
        }
        void DirectoryAt(int at, int size, string prefix, int depth)
        {
            if (size == 0) return;
            Util.Check(at >= 168 && size > 0 && size <= 10 * Util.MiB && depth < 64 &&
                prefix.Length <= 1024 && seen.Add(at) && (meta += size) <= 32*Util.MiB, "Invalid REZ directory");
            byte[] b = Util.Read(data, at, size);
            int p = 0;
            while (p < size)
            {
                int kind = Util.Int(b,p), pos = Util.Int(b,p+4), count = Util.Int(b,p+8);
                p += 16;
                Util.Check((kind == 0 || kind == 1) && count >= 0 && pos >= 0 && (long)pos+count <= data.Length &&
                    (count == 0 || pos >= 168), "Invalid REZ entry");
                if (kind == 1)
                {
                    DirectoryAt(pos,count,prefix+ReadName(b,ref p)+"/",depth+1);
                    continue;
                }
                string ext = new string(Util.Latin.GetString(b,p+4,4).Replace("\0","").Reverse().ToArray());
                int keys = Util.Int(b,p+8);
                p += 12;
                string leaf = ReadName(b,ref p);
                ReadName(b,ref p);
                Util.Check(keys >= 0 && keys < 4096, "Invalid REZ key count");
                p += keys*4;
                string key = Util.Key(prefix+leaf+(ext.Length == 0 ? "" : "."+ext));
                Util.Check(Ordered.Count + Duplicates.Count < 100000, "Too many REZ entries");
                if (Files.ContainsKey(key)) { Duplicates.Add(key); continue; }
                var e = new Entry { Name=key, Stream=data, Pos=pos, Size=count };
                Files.Add(key,e);
                Ordered.Add(e);
            }
            Util.Check(p == size,"Directory length");
        }

        // Some editions differ only in metadata or unrelated resources. Require
        // every DAT, SPR and DTX byte, and key, to match the supported release.
        public void CheckEquivalent(Fingerprint source, Action tick)
        {
            var inputs = Ordered.Where(e=>Regex.IsMatch(e.Name,@"\.(dat|spr|dtx)$")).OrderBy(e=>e.Name,StringComparer.Ordinal).ToList();
            var reason = source.Name + Util.T(" enthält abweichende Spieldaten. Blood II 2.1 auswählen.",
                " has different game data. Select the 2.1 release.");
            Util.Check(inputs.Count==source.Count && Duplicates.Count==0 &&
                inputs.Sum(e=>(long)e.Size) <= source.Size && inputs.All(e=>e.Size <= 32*Util.MiB && e.Name.Length <= 1024),reason);
            var fingerprint = new StringBuilder();
            foreach (var e in inputs)
            {
                tick();
                fingerprint.Append(e.Name).Append('\0').Append(Util.Hash(e.Read())).Append('\n');
            }
            Util.Check(Util.Hash(Util.Latin.GetBytes(fingerprint.ToString()))==source.Data,reason);
        }
    }

    internal sealed class Part
    {
        public string Key, Stem, Ext;
        public Func<byte[]> Read;
        public int Pos, Size;
        public Part(string key, Func<byte[]> read) { Key=key; Read=read; }
    }

    internal sealed class RezWriter
    {
        sealed class Folder
        {
            public string Name;
            public readonly List<Folder> Children = new List<Folder>();
            public readonly List<Part> Files = new List<Part>();
            public int Pos, Size;
        }
        readonly Folder root = new Folder();
        readonly HashSet<string> keys = new HashSet<string>();
        readonly BinaryWriter output;
        int maxDir, maxName, id = 1;
        public RezWriter(BinaryWriter w) { output=w; }
        int Position { get { return checked((int)output.BaseStream.Position); } }

        void Add(Part part)
        {
            string key = part.Key;
            Util.Check(Regex.IsMatch(key, @"^[a-z0-9 _!&$%#,+.'()\[\]@/-]+\.(dat|spr|dtx|pcx)\z") &&
                !key.Contains("..") && keys.Add(key), "Invalid output key "+key);
            string[] names = key.ToUpperInvariant().Split('/');
            Folder f = root;
            for (int i=0;i<names.Length-1;i++)
            {
                string name = names[i];
                Util.Check(name.Length>0 && name.Length<=255 && name!=".","Invalid output folder");
                maxDir = Math.Max(maxDir,name.Length+1);
                var sub = f.Children.Find(d=>d.Name==name);
                if (sub==null) { sub = new Folder{Name=name}; f.Children.Add(sub); }
                f=sub;
            }
            string file=names.Last();
            part.Stem=file.Substring(0,file.Length-4);
            part.Ext=file.Substring(file.Length-3);
            Util.Check(part.Stem.Length>0 && part.Stem.Length<=255,"Invalid file name");
            maxName=Math.Max(maxName,part.Stem.Length+1);
            f.Files.Add(part);
        }
        void Payload(Folder f, Action<int> progress)
        {
            foreach (var part in f.Files)
            {
                progress(Position);
                byte[] bytes=part.Read();
                Util.Check(bytes.Length>0 && bytes.Length<=32*Util.MiB, "Invalid output size");
                if(part.Ext=="DTX") Texture.Check(bytes);
                part.Pos=Position; part.Size=bytes.Length;
                output.Write(bytes);
            }
            foreach (var child in f.Children) Payload(child,progress);
        }
        void Name(string name) { output.Write(Encoding.ASCII.GetBytes(name)); output.Write((byte)0); }
        void Directory(Folder f)
        {
            foreach (var c in f.Children) Directory(c);
            f.Pos=Position;
            foreach (var c in f.Children)
            {
                output.Write(1); output.Write(c.Pos); output.Write(c.Size); output.Write(0); Name(c.Name);
            }
            foreach (var e in f.Files)
            {
                output.Write(0); output.Write(e.Pos); output.Write(e.Size); output.Write(0); output.Write(id++);
                Name(new string(e.Ext.Reverse().ToArray())); output.Write(0); Name(e.Stem); Name("");
            }
            f.Size=Position-f.Pos;
        }
        public void Write(List<Part> files,Action<int> progress)
        {
            foreach (var f in files) Add(f);
            var header=new byte[168];
            string text="\r\n"+"REZ v1 - Local data overlay".PadRight(60)+"\r\n"+
                "Akven 1.4 - local OpenBlood2 data, private copy".PadRight(60)+"\r\n\u001a";
            Encoding.ASCII.GetBytes(text).CopyTo(header,0);
            output.Write(header);
            Payload(root,progress);
            int end=Position;
            Directory(root);
            int i=127;
            foreach(int field in new[]{1,root.Pos,root.Size,0,end,0,0,maxDir,maxName,1})
            {
                Util.Put(header,i,field); i+=4;
            }
            header[167]=1;
            output.Seek(0,SeekOrigin.Begin);
            output.Write(header);
            output.Flush();
        }
    }
}
