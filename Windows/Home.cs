using System;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using Path=System.IO.Path;
namespace Pear {
partial class Desk {
 string category="AllRows",loadIssue="";
 bool homeReady,reading;
 void HomeSetup(){
  Click("Accounts",()=>Navigate(Managing?"Ops":"Accounts"));
  Click("NewAd",()=>Editor(1,0));
  Click("FastSmart",()=>Editor(1,2));
  Click("Manage",()=>{if(Current!=null&&Current.Automatic)Navigate("WatchCenter");else Editor(2,-1);});Click("TakeOver",()=>Editor(2,-1));
  Click("ViewOnly",()=>Editor(0,-1));
  Click("EditPicked",()=>{if(Selected.Count!=1)throw new InvalidDataException("请选一条任务");Editor(1,-1);B("FillOps").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));});
  Click("UseMat",()=>{if(Selected.Count!=1||String.IsNullOrEmpty(Selected[0].Material)||Selected[0].Material.Contains(","))throw new InvalidDataException("请先选一条单素材任务");Box("Mat").Text=Selected[0].Material;});
  GallerySetup();
  Click("CloseForm",()=>Editor(0,-1));
  for(int i=0;i<3;i++){int k=i;Click("Type"+i,()=>Combo("CreateKind").SelectedIndex=k);}
  foreach(string id in new[]{"Money","Copies"})Box(id).TextChanged+=(s,e)=>PreviewBudget();
  foreach(var n in new[]{"AllRows","LiveRows","HoldRows","BoostRows","CostRows","SmartRows"})Click(n,()=>{category=n;FilterRows();});
  Box("FindTask").TextChanged+=(s,e)=>FilterRows();
  GridOps.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e)=>{
   var btn=e.OriginalSource as Button;if(btn==null)return;var row=btn.DataContext as Line;if(row==null)return;
   Safe(()=>{GridOps.SelectedItem=row;
    if((string)btn.Tag=="detail"){
     Notice(row.Name+"\n任务 ID   "+row.Id+"\n"+row.Kind+"   ·   "+row.Status+"\n素材   "+(String.IsNullOrEmpty(row.Material)?"无":row.Material)+"\n预算   "+Engine.Fmt(row.Budget)+" 元     出价   "+Engine.Fmt(row.Bid)+"\n时长   "+row.HourText+" 小时\n消耗   "+Engine.Fmt(row.Cost)+" 元     支付单   "+row.Orders+"\n支付成交   "+Engine.Fmt(row.PayAmount)+" 元     支付 ROI   "+Engine.Fmt(row.PayRatio)+"\n净成交   "+Engine.Fmt(row.Net)+" 元     净 ROI   "+Engine.Fmt(row.Roi)+"\n"+row.Reason+"    "+(row.Lifetime?"全周期":"近三个自然日"),"任务详情");return;
    }
    if(working||Current.Active||Current.Pending)throw new InvalidDataException("请先结束托管或核对未决操作");
    GridOps.UnselectAll();GridOps.SelectedItem=row;Combo("ActionMode").SelectedIndex=1;
    Manual(row.State=="PROCESSING"?"PauseOps":"EnableOps");
   });
  }));
  w.ContentRendered+=(s,e)=>{if(!homeReady&&!test){homeReady=true;QueueRead();}};
 }
 bool inspection;
 void QueueRead(){
  if(!homeReady||test)return;
  var selected=Current;
  w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
   if(selected==null){if(Current==null&&page=="Ops")Navigate("Accounts");return;}
   if(selected==Current&&!Managing&&!working&&!selected.Active&&page=="Ops")B("RefreshOps").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  }));
 }
 void Editor(int mode,int kind){
  var g=GetGuard();
  if(g.Automatic){Navigate("WatchCenter");return;}
  if(g.Active&&mode!=2)throw new InvalidDataException("请先在托管规则中停止本计划托管");
  if(mode==1&&g.Pending)throw new InvalidDataException("请先核对未决操作");
  Combo("ActionMode").SelectedIndex=mode;
  if(kind>=0){Combo("CreateKind").SelectedIndex=kind;Box("Mat").Clear();Box("Offer").Clear();Box("Money").Text="100";Box("SpanHours").Text="24";Box("Copies").Text="1";Combo("MaterialList").SelectedIndex=-1;}
  if(mode==2&&Selected.Count>0){
   var ids=Selected.Where(x=>x.Kind==Engine.Boost).Select(x=>x.Material).Distinct().ToList();
   if(ids.Count==1&&String.IsNullOrEmpty(Box("RuleMaterial").Text)&&!g.Active)Box("RuleMaterial").Text=ids[0];
  }
  w.UpdateLayout();var scroll=UI<ScrollViewer>("Console");if(mode==2)scroll.ScrollToEnd();else {scroll.ScrollToTop();UI<ScrollViewer>("FormScroll").ScrollToTop();}
 }
 internal static string StatusText(string status){
  switch(status){case "DELIVERY_OK":return "可投放";case "LIVE_ROOM_OFF":return "已下播";case "DISABLE":return "已暂停";default:return status;}
 }
 void DisplayHome(){
  RoomButtons();var g=Current;
  if(page=="Ops")Label("Context",g==null?"连接直播间":g.R.Name);
  var rows=g==null?new List<Line>():g.Rows;
  bool loaded=g!=null&&g.At!=""&&!reading&&loadIssue=="";
  var live=rows.Where(x=>x.State=="PROCESSING").ToList();
  var sum=live.Sum(x=>x.Cost);var net=live.Sum(x=>x.Net);var paid=live.Sum(x=>x.PayAmount);
  bool full=loaded&&live.Count>0;
  var values=new[]{loaded&&(g.Partial==""||live.Count>0)?live.Count.ToString():"—",full&&live.All(x=>x.Cost.HasValue)?Engine.Fmt(sum):"—",full&&live.All(x=>x.Orders.HasValue)?live.Sum(x=>x.Orders).ToString():"—",full&&live.All(x=>x.Net.HasValue)?Engine.Fmt(net):"—",full&&live.All(x=>x.Net.HasValue&&x.Cost.HasValue)?Engine.Fmt(Engine.Ratio(net,sum)):"—",full&&live.All(x=>x.PayAmount.HasValue)?Engine.Fmt(paid):"—",full&&live.All(x=>x.PayAmount.HasValue&&x.Cost.HasValue)?Engine.Fmt(Engine.Ratio(paid,sum)):"—"};
  for(int i=0;i<7;i++)Label("K"+i,(values[i]!="—"&&(i==1||i==3||i==5)?"¥":"")+values[i]);
  CollectSpark(g,values,full);
  UI<TextBlock>("OpsState").ToolTip=g==null?"":g.Note+"  "+g.Partial+"  "+g.Api.ArtIssue;
  Label("OpsState",loaded&&!g.Pending&&g.Partial==""?"●  "+(g.Active?"托管中":"已同步"):g==null?"请在账号管理中连接千川":reading?"正在读取 "+g.R.Name+" 的任务…":loadIssue!=""?loadIssue:(loaded?StatusText(g.R.State):"未刷新")+"   ·   "+(g.Partial.Contains("缺失")?"部分数据可用":g.Note)+(g.Pending?"   有未决操作，请核对":""));
  var stamp=UI<TextBlock>("OpsStamp");
  stamp.Foreground=Color(loaded&&g.Partial!=""?"#933A23":"#526452");
  string scope=loaded?(g.Partial==""?"调控中任务合计":g.Partial.Contains("缺失")?(g.Partial.Contains("起量")?"只计素材，一键起量未读到":"只计起量，素材未读到"):g.Partial.Contains("断数")?"托管断数，含上次快照":"只计托管任务"):"";
  stamp.Text=g==null?"":loaded?scope+"   ·   近三个自然日   ·   "+g.At+" 更新":reading?"正在同步素材和一键起量":"刷新后查看最新数据";
  stamp.ToolTip=stamp.Text+(g==null?"":" "+g.Partial);
  LoadGallery(rows);
  FilterRows();
 }
 void FilterRows(){
  var g=Current;string q=Box("FindTask").Text.Trim();
  var source=g==null||reading||loadIssue!=""?new List<Line>():g.Rows;
  foreach(var n in new[]{"AllRows","LiveRows","HoldRows","BoostRows","CostRows","SmartRows"}){
   B(n).Background=Color(category==n?"#20452E":"Transparent");B(n).Foreground=Color(category==n?"White":"#314B35");
  }
  B("AllRows").Content="全部";
  var list=source.Where(x=>category=="AllRows"||category=="LiveRows"&&x.State=="PROCESSING"||category=="HoldRows"&&x.State=="DISABLE"||category=="BoostRows"&&x.Kind==Engine.Boost||category=="CostRows"&&x.Kind==Engine.Control||category=="SmartRows"&&x.Kind==Engine.Smart).Where(x=>(x.Id+" "+x.Name+" "+x.Subtitle+" "+x.Material).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).OrderByDescending(x=>x.State=="PROCESSING").ThenByDescending(x=>x.Id).ToList();
  GridOps.ItemsSource=list;
  Label("TaskNumber",list.Count.ToString());ResizeList();
  B("ExportTasks").IsEnabled=list.Count>0;
  Label("EmptyList",list.Count>0?"":reading?"正在从千川同步任务…":loadIssue!=""?"本次读取失败，请点击刷新任务":g==null?"先连接广告账户":g.At==""?"点击刷新任务读取千川数据":g.Partial!=""?"本次数据不完整，请刷新":source.Count==0?"近三天没有任务，可点击新建追投":"没有匹配任务，请修改筛选条件");
  SelectionInfo();
 }
 void PreviewBudget(){
  decimal unit;int copies=1;
  bool valid=decimal.TryParse(Box("Money").Text.Trim(),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out unit)&&unit>0
   &&(Combo("CreateKind").SelectedIndex==2||int.TryParse(Box("Copies").Text.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out copies))&&copies>0&&unit<decimal.MaxValue/copies;
  Label("DraftTotal",valid?"¥ "+(unit*copies).ToString("N2",CultureInfo.InvariantCulture):"—");
 }
 void HomeMode(){
  int mode=Combo("ActionMode").SelectedIndex;var g=Current;
  UI<Border>("EditorCard").Visibility=mode==2&&(g==null||!g.Automatic)?Visibility.Visible:Visibility.Collapsed;
  UI<Border>("Compose").Visibility=page=="Ops"&&mode==1?Visibility.Visible:Visibility.Collapsed;
  UI<FrameworkElement>("SummaryStrip").Visibility=Visibility.Visible;
  ResizeList();
  B("ClearPending").Visibility=g!=null&&g.Pending?Visibility.Visible:Visibility.Collapsed;
  B("ClearPending").IsEnabled=g!=null&&g.Pending&&!g.Active;
  B("ViewOnly").Visibility=mode==2&&g!=null&&!g.Active?Visibility.Visible:Visibility.Collapsed;
  foreach(string id in new[]{"PauseOps","EnableOps","EndOps"})B(id).Visibility=mode==1?Visibility.Visible:Visibility.Collapsed;
  foreach(string id in new[]{"FastSmart","NewAd","EditPicked"})B(id).IsEnabled=!working&&g!=null&&!g.Active&&!g.Pending;
  B("Manage").Content=g!=null&&g.Active?"管理托管":"托管规则";
  B("TakeOver").Content=g!=null&&g.Active?"查看托管":"托管所选";
  B("SelectRoom").IsEnabled=!working;B("Accounts").IsEnabled=!working||reading;B("RefreshOps").IsEnabled=!working&&g!=null&&!g.Active;
  bool smart=Combo("CreateKind").SelectedIndex==2;
  foreach(string id in new[]{"Mat","Copies","Offer"})((FrameworkElement)Box(id).Parent).Visibility=smart||id=="Offer"&&Combo("CreateKind").SelectedIndex!=1?Visibility.Collapsed:Visibility.Visible;
  UI<StackPanel>("ArtFields").Visibility=smart?Visibility.Collapsed:Visibility.Visible;
  UI<TextBlock>("SmartHint").Visibility=smart?Visibility.Visible:Visibility.Collapsed;
  for(int i=0;i<3;i++){bool on=i==Combo("CreateKind").SelectedIndex;B("Type"+i).Background=Color(on?"#2C675C":"Transparent");B("Type"+i).Foreground=Color(on?"White":"#314B35");}
  Label("EditingHint",smart?"一键起量":"追投设置");PreviewBudget();
  if(smart){B("CreateOps").Content="确认新建一键起量";}else B("CreateOps").Content="新建追投";
  B("FillOps").Visibility=B("EditOps").Visibility=Selected.Count==1?Visibility.Visible:Visibility.Collapsed;
 }
}
}