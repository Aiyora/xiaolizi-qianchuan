using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Controls;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
public class AdDay {
 public string Date, Account;
 public string Aweme;
 public decimal Total, Paid, Net, Orders, Settled;
 public decimal? Brand,Adjustment;
 public string AdjustmentIssue;
 public string Note;
 public List<string> Proof=new List<string>();
 static decimal Money(object value){
  decimal v;
  if(!decimal.TryParse(Convert.ToString(value,CultureInfo.InvariantCulture),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v))throw new InvalidDataException("消耗字段缺失或无效");
  return v;
 }
 Map Get(string key,string api,Map query){
  string url="https://api.oceanengine.com/open_api/v1.0/qianchuan/report/"+api+"/get/?advertiser_id="+Account+"&"+String.Join("&",query.Select(k=>k.Key+"="+Uri.EscapeDataString(k.Value.ToString())));
  for(int attempt=0;;attempt++){
   var req=(HttpWebRequest)WebRequest.Create(url);
   req.AllowAutoRedirect=false;req.Timeout=req.ReadWriteTimeout=15000;req.Headers["Access-Token"]=key;
   Map r;
   using(var response=(HttpWebResponse)req.GetResponse())
   using(var sr=new StreamReader(response.GetResponseStream()))r=Engine.Parse(sr.ReadToEnd());
   Proof.Add(r["request_id"].ToString());
   string code=r["code"].ToString();
   if(code=="0")return (Map)r["data"];
   if(code!="40100"||attempt>=3)throw new InvalidDataException("千川 "+api+" 返回 "+code);
   System.Threading.Thread.Sleep(new[]{5000,15000,40000}[attempt]);
  }
 }
 public static AdDay Read(DateTime day,string path,Room room){
  if(day>=DateTime.UtcNow.AddHours(2).Date)throw new InvalidDataException("营业日尚未结束");
  var ad=new AdDay{Date=day.ToString("yyyy-MM-dd"),Account=room.Account,Aweme=room.Aweme};
  string key=Trade.LocalKey(path);
  if(String.IsNullOrWhiteSpace(key)||key.Any(Char.IsControl))throw new InvalidDataException("千川凭据无效");
  var start=day.AddHours(6);var end=start.AddDays(1);
  var rows=ad.Get(key,"uni_promotion/dimension_data/author",new Map{{"start_time",start.ToString("yyyy-MM-dd HH:mm:ss")},{"end_time",end.AddSeconds(-1).ToString("yyyy-MM-dd HH:mm:ss")},{"aweme_id",room.Aweme},{"marketing_goal","LIVE_PROM_GOODS"},{"dimension","TIME_GRANULARITY_HOURLY"},{"metrics",Engine.Json(new[]{"stat_cost","total_pay_order_gmv_include_coupon_for_roi2","total_pay_order_count_for_roi2","total_order_settle_amount_for_roi2_1h","total_order_settle_count_for_roi2_1h"})},{"page_size",100}});
  var hours=new HashSet<DateTime>();
  foreach(Map row in (object[])rows["list"]){
   var hour=DateTime.ParseExact((string)row["stat_datetime"],new[]{"yyyy-MM-dd HH:mm:ss","yyyy-MM-dd HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None);
   if(row["aweme_id"].ToString()!=room.Aweme||row["advertiser_id"].ToString()!=room.Account||hour<start||hour>=end||hour.TimeOfDay.Ticks%TimeSpan.TicksPerHour!=0||!hours.Add(hour))throw new InvalidDataException("账号或时段不匹配");
   ad.Total+=Money(row["stat_cost"]);ad.Paid+=Money(row["total_pay_order_gmv_include_coupon_for_roi2"]);ad.Net+=Money(row["total_order_settle_amount_for_roi2_1h"]);
   ad.Orders+=Money(row["total_pay_order_count_for_roi2"]);ad.Settled+=Money(row["total_order_settle_count_for_roi2_1h"]);
  }
  if(hours.Count!=24||Convert.ToInt32(((Map)rows["page_info"])["total_number"])!=24)throw new InvalidDataException("分时仅返回 "+hours.Count+"/24 小时，未用其他直播间补数");
  try{
   var plans=(room.BrandIds??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries);if(plans.Length==0)throw new InvalidDataException("未配置品广计划");
   var seen=new HashSet<string>();decimal sum=0;int count=0;
   for(int page=1;;page++){
    var data=ad.Get(key,"ad",new Map{{"start_date",ad.Date},{"end_date",end.ToString("yyyy-MM-dd")},{"time_granularity","TIME_GRANULARITY_HOURLY"},{"fields","[\"stat_cost\"]"},{"filtering",Engine.Json(new {marketing_goal="LIVE_PROM_GOODS",campaign_scene="LIVE_HEAT",status="ALL_INCLUDE_DELETED",order_platform="QIANCHUAN"})},{"page",page},{"page_size",500}});
    var info=(Map)data["page_info"];
    foreach(Map row in (object[])data["list"]){
     count++;
     var hour=DateTime.ParseExact((string)row["stat_datetime"],new[]{"yyyy-MM-dd HH:mm:ss","yyyy-MM-dd HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None);
     if(hour<start||hour>=end)continue;
     if(!plans.Contains(row["ad_id"].ToString()))continue;
     if(!seen.Add(row["ad_id"]+"-"+hour.Ticks))throw new InvalidDataException("品广重复分时");
     sum+=Money(row["stat_cost"]);
    }
    if(page>=Convert.ToInt32(info["total_page"])){
     if(count!=Convert.ToInt32(info["total_number"]))throw new InvalidDataException("品广分页不全");
     break;
    }
   }
   if(seen.Count==24*plans.Length)ad.Brand=sum;else ad.Note="品广直播加热明细 "+seen.Count+"/"+(plans.Length*24)+" 条";
  }catch(Exception ex){ad.Note=ex is InvalidDataException?ex.Message:"品广查询失败 "+ex.GetType().Name;}
  try{
   var trade=new Trade(room,key){Interactive=true};
   var adjusted=trade.ControlCost(start,false)+trade.ControlCost(start,true);
   if(adjusted>ad.Total)throw new InvalidDataException("调控消耗超过总消耗");
   ad.Adjustment=adjusted;
  }catch(Exception ex){ad.AdjustmentIssue="调控拆分未核实 · "+ex.GetType().Name;}
  return ad;
 }
}
partial class Desk {
 const string Header="营业日,净结算,商品成本,运费包装,人工及其他";
 string Folder{get{return Path.Combine(ReportRoot,"日报");}}
 string Hook{get{return Path.Combine(ReportRoot,"feishu.dpapi");}}
 string Finance{get{return Path.Combine(ReportRoot,"经营成本.csv");}}
 string Snapshot(string date){return Path.Combine(Folder,date+".json");}
 internal static void Store(string path,string value){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllText(tmp,value,new UTF8Encoding(true));
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 AdDay Cached(string date){
  if(!File.Exists(Snapshot(date)))return null;
  var a=new JavaScriptSerializer().Deserialize<AdDay>(File.ReadAllText(Snapshot(date)));
  if(a.Account!=billing.Account||a.Date!=date||a.Aweme!=billing.Aweme)throw new InvalidDataException("账户或消耗校验失败");
  return a;
 }
 Dictionary<string,decimal[]> Finances(){
  var f=new Dictionary<string,decimal[]>();
  if(Directory.Exists(Folder))foreach(string path in Directory.GetFiles(Folder,"????-??-??.cost")){
   var v=new JavaScriptSerializer().Deserialize<decimal[]>(File.ReadAllText(path));
   f.Add(Path.GetFileNameWithoutExtension(path),new[]{v[0],v[1],v[2],0m,0m,v[3]});
  }
  if(!File.Exists(Finance))return f;
  var lines=File.ReadAllLines(Finance);var seenDates=new HashSet<string>();
  if(lines.Length==0||lines[0]!=Header)throw new InvalidDataException("经营成本.csv 表头不匹配");
  int i=1;
  foreach(var line in lines.Skip(1)){
   i++;if(String.IsNullOrWhiteSpace(line))continue;
   var cells=line.Split(',');DateTime dt;
   string error="经营成本.csv 第 "+i+" 行缺项、格式错误或日期重复";
   if(cells.Length!=5||!DateTime.TryParseExact(cells[0],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt)||!seenDates.Add(cells[0]))throw new InvalidDataException(error);
   var arr=new decimal[6];
   for(int j=1;j<=4;j++){
    decimal v;
    if(!decimal.TryParse(cells[j],NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out v)||v!=Math.Round(v,2)||(j>1&&v<0))throw new InvalidDataException(error);
    arr[j==4?5:j-1]=v;
   }
   f[cells[0]]=arr;
  }
  return f;
 }
 static string Yuan(decimal? n){return Engine.Fmt(n)+" 元";}
 string RenderDay(AdDay a,DateTime day){
  var month=day.ToString("yyyy-MM");bool close=day.AddDays(1).Day==1;
  var book=File.Exists(BookPath)?new JavaScriptSerializer().Deserialize<Dictionary<string,decimal[]>>(File.ReadAllText(BookPath)):new Dictionary<string,decimal[]>();
  var costs=Finances();var before=new Dictionary<string,decimal>();var completed=new List<Entry>();var ads=new List<AdDay>();
  for(int i=1;i<=day.Day;i++){
   string date=month+"-"+i.ToString("00");
   var row=date==a.Date?a:Cached(date);if(row==null)continue;ads.Add(row);
   decimal[] v;
   if(!costs.TryGetValue(date,out v)&&!book.TryGetValue(date,out v))continue;
   before[date]=v[0]-v[1]-v[2]-v[5]-row.Total;
   if(!row.Brand.HasValue)continue;
   v[3]=row.Total;v[4]=row.Brand.Value;book[date]=v;completed.Add(new Entry{Day=date,V=v});
  }
  if(completed.Count>0)Store(BookPath,Engine.Json(book));
  var current=completed.Find(x=>x.Day==a.Date);
  var text=new StringBuilder(billing.Name+"｜经营日报  "+a.Date+"\n北京时间 06:00 至次日 06:00\n");
  text.AppendLine("全域消耗 "+Yuan(a.Total)+"（不另加追投）");
  text.AppendLine("支付 "+a.Orders+" 单  "+Yuan(a.Paid)+"  ROI "+Engine.Fmt(Engine.Ratio(a.Paid,a.Total)));
  text.AppendLine("1小时净成交 "+a.Settled+" 单  "+Yuan(a.Net)+"  净ROI "+Engine.Fmt(Engine.Ratio(a.Net,a.Total)));
  text.AppendLine("扣品广前利润 "+(before.ContainsKey(a.Date)?Yuan(before[a.Date]):"缺净结算或成本"));
  text.AppendLine(a.Brand.HasValue?"品广直播加热 "+Yuan(a.Brand)+"  ·  合计 "+Yuan(a.Total+a.Brand):a.Note+"，未按零计入");
  if(current!=null)text.AppendLine("净结算 "+Yuan(current.Income)+"  ·  非广告成本 "+Yuan(current.Cost)+"\n经营利润 "+Yuan(current.Profit));

  string totals=month+(close?" 月结":" 月累计")+"\n全域 "+Yuan(ads.Sum(x=>x.Total))+"（"+ads.Count+"/"+day.Day+" 天）";
  totals+="\n扣品广前利润 "+(before.Count==0?"暂无":Yuan(before.Values.Sum()))+"（"+before.Count+"/"+day.Day+" 天）";
  var brand=ads.Where(x=>x.Brand.HasValue).ToList();
  totals+="\n品广 "+(brand.Count>0?Yuan(brand.Sum(x=>x.Brand.Value)):"无明细")+"（"+brand.Count+"/"+day.Day+" 天）";
  if(completed.Count>0)totals+="\n"+(completed.Count==day.Day?"经营利润":"已核算扣品广后利润")+" "+(completed.Count==0?"暂无":Yuan(completed.Sum(x=>x.Profit)))+"（"+completed.Count+"/"+day.Day+" 天）";
  if(close)Store(Path.Combine(Folder,month+"月结.txt"),totals);
  return text.AppendLine().Append(totals).ToString();
 }
}
}