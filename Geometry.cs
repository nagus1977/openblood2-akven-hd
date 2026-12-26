// Resource corrections and map conversion. Original files are read-only.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Globalization;

namespace BloodHD
{
    internal sealed class Texture
    {
        public int Width, Height, Mips, Flags, Pixels, Alpha, Delta;
        public bool Other;
        public Func<byte[]> Read;
        public static Texture Info(byte[] b, int length)
        {
            var t=new Texture { Width=Util.U16(b,8), Height=Util.U16(b,10),
                Mips=Util.U16(b,12), Flags=Util.Int(b,16) };
            if (Util.Int(b,0)!=0 || Util.Int(b,4)!=-2) { t.Other=true; return t; }
            int x=t.Width, y=t.Height;
            Util.Check(x>0 && y>0 && (x&(x-1))==0 && (y&(y-1))==0 && x<=1024 && y<=1024 &&
                t.Mips>=1 && t.Mips<=8 && (1<<(t.Mips-1))<=Math.Max(x,y) &&
                Util.U16(b,14)==0 && (t.Flags & ~43)==0 && length<=3*Util.MiB,"Unsupported DTX layout");
            for (int i=0;i<t.Mips;++i)
            {
                t.Pixels+=x*y;
                t.Alpha+=(x*y+1)/2;
                x=Math.Max(1,x/2); y=Math.Max(1,y/2);
            }
            t.Delta=length-1068-t.Pixels-((t.Flags&2)==2?t.Alpha:0);
            return t;
        }
        public static Texture Info(Entry e) { return Info(e.Head(44),e.Size); }
        public static Texture Check(byte[] b)
        {
            var t=Info(b,b.Length);
            Util.Check(!t.Other && t.Delta==0,"Invalid DTX payload");
            return t;
        }
        public static byte[] Lower(byte[] b,int drop)
        {
            if (drop==0) return b;
            var t=Check(b);
            int x=t.Width,y=t.Height,skip=0,maskSkip=0;
            for (int i=0;i<drop;i++)
            {
                skip+=x*y;
                if((t.Flags&2)!=0)maskSkip+=(x*y+1)/2;
                x=Math.Max(1,x/2); y=Math.Max(1,y/2);
            }
            var result=new byte[b.Length-skip-maskSkip];
            Buffer.BlockCopy(b,0,result,0,1068);
            Util.Short(result,8,x); Util.Short(result,10,y); Util.Short(result,12,t.Mips-drop);
            Buffer.BlockCopy(b,1068+skip,result,1068,t.Pixels-skip);
            if ((t.Flags&2)!=0) Buffer.BlockCopy(b,1068+t.Pixels+maskSkip,result,1068+t.Pixels-skip,t.Alpha-maskSkip);
            return result;
        }
    }

    internal sealed class Surface
    {
        public int At, End, NameAt, Flags, ParamAt, Faces;
        public string Name, Effect, Param;
        public float[] UV;
    }
    internal sealed class Geometry
    {
        public readonly List<Surface> Surfaces=new List<Surface>();
        public readonly List<int> Models=new List<int>();
        readonly byte[] b;
        int p;
        int Word() { int r=Util.Int(b,p); p+=4; return r; }
        int Short() { int r=Util.U16(b,p); p+=2; return r; }
        void Skip(int n) { p=checked(p+n); Util.Check(n>=0 && p<=b.Length,"DAT range"); }
        string Text() { int n=Short(),q=p; Skip(n); return Util.Latin.GetString(b,q,n); }
        public Geometry(byte[] data)
        {
            b=data;
            Util.Check(Word()==56,"DAT version");
            int objects=Word(),start=Word();
            Util.Check(objects>=16 && objects<start && start<=b.Length-28,"DAT offset");
            p=start; Model();
            int count=Word();
            Util.Check(count>=0 && count<=4096,"DAT model count");
            for(int i=0;i<count;i++) Model();
            Util.Check(p+24==b.Length,"DAT footer");
        }
        void Model()
        {
            Models.Add(p);
            int end=Word();
            Util.Check(end>p+36 && end<=b.Length,"DAT model end");
            Skip(36); Text(); Skip(4);
            Word(); int planes=Word(), surfaces=Word(); Word();
            int faces=Word(), leaves=Word(); Skip(16+40);
            Util.Check(surfaces>=0 && surfaces<=2000000 && leaves>=0 && leaves<=65536 &&
                faces>=0 && faces<=65536 && planes>=0 && planes<=2000000, "DAT limits");
            int span=Word(), names=Word(), next=checked(p+span);
            Util.Check(names>=0 && names<=65536 && names<=span && next<end,"DAT names");
            string[] keys=new string[names]; int[] loc=new int[names];
            for(int i=0;i<names;i++)
            {
                int q=Array.IndexOf(b,(byte)0,p,next-p);
                Util.Check(q>=p,"DAT texture name");
                loc[i]=p; keys[i]=Util.Key(Util.Latin.GetString(b,p,q-p)); p=q+1;
            }
            Util.Check(p==next,"DAT texture table");
            int[] lengths=new int[faces];
            for(int i=0;i<faces;i++)
            {
                lengths[i]=b[p++]+b[p++];
                Util.Check(lengths[i]>=3,"DAT polygon");
            }
            for(int i=0;i<leaves;i++)
            {
                int links=Short();
                if (links==65535) Skip(2);
                else for(int j=0;j<links;j++) { Skip(2); Skip(Short()); }
                Skip(Short()*4+4);
            }
            Skip(planes*16);
            int first=Surfaces.Count;
            for(int i=0;i<surfaces;i++)
            {
                var s=new Surface {At=p, UV=new float[6]};
                Skip(12);
                for(int j=0;j<6;j++)
                {
                    float val=BitConverter.ToSingle(b,p); Skip(4);
                    Util.Check(!Single.IsInfinity(val) && !Single.IsNaN(val),"DAT coordinates");
                    s.UV[j]=val;
                }
                Skip(36);
                int t=Short(),plane=Word();
                s.Flags=Word(); Skip(4);
                int effect=b[p++];
                Util.Check(t<names && plane>=0 && plane<planes && effect<=1,"DAT surface");
                s.Name=keys[t]; s.NameAt=loc[t];
                s.Effect=effect!=0?Text():"";
                s.ParamAt=p; s.Param=effect!=0?Text():"";
                Skip(2); s.End=p;
                Surfaces.Add(s);
            }
            foreach(int n in lengths)
            {
                Skip(12);
                int idx=Word();
                Util.Check(idx>=0 && idx<surfaces,"DAT face");
                Surfaces[first+idx].Faces++;
                Skip(n*5);
            }
            Util.Check(p<=end,"DAT model overflow");
            p=end;
        }
        public static void FixChrome(byte[] bytes)
        {
            // Environment mapping on these three props prevents Spooky Mansion from loading.
            int p=Util.Int(bytes,4),count=Util.Int(bytes,p),changed=0;
            p+=4;
            string marker="\x06\0Chrome\x05\0\0\0\0\x01\0\x01";
            for(int i=0;i<count;i++)
            {
                int len=Util.U16(bytes,p);p+=2;
                if(i==80 || i==81 || i==744)
                {
                    string obj=Util.Latin.GetString(bytes,p,len);
                    int n=obj.IndexOf(marker,StringComparison.Ordinal);
                    Util.Check(n>=0 && obj.LastIndexOf(marker,StringComparison.Ordinal)==n &&
                        obj.Substring(2,Util.U16(bytes,p))=="CDestructableModel","Unexpected Chrome flag");
                    bytes[p+n+marker.Length-1]=0;
                    changed++;
                }
                p+=len;
            }
            Util.Check(changed==3 && p==Util.Int(bytes,8),"Unexpected object layout");
        }
        public static string Pan(string text, int scale)
        {
            string[] tokens=Regex.Split(text.Trim(),@"\s+");
            Util.Check(tokens.Length<=2,"Pan arguments");
            for (int i=0;i<tokens.Length;i++)
            {
                double v;
                if(Double.TryParse(tokens[i],NumberStyles.Float,Util.Inv,out v))
                    tokens[i]=(v/scale).ToString("0.################",Util.Inv);
                else Util.Check(Regex.IsMatch(tokens[i],@"^(up|down|left|right)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant),"Pan direction");
            }
            return String.Join(" ",tokens).PadRight(text.Length);
        }
        public byte[] Replace(Dictionary<int,string> edits)
        {
            int last=0,delta=0,model=0;
            using(var stream=new MemoryStream(b.Length+512))
            {
                foreach(int start in Models)
                {
                    int end=Util.Int(b,start),translated=start+delta;
                    while (model<Surfaces.Count && Surfaces[model].At<end)
                    {
                        Surface s=Surfaces[model++];
                        string value;
                        if(!edits.TryGetValue(s.ParamAt,out value))continue;
                        Util.Check(s.ParamAt>=last && s.End<=end,"Pan bounds");
                        stream.Write(b,last,s.ParamAt-last);
                        var text=Util.Latin.GetBytes(value);
                        stream.WriteByte((byte)text.Length);stream.WriteByte((byte)(text.Length>>8));
                        stream.Write(text,0,text.Length);
                        last=s.End-2;
                        delta+=text.Length-s.Param.Length;
                    }
                    // If the previous stream write already included this model pointer,
                    // patch its translated position in the output as well.
                    if(start<last) Util.Put(stream.GetBuffer(),translated,end+delta);
                    else Util.Put(b,start,end+delta);
                }
                stream.Write(b,last,b.Length-last);
                return stream.ToArray();
            }
        }
    }
}
