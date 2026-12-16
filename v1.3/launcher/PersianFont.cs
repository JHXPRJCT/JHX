using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Security.Cryptography;
partial class JHX {
 // Display-only Persian shaping. Reserve otherwise unused nominal Arabic glyph slots
 // in this private font copy for the distinct Persian positional forms.
 static readonly int[] PersianForms={0xfb56,0xfb57,0xfb58,0xfb59,0xfb7a,0xfb7b,0xfb7c,0xfb7d,0xfb8a,0xfb8b,0xfb8e,0xfb8f,0xfb90,0xfb91,0xfb92,0xfb93,0xfb94,0xfb95,0xfbfc,0xfbfd,0xfbfe,0xfbff};
 static readonly Dictionary<char,int> Forms=new Dictionary<char,int>{
 {'آ',0xfe81},{'أ',0xfe83},{'ئ',0xfe89},{'ا',0xfe8d},{'ب',0xfe8f},{'ت',0xfe95},{'ث',0xfe99},{'ج',0xfe9d},{'ح',0xfea1},{'خ',0xfea5},{'د',0xfea9},{'ذ',0xfeab},{'ر',0xfead},{'ز',0xfeaf},{'س',0xfeb1},{'ش',0xfeb5},{'ص',0xfeb9},{'ض',0xfebd},{'ط',0xfec1},{'ظ',0xfec5},{'ع',0xfec9},{'غ',0xfecd},{'ف',0xfed1},{'ق',0xfed5},{'ل',0xfedd},{'م',0xfee1},{'ن',0xfee5},{'ه',0xfee9},{'و',0xfeed},{'پ',0xfb56},{'چ',0xfb7a},{'ژ',0xfb8a},{'ک',0xfb8e},{'گ',0xfb92},{'ی',0xfbfc}
 };
 static string ShapeFa(string line){
  bool Join(char c)=>Forms.ContainsKey(c)&&"آأادذرزوژ".IndexOf(c)<0;
  var sb=new StringBuilder();
  for(int i=line.Length-1;i>=0;i--){
   char c=line[i];if(c=='\u200c')continue;
   if(c==' '){sb.Append(c);continue;}
   bool right=i>0&&Join(line[i-1]),left=i+1<line.Length&&Forms.ContainsKey(line[i+1])&&Join(c);
   int shape=Forms[c]+(right?1:0)+(left?2:0);
   int slot=Array.IndexOf(PersianForms,shape);sb.Append((char)(slot>=0?0x621+slot:shape));
  }
  return sb.ToString();
 }
 class FaBits{
  List<byte> data=new List<byte>();int bit;
  public void Put(int value,int n){for(int i=n-1;i>=0;i--){if((bit&7)==0)data.Add(0);data[data.Count-1]|=(byte)(((value>>i)&1)<<(7-(bit&7)));bit++;}}
  public static int Width(int x,int y){int s=Math.Max(x<0?~x:x,y<0?~y:y);int n=1;while(s!=0){s>>=1;n++;}return n;}
  public byte[] Finish(){Put(0,6);return data.ToArray();}
 }
 static byte[] FaOutline(GlyphTypeface type,ushort glyph,double tolerance){
  var geometry=type.GetGlyphOutline(glyph,20480,20480).GetFlattenedPathGeometry(tolerance,ToleranceType.Absolute);
  var bits=new FaBits();bits.Put(0x20,8);
  foreach(var fig in geometry.Figures){
   int x=(int)Math.Round(fig.StartPoint.X),y=(int)Math.Round(fig.StartPoint.Y);
   int width=FaBits.Width(x,y);bits.Put(3,6);bits.Put(width,5);bits.Put(x,width);bits.Put(y,width);bits.Put(1,2);
   void Edge(Point pt){
    int u=(int)Math.Round(pt.X),v=(int)Math.Round(pt.Y),dx=u-x,dy=v-y;
    if(dx==0&&dy==0)return;
    int n=Math.Max(2,FaBits.Width(dx,dy));if(n>17)throw new InvalidDataException("Glyph");
    bits.Put(3,2);bits.Put(n-2,4);bits.Put(1,1);bits.Put(dx,n);bits.Put(dy,n);x=u;y=v;
   }
   foreach(var seg in fig.Segments){
    if(seg is PolyLineSegment chain){foreach(var pt in chain.Points)Edge(pt);}
    else if(seg is LineSegment ln)Edge(ln.Point);else throw new InvalidDataException("Line");
   }
   Edge(fig.StartPoint);
  }
  return bits.Finish();
 }
 static void MakeFaFont(string file){
  CheckPart(file,"A6A39A6A3562B376766E7C7A856C55AE8D889A77A29BFF923DED757B642EE433");
  var type=new GlyphTypeface(new Uri(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"tahoma.ttf")));
  var b=File.ReadAllBytes(file);int basePos=256,at=basePos+8+(5+4*(b[basePos+8]>>3)+7)/8+4,changed=0;
  int U16(int pos)=>BitConverter.ToUInt16(b,pos);
  void Word(int pos,int n){if(n<0||n>65535)throw new InvalidDataException("font offset");b[pos]=(byte)n;b[pos+1]=(byte)(n>>8);}
  while(at<b.Length-1){
   int kind=U16(at)>>6,len=U16(at)&63;at+=2;if(len==63){len=BitConverter.ToInt32(b,at);at+=4;}
   int j=at;at+=len;if(kind==0)break;if(kind!=75)continue;
   int k=j+5+b[j+4],n=U16(k),p=k+2,size=(b[j+2]&8)==0?2:4;
   int Offset(int i)=>p+(size==2?U16(p+i*2):BitConverter.ToInt32(b,p+i*4));
   int codes=Offset(n);int Find(int c)=>Enumerable.Range(0,n).FirstOrDefault(i=>U16(codes+2*i)==c);
   int first=Find(0x621),last=Find(0x64a);if(first==0||last==0)continue;
   int begin=Offset(first),end=Offset(last+1);
   for(int i=0;i<PersianForms.Length;i++)if(U16(codes+2*(first+i))!=0x621+i)throw new InvalidDataException("font slots");
   var glyphs=PersianForms.Select(c=>type.CharacterToGlyphMap[c]).ToArray();
   byte[][] shapes=null;
   foreach(int tol in new[]{18,32,55,90,150}){
    shapes=glyphs.Select(g=>FaOutline(type,g,tol)).ToArray();
    if(shapes.Sum(q=>q.Length)+2*(last-first+1-glyphs.Length)<=end-begin)break;
    shapes=null;
   }
   if(shapes==null)throw new InvalidDataException("font size");
   Array.Clear(b,begin,end-begin);int cursor=begin;
   for(int i=first;i<=last;i++){
    int ix=i-first,offset=p+i*size;
    if(size==2)Word(offset,cursor-p);else Buffer.BlockCopy(BitConverter.GetBytes(cursor-p),0,b,offset,4);
    var shape=ix<shapes.Length?shapes[ix]:new byte[]{32,0};
    Buffer.BlockCopy(shape,0,b,cursor,shape.Length);cursor+=shape.Length;
    if(ix<shapes.Length)Word(codes+n*2+6+i*2,(int)Math.Round(type.AdvanceWidths[glyphs[ix]]*20480));
   }
   changed++;
  }
  if(changed!=15)throw new InvalidDataException("font count "+changed);
  File.WriteAllBytes(file,b);
 }
}
