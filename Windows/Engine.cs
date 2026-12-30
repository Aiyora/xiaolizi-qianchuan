using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Reflection;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Pear {
public class Record {
 public string Id {get;set;}
 public string Name {get;set;}
 public string Kind {get;set;}
 public string State {get;set;}
 public decimal? Cost {get;set;}
 public decimal? Orders {get;set;}
 public decimal? Net {get;set;}
 public decimal? Roi {get;set;}
 public string Hint {get;set;}
 public string Status { get { switch(State) {
 case "PROCESSING":return "调控中"; case "FROZEN":return "已冻结"; case "DISABLE":return "已暂停";
 case "LIVE_ROOM_OFF":return "已下播"; case "OFFLINE_TIME":return "已到期"; case "DELETED":return "已删除";
 case "OFFLINE_BUDGET":return "预算结束"; case "":case null:return "状态缺失"; default:return State; } } }
 public string R {get{return Engine.Fmt(Roi);}}
 public string C {get{return Engine.Fmt(Cost);}}
 public string N {get{return Engine.Fmt(Net);}}
 public string O {get{return Orders.HasValue?Orders.Value.ToString("0"):"—";}}
}
public class Frame {
 public DateTime At; public string Source,Start,End;
 public List<Record> Items=new List<Record>();
 public Record Total(){
  var r=new Record(); if(Items.Count==0)return r;
  if(Items.All(x=>x.Cost.HasValue))r.Cost=Items.Sum(x=>x.Cost);
  if(Items.All(x=>x.Orders.HasValue))r.Orders=Items.Sum(x=>x.Orders);
  if(Items.All(x=>x.Net.HasValue))r.Net=Items.Sum(x=>x.Net);
  r.Roi=Engine.Ratio(r.Net,r.Cost);return r;
 }
 public Record Change(Frame prev){
  var r=new Record{Name=prev.At.ToString("MM/dd HH:mm")+"  →  "+At.ToString(prev.At.Date==At.Date?"HH:mm":"MM/dd HH:mm"),Id=At.ToString("yyyy-MM-dd HH:mm:ss"),Kind=Items.Count+" 条"};
  if(prev.Start!=Start||prev.At.Date!=At.Date||!Items.Any()||!Items.Select(x=>x.Id).OrderBy(x=>x).SequenceEqual(prev.Items.Select(x=>x.Id).OrderBy(x=>x))){r.Hint="范围变化，未计算";return r;}
  var a=Total();var b=prev.Total();
  r.Cost=a.Cost-b.Cost;r.Orders=a.Orders-b.Orders;r.Net=a.Net-b.Net;r.Roi=Engine.Ratio(r.Net,r.Cost);
  r.Hint=(!r.Cost.HasValue||!r.Net.HasValue||!r.Orders.HasValue)?"指标有缺口":(r.Cost<0||r.Net<0||r.Orders<0)?"数据回调":"同组差额";
  return r;
 }
}
public static class Engine {
 public const string Adv="",Plan="";
 public const string Smart="一键起量",Boost="素材放量",Control="控成本";
 public static readonly string[] Keys={"stat_cost_for_roi2_assist","total_pay_order_count_for_roi2_assist","total_order_settle_amount_for_roi2_1h_assist","total_prepay_and_pay_settle_roi2_1h_assist"};
 public static string Resource(string file){using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file)))return sr.ReadToEnd();}
 public static Map Parse(string s){return (Map)new JavaScriptSerializer{MaxJsonLength=16777216}.DeserializeObject(s);}
 public static string Json(object o){return new JavaScriptSerializer().Serialize(o);}
 public static Map Policy=Parse(Resource("policy.json"));
 public static string Fmt(decimal? n){return n.HasValue?n.Value.ToString("#,##0.00",CultureInfo.InvariantCulture):"—";}
 public static decimal? Ratio(decimal? n,decimal? c){return c>0?n/c:null;}
 public static string Rule(Record r){
  if(String.IsNullOrEmpty(r.State))return "先核对状态";
  if(r.State!="PROCESSING")return "不操作";
  if(r.Kind==Control)return "只观察";
  if(r.Kind!=Boost&&r.Kind!=Smart)return "核对类型";
  if(!r.Cost.HasValue||!r.Orders.HasValue||r.Cost<0||r.Orders<0)return "指标有缺口";
  var z=Convert.ToDecimal(Policy["zeroOrderCost"]);
  if(r.Orders==0)return (r.Kind==Smart?r.Cost>z:r.Cost>=z)?"建议暂停 · 无单":"继续观察";
  if(r.Cost<Convert.ToDecimal(Policy["paidMinCost"]))return "继续观察";
  var roi=r.Roi??Ratio(r.Net,r.Cost);
  return !roi.HasValue?"缺少净 ROI":roi<Convert.ToDecimal(Policy["minNetROI"])?"建议暂停 · 低投产":"继续观察";
 }
 static decimal? Num(object obj){return obj==null?(decimal?)null:Convert.ToDecimal(obj,CultureInfo.InvariantCulture);}
 static object Val(Map d,string k){object o;return d.TryGetValue(k,out o)?o:null;}
 static Record Read(string id,Map row,string kind,bool legacy){
  var m=legacy?(object[])row["metrics"]:Keys.Select(k=>Val((Map)row["metrics"],k)).ToArray();
  var r=new Record{Id=id,Name=Convert.ToString(row["name"]),State=Convert.ToString(Val(row,legacy?"status":"task_status")),Kind=kind,Cost=Num(m[0]),Orders=Num(m[1]),Net=Num(m[2]),Roi=Num(m[3])};
  if(!r.Cost.HasValue||r.Cost<=0)r.Roi=null;
  r.Hint=Rule(r);return r;
 }
 public static Frame Decode(string line,string kind,string source){
  Map d=Parse(line);bool legacy=d.ContainsKey("time");
  var f=new Frame{Source=source,At=DateTimeOffset.Parse(Convert.ToString(d[legacy?"time":"observed_at"]),CultureInfo.InvariantCulture).ToOffset(TimeSpan.FromHours(8)).DateTime,Start=""};
  if(legacy){
   if(!((object[])d["fields"]).Select(Convert.ToString).SequenceEqual(Keys))throw new InvalidDataException("历史字段顺序不符");
   foreach(var t in (Map)d["tasks"])f.Items.Add(Read(t.Key,(Map)t.Value,Control,true));
  }else{
   if(d.ContainsKey("query")){
    var q=(Map)d["query"];
    if(Convert.ToString(d["advertiser_id"])!=Adv||Convert.ToString(q["ad_id"])!=Plan)throw new InvalidDataException("历史账号或主计划不匹配");
    f.Start=Convert.ToString(q["start_time"]).Substring(0,10);f.End=Convert.ToString(q["end_time"]).Substring(0,10);
   }
   foreach(Map t in (object[])d["tasks"]){
    if(kind==Boost&&Convert.ToString(t["smart_bid_type"])!="SMART_BID_CONSERVATIVE")continue;
    f.Items.Add(Read(t["id"].ToString(),t,kind,false));
   }
  }
  if(f.Items.Select(x=>x.Id).Distinct().Count()!=f.Items.Count)throw new InvalidDataException("快照包含重复任务");
  return f;
 }
 public static List<Frame> History(string dir,string kind){
  var frames=new List<Frame>();
  string[] files=kind==Smart?new[]{"一键起量列表历史.jsonl","一键起量跨日连续.jsonl"}:new[]{kind==Control?"控成本小时记录.jsonl":"最新监控.json"};
  foreach(var file in files){
   string path=Path.Combine(dir,file);
   if(!File.Exists(path))continue;
   IEnumerable<string> data=file.EndsWith(".json")?new[]{File.ReadAllText(path)}:File.ReadLines(path);
   foreach(var l in data.Where(x=>!String.IsNullOrWhiteSpace(x))){
    var f=Decode(l,kind,file);
    if(kind==Smart&&f.End==f.Start)continue;




    frames.Add(f);
   }
  }
  return frames.GroupBy(x=>x.At).Select(x=>x.Last()).OrderBy(x=>x.At).ToList();
 }
 public static string Credential="";
 public static string CacheName(string adv,string plan,string kind,DateTime start,DateTime end){
  return adv+"_"+plan+"_"+kind+"_"+start.ToString("yyyy-MM-dd")+(start==end?"":"_"+end.ToString("yyyy-MM-dd"))+".jsonl";
 }
 public static Frame Fetch(string kind,string adv,string plan,DateTime start,string keyfile,string store,DateTime end){
  if(!System.Text.RegularExpressions.Regex.IsMatch(adv,@"^[1-9][0-9]{5,19}$")||!System.Text.RegularExpressions.Regex.IsMatch(plan,@"^[1-9][0-9]{5,19}$"))throw new InvalidDataException("请核对广告主和主计划数字 ID");
  string key=Trade.LocalKey(keyfile);
  if(string.IsNullOrWhiteSpace(key)||key.Any(Char.IsControl))throw new InvalidDataException("凭据文件缺少有效 api_key");
  var now=DateTime.UtcNow.AddHours(8);
  if(start.Date>end.Date||end.Date>now.Date)throw new InvalidDataException("请核对查询日期范围");
  string scene=kind==Smart?"SMART_BOOST":"MATERIAL_ADD_BUDGET";
  string date=start.ToString("yyyy-MM-dd");
  var query=new Map{{"ad_id",plan},{"scene",scene},{"start_time",date+" 00:00:00"},{"end_time",end.ToString("yyyy-MM-dd")+" 23:59:59"}};
  string url="https://api.oceanengine.com/open_api/v1.0/qianchuan/uni_promotion/ad/control_task/list/?advertiser_id="+adv+"&marketing_goal=LIVE_PROM_GOODS&page_size=100&fields="+Uri.EscapeDataString(Json(Keys))+"&"+String.Join("&",query.Select(x=>x.Key+"="+Uri.EscapeDataString(x.Value.ToString())));
  if(kind!=Smart)url+="&filtering="+Uri.EscapeDataString(Json(new {smart_bid_type=kind==Control?"SMART_BID_CUSTOM":"SMART_BID_CONSERVATIVE"}));
  var items=new List<Map>();var ids=new List<string>();int total=-1;
  for(int page=1; ;page++){
   if(page>1)System.Threading.Thread.Sleep(2100);
   Map res;
   for(int attempt=0;;attempt++){
   var req=(HttpWebRequest)WebRequest.Create(url+"&page="+page);
   req.Method="GET";req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=15000;req.Headers["Access-Token"]=key;
   using(var http=(HttpWebResponse)req.GetResponse()){
    if(http.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException("接口未返回有效数据");
    using(var sr=new StreamReader(http.GetResponseStream()))res=Parse(sr.ReadToEnd());
   }
   string code=Convert.ToString(res["code"]);
   if(code=="0")break;
   if(code!="40100")throw new InvalidDataException("接口返回 "+code+"，请核对账号权限及参数");
   if(attempt==2)throw new InvalidDataException("千川限流，已重试两次，请稍后查询");
   System.Threading.Thread.Sleep(attempt==0?5000:15000);
   }
   ids.Add(Convert.ToString(res["request_id"]));var d=(Map)res["data"];var info=(Map)d["page_info"];
   total=Convert.ToInt32(info["total_number"]);
   foreach(Map t in (object[])d["task_list"]){
    if(kind!=Smart&&Convert.ToString(t["smart_bid_type"])!=(kind==Control?"SMART_BID_CUSTOM":"SMART_BID_CONSERVATIVE"))throw new InvalidDataException("任务类型与查询不符");
    items.Add(new Map{{"id",t["id"].ToString()},{"name",t["name"]},{"task_status",Val(t,"task_status")},{"metrics",t["metrics"]},{"smart_bid_type",Val(t,"smart_bid_type")}});
   }
   if(page>=Convert.ToInt32(info["total_page"]))break;
  }
  if(items.Count!=total)throw new InvalidDataException("分页未取全，未入库");
  string raw=Json(new {advertiser_id=adv,query=query,observed_at=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("o"),tasks=items,request_ids=ids.ToArray()});
  Frame frame=DecodeForProfile(raw,kind,adv,plan);
  Directory.CreateDirectory(store);File.AppendAllText(Path.Combine(store,CacheName(adv,plan,kind,start,end)),raw+Environment.NewLine,new UTF8Encoding(false));
  return frame;
 }
 public static Frame DecodeForProfile(string raw,string kind,string adv,string plan){
  Map d=Parse(raw);var query=(Map)d["query"];
  if(Convert.ToString(d["advertiser_id"])!=adv||Convert.ToString(query["ad_id"])!=plan)throw new InvalidDataException("快照账户不符");
  d.Remove("query");var f=Decode(Json(d),kind,"官方 API · "+String.Join(" / ",((object[])d["request_ids"]).Select(Convert.ToString)));
  f.Start=query["start_time"].ToString().Substring(0,10);f.End=query["end_time"].ToString().Substring(0,10);return f;
 }
}
}