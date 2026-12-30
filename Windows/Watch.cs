using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Globalization;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
public class Watch {
 public bool Enabled,Boost=true,Smart=true,Control=true,Seed;
 public int Idle=120,Paused,Created;
 public string Author="",Anchor="",Session="",Start="",Last="";
 public bool Includes(bool smart){return smart?Smart:Boost||Control;}
 public bool Accept(Line l,Strategy p){
  if(l.State!="PROCESSING")return false;
  if(l.Kind==Engine.Control)return Control;
  if(!l.Lifetime)return false;
  if(l.Kind==Engine.Smart)return Smart;
  return Boost&&l.Kind==Engine.Boost&&(p.Material==""||l.Material==p.Material);
 }
 public void Validate(Strategy p){
  p.Check();
  if(!Smart&&!Boost&&!Control)throw new InvalidDataException("请至少选择一类任务");
  if(Idle<30)throw new InvalidDataException("待播检查间隔至少 30 秒");
  if(!Boost&&(p.Max>0||p.Best)||!Smart&&p.Replace||Seed&&p.Max==0)throw new InvalidDataException("补投、替换或择优与托管范围不匹配");
  if(p.Material!="")Trade.Id(p.Material);
  if(p.Best&&p.Material=="")throw new InvalidDataException("择优保留需指定单一素材 ID");
 }
}
public partial class Trade {
 public string Living(string author,string date){
  Id(author);
  var q=new Map{{"advertiser_id",Id(Room.Account)},{"aweme_id",Id(author)},{"date_time",date},{"fields","[\"stat_cost\"]"},{"room_status","LIVING"}};
  var rows=Pages(Base+"today_live/room/get/",q,"room_list").ToList();
  if(rows.Count==0)return "";
  if(rows.Count!=1||S(rows[0],"aweme_id")!=author||S(rows[0],"room_status")!="LIVING")throw new InvalidDataException("直播场次不唯一或账号不符");
  var id=S(rows[0],"room_id");Id(id);return id;
 }
 public bool IsRoomMaterial(string id){return liveArt.ContainsKey(id);}
}
public partial class Guard {
 public bool Automatic{get{return Active&&Batch!=null&&Batch.Auto!=null&&Batch.Auto.Enabled;}}
 public void RestoreWatch(){
  var b=Load<Batch>("智能批次.json");
  if(b==null||b.Auto==null||!b.Auto.Enabled)return;
  if(Pending||b.Auto.Anchor!=R.Anchor){b.Auto.Enabled=false;Batch=b;SaveBatch();Note="智能托管未启动，请核对账号或未决操作";return;}
  b.Auto.Validate(b.Rule);Trade.Id(b.Auto.Author);
  Batch=b;Active=true;Next=DateTime.UtcNow;Note="等待核实直播状态";
 }
 public void StartWatch(Watch a,Strategy p){
  Ready();a.Validate(p);Trade.Id(a.Author);
  if(Active||a.Anchor!=R.Anchor)throw new InvalidDataException("请先核对直播间和托管状态");
  a.Enabled=true;
  Batch=new Batch{Auto=a,Rule=p,Key=Unique()};
  SaveBatch();Log("智能托管启动 "+Engine.Json(Batch));Next=DateTime.UtcNow;Active=true;Note="等待核实直播状态";
 }
 class SessionEnded:Exception{}
 void WaitForLive(){
  var a=Batch.Auto;
  if(a.Session!=""){
   Log("停止本场监控 "+a.Session+" "+R.State);a.Session=a.Start="";
   Rows.Clear();At="";SaveBatch();
  }
  Partial="";Note=R.State=="DELIVERY_OK"?"待播 · 未检测到直播":"等待主计划可投放 · "+R.State;Next=DateTime.UtcNow.AddSeconds(a.Idle);
 }
 void CheckSession(){
  if(!Automatic)return;
  var a=Batch.Auto;
  if(a.Session==""||Api.Verify()!="DELIVERY_OK"||Api.Living(a.Author,a.Start)!=a.Session)throw new SessionEnded();
 }
 int liveErrors,lookback=1;
 bool ObserveLive(){
  var a=Batch.Auto;var today=DateTime.UtcNow.AddHours(8).Date;
  try{
   R.State=ReadPlan();
   string date=a.Start==""?today.ToString("yyyy-MM-dd"):a.Start;
   var id=R.State=="DELIVERY_OK"?Api.Living(a.Author,date):"";
   if(id==""&&R.State=="DELIVERY_OK"&&a.Start==""){
    date=today.AddDays(-lookback).ToString("yyyy-MM-dd");
    lookback=lookback%6+1;id=Api.Living(a.Author,date);
   }
   liveErrors=0;
   if(id==""){WaitForLive();return false;}
   if(id!=a.Session){
    a.Session=id;a.Start=date;Rows.Clear();
    var b=Batch;
    Batch=new Batch{Rule=b.Rule,Key=b.Key,Auto=a,Reserved=b.Reserved,Added=b.Added,Replaced=b.Replaced};
    SaveBatch();Log("开始监控直播场次 "+id);
   }
   return true;
  }catch(System.Net.WebException ex){Note=Desk.Error(ex);}
   catch(InvalidDataException ex){Note=ex.Message;}
  Note="直播状态未核实，不操作 · "+Note;
  Next=DateTime.UtcNow.AddSeconds(++liveErrors>=Batch.Rule.Failures?Batch.Rule.Retry:Batch.Rule.Period);
  if(liveErrors==1||liveErrors==Batch.Rule.Failures)Log(Note);
  return false;
 }
}
partial class Desk {
 bool Flag(string n){return UI<CheckBox>("Auto"+n).IsChecked==true;}
 void FillWatch(){
  var g=Current;
  if(g==null)return;
  var b=g.Automatic?g.Batch:g.Load<Batch>("智能设置.json");
  var a=b==null?new Watch():b.Auto;
  SetStrategy(b==null?new Strategy():b.Rule,"Auto");
  UI<CheckBox>("AutoBoost").IsChecked=a.Boost;UI<CheckBox>("AutoSmart").IsChecked=a.Smart;
  UI<CheckBox>("AutoControl").IsChecked=a.Control;UI<CheckBox>("AutoSeed").IsChecked=a.Seed;
  Box("AutoIdle").Text=a.Idle.ToString();WatchState();
 }
 void WatchState(){
  if(page!="WatchCenter")return;
  var g=Current;bool active=g!=null&&g.Active;
  var b=g==null?null:g.Automatic?g.Batch:g.Load<Batch>("智能批次.json");
  Label("Context",g==null?"请先连接账号":g.R.Name+"  /  "+g.R.Plan);
  Label("WatchTitle",g==null?"未连接":g.Automatic?(g.Batch.Auto.Session==""?"等待开播":"正在盯盘"):active?"手动托管中":"智能托管未开启");
  Label("WatchNote",g==null?"在账号管理中添加直播间":g.Note+"  "+g.Partial);
  Label("WatchStats",b==null?"暂无智能托管记录":String.Format("{0}  ·  已暂停 {1} 条    已补 {2} 条    预留 ¥{3}    剩余 ¥{4}",g.Automatic?"本批":"上批",b.Auto.Paused,b.Auto.Created,b.Reserved,b.Rule.Cap-b.Reserved));
  Label("WatchLast",b==null?"":b.Auto.Last);
  UI<StackPanel>("WatchFields").IsEnabled=g!=null&&!active&&!working;
  B("WatchOn").IsEnabled=B("WatchSave").IsEnabled=g!=null&&!active&&!working&&!g.Pending;
  B("WatchOff").IsEnabled=g!=null&&g.Automatic&&!working;
 }
 void ConfigureWatch(bool enable){
  var g=GetGuard();if(working||g.Active)return;g.Ready();
  var p=GetStrategy("Auto");
  var a=new Watch{Anchor=g.R.Anchor,Boost=Flag("Boost"),Control=Flag("Control"),Smart=Flag("Smart"),Seed=Flag("Seed"),Idle=Integer("AutoIdle")};
  a.Validate(p);
  if(!enable){Store(g.FileAt("智能设置.json"),Engine.Json(new Batch{Rule=p,Auto=a}));Info("已保存当前直播间的智能规则，未启动");return;}
  var message=g.R.Title+"\n开播后持续接管现有及新增的调控中任务，重开软件后继续。\n"+
   (a.Boost?"放量："+(p.Material==""?"全部素材":p.Material)+"，无单 ≥ "+p.Zero+" 元暂停。\n":"")+
   (a.Smart?"一键起量：无单 > "+p.SmartZero+" 元暂停。"+(p.Replace?"允许终止旧任务并替换一次。":"")+"\n":"")+
   (a.Control?"控成本只观察。\n":"")+"有单满 "+p.Paid+" 元、净 ROI < "+p.Roi+" 时暂停。"+(p.Best?"择优保留 "+p.Target+" 条。":"")+"\n"+
   "每 "+p.Period+" 秒检查。"+(p.Protect?"断数 "+p.Failures+" 次且满 "+p.Timeout+" 秒保护暂停。":"断数不暂停。")+"\n"+
   "放量最多补 "+p.Max+" 条，目标 "+p.Target+" 条。"+(a.Seed?"允许从零补投。":"")+"每条 "+p.Budget+" 元 / "+p.Hours+" 小时。\n新批次共用追加上限 "+p.Cap+" 元，跨场不重置。下播只停止托管，不关闭广告。";
  if(!Confirm("确认开启智能托管？",message,"确认开启"))return;
  Work(()=>{g.Api.Verify();g.Api.RefreshLiveArt();
   if(g.Api.ArtIssue!=""||String.IsNullOrEmpty(g.Api.AuthorId))throw new InvalidDataException("直播间身份未核实 "+g.Api.ArtIssue);
   if(p.Max>0&&g.Api.IsRoomMaterial(p.Material))throw new InvalidDataException("补投仅支持视频素材，请更换素材 ID");
   a.Author=g.Api.AuthorId;
   g.Api.Living(a.Author,Beijing.ToString("yyyy-MM-dd"));
   Store(g.FileAt("智能设置.json"),Engine.Json(new Batch{Rule=p,Auto=a}));
   g.StartWatch(a,p);
  },()=>{Combo("ActionMode").SelectedIndex=2;UpdatePanel(true);Info("已开启智能托管");});
 }
 void SetupWatch(){
  Click("WatchSave",()=>ConfigureWatch(false));Click("WatchOn",()=>ConfigureWatch(true));
  Click("WatchOff",()=>{var g=GetGuard();if(!working&&g.Automatic){g.Stop("已关闭智能托管，线上广告保持不变");Combo("ActionMode").SelectedIndex=0;UpdatePanel(true);FillWatch();}});
  Click("WatchLog",()=>B("LogOps").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
 }
}
}