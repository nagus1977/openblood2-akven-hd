// Optional conversion of the 13 indexed 4x PCX menu assets to the engine canvas.
using System;
using System.IO;
using System.Collections.Generic;

namespace BloodHD
{
    internal static class MenuArt
    {
        public static List<Part> Plan(Index menu)
        {
            var result=new List<Part>();
            foreach (var e in menu.Ordered)
            {
                Util.Check(e.Name.EndsWith(".pcx",StringComparison.Ordinal) && e.Size<=16*Util.MiB,"Menu PCX");
                result.Add(new Part(e.Name,()=>Convert(e.Read())));
            }
            Util.Check(result.Count==Known.MenuOut.Count,"Menu count");
            return result;
        }
        public static byte[] Convert(byte[] b)
        {
            int end=b.Length-769;
            Util.Check(end>128 && b[0]==10 && b[1]==5 && b[2]==1 && b[3]==8 &&
                Util.U16(b,8)-Util.U16(b,4)==2559 && Util.U16(b,10)-Util.U16(b,6)==1919 &&
                b[65]==1 && Util.U16(b,66)==2560 && b[end]==12,"Menu PCX header");
            int p=128;
            const int w=640,h=480;
            using(var output=new MemoryStream())
            {
                // Three true-color planes keep the averaged colors without re-quantization.
                var head=new byte[128];
                head[0]=10;head[1]=5;head[2]=1;head[3]=8;
                Util.Short(head,8,w-1);Util.Short(head,10,h-1);
                Util.Short(head,12,96);Util.Short(head,14,96);
                head[65]=3;Util.Short(head,66,w);Util.Short(head,68,1);
                output.Write(head,0,head.Length);
                int[] sum=new int[w*3];
                byte[] row=new byte[w*3];
                for(int y=0;y<h;y++)
                {
                    Array.Clear(sum,0,sum.Length);
                    for(int i=0;i<4;i++)
                    {
                        int x=0;
                        while (x<4*w)
                        {
                            Util.Check(p<end,"Menu PCX data");
                            int value=b[p++],run=1;
                            if((value&192)==192)
                            {
                                run=value&63;
                                Util.Check(run>0 && p<end,"Menu PCX run");
                                value=b[p++];
                            }
                            Util.Check(x+run<=w*4,"Menu PCX scanline");
                            int color=end+1+value*3;
                            for(int j=0;j<run;j++,x++)
                            {
                                int dest=x/4;
                                sum[dest]+=b[color];sum[dest+w]+=b[color+1];sum[dest+2*w]+=b[color+2];
                            }
                        }
                    }
                    for (int j=0;j<row.Length;++j)row[j]=(byte)((sum[j]+8)/16);
                    for(int plane=0;plane<3;plane++)
                    {
                        for(int x=plane*w;x<(plane+1)*w;)
                        {
                            int run=1;byte value=row[x];
                            while(run<63 && x+run<(plane+1)*w && row[x+run]==value)run++;
                            if(run>1 || value>=192)output.WriteByte((byte)(192+run));
                            output.WriteByte(value);x+=run;
                        }
                    }
                }
                Util.Check(p==end,"Menu PCX trailing data");
                return output.ToArray();
            }
        }
    }
}
