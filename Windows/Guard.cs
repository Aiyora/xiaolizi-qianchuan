using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
public class Batch {
 public Strategy Rule;
 public Watch Auto;
 public Dictionary<string,string> Finger=new Dictionary<string,string>();
 public List<string> Smart=new List<string>();
 public int Added,Failures;
 public int SmartFailures;
 public long SmartFirst;
 public List<string> Finished=new List<string>();
 public decimal Reserved;
 public bool Replaced;
 public long FirstFailure;
 public string Key;
 public void Add(Line l){Finger.Add(l.Id,l.Fingerprint());if(l.Kind==Engine.Smart)Smart.Add(l.Id);}
 public bool CanBuy(bool smart){
  return Reserved+Rule.Budget<=Rule.Cap&&(smart?Rule.Replace&&!Replaced:Added<Rule.Max);
 }
}
public partial class Guard {
 public Room R;public Trade Api;
 public Batch Batch;
 public bool Active;
 public string Note="托管未开启";
 public DateTime Next;
 public List<Line> Rows=new List<Line>();
 string folder;
 public Guard(Room r,string root){R=r;folder=Path.Combine(root,"调控",r.Key);Api=new Trade(r);}
 public string FileAt(string name){return Path.Combine(folder,name);}
 public T Load<T>(string name) where T:class{
  return File.Exists(FileAt(name))?new JavaScriptSerializer().Deserialize<T>(File.ReadAllText(FileAt(name))):null;
 }
 public void Log(string message){
  Directory.CreateDirectory(folder);
  File.AppendAllText(FileAt("记录.txt"),DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd HH:mm:ss")+"  "+message+Environment.NewLine);
 }
 public void SaveBatch(){Desk.Store(FileAt(Batch.Auto==null?"批次.json":"智能批次.json"),Engine.Json(Batch));}
 public bool Pending{get{return File.Exists(FileAt("未决.json"));}}
 public void Ready(){if(Pending)throw new InvalidDataException("存在未决操作，请先核对记录与平台状态");}
 public string Partial="",At="";
 public List<Line> Refresh(Strategy rule){
  string state=ReadPlan();
  var list=new List<Line>();Partial="";
  foreach(bool smart in new[]{false,true}){
   try{var tasks=Api.Read(smart);ObserveTasks(smart,tasks);list.AddRange(tasks);}
   catch(Exception ex){if(!Api.Interactive)throw;Partial+=(smart?" 起量":" 素材")+"缺失 "+Desk.Error(ex);}
  }
  if(list.Count==0&&Partial.Length>0){Rows=list;throw new InvalidDataException(Partial);}
  if(list.Select(x=>x.Id).Distinct().Count()!=list.Count)throw new InvalidDataException("任务 ID 冲突");
  if(Api.Interactive&&list.Any(l=>l.Art.Length>0)){
   Api.RefreshLiveArt();Api.ApplyLiveArt(list);
  }
  foreach(var x in list)x.Reason=rule.Decide(x);
  At=DateTime.UtcNow.AddHours(8).ToString("MM-dd HH:mm:ss");R.State=state;Rows=list;return list;
 }
 public void Live(){if(Api.Verify()!="DELIVERY_OK")throw new InvalidDataException("主计划未处于可投放状态");}
 public static string Unique(){return "梨_"+DateTime.UtcNow.AddHours(8).ToString("MMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,9);}
 Line Execute(string op,Map body,Line old,string kind,string reason,Func<Line,bool> check){
  Ready();string id=old==null?"":old.Id;
  CheckSession();
  Log(op+" "+id+" "+reason+" "+Engine.Json(body));
  Desk.Store(FileAt("未决.json"),Engine.Json(new {op,id,kind,body,reason}));
  Line actual;
  try{
  id=Api.Write(op,body,id);
  Log("已提交 "+id+" 请求号 "+Api.Request);
  actual=Api.Read(kind==Engine.Smart).SingleOrDefault(x=>x.Id==id);
  if(actual==null||!check(actual))throw new InvalidDataException("写入结果尚未核实，请查看操作记录");
  }catch{
   Report(Verb(op)+"待核对",old??new Line{Id=String.IsNullOrEmpty(id)?null:id,Kind=kind,Name=Convert.ToString(body["name"])},null,reason,true);throw;
  }
  Report("已"+Verb(op),actual,old,(Automatic?"智能托管":Active?"托管":"手动")+" · "+reason);
  Log("已回查 "+id+" "+actual.State+" "+Api.Request);
  if(Automatic){if(op=="PAUSE")Batch.Auto.Paused++;if(op=="CREATE")Batch.Auto.Created++;Batch.Auto.Last=DateTime.UtcNow.AddHours(8).ToString("MM/dd HH:mm")+"  "+reason+"  "+id;SaveBatch();}
  File.Delete(FileAt("未决.json"));return actual;
 }
 public Line Buy(string kind,string mat,decimal budget,decimal hours,decimal bid,string reason){
  Ready();string name=Unique();
  var body=Trade.Create(R,kind,mat,budget,hours,bid,name);
  Live();Api.Funds();
  var tasks=Api.Read(kind==Engine.Smart);
  if(tasks.Any(t=>t.Name==name||kind==Engine.Smart&&(t.State=="PROCESSING"||t.State=="DISABLE")))throw new InvalidDataException("已存在同名任务或一键起量仍占位");
  return Execute("CREATE",body,null,kind,reason,l=>l.Kind==kind&&l.Name==name&&l.Budget==budget&&l.Hours==hours&&l.State=="PROCESSING"&&(kind==Engine.Smart?l.Goal=="直播间支付":l.Material==mat)&&(kind!=Engine.Control||l.Bid==bid&&l.Goal=="直播间支付"));
 }
 public Line Change(Line l,string op,decimal budget,decimal hours,decimal bid,string reason){
  Ready();
  if(op!="PAUSE"&&op!="ENABLE"&&op!="DISABLE"&&op!="EDIT")throw new InvalidDataException("操作不支持");
  {
   if(op=="ENABLE"||op=="EDIT"){Live();Api.Funds();}
   var same=Api.Read(l.Kind==Engine.Smart);
   var current=same.SingleOrDefault(x=>x.Id==l.Id);
   if(current==null||current.Fingerprint()!=l.Fingerprint()||current.State!=l.State)throw new InvalidDataException("任务已变化，请刷新");
   if(Active&&op=="PAUSE"&&reason=="择优暂停"&&!Prune(same).Contains(l.Id))throw new InvalidDataException("排名变化，已取消暂停");
   if(Active&&op=="PAUSE"&&reason!="择优暂停"&&Batch.Rule.Decide(current)!=reason)throw new InvalidDataException("复核时止损条件已变化");
   if(Active&&op=="DISABLE"&&(same.Any(t=>t.Id!=l.Id&&(t.State=="PROCESSING"||t.State=="DISABLE"))||current.Orders!=0||current.Cost==null||current.Cost<=Batch.Rule.SmartZero||!current.Lifetime))throw new InvalidDataException("起量条件变化，取消替换");
  }
  if(l.State!="PROCESSING"&&l.State!="DISABLE"||op=="PAUSE"&&l.State!="PROCESSING"||op=="ENABLE"&&l.State!="DISABLE")throw new InvalidDataException("当前任务状态不可执行该操作");
  if(op=="EDIT"){
   if(!Trade.Price(budget)||hours!=l.Hours&&!Trade.Duration(hours)||l.Kind==Engine.Control&&(l.Bid==null||!Trade.Price(bid)||bid>budget))throw new InvalidDataException("预算、时长或出价不合法");
   var body=new Map{{"task_id",Trade.Id(l.Id)},{"name",l.Name},{"budget",budget}};
   if(hours!=l.Hours)body["duration"]=hours;
   if(l.Kind==Engine.Control)body["bid"]=bid;
   return Execute(op,body,l,l.Kind,reason,t=>t.Budget==budget&&t.Hours==hours&&(l.Kind!=Engine.Control||t.Bid==bid));
  }
  string expected=op=="PAUSE"?"DISABLE":op=="ENABLE"?"PROCESSING":"FROZEN";
  return Execute(op,new Map{{"task_ids",new[]{Trade.Id(l.Id)}},{"opt_type",op}},l,l.Kind,reason,t=>t.State==expected);
 }
 public void Arm(List<Line> selected,Strategy rule,bool resume){
  Ready();rule.Check();
  if(selected.Count==0||selected.Any(x=>x.State!="PROCESSING"||x.Kind!=Engine.Control&&!x.Lifetime))throw new InvalidDataException("只可托管调控中且累计可核实的任务");
  if(rule.Best&&(!selected.Any(x=>x.Kind==Engine.Boost)||selected.Any(x=>x.Kind==Engine.Boost&&(String.IsNullOrEmpty(x.Material)||x.Material.Contains(",")))))throw new InvalidDataException("择优模式只适用于单素材放量");
  if(rule.Max>0&&!selected.Any(x=>x.Kind==Engine.Boost&&x.Material==rule.Material))throw new InvalidDataException("补投素材需与勾选的放量任务一致");
  if(rule.Replace&&selected.Count(x=>x.Kind==Engine.Smart)!=1)throw new InvalidDataException("替换需选中一条一键起量");
  var b=new Batch{Rule=rule,Key=Unique()};
  foreach(var x in selected)b.Add(x);
  if(resume){
   var old=Load<Batch>("批次.json");
   if(old==null||Engine.Json(old.Rule)!=Engine.Json(rule)||!b.Finger.All(x=>old.Finger.ContainsKey(x.Key)&&old.Finger[x.Key]==x.Value))throw new InvalidDataException("与上批范围或规则不符，不能续管");
   b.Key=old.Key;b.Reserved=old.Reserved;b.Added=old.Added;b.Replaced=old.Replaced;b.Failures=old.Failures;b.FirstFailure=old.FirstFailure;b.SmartFailures=old.SmartFailures;b.SmartFirst=old.SmartFirst;
  }
  Batch=b;SaveBatch();Log((resume?"续管 ":"新批次 ")+Engine.Json(b));Rows=selected.ToList();Active=true;Next=DateTime.UtcNow;Note="已托管";
 }
 public void Stop(string why){if(Automatic){Batch.Auto.Enabled=false;Batch.Auto.Last=why;SaveBatch();}Active=false;Note=why;Log(why);}
 void Refill(bool smart){
  var b=Batch;var p=b.Rule;
  if(!b.CanBuy(smart))return;
  if(!smart&&Api.Read(false).Count(t=>t.State=="PROCESSING"&&t.Kind==Engine.Boost&&t.Material==p.Material)>=p.Target)return;
  b.Reserved+=p.Budget;if(smart)b.Replaced=true;else b.Added++;SaveBatch();
  var row=Buy(smart?Engine.Smart:Engine.Boost,p.Material,p.Budget,p.Hours,0,"自动补投 "+b.Key);
  b.Add(row);Rows.Add(row);SaveBatch();
 }
 public HashSet<string> Prune(List<Line> rows){
  var p=Batch.Rule;var drop=new HashSet<string>();if(!p.Best)return drop;
  foreach(var group in rows.Where(x=>x.Kind==Engine.Boost&&x.State=="PROCESSING"&&Batch.Finger.ContainsKey(x.Id)&&Batch.Finger[x.Id]==x.Fingerprint()).GroupBy(x=>x.Material)){
   var keep=group.Where(x=>x.Lifetime&&x.Orders>0&&x.Cost>=p.Paid&&x.Roi>=p.Roi&&x.Net.HasValue).OrderByDescending(x=>x.Roi).ThenByDescending(x=>x.Net).ThenBy(x=>x.Id).Take(p.Target).Select(x=>x.Id).ToList();
   if(keep.Count==p.Target)foreach(var x in group)if(!keep.Contains(x.Id)&&p.Decide(x)=="观察")drop.Add(x.Id);
  }
  return drop;
 }
 bool Due(bool smart){
  var b=Batch;
  return b.Finger.Keys.Any(id=>!b.Finished.Contains(id)&&b.Smart.Contains(id)==smart);
 }
 List<Line> Sample(bool smart,Exception error){
  var b=Batch;var p=b.Rule;
  if(Automatic?!Batch.Auto.Includes(smart):!Due(smart))return new List<Line>();
  var selected=b.Finger.Keys.Where(id=>!b.Finished.Contains(id)&&b.Smart.Contains(id)==smart).ToList();
  List<Line> rows;
  try{
   if(error!=null)throw error;
   var all=Api.Read(smart);ObserveTasks(smart,all);
   if(Automatic){
    int prior=selected.Count;
    foreach(var item in all.Where(x=>b.Auto.Accept(x,p)&&!b.Finger.ContainsKey(x.Id))){
     b.Add(item);selected.Add(item.Id);Log("自动纳入 "+item.Kind+" "+item.Id);
    }
    if(selected.Count>prior)SaveBatch();
   }
   rows=all.Where(x=>selected.Contains(x.Id)).ToList();
   foreach(var l in rows)l.Reason=p.Decide(l);
   if(rows.Count!=selected.Count||rows.Any(l=>String.IsNullOrEmpty(l.State)||l.Reason.StartsWith("缺")))throw new InvalidDataException("托管任务或指标缺失");
  }catch(Exception ex){
   int count=smart?++b.SmartFailures:++b.Failures;
   if(count==1){if(smart)b.SmartFirst=DateTime.UtcNow.Ticks;else b.FirstFailure=DateTime.UtcNow.Ticks;}
   SaveBatch();Partial+=(smart?" 起量":" 素材")+"断数 "+count+" 次 · "+Desk.Error(ex);
   if(count==1||count==p.Failures)Log(Partial);
   if(count>=p.Failures&&DateTime.UtcNow.Ticks-(smart?b.SmartFirst:b.FirstFailure)>=TimeSpan.FromSeconds(p.Timeout).Ticks){
    foreach(string id in selected)b.Finished.Add(id);
    SaveBatch();
    var safe=Rows.Where(x=>selected.Contains(x.Id)&&x.Kind!=Engine.Control&&x.State=="PROCESSING"&&b.Finger[x.Id]==x.Fingerprint()).ToList();
    if(p.Protect&&safe.Count>0){
     CheckSession();
     var ids=safe.Select(x=>Trade.Id(x.Id)).Distinct().ToArray();
     Desk.Store(FileAt("未决.json"),Engine.Json(new{op="PAUSE",ids}));
     Log("断数保护暂停 "+Engine.Json(ids));List<Line> check;try{Api.PauseAll(ids);Log("保护请求 "+Api.Request);
     check=Api.Read(smart);
     if(!safe.All(t=>check.Any(x=>x.Id==t.Id&&x.State=="DISABLE")))throw new InvalidDataException("保护暂停尚未核实");
      }catch{foreach(var x in safe)Report("暂停待核对",x,null,"断数保护",true);throw;}
     foreach(var x in safe){Report("已暂停",check.First(t=>t.Id==x.Id),x,"断数保护");x.State="DISABLE";}
     if(Automatic){b.Auto.Paused+=safe.Count;SaveBatch();}
     File.Delete(FileAt("未决.json"));Partial+=" 保护暂停已核实";Log(Partial);
    }else Log("断数超时，本类已退出托管");
    if(Automatic)throw new InvalidDataException("断数保护，需人工核对后重新开启");
   }
   return new List<Line>();
  }
  if(rows.Any(x=>x.Fingerprint()!=b.Finger[x.Id]))throw new InvalidDataException("任务设置已变化，请重新确认");
  bool dirty=(smart?b.SmartFailures:b.Failures)>0;
  if(smart){b.SmartFailures=0;b.SmartFirst=0;}else{b.Failures=0;b.FirstFailure=0;}
  foreach(var row in rows){
   if(row.State!="PROCESSING"){b.Finished.Add(row.Id);dirty=true;}
   Rows.RemoveAll(x=>x.Id==row.Id);Rows.Add(row);
  }
  if(dirty)SaveBatch();
  At=DateTime.UtcNow.AddHours(8).ToString("MM-dd HH:mm:ss");
  return rows;
 }
 public void Poll(){
  if(!Active)return;
  var b=Batch;var p=b.Rule;
  try{
   Ready();Partial="仅托管任务";Exception error=null;
   if(Automatic){if(!ObserveLive())return;b=Batch;}
   else try{R.State=ReadPlan();}catch(Exception ex){error=ex;}
   if(error==null&&R.State!="DELIVERY_OK"){Stop("主计划状态 "+R.State+"，已停止托管");return;}
   var chosen=Sample(false,error).Concat(Sample(true,error)).ToList();
   int running=chosen.Count(x=>x.Kind==Engine.Boost&&x.Material==p.Material&&x.State=="PROCESSING");
   bool replace=false;
   var drop=Prune(chosen);
   foreach(var x in chosen.Where(x=>drop.Contains(x.Id)))x.Reason="择优暂停";
   foreach(var x in chosen.Where(x=>x.Reason.EndsWith("暂停"))){
    var paused=Change(x,"PAUSE",0,0,0,x.Reason);
    x.State=paused.State;b.Finished.Add(x.Id);SaveBatch();
    if(x.Kind==Engine.Boost&&x.Material==p.Material)running--;
    if(x.Kind==Engine.Smart&&x.Reason=="无单暂停"&&b.CanBuy(true)&&paused.Orders==0&&paused.Cost>p.SmartZero&&paused.Lifetime){
     var all=Api.Read(true);
     if(!all.Any(t=>t.Id!=x.Id&&(t.State=="PROCESSING"||t.State=="DISABLE"))){
      Change(paused,"DISABLE",0,0,0,"起量零单替换，释放占位");x.State="FROZEN";replace=true;
     }
    }
   }
   if(replace)Refill(true);
   if(running<p.Target&&b.CanBuy(false)&&b.Failures==0&&((Automatic&&b.Auto.Seed)||chosen.Any(x=>x.Kind==Engine.Boost&&x.Material==p.Material&&(x.State=="PROCESSING"||x.Reason.EndsWith("暂停")||x.State=="OFFLINE_TIME"||x.State=="OFFLINE_BUDGET"))))Refill(false);
   Next=DateTime.UtcNow.AddSeconds(((Automatic||Due(false))&&b.Failures>=p.Failures)||((Automatic||Due(true))&&b.SmartFailures>=p.Failures)?p.Retry:p.Period);
   Note=DateTime.UtcNow.AddHours(8).ToString("HH:mm:ss")+"  托管 "+(b.Finger.Count-b.Finished.Count)+" 条 · 追加预留 "+b.Reserved+" 元";
   if(!Automatic&&!Due(false)&&!Due(true))Stop("没有在投任务，已停止托管");
  }catch(SessionEnded){WaitForLive();}
  catch(Exception ex){Stop("托管已停止 · "+Desk.Error(ex)+(Pending?" · 写入结果待核对":""));
   if(Notice!=null)Notice(R,"托管异常停止 · "+R.Plan,"千川助手｜托管异常停止\n"+R.Name+" · "+R.Plan+"\n"+(Pending?"存在未确认操作，请勿重复提交。":"请查操作记录，核对计划状态。")+"\n停止托管不会自动暂停所有广告。\n北京时间 "+DateTime.UtcNow.AddHours(8).ToString("MM-dd HH:mm:ss"),null);
  }
 }
}
}