using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
public class Dispatch {
 internal static readonly string[] Events={"新建计划","暂停","恢复","终止","止损与保护","自动补投","预算","出价","投放时长","素材","名称","主计划状态","其他状态","异常与核对"};
 internal static readonly int[] Rates={-1,0,5,10,15,30,60,120,180,360,720,1440};
 internal static int[] Defaults(){return new[]{0,0,0,0,0,0,30,30,30,30,30,0,0,0};}
 public int[] Frequencies=Defaults();
 internal bool Subscribed{get{return !String.IsNullOrEmpty(AlertKey)&&Frequencies.Any(x=>x>=0);}}

 public string Id=Guid.NewGuid().ToString("N"), Group="", Vault="", Time="08:00";
 [System.Web.Script.Serialization.ScriptIgnore] public PearCard Card;
 public string AppVault="",Details="";
 public string AlertKey="",AlertName="";
 public bool Monthly,WeCom,Enabled;
 public int Day=1;
 public DateTime Start;
 public int[] Fields=new[]{0,1,2,3,4,5,6};
 public string Title{get{return Group+"  ·  "+(WeCom?"企业微信":"飞书")+"  ·  "+(Monthly?"每月 "+Day+" 日":"每天")+" "+Time+(Enabled?"":"  报表关闭")+(!Subscribed?"":"  ·  变动通知 "+AlertName);}}
 public DateTime Due(DateTime now){
  var d=Monthly?new DateTime(now.Year,now.Month,Math.Min(Day,DateTime.DaysInMonth(now.Year,now.Month))):now.Date;
  return d.Add(TimeSpan.ParseExact(Time,@"hh\:mm",CultureInfo.InvariantCulture));
 }
 public DateTime End(DateTime due){
  return Monthly?new DateTime(due.Year,due.Month,1).AddDays(-1):due.AddHours(-6).Date.AddDays(-1);
 }
 public string Period(DateTime d){return d.ToString(Monthly?"yyyy-MM":"yyyy-MM-dd");}
}
partial class Desk {
 static readonly string[] Topics={"全域消耗","支付成交","支付单数","支付 ROI","1小时净成交","1小时净单数","净 ROI","品广消耗","含品广总消耗","含品广支付 ROI","含品广净 ROI","净结算","商品成本","运费包装","人工及其他","扣品广前利润","经营利润"};
 string Routes{get{return Path.Combine(ReportRoot,"群报表.json");}}
 List<Dispatch> Jobs(){
  return File.Exists(Routes)?new JavaScriptSerializer().Deserialize<List<Dispatch>>(File.ReadAllText(Routes)):new List<Dispatch>();
 }
 static void ValidateJob(Dispatch j){
  if(j.Frequencies==null||j.Frequencies.Length!=Dispatch.Events.Length||j.Frequencies.Any(v=>!Dispatch.Rates.Contains(v)))throw new InvalidDataException("通知频率无效");
  TimeSpan t;
  if(!Regex.IsMatch(j.Id,@"\A[a-f0-9]{32}\z")||String.IsNullOrWhiteSpace(j.Group)||j.Group.Length>30||j.Group.Any(Char.IsControl)||j.Group.Contains("://"))throw new InvalidDataException("请填写群简称，地址请填入 Webhook");
  if(!TimeSpan.TryParseExact(j.Time,@"hh\:mm",CultureInfo.InvariantCulture,out t)||t.TotalHours>=24||j.Day<1||j.Day>31)throw new InvalidDataException("时间格式为 08:30，日期为 1 到 31");
  if(j.Monthly&&j.Day==1&&t.TotalHours<6)throw new InvalidDataException("上月最后一个营业日于 1 日 06:00 结束，请选之后的时间");
  if(j.Fields==null||j.Fields.Length==0||j.Fields.Any(i=>i<0||i>=Topics.Length))throw new InvalidDataException("请选择报表指标");
 }
 static void Address(bool wx,string url,string secret){
  if(!Regex.IsMatch(url,wx?@"\Ahttps://qyapi\.weixin\.qq\.com/cgi-bin/webhook/send\?key=[a-zA-Z0-9_-]+\z":@"\Ahttps://open\.feishu\.cn/open-apis/bot/v2/hook/[a-zA-Z0-9_-]+\z")||wx&&secret!="")throw new InvalidDataException("机器人地址与平台不符，请检查 Webhook");
 }
 static string VaultFor(bool wx,string url,string secret){
  Address(wx,url,secret);
  return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Engine.Json(new {url,secret})),null,DataProtectionScope.CurrentUser));
 }
 static Map Credentials(Dispatch j){
  var pair=Engine.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(j.Vault),null,DataProtectionScope.CurrentUser)));
  Address(j.WeCom,(string)pair["url"],(string)pair["secret"]);return pair;
 }
 static Map Body(bool wx,string text,string secret){
  if(wx)return new Map{{"msgtype","text"},{"text",new {content=text}}};
  return Payload(text,secret,DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
 }
 static void Receipt(bool wx,Map data){
  object code;
  if(!data.TryGetValue(wx?"errcode":"code",out code)||Convert.ToString(code)!="0")throw new InvalidDataException("机器人未确认，请检查权限、关键词或签名");
 }
 static void PostGroup(Dispatch j,string text){
  var c=Credentials(j);
  SendHttp(j.WeCom,(string)c["url"],text,(string)c["secret"],j);
 }
 static void SendHttp(bool wx,string address,string text,string secret,Dispatch route=null){
  var req=(HttpWebRequest)WebRequest.Create(address);
  req.Method="POST";req.AllowAutoRedirect=false;req.ContentType="application/json; charset=utf-8";req.Timeout=req.ReadWriteTimeout=15000;
  var buf=Encoding.UTF8.GetBytes(Engine.Json(wx||route==null?Body(wx,text,secret):FeishuBody(route,text,secret)));
  using(var s=req.GetRequestStream())s.Write(buf,0,buf.Length);
  using(var resp=(HttpWebResponse)req.GetResponse())
  using(var r=new StreamReader(resp.GetResponseStream())){
   if(resp.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException("机器人未确认");
   Receipt(wx,Engine.Parse(r.ReadToEnd()));
  }
 }
 string ComposeText(Dispatch j,DateTime end){
  ValidateJob(j);
  var dates=Enumerable.Range(0,j.Monthly?end.Day:1).Select(i=>end.AddDays(-i).ToString("yyyy-MM-dd")).ToList();
  var ads=dates.Select(Cached).Where(a=>a!=null).ToList();
  var have=ads.Count;
  var text=new StringBuilder(billing.Name+" "+(j.Monthly?"月报":"日报")+"  "+j.Period(end)+"\n");
  text.AppendLine("北京 06:00 换日 · 投放数据 "+have+"/"+dates.Count+" 天");
  decimal total=ads.Sum(a=>a.Total),pay=ads.Sum(a=>a.Paid),net=ads.Sum(a=>a.Net);
  var brand=ads.Where(a=>a.Brand.HasValue).ToList();
  decimal sumBrand=brand.Sum(a=>a.Brand.Value),all=total+sumBrand;
  var values=new string[Topics.Length];
  if(have>0){
   values[0]=Yuan(total);values[1]=Yuan(pay);values[2]=ads.Sum(a=>a.Orders)+" 单";values[3]=Engine.Fmt(Engine.Ratio(pay,total));
   values[4]=Yuan(net);values[5]=ads.Sum(a=>a.Settled)+" 单";values[6]=Engine.Fmt(Engine.Ratio(net,total));
   if(brand.Count==have){
    values[7]=Yuan(sumBrand);values[8]=Yuan(all);values[9]=Engine.Fmt(Engine.Ratio(pay,all));values[10]=Engine.Fmt(Engine.Ratio(net,all));
   }
  }
  if(j.Fields.Any(i=>i>=11)){
   var f=Finances();
   var book=File.Exists(BookPath)?new JavaScriptSerializer().Deserialize<Dictionary<string,decimal[]>>(File.ReadAllText(BookPath)):new Dictionary<string,decimal[]>();
   var list=dates.Select(d=>f.ContainsKey(d)?f[d]:book.ContainsKey(d)?book[d]:null).Where(v=>v!=null).ToList();
   if(list.Count==dates.Count){
    int n=11;foreach(int k in new[]{0,1,2,5})values[n++]=Yuan(list.Sum(v=>v[k]));
    if(have==dates.Count){
     decimal before=list.Sum(v=>v[0]-v[1]-v[2]-v[5])-total;
     values[15]=Yuan(before);if(brand.Count==have)values[16]=Yuan(before-sumBrand);
    }
   }else text.AppendLine("成本登记 "+list.Count+"/"+dates.Count+" 天");
  }
  var card=new PearCard{Room=billing.Name,Mode=j.Monthly?"month":"day",Date=j.Monthly?end.ToString("yyyy 年 MM 月"):end.ToString("MM月dd日")+"  06:00 至次日 06:00",Title=j.Monthly?"经营月报":"投流日报",Foot="投放数据 "+have+"/"+dates.Count+" 天 · 1小时净成交",Tone=j.Monthly?"turquoise":"green"};
  var first=j.Monthly?new[]{15,16,4,10,0,7}:new[]{8,10,1,9,4,2};
  foreach(int i in first.Concat(j.Fields).Distinct().Where(j.Fields.Contains))
   card.Add(Topics[i],values[i]==null?"数据不全":values[i].EndsWith(" 元")?"¥"+values[i].Replace(" 元",""):values[i]);
  if(j.Monthly&&j.Fields.Contains(4))card.Trend=dates.AsEnumerable().Reverse().Select(d=>ads.Where(a=>a.Date==d).Select(a=>(decimal?)a.Net).FirstOrDefault()).ToArray();
  if(!j.Monthly&&have==1&&brand.Count==1&&j.Fields.Contains(0)&&j.Fields.Contains(7)){
   var split=ads[0].Adjustment;
   if(split>=0&&split<=total){card.Costs=new[]{total-split.Value,split.Value,sumBrand};card.Labels=new[]{"基础投放（差额）","追投及起量","品广消费"};}
   else {card.Costs=new[]{total,sumBrand};card.Labels=new[]{"千川消耗（未拆分）","品广消费"};}
   if(j.Fields.Contains(8)&&j.AppVault!=""&&!j.WeCom&&card.Costs.Sum()>0)card.Rows.RemoveAll(x=>x[0]==Topics[0]||x[0]==Topics[7]);
  }
  j.Card=card;
  foreach(int i in j.Fields)text.AppendLine(Topics[i]+"    "+(values[i]??"数据不全"));
  if(have<dates.Count)text.AppendLine("投放指标仅含已读取日期，缺失未按零计算。");
  return text.ToString().Trim();
 }
 string Mark(Dispatch j,DateTime end){return Path.Combine(Folder,j.Id+"_"+j.Period(end)+".push");}
 void DispatchOne(Dispatch j,DateTime end,Action<Dispatch,string> post,bool manual){
  ValidateJob(j);Directory.CreateDirectory(Folder);
  var file=Mark(j,end);
  using(var guard=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   if(File.Exists(file)&&(File.ReadAllText(file).StartsWith("成功")||!manual))return;
   string now=DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd HH:mm");
   try{
    string msg=ComposeText(j,end);
    if(!j.Monthly&&Cached(end.ToString("yyyy-MM-dd"))==null&&j.Fields.Any(i=>i<11||i>=15))throw new InvalidDataException("缺当日千川快照");
    Store(file,"待核对 "+now);
    post(j,msg);
   }catch(Exception ex){Store(file,"未确认 "+now+" · "+(ex is InvalidDataException?ex.Message:"请检查网络、授权或群回执"));throw;}
   Store(file,"成功 "+now);
  }
 }
 void TickJobs(DateTime now,Action<Dispatch,string> send){
  var attempted=new HashSet<string>();
  foreach(var j in Jobs().Where(q=>q.Enabled)){
   try{
    ValidateJob(j);var due=j.Due(now);var end=j.End(due);
    if(now<due||due<j.Start||File.Exists(Mark(j,end)))continue;
    string date=end.ToString("yyyy-MM-dd");
    if(!File.Exists(Snapshot(date))&&attempted.Add(date)){
     try{Run(end,false);}catch(Exception e){Store(StatusPath,date+" 采集失败 · "+Error(e));}
    }
    var live=Jobs().FirstOrDefault(x=>x.Id==j.Id);
    if(live!=null&&live.Enabled&&Engine.Json(live)==Engine.Json(j))DispatchOne(j,end,send,false);
   }catch(Exception err){Store(StatusPath,"群报表未完成 · "+j.Group+" · "+err.GetType().Name);}
  }
 }
}
}