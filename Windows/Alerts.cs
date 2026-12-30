using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Pear {
public partial class Guard {
 public Action<Room,string,string,PearCard> Notice;
 string previousPlan;
 string ReadPlan(){
  var state=Api.Verify();
  if(Notice!=null&&previousPlan!=null&&state!=previousPlan)
   Notice(R,"主计划状态 · "+R.Plan,"千川助手｜主计划状态变动\n"+R.Name+" · "+R.Plan+"\n"+Desk.StatusText(previousPlan)+" → "+Desk.StatusText(state)+"\n北京时间 "+DateTime.UtcNow.AddHours(8).ToString("MM-dd HH:mm:ss"),null);
  previousPlan=state;return state;
 }
 readonly Dictionary<string,Line> seen=new Dictionary<string,Line>();
 readonly HashSet<bool> initialized=new HashSet<bool>();
 static string D(decimal? n){return n.HasValue?n.Value.ToString("0.##"):"—";}
 static string Params(Line x){return "预算 ¥"+D(x.Budget)+" · "+D(x.Hours)+" 小时"+(x.Bid.HasValue?" · 出价 "+D(x.Bid):"");}
 static HashSet<string> Materials(Line x){return new HashSet<string>((x.Material??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries));}
 static Dictionary<int,string> Delta(Line a,Line b){
  var parts=new Dictionary<int,string>();
  if(a.Budget!=b.Budget)parts.Add(6,"预算 "+D(a.Budget)+" → "+D(b.Budget)+" 元");
  if(a.Bid!=b.Bid)parts.Add(7,"出价 "+D(a.Bid)+" → "+D(b.Bid));
  if(a.Hours!=b.Hours)parts.Add(8,"时长 "+D(a.Hours)+" → "+D(b.Hours)+" 小时");
  if(a.Name!=b.Name)parts.Add(10,"改名为 "+b.Name);
  var old=Materials(a);var current=Materials(b);
  if(old.Count>0&&current.Count>0&&!old.SetEquals(current))parts.Add(9,"素材新增 "+current.Except(old).Count()+" / 移除 "+old.Except(current).Count());
  return parts;
 }
 void Report(string action,Line item,Line before,string why,bool unknown=false){
  if(!unknown)seen[item.Id]=item;
  if(Notice==null)return;
  if(!unknown&&action.StartsWith("已")&&Desk.NoticeWorkerActive&&!BackgroundScan){
   try{Desk.Store(FileAt("回查-"+Trade.Id(item.Id)+".txt"),item.State+" "+item.Fingerprint());}catch(IOException){Log("无法保存通知去重标记 "+item.Id);}
  }
  string key=action+" · "+(item.Id??"新任务");
  string text="千川助手｜"+action+" · "+item.Kind+"\n"+R.Name+"  主计划 "+R.Plan+
   "\n任务 "+(item.Id??"ID 未确认")+"  "+item.Name+
   (String.IsNullOrEmpty(item.Material)?"":"\n素材 "+item.Material)+
   "\n"+why+"\n"+(unknown?"结果未确认，请核对千川，勿重复提交":(before==null?"":before.Status+" → ")+item.Status+
    "\n"+(before!=null&&Params(before)!=Params(item)?Params(before)+" → ":"")+Params(item)+
    "\n消耗 ¥"+D(item.Cost)+" · 支付 "+D(item.Orders)+" 单 · 支付成交 ¥"+D(item.PayAmount)+
    "\n支付 ROI "+D(item.PayRatio)+" · 净成交 ¥"+D(item.Net)+" · 净 ROI "+D(item.Roi))+
    "\n北京时间 "+DateTime.UtcNow.AddHours(8).ToString("MM-dd HH:mm:ss");
  var card=PearCard.Alert(R,action,item,before,why,unknown);
  if(!unknown&&before!=null&&before.State==item.State&&(action=="检测到变动"||action=="已修改参数")){
   var delta=Delta(before,item);
   if(delta.Count==0)return;
   card.Changes=delta;
   card.TaskLabel=item.Kind+" · "+item.Id;card.DigestLine=card.TaskLabel;
  }
  bool auto=why.StartsWith("智能托管")||why.StartsWith("托管")||why=="断数保护";
  card.Category=unknown?13:before==null?(auto?5:0):item.State=="DISABLE"?(auto?4:1):item.State=="PROCESSING"?2:item.State=="FROZEN"?3:12;
  if(card.Changes==null)card.DigestLine=Dispatch.Events[card.Category]+" · "+item.Id+"  "+item.Status+"  "+why;
  Notice(R,key,text,card);
 }
 bool BackgroundScan;
 public void CheckNotices(){
  BackgroundScan=true;
  Api.Interactive=true;
  var state=ReadPlan();
  var list=Api.Read(false);
  ObserveTasks(false,list);
  var speed=Api.Read(true);
  ObserveTasks(true,speed);
  Desk.Store(FileAt("通知检查.txt"),DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd HH:mm:ss")+" · "+state+" · 素材 "+list.Count+" · 起量 "+speed.Count);
 }
 void ObserveTasks(bool smart,List<Line> tasks){
  bool first=initialized.Add(smart);
  foreach(var line in tasks){
   if(BackgroundScan){
    var mark=FileAt("回查-"+Trade.Id(line.Id)+".txt");
    if(File.Exists(mark)){
     bool same=File.GetLastWriteTimeUtc(mark)>DateTime.UtcNow.AddMinutes(-3)&&File.ReadAllText(mark)==line.State+" "+line.Fingerprint();
     File.Delete(mark);
     if(same){seen[line.Id]=line;continue;}
    }
   }
   Line prior;
   if(seen.TryGetValue(line.Id,out prior)){
    if(line.State!=prior.State||Delta(prior,line).Count>0)
     Report("检测到变动",line,prior,"千川读取比对"+(line.Name!=prior.Name?" · 原名 "+prior.Name:"")+(!Materials(line).SetEquals(Materials(prior))?" · 原素材 "+prior.Material:""));
   }else if(!first)Report("首次发现任务",line,null,"千川读取比对");
   seen[line.Id]=line;
  }
 }
 static string Verb(string op){switch(op){case "PAUSE":return "暂停";case "ENABLE":return "恢复";case "EDIT":return "修改参数";case "CREATE":return "新建";default:return "终止";}}
}
partial class Desk {
 internal static bool NoticeWorkerActive{get{return Running();}}
 volatile Task noticeTail=Task.FromResult(0);
 void QueueNotice(Room r,string key,string text,PearCard card){
  if(test||inspection)return;
  try{
   if(w!=null&&Running()&&(key.StartsWith("检测到变动")||key.StartsWith("首次发现任务")||key.StartsWith("主计划状态")))return;
   var routes=Jobs().Where(j=>j.AlertKey==r.Key).ToList();
   if(routes.Count==0)return;
   if(card==null)card=new PearCard{Category=key.StartsWith("主计划状态")?11:13,DigestLine=key+"  "+text.Split('\n')[2],Title=key.Split('·')[0],Tag="状态更新",Date=Beijing.ToString("MM月dd日  HH:mm"),Room=r.Name,Reason=text.Split('\n')[2],Tone=key.Contains("异常")?"purple":text.Contains("→ 可投放")?"green":"red",Foot="主计划 "+r.Plan};
   routes=routes.Where(j=>RouteNotice(j,card,Beijing)).ToList();
   if(routes.Count==0)return;
   noticeTail=noticeTail.ContinueWith(previous=>SendNotices(routes,key,text,PostGroup),TaskScheduler.Default);
  }catch(Exception){NoticeWarning("计划通知配置读取失败，请检查消息中心");}
 }
 bool RouteNotice(Dispatch j,PearCard card,DateTime at){
  var lines=card.Changes??new Dictionary<int,string>{{card.Category,card.DigestLine}};
  var instant=new List<string>();
  foreach(var pair in lines){
   int minutes=j.Frequencies[pair.Key];
   if(minutes==0)instant.Add(pair.Value);
   if(minutes>0)SaveChange(j,at,pair.Key,card.Changes==null?pair.Value:card.TaskLabel+"  "+pair.Value);
  }
  if(instant.Count==0)return false;
  j.Card=card.Changes!=null&&instant.Count!=lines.Count?new PearCard{Mode="digest",Title="投流参数变动",Tone="turquoise",DigestLine=j.AlertName+" · "+card.TaskLabel+"\n"+String.Join("\n",instant)}:card;
  return true;
 }
 string ChangeFolder(Dispatch j){return Path.Combine(Folder,"参数汇总",Guid.ParseExact(j.Id,"N").ToString("N"),j.AlertKey);}
 void SaveChange(Dispatch j,DateTime at,int category,string line){
  Store(Path.Combine(ChangeFolder(j),at.ToString("yyyyMMddHHmm_ssfffffff")+"_"+Guid.NewGuid().ToString("N")+"_"+category+".change"),line);
 }
 void FlushChanges(Dispatch j,DateTime now,Action<Dispatch,string> post){
  string dir=ChangeFolder(j);
  if(!Directory.Exists(dir))return;
  var files=new List<string>();
  foreach(var f in Directory.GetFiles(dir,"*.change").OrderBy(x=>x)){
   var p=Path.GetFileNameWithoutExtension(f).Split('_');
   var at=DateTime.ParseExact(p[0],"yyyyMMddHHmm",System.Globalization.CultureInfo.InvariantCulture);
   int minutes=j.Frequencies[p.Length==3?6:Int32.Parse(p[3])];
   if(minutes<0){File.Delete(f);continue;}
   if(minutes==0||now>=at.Date.AddMinutes(((int)at.TimeOfDay.TotalMinutes/minutes+1)*minutes))files.Add(f);
  }
  if(files.Count==0)return;
  var rows=files.Select(f=>File.ReadAllText(f)).Distinct().ToArray();
  string text=j.AlertName+" · 截至 "+now.ToString("MM/dd HH:mm")+"（北京时间）\n"+String.Join("\n",rows);
  j.Card=new PearCard{Mode="digest",Title="投流通知汇总 · "+rows.Length+" 项",Tone="turquoise"};
  SendNotices(new List<Dispatch>{j},"通知汇总 · "+rows.Length+" 项",text,post);
  foreach(var f in files)File.Delete(f);
 }
 void NoticeWarning(string msg){
  if(w==null){Store(Path.Combine(Folder,"通知异常.txt"),Beijing.ToString("s")+" "+msg);return;}
  if(!test)w.Dispatcher.BeginInvoke(new Action(()=>Info(msg)));
 }
 void SendNotices(List<Dispatch> routes,string key,string text,Action<Dispatch,string> post){
  foreach(var j in routes){
   string result;
   try{post(j,j.Card!=null&&j.Card.Mode=="digest"&&j.Card.DigestLine!=null?j.Card.DigestLine:text);result="成功";}
   catch(Exception){result="未确认，请查群";NoticeWarning(j.Group+" · "+key+" 发送未确认");}
   var at=Beijing;
   try{Store(Path.Combine(Folder,j.Id+"_"+at.ToString("yyyyMMddHHmmssfffffff")+"_"+Guid.NewGuid().ToString("N")+".notice"),at.ToString("MM/dd HH:mm:ss")+"  "+key+"  "+result);}
   catch(Exception){NoticeWarning("计划通知回执保存失败");}
  }
 }
}
}