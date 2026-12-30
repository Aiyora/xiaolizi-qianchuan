using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Globalization;
namespace Pear {
partial class Desk {
 BitmapImage town;
 ImageBrush Tile(int x,int y,int width,int height){
  return new ImageBrush(new CroppedBitmap(town,new Int32Rect(x,y,width,height))){Stretch=Stretch.Fill};
 }
 Brush paper;
 FrameworkElement Companions(){
  return (FrameworkElement)System.Windows.Markup.XamlReader.Parse(Engine.Resource("Companions.xaml"));
 }
 Border ScenicHeader(int height){
  var pair=Companions();pair.HorizontalAlignment=HorizontalAlignment.Left;pair.Margin=new Thickness(22,4,0,0);
  return new Border{Height=height,Background=Tile(820,0,552,211),CornerRadius=new CornerRadius(16,16,0,0),Child=pair};
 }
 FrameworkElement friends;
 void PrepareTown(){
  town=Painting("town.png");
  paper=Tile(520,938,352,78);
  var texture=(ImageBrush)paper;
  texture.TileMode=TileMode.FlipXY;texture.ViewportUnits=BrushMappingMode.Absolute;texture.Viewport=new Rect(0,0,352,78);
  UI<Grid>("ShellRoot").Background=paper;
  UI<Border>("Cloud").Background=paper;
  var roof=Tile(1382,41,154,42);roof.RelativeTransform=new ScaleTransform(1,-1,.5,.5);UI<Border>("Roof").Background=roof;
  UI<Border>("Sky").Background=Tile(236,0,1300,211);
  UI<Border>("Leaves").Background=Tile(236,0,1300,211);
  UI<Border>("Forest").Background=Tile(0,600,236,424);
  UI<Grid>("Rail").Background=Tile(0,588,236,30);
  friends=Companions();
  UI<Grid>("Rail").Children.Insert(1,friends);
  UI<Grid>("Backdrop").IsHitTestVisible=false;
  UI<Grid>("ShellRoot").UseLayoutRounding=true;
  B("SelectRoom").ToolTip="切换直播间";
 }
 int pageRows=6;
 void MovePage(int by){
  var sv=FindScroller(GridOps);if(sv==null)return;
  int start=Math.Max(0,Math.Min(GridOps.Items.Count-pageRows,(int)sv.VerticalOffset+by*pageRows));sv.ScrollToVerticalOffset(start);
 }
 static ScrollViewer FindScroller(DependencyObject d){
  if(d is ScrollViewer)return (ScrollViewer)d;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(d);i++){
   var result=FindScroller(VisualTreeHelper.GetChild(d,i));if(result!=null)return result;
  }
  return null;
 }
 void PageInfo(){
  int count=GridOps.Items.Count;
  var sv=FindScroller(GridOps);
  int start=sv==null?0:(int)sv.VerticalOffset;
  Label("PageLabel",count==0?"0":(start+1)+" – "+Math.Min(count,start+pageRows)+" / "+count);
  B("PrevTasks").IsEnabled=start>0;B("NextTasks").IsEnabled=start+pageRows<count;
 }
 void LayoutTown(bool side){
  double width=w.ActualWidth-UI<Grid>("Rail").Width;
  double height=w.ActualHeight;
  bool compact=height<800;
  var compose=UI<Border>("Compose");compose.Width=width<990?300:352;
  double space=width-58-(side?compose.Width+12:0);
  double mast=page=="Ops"?Math.Min(width*.164,Math.Max(114,height*.208)):Math.Min(150,Math.Max(105,height*.147));
  if(page=="Accounts"&&pendingRooms!=null)mast=112;
  if(side)mast=Math.Min(mast,compact?110:138);
  UI<Grid>("Backdrop").Height=UI<Grid>("Mast").Height=Math.Round(mast);
  UI<Border>("AuthCard").Margin=new Thickness(0,Math.Round(mast),0,0);
  UI<TextBlock>("Heading").FontSize=Math.Round(Math.Min(50,mast*.245));
  UI<TextBlock>("Context").Visibility=page=="Ops"||page=="Accounts"?Visibility.Collapsed:Visibility.Visible;
  UI<TextBlock>("OpsState").MaxWidth=width*.28;
  B("SelectRoom").FontSize=width>1040?19:16;
  var summary=UI<Border>("Summary");summary.Height=compact?83:height<920?109:133;
  summary.Margin=new Thickness(1,0,1,compact?8:19);
  bool dense=space<980;
  UI<UniformGrid>("SummaryStrip").Columns=space<650?3:6;
  if(space<650)summary.Height=compact?129:154;
  foreach(int id in new[]{1,2,3,4,5,6}){
   UI<TextBlock>("K"+id).FontSize=space<980?18:space<1150?24:31;
   UI<TextBlock>("Metric"+id).FontSize=dense?13:16;
   var box=UI<Viewbox>("TrendBox"+id);box.Width=dense?93:130;box.Height=height<920?21:32;
   box.Visibility=compact||space<650||UI<Canvas>("Spark"+id).Children.Count==0?Visibility.Collapsed:Visibility.Visible;
  }
  UI<StackPanel>("TaskLabel").Width=Math.Max(206,space-438);
  UI<StackPanel>("TaskLabel").LayoutTransform=space<595?new ScaleTransform(.77,.77):Transform.Identity;
  UI<Grid>("SearchBox").Width=space>960?300:space>720?182:space<540?95:124;
  UI<WrapPanel>("FilterBar").SetValue(TextBlock.FontSizeProperty,dense?13.0:15.0);
  foreach(var b in UI<WrapPanel>("FilterBar").Children.OfType<Button>())b.Padding=new Thickness(dense?7:16,6,dense?7:16,6);
  GridOps.FontSize=dense?12:space<1120?14:17;
  GridOps.Columns[0].MinWidth=103;
  GridOps.Tag=space<540?33.0:dense?52.0:space<1120?86.0:110.0;
  UI<WrapPanel>("Toolbar").Margin=new Thickness(0,compact?0:10,0,compact?6:20);
  UI<StackPanel>("TopActions").LayoutTransform=new ScaleTransform(space<620?.83:1,space<620?.83:1);
  UI<WrapPanel>("FilterBar").LayoutTransform=new ScaleTransform(space<540?.85:1,space<540?.85:1);
  double row=compact?53:height<920?57:60;
  GridOps.RowHeight=row;
  int[] wide={0,0,112,102,102,0,120,108,116,101,0,112};
  int[] slim={0,0,76,72,72,0,83,69,83,69,0,92};
  for(int i=1;i<wide.Length;i++){
   int v=dense?slim[i]:(int)Math.Round(wide[i]*Math.Min(1,space/1250));
   bool show=v!=0&&!(i==3&&space<810)&&!(space<705&&(i==6||i==7))&&!(space<575&&i==2);
   var col=GridOps.Columns[i];col.Visibility=show?Visibility.Visible:Visibility.Collapsed;
   if(space<500)v-=8;
   if(show){col.MinWidth=v;col.Width=new DataGridLength(v);}
  }
  GridOps.Columns[0].Width=new DataGridLength(Math.Max(103,space-32-GridOps.Columns.Skip(1).Where(c=>c.Visibility==Visibility.Visible).Sum(c=>c.MinWidth)));
  pageRows=Math.Max(2,(int)((height-mast-summary.Height-(compact?254:292)-(side?64:0))/row));
  GridOps.Height=42+row*pageRows;
  UI<TextBlock>("OpsStamp").Visibility=space<545?Visibility.Collapsed:Visibility.Visible;
  UI<DockPanel>("BatchButtons").Visibility=Selected.Count>0||Combo("ActionMode").SelectedIndex>0||Current!=null&&Current.Pending?Visibility.Visible:Visibility.Collapsed;
  UI<TextBlock>("OpsStamp").MaxWidth=Math.Max(100,space-380);
  UI<TextBlock>("OpsStamp").TextTrimming=TextTrimming.CharacterEllipsis;
  B("SelectRoom").MaxWidth=width*.35;
  UI<TextBlock>("Context").MaxWidth=width*.40;
  PageInfo();
 }
 class Series {
  public string At;
  public List<decimal?[]> Samples=new List<decimal?[]>();
 }
 readonly Dictionary<Guard,Series> samples=new Dictionary<Guard,Series>();
 void CollectSpark(Guard g,string[] v,bool ready){
  Series series=null;
  if(ready&&g.Partial==""){
   if(!samples.TryGetValue(g,out series))samples[g]=series=new Series();
   if(series.At!=g.At){
    series.At=g.At;
    series.Samples.Add(v.Select(x=>{decimal d;return decimal.TryParse(x,NumberStyles.Number,CultureInfo.InvariantCulture,out d)?(decimal?)d:null;}).ToArray());
    if(series.Samples.Count>24)series.Samples.RemoveAt(0);
   }
  }
  foreach(int k in new[]{1,2,3,4,5,6}){
   var canvas=UI<Canvas>("Spark"+k);canvas.Children.Clear();canvas.ToolTip=null;
   if(series==null)continue;
   var values=series.Samples.AsEnumerable().Reverse().TakeWhile(t=>t[k].HasValue).Reverse().Select(t=>(double)t[k].Value).ToList();
   if(values.Count<2)continue;
   var points=new PointCollection();double lo=values.Min(),hi=values.Max();
   for(int i=0;i<values.Count;i++)points.Add(new Point(i*130.0/(values.Count-1),lo==hi?16:28-25*(values[i]-lo)/(hi-lo)));
   var color=k==2?"#DA6947":"#69A56A";
   var curve=new PathFigure{StartPoint=points[0]};
   for(int i=1;i<points.Count;i++){
    Point a=points[i-1],b=points[i];double mid=(a.X+b.X)/2;
    curve.Segments.Add(new BezierSegment(new Point(mid,a.Y),new Point(mid,b.Y),b,true));
   }
   var area=curve.Clone();area.Segments.Add(new LineSegment(new Point(130,32),false));area.Segments.Add(new LineSegment(new Point(0,32),false));area.IsClosed=true;
   canvas.Children.Add(new Path{Data=new PathGeometry(new[]{area}),Fill=new LinearGradientBrush(((SolidColorBrush)Color(color)).Color,Colors.Transparent,90),Opacity=.26});
   canvas.Children.Add(new Path{Data=new PathGeometry(new[]{curve}),Stroke=Color(color),StrokeThickness=2.3,StrokeLineJoin=PenLineJoin.Round});
   canvas.ToolTip="当前直播间最近 "+values.Count+" 次完整读取 · 调控中任务合计";
  }
 }
}
}