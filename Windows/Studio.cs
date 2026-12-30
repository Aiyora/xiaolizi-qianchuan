using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
namespace Pear {
partial class Desk {
 string LastRoom{get{return Path.Combine(root,"上次直播间.txt");}}
 static BitmapImage Painting(string file){
  var img=new BitmapImage();
  using(var stream=typeof(Desk).Assembly.GetManifestResourceStream(file)){
   img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=stream;img.EndInit();img.Freeze();
  }
  return img;
 }
 void SetupStudio(){
  System.Windows.Shell.WindowChrome.SetWindowChrome(w,new System.Windows.Shell.WindowChrome{
   CaptionHeight=38,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false
  });
  System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(UI<StackPanel>("CaptionKeys"),true);
  Click("MinApp",()=>SystemCommands.MinimizeWindow(w));
  Click("MaxApp",()=>{if(w.WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(w);else SystemCommands.MaximizeWindow(w);});
  Click("ExitApp",()=>w.Close());
  w.StateChanged+=(s,e)=>{SetChooser(false);CaptionState(w.WindowState==WindowState.Maximized);};
  UI<Border>("Landscape").Background=new ImageBrush(Painting("bridge.png")){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Center};
  UI<Border>("PostArt").Background=new ImageBrush(Painting("post.png")){Stretch=Stretch.UniformToFill};
  
  Garden();
  Click("ExportTasks",()=>{
   var g=GetGuard();var items=GridOps.Items.Cast<Line>().ToArray();
   if(items.Length==0)throw new InvalidDataException("当前筛选没有数据");
   var dlg=new SaveFileDialog{FileName="千川任务_"+g.R.Plan+"_"+DateTime.UtcNow.AddHours(8).ToString("yyyyMMdd_HHmm")+".csv",Filter="CSV 文件|*.csv"};
   if(dlg.ShowDialog(w)==true){
    File.WriteAllText(dlg.FileName,TaskExport(g,items),new UTF8Encoding(true));Info("已导出当前筛选的 "+items.Length+" 条任务");
   }
  });
  w.SizeChanged+=(s,e)=>ResizeList();
 }
 void SelectionInfo(){
  var sel=Selected;
  UI<DockPanel>("BatchButtons").Visibility=sel.Count>0||Combo("ActionMode").SelectedIndex>0||Current!=null&&Current.Pending?Visibility.Visible:Visibility.Collapsed;
  if(sel.Count==0){Label("Chosen","");return;}
  var total=sel.All(x=>x.Cost.HasValue)?sel.Sum(x=>x.Cost):null;
  var pay=sel.All(x=>x.PayAmount.HasValue)?sel.Sum(x=>x.PayAmount):null;
  var net=sel.All(x=>x.Net.HasValue)?sel.Sum(x=>x.Net):null;
  Label("Chosen",(sel.Count==1?"ID "+sel[0].Id:"已选 "+sel.Count+" 条")+"    消耗 "+Engine.Fmt(total)+"    支付成交 "+Engine.Fmt(pay)+"    支付 ROI "+Engine.Fmt(Engine.Ratio(pay,total))+"    净成交 "+Engine.Fmt(net)+"    净 ROI "+Engine.Fmt(Engine.Ratio(net,total)));
 }
 void ResizeList(){
  if(w.ActualHeight<1)return;
  GardenSize();bool side=Combo("ActionMode").SelectedIndex==1;
  LayoutTown(side&&page=="Ops");
 }
 static string TaskExport(Guard g,Line[] items){
  var sb=new StringBuilder("直播间,广告主,主计划,读取时间,数据范围,任务ID,任务名称,类型,状态,素材ID,预算,时长,出价,消耗,支付单,支付成交,支付ROI,净成交,净ROI,规则\r\n");
  Func<decimal?,string> val=n=>n.HasValue?n.Value.ToString("0.##",CultureInfo.InvariantCulture):"";
  foreach(var x in items){
   sb.AppendLine(String.Join(",",new[]{g.R.Name,"ID "+g.R.Account,"ID "+g.R.Plan,g.At,"近三个自然日 "+g.Partial,"ID "+x.Id,x.Name,x.Kind,x.Status,String.IsNullOrEmpty(x.Material)?"":"ID "+x.Material,val(x.Budget),val(x.Hours),val(x.Bid),val(x.Cost),val(x.Orders),val(x.PayAmount),val(x.PayRatio),val(x.Net),val(x.Roi),x.Reason}.Select(Csv)));
  }
  return sb.ToString();
 }
}
}