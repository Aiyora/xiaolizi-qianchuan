using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using Path=System.IO.Path;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
partial class Desk {
 Window w;
 T UI<T>(string n) where T:class{return (T)w.FindName(n);}
 Button B(string n){return UI<Button>(n);}
 TextBox Box(string n){return UI<TextBox>(n);}
 void Label(string key,string val){UI<TextBlock>(key).Text=val;}
 void Info(string s){Label("Footer",s);if(Managing)Label("AccountInfo",s); }
 void Click(string n,Action a){B(n).Click+=(s,e)=>Safe(a);}
 void Safe(Action a){try{a();}catch(Exception ex){Info("未完成 · "+Error(ex));if(test)throw;}}
 internal static string Error(Exception e){return e is InvalidDataException?e.Message:e is FileNotFoundException?"找不到文件，请核对数据连接":e is System.Net.WebException?"网络请求失败 "+((System.Net.WebException)e).Status:e.GetType().Name+"，请检查文件格式和读写权限";}
 static Brush Color(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Xiaolizi","QianchuanShare");
 string archive="";
 string adv=Engine.Adv,plan=Engine.Plan,keyfile=Engine.Credential;
 DateTime since=Beijing.Date,until=Beijing.Date;
 bool MultiDay{get{return since<until;}}
 string preset="TodayDetail";
 readonly string[] quickDates={"TodayDetail","YesterdayDetail","Days3","Days7","Days30","ThisMonth","LastMonth"};
 string RangeLabel{get{return DayKey+(MultiDay?" 至 "+until.ToString("yyyy-MM-dd"):"");}}
 List<Record> byDay=new List<Record>();
 string kind=Engine.Smart,page="Detail";
 List<Frame> frames=new List<Frame>();
 List<Record> data=new List<Record>();
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromHours(1)};
 bool online,busy,test,scheduled;
 DataGrid table;
 string Config{get{return Path.Combine(root,"settings.json");}}
 void Init(){
  w=(Window)XamlReader.Parse(Engine.Resource("Main.xaml"));table=UI<DataGrid>("Table");
  SetupStudio();
  SetupProfile();SetupGuide();
  foreach(string n in new[]{"Detail","Trend","Setup","Rules","Ledger","Ops","Mail","WatchCenter"})Click(n,()=>Navigate(n));
  Click("Smart",()=>Load(Engine.Smart));Click("Material",()=>Load(Engine.Boost));Click("Cost",()=>Load(Engine.Control));
  var picker=UI<DatePicker>("DetailDate");picker.DisplayDateEnd=Beijing.Date;picker.SelectedDate=since;
  picker.CalendarOpened+=(s,e)=>picker.DisplayDateEnd=Beijing.Date;
  picker.SelectedDateChanged+=(s,e)=>Safe(()=>{if(picker.SelectedDate.HasValue&&(MultiDay||picker.SelectedDate!=since))ChooseDate(picker.SelectedDate.Value);});
  foreach(var n in quickDates)Click(n,()=>QuickRange(n,Beijing.Date));
  B("Local").Visibility=Visibility.Collapsed;Click("Cache",()=>Load(kind));Click("Fetch",()=>Fetch());Click("Save",Save);
  Click("Customize",()=>{if(Current==null){Navigate("Accounts");return;}Navigate("Ops");Editor(2,-1);});
  Click("ManageLogin",()=>Navigate("Accounts"));
  Click("Export",Export);Click("Evaluate",Evaluate);
  UI<Canvas>("Plot").SizeChanged+=(s,e)=>Plot();
  table.SelectionChanged+=(s,e)=>{var row=table.SelectedItem as Record;if(row!=null)Info(row.Name+"   ·   "+row.Id+"   ·   "+row.Hint);};
  timer.Tick+=(s,e)=>{if(since!=Beijing.Date){StopTimer();Info("已跨日，定时查询停止");return;}if(!busy&&timer.IsEnabled)Fetch();};
  var p0=Engine.Policy;
  Label("Explain",String.Format("无支付单时，素材放量满 {0} 元、一键起量超过 {0} 元才建议暂停。\n已有支付单时，消耗满 {1} 元且净 ROI 低于 {2} 才建议暂停。控成本仅观察。",p0["zeroOrderCost"],p0["paidMinCost"],p0["minNetROI"]));
  SetupOps();SetupDaily();RouteSetup();SetupLedger();SelectProfile();Safe(()=>Load(kind));
 }
 void Navigate(string n,string ruleId=null){
  if((n=="Mail"||n=="Ledger")&&billing==null){Navigate("Setup");Info("先绑定报表直播间并重启，再使用账本和消息中心");return;}
  w.Title="小梨子 · 千川助手（通用版）";
  page=n;GardenPage(n);
  UI<ScrollViewer>("WatchPage").Visibility=n=="WatchCenter"?Visibility.Visible:Visibility.Collapsed;
  UI<Grid>("MailPage").Visibility=n=="Mail"?Visibility.Visible:Visibility.Collapsed;
  UI<Border>("Compose").Visibility=n=="Ops"&&Combo("ActionMode").SelectedIndex==1?Visibility.Visible:Visibility.Collapsed;
  UI<TextBlock>("Footer").Foreground=Color("#425637");
  if(n=="Mail")OpenJobs(ruleId);
  bool report=n=="Detail"||n=="Trend";
  foreach(string t in new[]{"Detail","Trend","Setup","Rules","Ledger","Ops","Mail"})B(t).Background=Color(t==n?"#DCE8CE":"Transparent");
  foreach(string t in new[]{"Report","Settings","Calculator","Book","Console"})UI<FrameworkElement>(t).Visibility= (t=="Console"?n=="Ops":t=="Report"?report:t=="Settings"?n=="Setup":t=="Book"?n=="Ledger":n=="Rules")?Visibility.Visible:Visibility.Collapsed;
  B("Fetch").Visibility=B("Export").Visibility=report?Visibility.Visible:Visibility.Collapsed;
  UI<FrameworkElement>("TopActions").Visibility=n=="Ops"?Visibility.Visible:Visibility.Collapsed;
  Label("Heading",n=="WatchCenter"?"智能托管中心":n=="Accounts"?"账号管理":n=="Mail"?"消息中心":n=="Ops"?"直播投放":n=="Detail"?"追投明细":n=="Trend"?"时段复盘":n=="Rules"?"规则试算":n=="Ledger"?"经营账本":"数据连接");
  ResizeList();
  Label("Context",n=="Mail"?billing.Name+"   ·   企业微信与飞书":n=="Ops"&&Current!=null?Current.R.Name:n=="Ledger"?billing.Name+"   ·   06:00 交接":n=="Rules"?"按当前直播间的规则预演，不修改广告":"小梨子   /   千川助手");
  if(n=="Accounts")Label("AccountInfo","");else Info("北京时间    ·    小梨子  0.11.3 通用");
  if(n=="WatchCenter"){FillWatch();WatchState();}
  if(report)Render();
  if(n=="Setup"){
   Label("Binding",billing==null?"尚未绑定报表": "当前报表  ·  "+billing.Name);Box("AuthorId").Text=Current==null?"":Current.R.Aweme??"";Box("BrandPlans").Text=billing!=null&&Current!=null&&billing.Key==Current.R.Key?billing.BrandIds:"";
   Label("LocalProfile",Current==null?"尚未选择直播间":Current.R.Name+(File.Exists(Current.R.File)?"    ·    已沿用本机授权文件":"    ·    授权文件未找到"));
   Box("Account").Text=adv;Box("Plan").Text=plan;Box("KeyFile").Text=keyfile;Box("Archive").Text=archive;
   UI<DatePicker>("Since").SelectedDate=since;UI<CheckBox>("TimerBox").IsChecked=scheduled;
  }
  if(n=="Rules"){
   var p=Current==null?new Strategy():RulesFor(Current);
   Label("Explain",(Current==null?"默认规则":Current.R.Name+"  /  已保存规则")+"  ·  放量无单 ≥ "+p.Zero+" 元，起量无单 > "+p.SmartZero+" 元。有单消耗满 "+p.Paid+" 元且净 ROI 低于 "+p.Roi+" 暂停，控成本只观察。");Label("Result","填写左侧数据后，点击「试算止损」");
  }
  if(n=="Ledger"){UpdateMonth();ScheduleLabel();}
 }
 void StopTimer(){timer.Stop();scheduled=false;}
 void QuickRange(string name,DateTime today){
  var first=new DateTime(today.Year,today.Month,1);
  switch(name){
   case "YesterdayDetail": ChooseDate(today.AddDays(-1));break;
   case "ThisMonth": SelectRange(first,today,name);break;
   case "LastMonth": SelectRange(first.AddMonths(-1),first.AddDays(-1),name);break;
   default: SelectRange(today.AddDays(name=="Days3"?-2:name=="Days7"?-6:name=="Days30"?-29:0),today,name);break;
  }
 }
 void ChooseDate(DateTime date){
  SelectRange(date.Date,date.Date,date.Date==Beijing.Date?"TodayDetail":date.Date==Beijing.Date.AddDays(-1)?"YesterdayDetail":"");
 }
 void SelectRange(DateTime start,DateTime end,string name){
  if(busy)return;
  since=start;until=end;preset=name;
  var picker=UI<DatePicker>("DetailDate");picker.DisplayDateEnd=Beijing.Date;picker.SelectedDate=MultiDay?(DateTime?)null:since;
  UI<TextBlock>("RangeDateHint").Visibility=MultiDay?Visibility.Visible:Visibility.Collapsed;
  Load(kind);
 }





 bool oldArchive;
 string DayKey{get{return since.ToString("yyyy-MM-dd");}}
 void Load(string type,bool legacy=false){
  if(busy)return;
  StopTimer();kind=type;online=false;oldArchive=legacy;frames.Clear();byDay.Clear();Navigate(page=="Trend"?"Trend":"Detail");
  if(Current!=null)ReadPeriod();
  Render();
 }




 string CachePath {get{return Path.Combine(root,Engine.CacheName(adv,plan,kind,since,until));}}
 void ReadPeriod(){
  var rows=new List<Frame>();

  var daily=new List<Record>();
  for(var d=since;d<=until;d=d.AddDays(1)){
   var file=Path.Combine(root,Engine.CacheName(adv,plan,kind,d,d));
   if(File.Exists(file))rows.AddRange(File.ReadLines(file).Where(x=>!String.IsNullOrWhiteSpace(x)).Select(x=>Engine.DecodeForProfile(x,kind,adv,plan)));
   if(!MultiDay)continue;
   var day=d.ToString("yyyy-MM-dd");
   var snap=rows.Where(x=>x.Start==day&&x.End==day).OrderBy(x=>x.At).LastOrDefault();
   if(snap==null)continue;
   var r=snap.Total();r.Name=r.Id=day;r.Kind=snap.Items.Count+" 条";r.Hint=snap.Items.Count==0?"无任务":"单日累计";daily.Add(r);
  }
  if(MultiDay&&File.Exists(CachePath))rows.AddRange(File.ReadLines(CachePath).Where(x=>!String.IsNullOrWhiteSpace(x)).Select(x=>Engine.DecodeForProfile(x,kind,adv,plan)));
  frames=rows.Where(x=>x.Start==DayKey&&x.End==until.ToString("yyyy-MM-dd")).OrderBy(x=>x.At).ToList();
  byDay=daily;








 }







 void Save(){
  if(busy)return;
  string acct=Box("Account").Text.Trim(),ad=Box("Plan").Text.Trim();
  var ds=UI<DatePicker>("Since").SelectedDate;
  if(!System.Text.RegularExpressions.Regex.IsMatch(acct,@"^[1-9][0-9]{5,19}$")||!System.Text.RegularExpressions.Regex.IsMatch(ad,@"^[1-9][0-9]{5,19}$"))throw new InvalidDataException("请核对广告主及主计划数字 ID");
  if(!ds.HasValue||ds.Value>DateTime.UtcNow.AddHours(8).Date)throw new InvalidDataException("请填写有效起始日");
  bool run=UI<CheckBox>("TimerBox").IsChecked==true;
  Directory.CreateDirectory(root);
  var settings=new {adv=acct,plan=ad,since=ds.Value.ToString("yyyy-MM-dd"),keyfile=Box("KeyFile").Text.Trim(),archive=Box("Archive").Text.Trim()};
  File.WriteAllText(Config,Engine.Json(settings));
  adv=acct;plan=ad;keyfile=settings.keyfile;archive=settings.archive;
  ChooseDate(ds.Value);scheduled=run&&since==Beijing.Date;Info("日期已保存。点击查询千川获取单日数据。"+(scheduled?"有在投任务时启动按小时查询。":""));

 }
 async void Fetch(){
  if(Current==null){Navigate("Accounts");Info("请先验证自己的千川授权");return;}
  if(busy||test)return;
  busy=true;B("Fetch").IsEnabled=false;B("Save").IsEnabled=false;UI<WrapPanel>("DateBar").IsEnabled=UI<WrapPanel>("KindBar").IsEnabled=false;
  Info("正在查询 "+kind+" · "+RangeLabel+"，遇到限流将自动等待重试");
  try{
   bool daily=MultiDay&&page=="Trend";
   var live=await Task.Run(()=>Engine.Fetch(kind,adv,plan,since,keyfile,root,until));
   oldArchive=false;online=true;ReadPeriod();
   if(daily){
    for(var d=since;d<=until;d=d.AddDays(1)){
     if(d!=Beijing.Date&&byDay.Any(r=>r.Id==d.ToString("yyyy-MM-dd")))continue;
     Info("补查单日明细  "+d.ToString("MM/dd")+"  ·  "+RangeLabel);
     var day=d;await Task.Delay(2100);
     await Task.Run(()=>Engine.Fetch(kind,adv,plan,day,keyfile,root,day));
    }
    ReadPeriod();
   }



   if(!live.Items.Any(x=>x.State=="PROCESSING")||live.Items.Any(x=>x.State=="LIVE_ROOM_OFF"))StopTimer();
   else if(scheduled)timer.Start();
   if(page=="Detail"||page=="Trend")Render();
  }catch(Exception e){StopTimer();if(MultiDay&&online){ReadPeriod();if(page=="Detail"||page=="Trend")Render();}Info("查询未完成，已保留可用记录 · "+Error(e));}
  finally{busy=false;B("Fetch").IsEnabled=true;B("Save").IsEnabled=true;UI<WrapPanel>("DateBar").IsEnabled=UI<WrapPanel>("KindBar").IsEnabled=true;}
 }
 void Render(){
  foreach(string n in new[]{"Smart","Material","Cost"}){
   bool match=B(n).Content.ToString()==kind;B(n).Background=Color(match?"#274831":"#F1E6D2");B(n).Foreground=Color(match?"White":"#415639");}
  var f=frames.LastOrDefault();bool trend=page=="Trend";
  B("Local").Visibility=B("Cache").Visibility=MultiDay?Visibility.Collapsed:Visibility.Visible;
  B("Fetch").Content=MultiDay&&page=="Trend"?"查询并补齐每日":"查询千川";
  foreach(var n in quickDates.Concat(new[]{"Cache","Local"})){
   bool active=n=="Local"?oldArchive:n=="Cache"?!oldArchive:n==preset;

   B(n).Background=Color(active?"#274831":"#F1E6D2");B(n).Foreground=Color(active?"White":"#415639");
  }
  Label("Context",RangeLabel+"  ·  "+(oldArchive?"旧档累计":online?"官方查询":"本地快照")+"  /  北京时间");
  Label("Stamp",f==null?"无记录":f.At.ToString("MM/dd  HH:mm:ss")+" 采样"+(timer.IsEnabled?" · 每小时":""));

  var intervals=frames.Where(x=>x.At.Date==since).ToList();
  data=trend?(MultiDay?byDay.AsEnumerable().Reverse().ToList():intervals.Skip(1).Select((v,i)=>v.Change(intervals[i])).Reverse().ToList()):f==null?new List<Record>():f.Items.OrderByDescending(r=>r.Cost).ToList();
  var r0=trend&&!MultiDay?data.FirstOrDefault():f==null?null:f.Total();
  var values=r0==null?new[]{"—","—","—","—"}:new[]{r0.C,r0.O,r0.N,r0.R};
  for(int i=0;i<4;i++)Label("M"+i,values[i]);
  Label("TableTitle",trend?(MultiDay?"每日投放":"当日相邻采样差额"):kind+(MultiDay?"  /  区间累计":oldArchive?"  /  旧档累计（可能跨天）":"  /  单日累计"));
  Label("Count",trend?data.Count+(MultiDay?" 天":" 个区间"):data.Count+" 条任务   ·   "+data.Count(r=>r.State=="PROCESSING")+" 条调控中   ·   "+data.Count(r=>String.IsNullOrEmpty(r.State))+" 条状态缺失");
  table.Columns[0].Header=trend?"统计区间":"任务名称";table.Columns[1].Header=trend?"任务数":"状态";
  table.Columns[1].Visibility=trend?Visibility.Collapsed:Visibility.Visible;
  table.Columns[6].Header=trend?"口径":"规则提示";table.ItemsSource=data;
  Label("GraphTitle",MultiDay?(trend?"每日消耗  /  元":"各任务消耗  /  元"):trend?"各区间消耗  /  元":intervals.Count>1?"累计消耗趋势  /  元":"各任务消耗  /  元");
  Label("GraphNote",trend?(data.Count==0?"需要当日内至少两次采样":"上方为最近区间  "+data[0].Name):intervals.Count+" 次日内采样   ·   上方为末次累计");
  if(MultiDay)Label("GraphNote",trend?"已有 "+data.Count+" / "+((until-since).Days+1)+" 天明细  ·  上方为区间累计":"区间累计  ·  "+RangeLabel);
  Plot();
  Info(f==null?(oldArchive?"该日没有旧档采样":"该日暂无单日记录，点击「查询千川」读取。"):oldArchive?"旧档按采样日展示，累计值可能含前日消耗，不能当作单日金额。":f.Items.Count==0?"千川该日未返回任务":trend?"仅比较所选日内相邻采样，事后回查无法还原小时走势。":"统计日期 "+DayKey+"  ·  "+f.Source);
  if(MultiDay)Info(trend?"按日显示已有快照，缺失日期不计零。点击查询补齐，逐日读取需要时间。":f==null?"本区间暂无快照，点击「查询千川」读取区间合计。":"区间累计 · "+RangeLabel+" · 净 ROI 按总净成交与总消耗计算");
  B("Export").IsEnabled=data.Any();
 }
 void Plot(){
  var c=UI<Canvas>("Plot");c.Children.Clear();double width=c.ActualWidth;
  bool trend=page=="Trend";
  var samples=frames.Where(x=>x.At.Date==since).ToList();
  bool series=!MultiDay&&samples.Count>1;
  var vals=trend?data.Select(t=>t.Cost).Reverse().ToList():series?samples.Select(x=>x.Total().Cost).ToList():data.Select(t=>t.Cost).ToList();
  Label("Begin",vals.Count==0?"暂无可比较记录":series?samples.First().At.ToString("MM/dd HH:mm"):"按消耗降序");
  Label("End",series?samples.Last().At.ToString("MM/dd HH:mm"):"");
  if(MultiDay&&trend&&data.Count>0){Label("Begin",data.Last().Name);Label("End",data.First().Name);}
  if(width<1||vals.Count==0)return;
  double max=Math.Max(1,vals.Max(x=>Math.Abs((double)(x??0)))),step=width/vals.Count;
  for(int i=0;i<vals.Count;i++){
   if(!vals[i].HasValue)continue;
   double h=Math.Max(2,Math.Abs((double)vals[i].Value)/max*66);
   var bar=new Border{Width=Math.Min(56,step*.70),Height=h,Background=Color(vals[i]<0?"#D18838":i==vals.Count-1?"#2B583A":"#8FAB78"),CornerRadius=new CornerRadius(3,3,0,0),ToolTip=Engine.Fmt(vals[i])+" 元"};
   Canvas.SetLeft(bar,(i+.5)*step-bar.Width/2);Canvas.SetTop(bar,69-h);c.Children.Add(bar);
  }
 }
 void Evaluate(){
  decimal cost,net;int count;
  if(!decimal.TryParse(Box("Spend").Text,out cost)||!int.TryParse(Box("Paid").Text,out count)||!decimal.TryParse(Box("Gmv").Text,out net)||cost<0||count<0||net<0){Label("Result","请输入非负金额和整数单数");return;}
  var r=new Record{Kind=((ComboBoxItem)UI<ComboBox>("Mode").SelectedItem).Content.ToString(),State="PROCESSING",Cost=cost,Orders=count,Net=net,Roi=Engine.Ratio(net,cost)};
  var p=Current==null?new Strategy():RulesFor(Current);
  var reason=p.Decide(new Line{Kind=r.Kind,State="PROCESSING",Lifetime=true,Cost=cost,Orders=count,Roi=r.Roi});
  Label("Result",(reason.EndsWith("暂停")?"建议暂停 · ":"")+reason+"     /     净 ROI  "+r.R);
 }
 static string Csv(string s){
  s=s??"";if("=+-@\t\r".Contains(s.Substring(0,Math.Min(s.Length,1)))&&s.Length>0)s="'"+s;
  return "\""+s.Replace("\"","\"\"")+"\"";
 }
 void Export(){
  var dlg=new SaveFileDialog{FileName=kind+"_"+page+"_"+RangeLabel+(MultiDay?"_区间":oldArchive?"_旧档累计":"_单日")+".csv",Filter="CSV|*.csv"};
  if(dlg.ShowDialog()!=true)return;
  using(var writer=new StreamWriter(dlg.FileName,false,new UTF8Encoding(true))){
   writer.WriteLine("统计或采样日期,来源,广告主,主计划,类型,采样时间或区间终点,任务或区间,任务ID,状态,消耗,支付单,净成交,净ROI,说明");
   foreach(var r in data)writer.WriteLine(String.Join(",",new[]{RangeLabel,MultiDay?"千川区间":oldArchive?"旧档累计可能跨天":"千川单日","ID "+adv,"ID "+plan,kind,page=="Trend"?r.Id:frames.Last().At.ToString("yyyy-MM-dd HH:mm:ss"),r.Name,page=="Trend"?"":"ID "+r.Id,page=="Trend"?"":r.Status,r.C,r.O,r.N,r.R,r.Hint}.Select(Csv)));
  }
  Info("已导出至 "+dlg.FileName);
 }
 [STAThread] public static int Main(string[] args){
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  var desk=new Desk();desk.InitBilling();
  if(args.Length>0&&(args[0]=="--rebuild"||args[0]=="--sync"||args[0]=="--daily"))return desk.Batch(args);
  string folder=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));
  try{
   if(desk.test)desk.root=Path.Combine(Path.GetTempPath(),"pear-check-"+Guid.NewGuid().ToString("N"));
   if(args.Length==1&&args[0]=="--daily-worker")return desk.Worker();
   if(args.Length==1&&args[0]=="--install-daily"){SetDaily(true);return 0;}
   System.Threading.Mutex single=null;
   if(!desk.test){bool first;single=new System.Threading.Mutex(true,"Local\\PearQCControlsShare",out first);if(!first){StartupNotice("已有千川助手运行中，请先退出旧窗口。退出会停止托管，广告不会暂停。");return 2;}}
   desk.Init();

   if(args.Length==2&&args[0]=="--notice-rule"){
    desk.Navigate("Mail",args[1]);
    desk.w.ContentRendered+=(sender,e)=>desk.ShowNoticeRule(args[1]);
   }else desk.Navigate("Ops");
   if(args.Contains("--from-installer"))desk.w.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromMilliseconds(600)));
   desk.w.Show();if(desk.Current==null)desk.Guide();Dispatcher.Run();GC.KeepAlive(single);return 0;
  }catch(Exception ex){
   if(args.Contains("--install-daily"))File.WriteAllText(Path.Combine(folder,"本机定时核验.txt"),ex.ToString());else if(args.Contains("--discover")||args.Contains("--inspect"))File.WriteAllText(Path.Combine(folder,"授权核对.txt"),Error(ex));else if(desk.test)File.WriteAllText(Path.Combine(folder,"验收.txt"),ex.ToString());else StartupNotice(Error(ex));
   return 1;
  }
 }
}
}