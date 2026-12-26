using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace BloodHD
{
    // Plans the same baseline as the cross-platform reference. High detail is a
    // separate, reversible layer of map records using existing texture entries.
    internal sealed class Converter
    {
        readonly Dictionary<string,Entry> stock=new Dictionary<string,Entry>(StringComparer.Ordinal);
        readonly Dictionary<string,Texture> images=new Dictionary<string,Texture>();
        readonly Dictionary<string,List<string>> frames=new Dictionary<string,List<string>>();
        readonly Dictionary<string,Texture> original=new Dictionary<string,Texture>();
        readonly List<Part> parts=new List<Part>();
        readonly HashSet<string> keys=new HashSet<string>();
        readonly Index tex,skins;
        readonly bool expansion,sharp;
        readonly Action<int> progress;
        int fixedCounts, masks, spriteFixes;
        public readonly Dictionary<Fingerprint,List<Part>> Files=new Dictionary<Fingerprint,List<Part>>();
        static readonly Dictionary<string,double> Budgets=new Dictionary<string,double>{
            {"worlds_ao/gabby_cc_g.dat",55},
            {"worlds_ao/ishmael_cc_i.dat",58},
            {"worlds_ao/ophelia_cc_o.dat",47},
            {"worlds/02_cityhub.dat",58},
            {"worlds/02_cityhubb.dat",56},
            {"worlds/02_cityhubc.dat",58},
            {"worlds/03_museum.dat",59},
            {"worlds/09_abandoned_buildings.dat",50},
            {"worlds/11_slaughter_house.dat",53},
            {"worlds/12_train_station.dat",51.1},
            {"worlds/12_train_stationb.dat",69},
            {"worlds/13_downtown.dat",64},
            {"worlds/16_bridge.dat",61},
            {"worlds/17_entrance.dat",80},
            {"worlds/19_lobby.dat",70},
            {"worlds/21_laboratory.dat",66},
            {"worlds/22_office.dat",64}
        };
        static readonly Dictionary<string,double> Extra=new Dictionary<string,double>{
            {"worlds_ao/gabby_cc_g.dat",7},
            {"worlds_ao/ishmael_cc_i.dat",7},
            {"worlds_ao/ophelia_cc_o.dat",5},
            {"worlds/02_cityhub.dat",8},
            {"worlds/02_cityhubb.dat",7},
            {"worlds/02_cityhubc.dat",7},
            {"worlds/03_museum.dat",7},
            {"worlds/05_cdm.dat",4},
            {"worlds/07_cathedral.dat",4},
            {"worlds/09_abandoned_buildings.dat",4},
            {"worlds/11_slaughter_house.dat",5},
            {"worlds/12_train_station.dat",5},
            {"worlds/12_train_stationb.dat",6},
            {"worlds/13_downtown.dat",5},
            {"worlds/16_bridge.dat",6},
            {"worlds/17_entrance.dat",7},
            {"worlds/19_lobby.dat",4},
            {"worlds/21_laboratory.dat",4},
            {"worlds/22_office.dat",3}
        };
        static readonly Regex Signs=new Regex("poster|sign|advert|machine|monitor|panel|buttons|letter|exit|keypad|face|screen|writing|notice|label|subway|mural|graff|map[0-9]");
        static readonly Regex Small=new Regex(@"/gibs/|/(powerups|worldobjects|ammo|casings)");
        static readonly Regex Addon=new Regex(@"^(skins_ao|textures_ao|2extures_ao|worlds_ao)/");
        static string Original(string k)
        {
            if(k.StartsWith("1prite",StringComparison.Ordinal))return "s"+k.Substring(1);
            if(k.StartsWith("1exture",StringComparison.Ordinal))return "t"+k.Substring(1);
            return k;
        }
        void Add(string name,Func<byte[]> read)
        {
            Util.Check(keys.Add(name),"Duplicate output "+name);
            parts.Add(new Part(name,read));
        }
        Texture ConvertTexture(Entry e,int drop)
        {
            Texture info=Texture.Info(e);
            Util.Check(!info.Other,"DTX version "+e.Name);
            int count=info.Mips;
            bool fill=false;
            if(info.Delta!=0)
            {
                if(count==1 && (info.Flags&2)==0 && e.Size==1068+info.Pixels*85/64)
                { count=4; fixedCounts++; }
                else if((info.Flags&2)!=0 && info.Delta==-info.Alpha)
                {
                    byte[] old=stock[Original(e.Name)].Read(),palette=e.Head(1068);
                    var t=Texture.Check(old);
                    Util.Check((t.Flags&2)!=0 && old.Skip(1068+t.Pixels).All(v=>v==255),"Non-opaque original mask");
                    for(int i=44;i<1068;i+=4) Util.Check(palette[i]==255,"Non-opaque palette");
                    fill=true; masks++;
                }
                else throw new InvalidDataException("DTX payload "+e.Name);
            }
            Util.Check(drop>=0 && drop<count,"DTX mip "+e.Name);
            return new Texture{Width=info.Width>>drop,Height=info.Height>>drop,Flags=info.Flags,Read=delegate{
                byte[] b=e.Read();
                if(count!=info.Mips)Util.Short(b,12,count);
                if(fill)
                {
                    int old=b.Length;Array.Resize(ref b,old+info.Alpha);
                    for(int i=old;i<b.Length;i++)b[i]=255;
                }
                return Texture.Lower(b,drop);
            }};
        }
        static List<string> Sprite(byte[] b,Func<string,string> map)
        {
            int n=Util.Int(b,0),p=20;
            Util.Check(n>0 && n<=4096,"Sprite frame count");
            var list=new List<string>();
            for(int i=0;i<n;++i)
            {
                int len=Util.U16(b,p);p+=2;
                string old=Util.Key(Util.Latin.GetString(b,p,len));
                Util.Check(old.IndexOf('\0')<0 && old.EndsWith(".dtx",StringComparison.Ordinal),"Sprite reference");
                string target=map==null?old:map(old);
                Util.Check(target.Substring(1)==old.Substring(1),"Sprite alias");
                if(old!=target)b[p]=(byte)target[0];
                list.Add(target);p+=len;
            }
            Util.Check(p==b.Length,"Sprite length");
            return list;
        }
        Texture Stock(string key)
        {
            if(key==null || !stock.ContainsKey(key))return null;
            if(!original.ContainsKey(key))original[key]=Texture.Info(stock[key]);
            return original[key];
        }
        Texture Image(string k)
        {
            return k!=null && images.ContainsKey(k)?images[k]:Stock(k);
        }
        List<string> Frames(string k,bool modified=true)
        {
            if(!k.EndsWith(".spr",StringComparison.Ordinal))return new List<string>{k};
            if(modified && frames.ContainsKey(k))return frames[k];
            Entry src;
            return stock.TryGetValue(Original(k),out src)?Sprite(src.Read(),null):new List<string>();
        }
        string Mip(string k)
        {
            string key="2"+k.Substring(1);
            if(!images.ContainsKey(key))
            {
                Util.Check(!stock.ContainsKey(key) && !tex.Files.ContainsKey(key) && !skins.Files.ContainsKey(key),"Alias collision");
                var t=ConvertTexture(tex.Files[k],1);Add(key,t.Read);images[key]=t;
            }
            return key;
        }
        void Weather(Dictionary<string,string> changes,string sprite,string name)
        {
            string k="sprites/"+sprite+".spr",alias="2"+k.Substring(1);
            string image="textures/sky/"+name+".dtx",small=Mip(image);
            byte[] b=stock[k].Read();
            var seq=Sprite(b,x=>x==image?small:x);
            Util.Check(seq.Contains(small),"Weather frame");
            frames.Add(alias,seq);Add(alias,()=>b);
            changes[image]=small; changes[k]=alias;
        }
        static string Lookup(Dictionary<string,string> change,string k) { string v; return change.TryGetValue(k,out v)?v:k; }
        static int CompareKey(string a,string b)
        {
            const string order="_./0123456789abcdefghijklmnopqrstuvwxyz";
            for(int i=0;i<Math.Min(a.Length,b.Length);++i)
                if (a[i]!=b[i])return order.IndexOf(a[i])-order.IndexOf(b[i]);
            return a.Length-b.Length;
        }
        sealed class Candidate { public string Key; public double Score; }
        Dictionary<string,string> Allocate(string name,Geometry layout,out Dictionary<string,string> detail)
        {
            var cost=new Dictionary<string,long>();
            var freq=new Dictionary<string,int>();
            var animated=new HashSet<string>();var extra=new HashSet<string>();
            var changes=new Dictionary<string,string>();
            if(name=="worlds/09_abandoned_buildings.dat")
            {
                Weather(changes,"lightning1","lightning1");Weather(changes,"stormyclouds1","stormy1");
            }
            foreach(var s in layout.Surfaces)
            {
                if(s.Faces==0 || (s.Flags&20)!=0 || s.Name=="default")continue;
                bool sprite=s.Name.EndsWith(".spr",StringComparison.Ordinal);
                foreach(string k in Frames(Lookup(changes,s.Name)))
                {
                    Texture t=Image(k);
                    if(t==null || t.Width==0 || t.Height==0)continue;
                    if(sprite)animated.Add(k);
                    cost[k]=(long)t.Width*t.Height*4;
                    int count;freq.TryGetValue(k,out count);freq[k]=count+s.Faces;
                    if(!sprite && (s.Flags&8)!=0 && (t.Flags&2)==0)extra.Add(k);
                }
            }
            foreach(var k in extra)cost[k]*=2;
            double sizeBytes=cost.Values.Sum();
            var choices=new List<Candidate>();
            foreach(string k in cost.Keys)
            {
                if(!(k.StartsWith("textures/",StringComparison.Ordinal)||k.StartsWith("textures_ao/",StringComparison.Ordinal)) ||
                    animated.Contains(k) || !tex.Files.ContainsKey(k))continue;
                var t=images[k];int size=Math.Max(t.Width,t.Height);
                if(size<256)continue;
                double priority=(1+Math.Sqrt(freq[k]))*(t.Width==t.Height?1:1.04);
                if(size<512)priority*=1.6;
                if(Signs.IsMatch(k))priority*=2.6;
                choices.Add(new Candidate{Key=k,Score=priority/Math.Sqrt(cost[k])});
            }
            choices.Sort((a,b)=>a.Score==b.Score?CompareKey(a.Key,b.Key):a.Score.CompareTo(b.Score));
            double budget;
            if(!Budgets.TryGetValue(name,out budget))budget=72;
            double extraMiB;Extra.TryGetValue(name,out extraMiB);
            detail=sharp && extraMiB>0 ? new Dictionary<string,string>(changes):null;
            foreach(var c in choices)
            {
                if(sizeBytes<=budget*Util.MiB)break;
                changes[c.Key]=Mip(c.Key);
                if(detail!=null && sizeBytes>(budget+extraMiB)*Util.MiB)detail[c.Key]=changes[c.Key];
                sizeBytes-=0.75*cost[c.Key];
            }
            Util.Check(sizeBytes<=budget*Util.MiB,"Texture budget "+name);
            return changes;
        }
        byte[] Map(string name,Geometry desired,Dictionary<string,string> changes)
        {
            byte[] src=stock[name].Read();
            var geo=new Geometry(src);
            Util.Check(src.Length==tex.Files[name].Size && geo.Models.Count==desired.Models.Count &&
                geo.Surfaces.Count==desired.Surfaces.Count,"Unexpected map layout "+name);
            if(name=="worlds_ao/gabby_cc_g.dat") Geometry.FixChrome(src);
            var edits=new Dictionary<int,string>();
            for(int i=0;i<geo.Surfaces.Count;++i)
            {
                Surface s=geo.Surfaces[i],hd=desired.Surfaces[i];
                string key=Lookup(changes,hd.Name);
                Util.Check(s.At==hd.At && s.End==hd.End && s.NameAt==hd.NameAt && key.Length==s.Name.Length,"Surface layout");
                if(key!=s.Name)
                {
                    Util.Check(Original(hd.Name)==s.Name && key.Substring(1)==s.Name.Substring(1),"Surface alias");
                    src[s.NameAt]=(byte)key[0];
                }
                Texture before=Stock(Frames(s.Name,false).FirstOrDefault());
                Texture after=Image(Frames(key).FirstOrDefault());
                int scale=1;
                if(after!=null && before!=null && after.Width>0 && after.Height>0 && before.Width>0 && before.Height>0)
                {
                    scale=after.Width/before.Width;
                    Util.Check((scale==1 || scale==2 || scale==4 || scale==8) &&
                        scale*before.Width==after.Width && scale*before.Height==after.Height,"Sprite scale "+key);
                }
                else if(after!=null && after.Width>0 && before!=null && before.Other)scale=changes.ContainsKey(hd.Name)?2:4;
                for(int j=0;j<6;++j)
                {
                    Util.Check(s.UV[j]*4==hd.UV[j],"UV basis "+name);
                    Buffer.BlockCopy(BitConverter.GetBytes(s.UV[j]*scale),0,src,s.At+12+4*j,4);
                }
                if(s.Effect.Trim().Equals("pan",StringComparison.OrdinalIgnoreCase) && s.Param.Length>0 && scale!=1)
                    edits.Add(s.ParamAt,Geometry.Pan(s.Param,scale));
            }
            byte[] output=geo.Replace(edits);
            var test=new Geometry(output);
            Util.Check(test.Models.Count==geo.Models.Count && test.Surfaces.Count==geo.Surfaces.Count &&
                test.Surfaces.All(s=>s.Param.IndexOf('\0')<0),"Invalid map output "+name);
            return output;
        }
        public Converter(List<Index> sources,Index textures,Index skinData,bool plus,Action<int> step)
        {
            expansion=sources.Count==4;tex=textures;skins=skinData;sharp=plus;progress=step;
            foreach(var archive in sources)foreach(var e in archive.Ordered)stock[e.Name]=e;
            Files[Known.Base]=new List<Part>();
            if(expansion)Files[Known.Nightmares]=new List<Part>();
            if(sharp)Files[Known.Detail]=new List<Part>();
            if(sharp && expansion)Files[Known.DetailNM]=new List<Part>();
        }
        public void Plan()
        {
            int corrected=0;
            foreach(var e in tex.Ordered.Concat(skins.Ordered))
            {
                if(!e.Name.EndsWith(".dtx",StringComparison.Ordinal))continue;
                if(!expansion && e.Name.StartsWith("skins_ao/",StringComparison.Ordinal))continue;
                int drop=0;
                if(skins.Files.ContainsKey(e.Name))
                {
                    int cap=Small.IsMatch(e.Name)?256:e.Name.EndsWith("_pv_t.dtx",StringComparison.Ordinal)?1024:512;
                    var info=Texture.Info(e);
                    while((Math.Max(info.Width,info.Height)>>drop)>cap)drop++;
                }
                var t=ConvertTexture(e,drop);
                images.Add(e.Name,t);Add(e.Name,t.Read);
                if(++corrected%120==0)progress(0);
            }
            Util.Check(fixedCounts==35 && masks==(expansion?23:0),"Unexpected DTX corrections");
            foreach(var e in tex.Ordered.Where(x=>x.Name.EndsWith(".spr",StringComparison.Ordinal)))
            {
                var b=stock[Original(e.Name)].Read();
                byte[] mod=e.Read();
                Util.Check(b.Take(20).SequenceEqual(mod.Take(20)),"Sprite header");
                var list=Sprite(b,n=>"1"+n.Substring(1));
                Util.Check(list.All(k=>images.ContainsKey(k)),"Sprite texture");
                if (!b.SequenceEqual(mod)) { Util.Check(e.Name=="sprites/twins.spr","Unexpected frame");spriteFixes++; }
                frames.Add(e.Name,list); Add(e.Name,()=>b);
            }
            Util.Check(spriteFixes==1,"Sprite correction");
            int maps=0;
            foreach(var entry in tex.Ordered)
            {
                string name=entry.Name;
                if(!Regex.IsMatch(name,@"^worlds(_ao)?/[^/]+\.dat$") || name=="worlds/drop.dat" || name=="worlds/credits.dat")continue;
                var hd=new Geometry(entry.Read());
                Dictionary<string,string> detail;
                var changes=Allocate(name,hd,out detail);
                bool nm=Addon.IsMatch(name);
                if(nm && !expansion)continue;
                byte[] bytes=Map(name,hd,changes);
                Add(name,()=>bytes);
                if(detail!=null)
                {
                    byte[] improved=Map(name,hd,detail);
                    Files[nm?Known.DetailNM:Known.Detail].Add(new Part(name,()=>improved));
                }
                progress(++maps);
            }
            Util.Check(maps==(expansion?41:34),"Map count");
            foreach(var part in parts)
            {
                bool nm=Addon.IsMatch(part.Key);
                if(!nm || expansion)Files[nm?Known.Nightmares:Known.Base].Add(part);
            }
            foreach(var entry in Files)Util.Check(entry.Value.Count==entry.Key.Count,"Unexpected entry count "+entry.Key.Name);
        }
    }
}
