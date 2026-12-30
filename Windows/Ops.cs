using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
namespace Pear {
partial class Desk {
 List<Guard> guards=new List<Guard>();
 string RoomsFile{get{return Path.Combine(root,"直播间.json");}}
 string auth="";
 ComboBox Combo(string name){return UI<ComboBox>(name);}
 Guard Current{get{return guards.FirstOrDefault(g=>g.R==Combo("Rooms").SelectedItem);}}
 DataGrid GridOps{get{return UI<DataGrid>("Tasks");}}
 List<Line> Selected{get{return GridOps.SelectedItems.Cast<Line>().ToList();}}
 bool working;
 string editing;
 DispatcherTimer pulse=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 void SetupOps(){
  HomeSetup();SetupWatch();
  Combo("Rooms").SelectionChanged+=(s,e)=>Safe(()=>{if(rebinding)return;SelectProfile();Box("Mat").Clear();Combo("ActionMode").SelectedIndex=Current!=null&&Current.Active?2:0;if(homeReady&&!test&&!inspection&&Current!=null)Store(LastRoom,Current.R.Key);loadIssue="";category="AllRows";Box("FindTask").Clear();UpdatePanel(true);if(page=="WatchCenter")FillWatch();if(!Managing&&Current!=null&&!Current.Active&&Current.At=="")QueueRead();});
  Combo("ActionMode").SelectionChanged+=(s,e)=>Safe(()=>{
   if(Current!=null&&Current.Active&&Combo("ActionMode").SelectedIndex!=2){Combo("ActionMode").SelectedIndex=2;Info("请先停止该直播间的托管");return;}Modes();
  });
  Combo("CreateKind").SelectionChanged+=(s,e)=>Modes();
  GridOps.SelectionChanged+=(s,e)=>{editing=null;var l=Selected;B("FillOps").Visibility=B("EditOps").Visibility=l.Count==1?Visibility.Visible:Visibility.Collapsed;SelectionInfo();};
  Click("Pick",()=>{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="授权文件|*.json"};if(dlg.ShowDialog(w)==true){auth=dlg.FileName;HintFile();}});
  Click("AddKey",()=>{
   var input=UI<PasswordBox>("NewKey");string key=input.Password.Trim();input.Clear();
   if(String.IsNullOrWhiteSpace(key)||key.Any(Char.IsControl))throw new InvalidDataException("授权不能为空");
   var folder=Path.Combine(root,"账号授权");
   string file=Path.Combine(folder,Guid.NewGuid().ToString("N")+".dpapi");
   var source=new Trade(new Room{File=file,Account=Box("AdvFilter").Text.Trim()},key);
   List<Room> found=null;
   Work(()=>{found=source.Discover();Directory.CreateDirectory(folder);File.WriteAllBytes(file,System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(key),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));},()=>{auth=file;Merge(found);HintFile();Info("授权已验证并按当前 Windows 用户加密存储");});
  });
  Click("Scan",()=>{
   if(String.IsNullOrEmpty(auth))throw new InvalidDataException("请选择授权文件，或展开新增授权输入 API Key");string explicitId=Box("AdvFilter").Text.Trim();var source=new Trade(new Room{File=auth,Account=explicitId});
   List<Room> rooms=null;
   Work(()=>rooms=source.Discover(),()=>{Merge(rooms);Info("已读取 "+rooms.Count+" 个直播计划");});
  });
  Click("Forget",()=>{
   var chosen=LocalSelection();if(chosen.Length==0)return;
   PreviewRemoval(chosen);
  });
  Click("AllOps",()=>{
   var all=guards.ToArray();
   if(all.Any(x=>x.Active))throw new InvalidDataException("有托管运行中，请按直播间单独查看，以免阻塞托管");
   Work(()=>{foreach(var g in all){
    try{g.Api.Interactive=true;g.Refresh(RulesFor(g));g.Note="已刷新";}
    catch(Exception ex){g.Rows.Clear();g.At="";g.Note=Error(ex);}
    finally{g.Api.Interactive=false;}
   }},()=>UpdatePanel(false));
  });
  Click("RefreshOps",()=>{var g=GetGuard();if(g.Active)throw new InvalidDataException("该计划由托管自动刷新");var p=RulesFor(g);reading=true;loadIssue="";DisplayHome();Work(()=>{g.Api.Interactive=true;try{g.Refresh(p);}finally{g.Api.Interactive=false;}},()=>{reading=false;g.Note="已同步";UpdatePanel(false);});});
  Click("LogOps",()=>{
   var g=GetGuard();var file=g.FileAt("记录.txt");
   var text=File.Exists(file)?String.Join(Environment.NewLine,File.ReadLines(file).Reverse().Take(100)):"本机尚未对该计划执行调控。";
   Confirm(g.R.Name+" · 最近 100 条操作记录","",null,new TextBox{Text=text,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Background=System.Windows.Media.Brushes.Transparent,BorderThickness=new Thickness(0),Margin=new Thickness(20)});
  });
  Click("ClearPending",()=>{
   var g=GetGuard();if(!g.Pending||g.Active)throw new InvalidDataException("没有可核对的未决操作");
   var json=File.ReadAllText(g.FileAt("未决.json"));
   Work(()=>g.Refresh(RulesFor(g)),()=>{
    UpdatePanel(false);
    if(Ask(g.R.Title+"\n"+json+"\n已刷新列表。仅在逐项核对千川后台、确认结果后解除锁定。不会重发。")){g.Log("人工核对解锁 "+json);File.Delete(g.FileAt("未决.json"));UpdatePanel(false);}
   });
  });
  Click("Legacy",()=>SetStrategy(new Strategy{Max=3,Cap=300,Replace=false,Best=true}));
  Click("Defaults",()=>SetStrategy(new Strategy()));
  Click("SaveOps",()=>{var g=GetGuard();if(g.Active)return;var p=GetStrategy();Store(g.FileAt("规则.json"),Engine.Json(p));foreach(var l in g.Rows)l.Reason=p.Decide(l);GridOps.Items.Refresh();Info("已保存 "+g.R.Name+" 独立规则，未启动托管");});
  Click("FillOps",()=>{
   if(Selected.Count!=1)throw new InvalidDataException("请选择一条任务");var l=Selected.Single();editing=GetGuard().R.Key+l.Fingerprint();Combo("CreateKind").SelectedIndex=l.Kind==Engine.Smart?2:l.Kind==Engine.Control?1:0;
   Box("Mat").Text=l.Material;Box("Money").Text=l.Budget.ToString();Box("SpanHours").Text=l.Hours.ToString();Box("Offer").Text=l.Bid.ToString();
  });
  Click("CreateOps",CreateOps);
  foreach(string name in new[]{"PauseOps","EnableOps","EndOps","EditOps"})Click(name,()=>Manual(name));
  Click("ArmOps",()=>Arm(false));Click("ResumeOps",()=>Arm(true));
  Click("StopOps",()=>{var g=GetGuard();if(g.Active){g.Stop("已停止托管，广告状态保持不变");UpdatePanel(true);}});
  if(File.Exists(RoomsFile))foreach(var r in new JavaScriptSerializer().Deserialize<Room[]>(File.ReadAllText(RoomsFile)))guards.Add(new Guard(r,root){Notice=QueueNotice});
  if(!test&&!inspection)foreach(var g in guards)try{g.RestoreWatch();}catch(Exception ex){g.Note="智能托管恢复失败 · "+Error(ex);Info(g.Note);}
  BindRooms(false);ListLocal();HintFile();
  pulse.Tick+=(s,e)=>{
   if(working||test||inspection||asking)return;
   var g=guards.Where(x=>x.Active&&x.Next<=DateTime.UtcNow).OrderBy(x=>x.Next).FirstOrDefault();
   if(g!=null)Work(()=>{g.Api.InGuard=true;try{g.Poll();}finally{g.Api.InGuard=false;}},()=>{if(g==Current)UpdatePanel(false);else Modes();if(!g.Active)Info(g.R.Name+" "+g.Note);});
  };
  if(!test)pulse.Start();
  SetupExit();
 }
 void Inspect(string folder){
  Navigate("Ops");var g=GetGuard();
  w.ShowActivated=false;w.ShowInTaskbar=false;w.Opacity=0;w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-4000;w.Top=-4000;
  var frame=new DispatcherFrame();var start=DateTime.UtcNow;
  var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
  wait.Tick+=(s,e)=>{if((homeReady&&!working&&(g.At!=""||loadIssue!=""))||(DateTime.UtcNow-start).TotalSeconds>125)frame.Continue=false;};
  wait.Start();w.Show();Dispatcher.PushFrame(frame);wait.Stop();
  if(g.At=="")throw new InvalidDataException("启动读取未成功 "+loadIssue);
  File.WriteAllText(Path.Combine(folder,"只读验收.txt"),g.R.Name+"  "+g.R.Plan+" "+g.R.State+" 任务 "+g.Rows.Count+" 调控中 "+g.Rows.Count(x=>x.State=="PROCESSING")+"  "+g.Api.Request+g.Partial);
  var art=library.Take(6).ToArray();foreach(var item in art){var pic=item.Picture;}
  start=DateTime.UtcNow;frame=new DispatcherFrame();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
  timer.Tick+=(s,e)=>{if(art.All(a=>a.Picture==null||!a.Picture.IsDownloading)||(DateTime.UtcNow-start).TotalSeconds>10)frame.Continue=false;};
  timer.Start();Dispatcher.PushFrame(frame);timer.Stop();
  File.AppendAllText(Path.Combine(folder,"只读验收.txt")," 素材 "+library.Count+" 已解码 "+art.Count(a=>a.Picture!=null&&!a.Picture.IsDownloading&&a.Picture.PixelWidth>1));
  Picture(folder,"投放中心实测");B("FastSmart").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Picture(folder,"一键起量");Editor(1,0);if(library.Count>0){Combo("MaterialList").SelectedIndex=0;if(Box("Mat").Text!=library[0].Id)throw new Exception("素材未同步");Box("Mat").Text="";if(Combo("MaterialList").SelectedIndex!=-1)throw new Exception("封面残留");Box("Mat").Text=library[0].Id;if(Combo("MaterialList").SelectedIndex!=0)throw new Exception("未匹配封面");}UI<ScrollViewer>("Console").ScrollToEnd();Picture(folder,"手动调控");B("LiveRows").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));GridOps.SelectedIndex=0;B("Type1").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));w.UpdateLayout();Picture(folder,"选中追投");w.Width=960;w.Height=680;w.UpdateLayout();Picture(folder,"窄屏追投");w.Width=1280;w.Height=858;w.UpdateLayout();Combo("ActionMode").SelectedIndex=2;w.UpdateLayout();UI<ScrollViewer>("Console").ScrollToEnd();Picture(folder,"自动托管");Editor(0,-1);w.Width=960;w.Height=680;w.UpdateLayout();Picture(folder,"紧凑窗口");w.Close();
 }
 void HintFile(){Label("FileHint","授权文件  "+Path.GetFileName(auth)+"   ·   输入框留空读已授权账户，或输入广告主 ID。选文件后点读取授权。");}
 void Merge(List<Room> rooms){
  foreach(var r in rooms){
   var old=guards.FirstOrDefault(x=>x.R.Key==r.Key);
   if(old!=null&&(old.Active||old.Pending))continue;
   if(old!=null)guards.Remove(old);guards.Add(new Guard(r,root){Notice=QueueNotice});
  }
  BindRooms(true);Navigate("Ops");
 }
 void BindRooms(bool save){
  if(save)Store(RoomsFile,Engine.Json(guards.Select(g=>g.R).ToArray()));
  Combo("Rooms").ItemsSource=guards.Select(x=>x.R).ToArray();
  var last=!test&&!inspection&&File.Exists(LastRoom)?File.ReadAllText(LastRoom):"";
  Combo("Rooms").SelectedIndex=guards.Count==0?-1:Math.Max(0,guards.FindIndex(g=>g.R.Key==last));UpdatePanel(true);
 }
 Guard GetGuard(){if(Current==null)throw new InvalidDataException("请先读取授权并选择计划");return Current;}
 bool asking;
 bool Ask(string msg){return Confirm("确认操作",msg,"确认");}
 void Modes(){
  int mode=Combo("ActionMode").SelectedIndex;bool manual=mode==1,auto=mode==2;
  var g=Current;bool enabled=g!=null&&!g.Active&&!g.Pending;
  UI<Border>("Compose").Visibility=manual?Visibility.Visible:Visibility.Collapsed;
  UI<StackPanel>("AutoPanel").Visibility=auto?Visibility.Visible:Visibility.Collapsed;
  UI<TextBlock>("ReadHint").Visibility=mode==0?Visibility.Visible:Visibility.Collapsed;
  foreach(string n in new[]{"PauseOps","EnableOps","EndOps","CreateOps","EditOps","FillOps"})B(n).IsEnabled=manual&&enabled;
  foreach(string n in new[]{"ArmOps","ResumeOps","SaveOps","Defaults","Legacy"})B(n).IsEnabled=auto&&enabled;
  foreach(var f in typeof(Strategy).GetFields())UI<Control>((f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name)).IsEnabled=enabled;
  B("RefreshOps").IsEnabled=g!=null&&!g.Active;B("StopOps").IsEnabled=g!=null&&g.Active;B("ClearPending").IsEnabled=manual&&g!=null&&g.Pending;
  Box("Offer").IsEnabled=Combo("CreateKind").SelectedIndex==1;Box("Mat").IsEnabled=Box("Copies").IsEnabled=Combo("CreateKind").SelectedIndex!=2;
  UI<DataGrid>("Overview").ItemsSource=guards.Select(x=>new {Name=x.R.Name,Account=x.R.Account,Status=StatusText(x.R.State),Count=x.At==""||x.Partial!=""?"—":x.Rows.Count(l=>l.State=="PROCESSING").ToString(),Managed=x.Active?"开启":"关闭",At=x.At+" "+x.Note+" "+x.Partial}).ToList();
  HomeMode();
  int nActive=guards.Count(x=>x.Active);
  Label("Badge",nActive>0?"●   托管中 "+nActive+" 间":manual?"●   手动调控":auto?"●   托管未启动":"●   只读模式");
 }
 void UpdatePanel(bool load){
  var g=Current;
  if(load)SetStrategy(g==null?new Strategy():g.Active?g.Batch.Rule:RulesFor(g));
  DisplayHome();
  Modes();WatchState();
 }
 Strategy RulesFor(Guard g){return g.Load<Strategy>("规则.json")??new Strategy();}
 void SetStrategy(Strategy p,string prefix=""){
  foreach(var f in typeof(Strategy).GetFields())if(f.FieldType==typeof(bool))UI<CheckBox>(prefix!=""?prefix+f.Name:(f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name)).IsChecked=(bool)f.GetValue(p);else Box(prefix!=""?prefix+f.Name:(f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name)).Text=Convert.ToString(f.GetValue(p),CultureInfo.InvariantCulture);
 }
 decimal Number(string n){decimal v;if(!decimal.TryParse(Box(n).Text.Trim(),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v))throw new InvalidDataException("请填写正确金额、时长或间隔");return v;}
 int Integer(string n){int v;if(!int.TryParse(Box(n).Text.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out v))throw new InvalidDataException("条数及间隔请填整数");return v;}
 Strategy GetStrategy(string prefix=""){
  var p=new Strategy();
  foreach(var f in typeof(Strategy).GetFields()){
   object v;if(f.FieldType==typeof(bool))v=UI<CheckBox>(prefix!=""?prefix+f.Name:(f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name)).IsChecked==true;else if(f.FieldType==typeof(int))v=Integer(prefix!=""?prefix+f.Name:(f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name));else if(f.FieldType==typeof(decimal))v=Number(prefix!=""?prefix+f.Name:(f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name));else v=Box(prefix!=""?prefix+f.Name:(f.Name=="Material"||f.Name=="Paid"?"Rule"+f.Name:f.Name)).Text.Trim();f.SetValue(p,v);
  }
  p.Check();return p;
 }
 async void Work(Action action,Action done){
  if(working){Info("另一个请求正在核对，未提交本次操作");return;}var target=Current;bool query=reading;working=true;WatchState();if(query)ReadControls(true);else {UI<FrameworkElement>("Console").IsEnabled=false;UI<Border>("AuthCard").IsEnabled=false;}HomeMode();
  try{if(page=="Ops")Info("正在请求千川并核对结果…");await Task.Run(action);if(query&&target!=Current)return;if(page=="Ops")Info("已完成");done();}
  catch(Exception ex){if(query&&target!=Current)return;if(reading){reading=false;loadIssue=Error(ex);Info(loadIssue);}else Info(Error(ex)+" · 请检查记录");if(Current!=null)Current.Note=Error(ex);UpdatePanel(false);}
  finally{working=false;if(query){ReadControls(false);if(target!=Current){reading=false;UpdatePanel(false);Info("当前直播间未重新请求，点击刷新任务可获取最新数据");}}UI<FrameworkElement>("Console").IsEnabled=true;UI<Border>("AuthCard").IsEnabled=pendingRooms==null;HomeMode();WatchState();}
 }
 string Kind(){return new[]{Engine.Boost,Engine.Control,Engine.Smart}[Combo("CreateKind").SelectedIndex];}
 Guard ManualGuard(){
  var g=GetGuard();g.Ready();if(g.Active||Combo("ActionMode").SelectedIndex!=1)throw new InvalidDataException("请先切换到手动调控");return g;
 }
 void CreateOps(){
  var g=ManualGuard();string kind=Kind(),mat=kind==Engine.Smart?"":Box("Mat").Text.Trim();
  int count=kind==Engine.Smart?1:Integer("Copies");if(count<1)throw new InvalidDataException("至少一条");
  decimal budget=Number("Money"),h=Number("SpanHours"),bid=kind==Engine.Control?Number("Offer"):0;
  Trade.Create(g.R,kind,mat,budget,h,bid,"校验");
  if(!Ask(g.R.Title+"\n"+kind+" "+mat+"   "+count+" 条 × "+budget+" 元，每条 "+h+" 小时"+(bid>0?"  出价 "+bid:"")+"\n新增预算合计 "+count*budget+" 元。确认提交？"))return;
  Work(()=>{for(int i=0;i<count;i++)g.Buy(kind,mat,budget,h,bid,"手动第 "+(i+1)+"/"+count+" 条");g.Refresh(RulesFor(g));},()=>{g.Note="已回查新建 "+count+" 条";UpdatePanel(false);});
 }
 void Manual(string button){
  var g=ManualGuard();var rows=Selected;
  if(rows.Count==0)throw new InvalidDataException("请先选择任务");
  string op=button=="PauseOps"?"PAUSE":button=="EnableOps"?"ENABLE":button=="EndOps"?"DISABLE":"EDIT";
  bool edit=op=="EDIT";
  if(edit&&(rows.Count!=1||rows[0].Kind!=Kind()||editing!=g.R.Key+rows[0].Fingerprint()))throw new InvalidDataException("修改前请选择一条同类型任务并带入参数");
  decimal budget=edit?Number("Money"):0,h=edit?Number("SpanHours"):0,bid=edit&&Kind()==Engine.Control?Number("Offer"):0;
  string msg=edit?"原时长 "+rows[0].Hours+" 小时，原出价 "+rows[0].Bid+"\n新预算 "+budget+" 元，时长 "+h+" 小时"+(bid>0?"，出价 "+bid:""):op=="DISABLE"?"终止后不可恢复":op=="ENABLE"?"恢复后将继续消耗预算":"暂停所选任务";
  if(!Ask(g.R.Title+"\n"+msg+" · "+rows.Count+" 条\n"+String.Join("\n",rows.Select(x=>x.Kind+" "+x.Id+"  原预算 "+x.Budget))))return;
  Work(()=>{foreach(var x in rows)g.Change(x,op,budget,h,bid,"手动");g.Refresh(RulesFor(g));},()=>{g.Note="已回查 "+rows.Count+" 条";UpdatePanel(false);});
 }
 void Arm(bool resume){
  var g=GetGuard();var p=GetStrategy();var selected=Selected;
  if(selected.Count==0)throw new InvalidDataException("请先选择托管任务");if(g.Active||Combo("ActionMode").SelectedIndex!=2)return;
  if(!Ask(g.R.Title+"\n"+(resume?"沿用上批剩余额度":"新批次，独立授权额度")+" · "+selected.Count+" 条\n"+String.Join("、",selected.Select(x=>x.Id))+"\n放量无单 ≥ "+p.Zero+"，起量无单 > "+p.SmartZero+"；有单满 "+p.Paid+" 且净 ROI 低于 "+p.Roi+" 暂停。控成本仅观察。\n放量最多补 "+p.Max+" 条 "+p.Material+"，目标 "+p.Target+" 条。择优暂停 "+(p.Best?"开启":"关闭")+"。起量终止旧任务并替换一次 "+(p.Replace?"允许":"关闭")+"\n每条 "+p.Budget+" 元 / "+p.Hours+" 小时，追加总上限 "+p.Cap+" 元。每 "+p.Period+" 秒检查。"+(p.Protect?"断数满 "+p.Timeout+" 秒且连续失败 "+p.Failures+" 次保护暂停。":"不启用断数保护。")))return;
  Work(()=>{g.Live();var fresh=g.Refresh(p);if(!selected.All(x=>fresh.Any(l=>l.Fingerprint()==x.Fingerprint()&&l.State=="PROCESSING")))throw new InvalidDataException("任务已经变化，请刷新");g.Arm(selected,p,resume);Store(g.FileAt("规则.json"),Engine.Json(p));},()=>UpdatePanel(true));
 }
}
}