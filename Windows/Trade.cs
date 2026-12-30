using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Net;
using System.Globalization;
using System.Collections.Generic;
using System.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
public class Room {
 public string Account,Plan,Anchor,Aweme,BrandIds,Name,Scene,File,Owner,State;
 public string Key{get{return Account+"_"+Plan;}}
 public string Title{get{return Name+"   /   "+Owner+"   ·   "+Plan;}}
}
public class Line {
 [System.Web.Script.Serialization.ScriptIgnore] public Artwork[] Art=new Artwork[0];
 [System.Web.Script.Serialization.ScriptIgnore] public Artwork FirstArt{get{return Art.FirstOrDefault();}}
 [System.Web.Script.Serialization.ScriptIgnore] public string ShortName{
  get{
   var parts=(Name??"").Split('_');DateTime date;
   if(parts.Length>=3&&DateTime.TryParseExact(parts[0],"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)&&parts.Last().Contains(":"))
    return parts.Last()+"  "+Kind+"  "+date.ToString("MM/dd");
   return Name;
  }
 }
 [System.Web.Script.Serialization.ScriptIgnore] public string DisplayName{get{return FirstArt!=null&&FirstArt.Live?"直播画面直投":FirstArt!=null&&!String.IsNullOrWhiteSpace(FirstArt.Title)?FirstArt.Title:Kind+" · "+(FirstArt==null?Id:FirstArt.Id);}}
 [System.Web.Script.Serialization.ScriptIgnore] public string Dot{get{return State=="PROCESSING"?"#60A22B":State=="DISABLE"?"#EA9A24":"#879783";}}
 public string Subtitle{get{return Art.Length==0?Kind==Engine.Smart?"一键起量":"无素材信息":(Art.Length>1?Art.Length+" 条 · ":"")+FirstArt.Caption;}}
 public string Id{get;set;} public string Name{get;set;} public string Kind{get;set;} public string State{get;set;}
 public decimal? Cost{get;set;} public decimal? Orders{get;set;} public decimal? Roi{get;set;} public decimal? Budget{get;set;} public decimal? Bid{get;set;}
 public decimal? Net{get;set;}
 public decimal? PayAmount{get;set;}
 public decimal? PayRatio{get{return Engine.Ratio(PayAmount,Cost);}}
 public string Tint{get{return State=="PROCESSING"?"#D6EDDB":State=="DISABLE"?"#F9E5C7":"#EAE7DE";}}
 public string Ink{get{return State=="PROCESSING"?"#19583F":State=="DISABLE"?"#894719":"#57574F";}}
 public string HourText{get{return Hours.HasValue?Hours.Value.ToString("0.#"):"—";}}
 public decimal? Hours{get;set;} public string Material,Goal; public bool Lifetime;
 public string Quick{get{return State=="PROCESSING"?"暂停":"恢复";}}
 public string ActionVisible{get{return State=="PROCESSING"||State=="DISABLE"?"Visible":"Collapsed";}}
 public string Status{get{switch(State){case "PROCESSING":return "调控中";case "DISABLE":return "暂停";case "FROZEN":return "已终止";case "LIVE_ROOM_OFF":return "下播";case "OFFLINE_TIME":return "已到期";case "OFFLINE_BUDGET":return "预算用完";default:return State;}}}
 public string Reason{get;set;}
 public string Fingerprint(){return Engine.Json(new {Id,Kind,Name,Budget,Bid,Hours,Material,Goal});}
}
public class Strategy {
 public decimal Zero=10,SmartZero=10,Paid=15,Roi=6,Budget=100,Hours=24,Cap=0;
 public int Failures=3,Retry=60,Timeout=300,Period=15,Target=4,Max=0;
 public string Material="";
 public bool Replace=false,Protect=true,Best=false;
 public void Check(){
  if(Zero<=0||SmartZero<=0||Paid<=0||Roi<=0||Failures<1||Period<10||Retry<10||Timeout<Retry||Max<0||Target<1||Cap<0||!Trade.Price(Budget)||!Trade.Duration(Hours)||Cap!=Math.Round(Cap,2))throw new InvalidDataException("检查阈值、间隔（至少10秒）、预算和时长");
  if(Max>0)Trade.Id(Material);
  if((Max>0||Replace)&&Cap<Budget)throw new InvalidDataException("补投总额须覆盖至少一条预算");
 }
 public string Decide(Line l){
  if(l.State!="PROCESSING")return "不操作";
  if(l.Kind==Engine.Control)return "仅观察";
  if(!l.Lifetime||l.Cost==null||l.Orders==null||l.Cost<0||l.Orders<0)return "缺累计";
  if(l.Orders==0)return (l.Kind==Engine.Smart?l.Cost>SmartZero:l.Cost>=Zero)?"无单暂停":"观察";
  if(l.Cost<Paid)return "观察";
  return l.Roi==null?"缺净ROI":l.Roi<Roi?"低投产暂停":"观察";
 }
}
public partial class Trade {
 const string Base="v1.0/qianchuan/",TaskPath=Base+"uni_promotion/ad/control_task/";
 public Room Room;
 string token;
 public string Request;
 public static long Id(string s){long v;if(!long.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out v)||v<100000||v.ToString()!=s)throw new InvalidDataException("需要完整数字 ID");return v;}
 public static bool Price(decimal v){return v>0&&v==Math.Round(v,2);}
 public static bool Duration(decimal h){return h>=0.5m&&h<=24&&h*2==Math.Truncate(h*2);}
 static string S(Map m,string k){return m.ContainsKey(k)?Convert.ToString(m[k],CultureInfo.InvariantCulture):"";}
 static decimal? N(Map m,string k){decimal n;return decimal.TryParse(S(m,k),NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n:(decimal?)null;}
 public Trade(Room r,string key=null){Room=r;token=key;}
 static DateTime last=DateTime.MinValue;
 public static string LocalKey(string path){
  if(!Path.IsPathRooted(path)||new Uri(path).IsUnc)throw new InvalidDataException("请选择本机凭据文件");
  if(path.EndsWith(".dpapi",StringComparison.OrdinalIgnoreCase))return Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(path),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
  return S(Engine.Parse(File.ReadAllText(path)),"api_key");
 }
 protected virtual Map Call(string route,Map q,bool post=false){
  if(token==null){
   token=LocalKey(Room.File);
   if(String.IsNullOrWhiteSpace(token)||token.Any(Char.IsControl))throw new InvalidDataException("授权文件无有效 api_key");
  }
  if(route==TaskPath+"list/"){
   double wait=2100-(DateTime.UtcNow-last).TotalMilliseconds;
   if(wait>0)Thread.Sleep((int)wait+1);last=DateTime.UtcNow;
  }
  string url="https://api.oceanengine.com/open_api/"+route;
  if(!post)url+="?"+String.Join("&",q.Select(x=>x.Key+"="+Uri.EscapeDataString(x.Value.ToString())));
  var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
  req.Headers["Access-Token"]=token;req.ContentType="application/json";
  if(post){req.Method="POST";var bytes=Encoding.UTF8.GetBytes(Engine.Json(q));using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);}
  Map res;
  using(var resp=(HttpWebResponse)req.GetResponse())using(var sr=new StreamReader(resp.GetResponseStream()))res=Engine.Parse(sr.ReadToEnd());
  Request=S(res,"request_id");
  if(S(res,"code")!="0")throw new InvalidDataException("千川 "+S(res,"code")+(S(res,"code")=="40100"?" 限流":" 请核对权限及参数")+"  "+Request);
  return (Map)res["data"];
 }
 public bool Interactive;
 Map Page(string route,Map q){
  for(int n=0;;n++){
   try{return Call(route,q);}
   catch(InvalidDataException ex){
    if(!ex.Message.Contains("40100")||n>=2||(!Interactive&&route!=Base+"uni_promotion/list/"&&route!="v3.0/customer_center/account/list/")||InGuard)throw;
    Thread.Sleep(n==0?3000:9000);
   }
  }
 }
 public bool InGuard;
 IEnumerable<Map> Pages(string route,Map q,string field){
  int count=0;
  for(int i=1;;i++){
   q["page"]=i;q["page_size"]=100;
   var d=Page(route,q);var info=(Map)d["page_info"];
   foreach(Map m in (object[])d[field]){count++;yield return m;}
   if(i>=Convert.ToInt32(info["total_page"])){
    if(count!=Convert.ToInt32(info[info.ContainsKey("total_num")?"total_num":"total_number"]))throw new InvalidDataException("列表不完整");yield break;
   }
  }
 }
 public List<Room> Discover(){
  var accounts=new Dictionary<string,string>();
  if(!String.IsNullOrWhiteSpace(Room.Account)){Id(Room.Account);accounts[Room.Account]=Room.Account;}
  else foreach(Map x in (object[])Call("oauth2/advertiser/get/",new Map())["list"]){
   if(!Object.Equals(x["is_valid"],true))continue;
   if(S(x,"account_role")=="CUSTOMER_ADMIN"){
    foreach(var a in Pages("v3.0/customer_center/account/list/",new Map{{"account_id",S(x,"account_id")},{"filter","{\"account_type\":\"QIANCHUAN\"}"}},"accounts"))accounts[S(a,"account_id")]=S(a,"account_name");
   }else if(S(x,"account_type")=="QIANCHUAN")accounts[S(x,"advertiser_id")]=S(x,"advertiser_name");
  }
  var rooms=new List<Room>();
  foreach(var acct in accounts)foreach(string scene in new[]{"UNI_PROJECT","OVERALL_PROJECT"}){
   rooms.AddRange(Plans(acct.Key,acct.Value,scene));
  }
  if(rooms.Count==0)throw new InvalidDataException("未找到直播计划，可指定广告主 ID 再查询");
  return rooms;
 }
 IEnumerable<Room> Plans(string account,string owner,string scene){
  foreach(var x in Pages(Base+"uni_promotion/list/",new Map{{"advertiser_id",Id(account)},{"marketing_goal","LIVE_PROM_GOODS"},{"adlab_scene",scene}},"ad_list")){
   var ad=(Map)x["ad_info"];var room=x["room_info"] as object[];
   if(room==null||room.Length!=1||S(ad,"marketing_goal")!="LIVE_PROM_GOODS")continue;
   var a=(Map)room[0];
   yield return new Room{Account=account,Plan=S(ad,"id"),Scene=scene,Name=S(a,"anchor_name"),Anchor=S(a,"anchor_id"),Aweme=S(a,"aweme_id"),Owner=owner,File=Room.File,State=S(ad,"status")};
  }
 }
 public string Verify(){
  var m=Plans(Room.Account,Room.Owner,Room.Scene).SingleOrDefault(x=>x.Plan==Room.Plan&&x.Anchor==Room.Anchor&&!String.IsNullOrEmpty(x.Anchor));
  if(m==null)throw new InvalidDataException("主计划与直播间不匹配");return m.State;
 }
 const string Gmv="total_pay_order_gmv_include_coupon_for_roi2_assist";
 readonly Dictionary<string,Artwork> liveArt=new Dictionary<string,Artwork>();
 DateTime artDate;
 public string AuthorId="";
 public string ArtIssue="";
 public void RefreshLiveArt(){
  var today=DateTime.UtcNow.AddHours(8).Date;
  if(artDate==today&&liveArt.Count>0)return;
  AuthorId="";
  liveArt.Clear();
  var filter=new {material_type="LIVE_ROOM",material_status="ALL",start_date=today.ToString("yyyy-MM-dd"),end_date=today.ToString("yyyy-MM-dd")};
  var query=new Map{{"advertiser_id",Id(Room.Account)},{"ad_id",Id(Room.Plan)},{"filtering",Engine.Json(filter)},{"fields",Engine.Json(new[]{"stat_cost_for_roi2"})},{"order_field","stat_cost_for_roi2"},{"order_type","DESC"}};
  var request=Request;
  try{
   foreach(var item in Pages(Base+"uni_promotion/ad/material/get/",query,"ad_material_infos")){
    var info=(Map)item["material_info"];
    if(S(info,"material_type")!="LIVE_ROOM")continue;
    var room=(Map)info["room_material"];var id=S(room,"material_id");
    if(id=="")continue;
    object value;room.TryGetValue("aweme_avatar",out value);
    var avatars=value as object[]??new object[0];
    if(AuthorId!=""&&AuthorId!=S(room,"aweme_id"))throw new InvalidDataException("直播账号不唯一");
    AuthorId=S(room,"aweme_id");
    liveArt[id]=new Artwork{Id=id,Live=true,Title=S(room,"aweme_name"),Url=avatars.OfType<string>().FirstOrDefault(u=>u.StartsWith("https://",StringComparison.OrdinalIgnoreCase))};
   }
   artDate=today;ArtIssue=liveArt.Count==0?"未返回直播画面素材":"";
  }catch(Exception ex){liveArt.Clear();ArtIssue="直播画面识别失败 · "+Desk.Error(ex);}
  finally{Request=request;}
 }
 public void ApplyLiveArt(IEnumerable<Line> rows){
  foreach(var row in rows)for(int i=0;i<row.Art.Length;i++){
   Artwork art;if(liveArt.TryGetValue(row.Art[i].Id,out art))row.Art[i]=art;
  }
 }
 public decimal ControlCost(DateTime start,bool smart){
  var q=new Map{{"advertiser_id",Id(Room.Account)},{"ad_id",Id(Room.Plan)},{"scene",smart?"SMART_BOOST":"MATERIAL_ADD_BUDGET"},{"marketing_goal","LIVE_PROM_GOODS"},{"fields",Engine.Json(new[]{Engine.Keys[0]})},{"start_time",start.ToString("yyyy-MM-dd HH:mm:ss")},{"end_time",start.AddDays(1).AddSeconds(-1).ToString("yyyy-MM-dd HH:mm:ss")}};
  decimal sum=0;var ids=new HashSet<string>();
  foreach(var row in Pages(TaskPath+"list/",q,"task_list")){
   var cost=N((Map)row["metrics"],Engine.Keys[0]);
   if(!ids.Add(S(row,"id"))||!cost.HasValue||cost<0)throw new InvalidDataException("调控消耗无法核对");
   sum+=cost.Value;
  }
  return sum;
 }
 public List<Line> Read(bool smart){
  var start=DateTime.UtcNow.AddHours(8).Date.AddDays(-2);
  var q=new Map{{"advertiser_id",Id(Room.Account)},{"ad_id",Id(Room.Plan)},{"scene",smart?"SMART_BOOST":"MATERIAL_ADD_BUDGET"},{"marketing_goal","LIVE_PROM_GOODS"},{"fields",Engine.Json(Engine.Keys.Concat(new[]{Gmv}).ToArray())},{"start_time",start.ToString("yyyy-MM-dd HH:mm:ss")},{"end_time",start.AddDays(2).ToString("yyyy-MM-dd")+" 23:59:59"}};
  var items=new List<Line>();
  foreach(var x in Pages(TaskPath+"list/",q,"task_list")){
   string kind=smart?Engine.Smart:S(x,"smart_bid_type")=="SMART_BID_CUSTOM"?Engine.Control:S(x,"smart_bid_type")=="SMART_BID_CONSERVATIVE"?Engine.Boost:null;
   if(kind==null)continue;
   var m=x["metrics"] as Map??new Map();var k=Engine.Keys;DateTime created;
   var mats=x.ContainsKey("material_list")?x["material_list"] as object[]:null;
   var row=new Line{Id=S(x,"id"),Name=S(x,"name"),State=S(x,"task_status"),Kind=kind,Budget=N(x,"budget"),Hours=N(x,"duration"),Bid=N(x,"bid"),PayAmount=N(m,Gmv),Net=N(m,k[2]),Cost=N(m,k[0]),Orders=N(m,k[1]),Roi=N(m,k[3])??Engine.Ratio(N(m,k[2]),N(m,k[0])),Lifetime=DateTime.TryParse(S(x,"create_time"),CultureInfo.InvariantCulture,DateTimeStyles.None,out created)&&created>=start,Goal=S(x,"external_action_name"),Material=mats==null?"":String.Join(",",mats.Cast<Map>().Select(a=>S(a,"material_id")))};
   if(mats!=null)row.Art=mats.Cast<Map>().Select(a=>{
    var cover=a.ContainsKey("cover_image")?a["cover_image"] as Map:null;
    return new Artwork{Id=S(a,"material_id"),Title=S(a,"title"),Url=cover==null?"":S(cover,"image_url")};
   }).ToArray();
   Id(row.Id);if(items.Any(t=>t.Id==row.Id))throw new InvalidDataException("重复任务 ID");
   items.Add(row);
  }
  ApplyLiveArt(items);return items;
 }
 public void Funds(){
  var d=Call(Base+"account/balance/get/",new Map{{"advertiser_id",Id(Room.Account)}});
  var amount=N(d,"account_bidding_valid");var common=N(d,"account_general_valid");
  if(S(d,"advertiser_id")!=Room.Account||amount==null||common==null||amount+common<=0)throw new InvalidDataException("请核对竞价及通用可用余额");
 }
 public static Map Create(Room r,string kind,string mat,decimal budget,decimal hours,decimal bid,string name){
  if(!Price(budget)||!Duration(hours)||name.Length<1||name.Length>50)throw new InvalidDataException("预算需为正且最多两位小数，时长 0.5 至 24 小时，步长 0.5");
  var m=new Map{{"ad_id",Id(r.Plan)},{"budget",budget},{"duration",hours},{"name",name}};
  if(kind==Engine.Smart){m["scene"]="SMART_BOOST";m["external_action"]="AD_CONVERT_TYPE_LIVE_SUCCESSORDER_PAY";}
  else{
   m["scene"]="MATERIAL_ADD_BUDGET";m["material_type"]="VIDEO";m["material_ids"]=new[]{Id(mat)};
   if(kind==Engine.Control){if(!Price(bid)||bid>budget)throw new InvalidDataException("控成本出价需大于 0 且不超过预算");m["bid"]=bid;m["smart_bid_type"]="SMART_BID_CUSTOM";}
   else if(kind==Engine.Boost)m["smart_bid_type"]="SMART_BID_CONSERVATIVE";else throw new InvalidDataException("任务类型无效");
  }
  return m;
 }
 public void PauseAll(long[] ids){
  var d=Call(TaskPath+"status/update/",new Map{{"advertiser_id",Id(Room.Account)},{"task_ids",ids},{"opt_type","PAUSE"}},true);
  if(d.ContainsKey("errors")&&d["errors"] is object[]&&((object[])d["errors"]).Length>0||!((object[])d["task_ids"]).Select(x=>Convert.ToInt64(x)).OrderBy(x=>x).SequenceEqual(ids.OrderBy(x=>x)))throw new InvalidDataException("保护暂停结果不完整");
 }
 public string Write(string op,Map body,string id){
  body["advertiser_id"]=Id(Room.Account);
  string path=op=="CREATE"?"create/":op=="EDIT"?"update/":"status/update/";
  var d=Call(TaskPath+path,body,true);
  if(op=="CREATE"){id=S(d,"id");Id(id);}
  else if(op!="EDIT"){
   var err=d.ContainsKey("errors")?d["errors"] as object[]:null;
   if((err!=null&&err.Length>0)||!((object[])d["task_ids"]).Select(x=>x.ToString()).SequenceEqual(new[]{id}))throw new InvalidDataException("千川未确认指定任务");
  }
  return id;
 }
}
}