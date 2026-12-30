using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Globalization;
namespace Pear {
public class PearCard {
 public string Mode="alert",Title="投流通知",Room="示例直播间",Date="",Tone="green",Reason="",Tag="",Foot="";
 internal string DigestLine,TaskLabel;
 internal int Category;
 internal Dictionary<int,string> Changes;
 public bool Demo;
 public List<string[]> Rows=new List<string[]>();
 public decimal?[] Trend;
 public decimal[] Costs;
 public string[] Labels;
 int CostsView(int y){
  Rule(y);Write("消耗构成",62,y+53,900,40,true);
  var palette=new[]{"#10653B","#D99E32","#CE6136"};int left=60;
  for(int i=0;i<Costs.Length;i++){
   int index=i==1&&Costs.Length==2?2:i;
   int w=(int)Math.Round(1000*Costs[i]/Costs.Sum());
   using(var b=new SolidBrush(C(palette[index]))){
    var state=g.Save();using(var path=new GraphicsPath()){path.AddArc(60,y+103,56,56,90,180);path.AddArc(1004,y+103,56,56,270,180);path.CloseFigure();g.SetClip(path);g.FillRectangle(b,left,y+103,w,56);}g.Restore(state);
    g.FillEllipse(b,66,y+193+i*71,23,23);
   }
   if(w>=75)Write((100*Costs[i]/Costs.Sum()).ToString("0.#")+"%",left,y+130,w,31,true,"White",1);
   left+=w;
   Write(Labels[i],108,y+205+i*71,520,35);
   Write(Cash(Costs[i]),633,y+205+i*71,427,35,true,ink,2);
  }
  return y+190+Costs.Length*71;
 }
 public void Add(string k,string v){Rows.Add(new[]{k,v});}
 public string Accent{get{return Tone=="red"?"#CB3022":Tone=="orange"?"#BC600A":Tone=="blue"?"#175FC2":Tone=="purple"?"#7144B9":"#076538";}}
 public static PearCard Alert(Room r,string action,Line x,Line old,string why,bool unknown){
  bool compare=action.StartsWith("检测")||action.StartsWith("首次");
  var a=new PearCard{Title=action+" · "+x.Kind,Room=r.Name,Date=DateTime.UtcNow.AddHours(8).ToString("MM月dd日  HH:mm"),Tag=unknown?"待核对":compare?"平台比对":"回查确认",Reason=unknown?"结果未确认，请核对千川，勿重复提交":why,Foot="主计划 "+r.Plan};
  a.Tone=unknown?"purple":action.Contains("暂停")||action.Contains("终止")?"red":action.Contains("恢复")?"blue":action.Contains("修改")?"orange":compare&&old!=null?(old.State==x.State?"orange":x.State=="PROCESSING"?"blue":"red"):"green";
  if(compare&&old!=null)a.Reason=old.Status+" → "+x.Status+" · "+why;
  if(!unknown){
   a.Add("消耗",Cash(x.Cost));a.Add("支付单数",x.Orders.HasValue?x.Orders+" 单":"—");a.Add("支付 ROI",Engine.Fmt(x.PayRatio));
  }
  a.Add("任务",x.Id??"ID 未确认");
  if(!unknown){
   a.Add("预算",(old!=null&&old.Budget!=x.Budget?Cash(old.Budget)+" → ":"")+Cash(x.Budget));
   a.Add("投放时长",(old!=null&&old.Hours!=x.Hours?old.HourText+" → ":"")+x.HourText+" 小时");
   if(x.Bid.HasValue)a.Add("出价",(old!=null&&old.Bid!=x.Bid?Cash(old.Bid)+" → ":"")+Cash(x.Bid));
   a.Add("支付成交",Cash(x.PayAmount));a.Add("净成交",Cash(x.Net));a.Add("净 ROI",Engine.Fmt(x.Roi));
  }
  if(!String.IsNullOrEmpty(x.Material))a.Add("素材",x.Material);
  return a;
 }
 static string Cash(decimal? n){return n.HasValue?"¥"+Engine.Fmt(n):"—";}
 static Color C(string s){return ColorTranslator.FromHtml(s);}
 const string ink="#19221F",grey="#505854",pine="#074832";
 Graphics g;
 void Write(string s,int x,int y,int width,int size,bool bold=false,string color=ink,int align=0){
  using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(C(color)))
  using(var sf=new StringFormat{Alignment=(StringAlignment)align,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){
   float w=g.MeasureString(s,f).Width;
   if(w>width&&size>24){Write(s,x,y,width,Math.Max(24,(int)(size*width/w)-1),bold,color,align);return;}
   g.DrawString(s,f,b,new RectangleF(x,y-size,width,size*2),sf);
  }
 }
 void Box(int x,int y,int w,int h,string col,int r=24,bool outline=false){
  using(var p=new GraphicsPath()){
   int d=2*r;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
   if(outline){using(var pen=new Pen(C(col),3))g.DrawPath(pen,p);}else using(var b=new SolidBrush(C(col)))g.FillPath(b,p);
  }
 }
 void Rule(int y){using(var p=new Pen(C("#DFE5E1"),2))g.DrawLine(p,60,y,1062,y);}
 void HeaderArt(){
  int h=Mode=="day"?306:Mode=="month"?287:325;
  using(var stream=typeof(PearCard).Assembly.GetManifestResourceStream("bridge.png"))using(var art=Image.FromStream(stream))g.DrawImage(art,new Rectangle(0,0,1122,h));
  Write(Mode=="day"?"投流日报":Mode=="month"?"经营月报":"投流通知",65,130,520,66,true);
  int top=Mode=="day"?204:Mode=="month"?197:202;
  using(var bg=new LinearGradientBrush(new Rectangle(62,top,558,54),C("#FFF3DD"),C("#FCEED7"),0f))g.FillRectangle(bg,62,top,Mode=="day"?546:Mode=="month"?256:330,54);
  Write(Date,73,top+27,Mode=="day"?530:Mode=="month"?243:316,34,false,ink);
  Write(Room,65,h+52,900,39,true);
 }
 void Metric(int i,int x,int y,int w,int size=54,string color=ink){
  if(i>=Rows.Count)return;
  Write(Rows[i][0],x,y,w,33,false,grey);Write(Rows[i][1],x,y+71,w,size,true,color);
 }
 int Pairs(int i,int top){
  for(;i<Rows.Count;i++,top+=78){
   Rule(top);Write(Rows[i][0],55,top+38,346,34,false,grey);Write(Rows[i][1],405,top+38,655,36,true,ink,2);
  }
  return top;
 }
 int Event(){
  Box(74,457,80,80,Accent,40);
  if(Tone=="red"){Box(96,476,11,42,"White",4);Box(121,476,11,42,"White",4);}
  else Write(Tone=="green"?"+":Tone=="blue"?"▶":Tone=="orange"?"↗":"!",75,494,78,48,true,"White",1);
  Write(Title,177,495,550,55,true);
  Box(749,461,302,72,Tone=="purple"?"#F2E9FF":"#E3F5E6",18);Write(Tag=="回查确认"?"✓  "+Tag:Tag,755,496,290,36,true,Tone=="purple"?Accent:"#227B37",1);
  var c=C(Accent);string tint=ColorTranslator.ToHtml(Color.FromArgb(230+c.R/11,230+c.G/11,230+c.B/11));
  Box(61,570,1000,107,tint);Write(Reason,84,622,954,41,true,Accent);
  if(Rows.Count<3||Rows[0][0]!="消耗")return Pairs(0,720);
  for(int i=0;i<3;i++)Metric(i,70+i*337,742,311,62);
  return Pairs(3,884);
 }
 int Summary(){
  bool month=Mode=="month";
  int top=month?372:394;
  if(Rows.Count<2)return Pairs(0,top);
  Box(43,top,1036,month?211:182,month?"#DEF6ED":"#E6F0DF",31);
  int n=2;
  if(month&&Rows[0][0]=="扣品广前利润"){
   Metric(0,80,top+37,952,71,"#076538");
   if(Rows[1][0]=="扣品广后利润")Write(Rows[1][0]+"   "+Rows[1][1],80,top+179,940,32,true,grey);else n=1;
  }else {Metric(0,93,top+47,440,62,pine);Metric(1,595,top+47,449,62,pine);}
  int i=n;
  for(;i<Math.Min(n+4,Rows.Count);i++)Metric(i,80+(i-n)%2*513,633+(i-n)/2*139,483);
  int y=625+((i-n+1)/2)*139;
  if(Trend!=null&&Trend.Any(v=>v.HasValue)){
   Rule(y);Write("每日净成交趋势  /  元",60,y+53,930,39,true);
   decimal max=Math.Max(1,Trend.Max()??1);PointF? prev=null;
   using(var pen=new Pen(C("#068754"),5)){
    for(int t=0;t<Trend.Length;t++){
     if(!Trend[t].HasValue){prev=null;continue;}
     var pt=new PointF(184+860f*t/Math.Max(1,Trend.Length-1),y+281-(float)(Trend[t].Value/max)*170);
     if(prev.HasValue){var a=prev.Value;using(var b=new SolidBrush(C("#DDF5EB")))g.FillPolygon(b,new[]{a,pt,new PointF(pt.X,y+281),new PointF(a.X,y+281)});g.DrawLine(pen,a,pt);}
     g.FillEllipse(t==Trend.Length-1?Brushes.Goldenrod:pen.Brush,pt.X-6,pt.Y-6,12,12);prev=pt;
    }
   }
   Write(max.ToString("#,##0.##"),43,y+110,125,25);Write("0",64,y+277,82,25);
   using(var axis=new Pen(C("#9CADAA"),2)){g.DrawLine(axis,181,y+110,181,y+281);g.DrawLine(axis,181,y+281,1046,y+281);}
   for(int k=1;k<=3;k++)Write((max*k/4).ToString("#,##0.##"),43,y+281-k*42,125,24);
   Write("01日",166,y+314,155,28);Write("10日",408,y+314,150,28);Write("20日",680,y+314,140,28);Write(Trend.Length+"日",875,y+314,175,28,false,grey,2);y+=360;
  }
  if(Costs!=null&&Costs.Sum()>0)y=CostsView(y);
  return Pairs(i,y);
 }
 public byte[] Render(){
  using(var canvas=new Bitmap(1122,3600)){
   using(g=Graphics.FromImage(canvas)){
    g.Clear(Color.White);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    HeaderArt();int y=Mode=="alert"?Event():Summary();
    if(Demo){
     Box(58,y+14,1006,100,pine,15,true);Write("查看"+(Mode=="day"?"日报":Mode=="month"?"月报":"任务")+"明细",60,y+63,1000,39,true,pine,1);y+=135;
    }
    Rule(y);Write("小梨子 · 千川助手",61,y+62,338,28,false,grey);Write(Demo?"示例数据":Foot,405,y+62,656,28,false,grey,2);
    using(var final=canvas.Clone(new Rectangle(0,0,1122,y+119),PixelFormat.Format24bppRgb))
    using(var m=new MemoryStream()){final.Save(m,ImageFormat.Png);return m.ToArray();}
   }
  }
 }
}
}