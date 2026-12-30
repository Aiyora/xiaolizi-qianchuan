using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using Path=System.IO.Path;
namespace Pear {
public class Entry {
 public string Day {get;set;}
 public decimal[] V {get;set;}
 public decimal Income {get{return V[0];}}
 public decimal Spend {get{return V[3]+V[4];}}
 public decimal Cost {get{return V[1]+V[2]+V[5];}}
 public decimal Profit {get{return Income-Spend-Cost;}}
}
partial class Desk {
 string BookPath{get{return Path.Combine(ReportRoot,"营业账本.json");}}
 Dictionary<string,decimal[]> ledger=new Dictionary<string,decimal[]>();
 DateTime Day{get{var v=UI<DatePicker>("Day").SelectedDate;if(v==null)throw new InvalidDataException("请选营业日");return v.Value;}}
 string Ymd{get{return Day.ToString("yyyy-MM-dd");}}
 string Prefix{get{return Day.ToString("yyyy-MM");}}
 string summary;
 void SetupLedger(){
  if(File.Exists(BookPath))ledger=new JavaScriptSerializer().Deserialize<Dictionary<string,decimal[]>>(File.ReadAllText(BookPath));
  UI<DatePicker>("Day").SelectedDateChanged+=(s,e)=>Safe(ShowDay);
  for(int i=0;i<6;i++)Box("V"+i).TextChanged+=(s,e)=>PreviewDay();
  UI<DatePicker>("Day").SelectedDate=Closed;
  Click("SaveBook",SaveDay);
  Click("MonthCsv",()=>{
   if(!test&&Directory.Exists(Folder)&&Directory.GetFiles(Folder,Prefix+"-??.json").Length>0){
    var dlg2=new Microsoft.Win32.SaveFileDialog{FileName="_"+Prefix+".csv",Filter="CSV|*.csv"};
    if(dlg2.ShowDialog()==true){
     var rows=new List<string>{"营业日,净结算,全域消耗,非广告成本,扣品广前利润,品广加热,扣品广后利润"};
     var costs=Finances();
     foreach(string path in Directory.GetFiles(Folder,Prefix+"-??.json").OrderBy(x=>x)){
      var a=Cached(Path.GetFileNameWithoutExtension(path));decimal[] v;
      bool ok=costs.TryGetValue(a.Date,out v)||ledger.TryGetValue(a.Date,out v);
      decimal? income=ok?v[0]:(decimal?)null,other=ok?v[1]+v[2]+v[5]:(decimal?)null;
      rows.Add(a.Date+","+String.Join(",",new decimal?[]{income,a.Total,other,income-other-a.Total,a.Brand,income-other-a.Total-a.Brand}.Select(x=>x.HasValue?x.Value.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"")));
     }
     File.WriteAllLines(dlg2.FileName,rows,new UTF8Encoding(true));
    }
    return;
   }
   if(!ledger.Keys.Any(k=>k.StartsWith(Prefix+"-")))throw new InvalidDataException("当月尚未登记");
   var dlg=new Microsoft.Win32.SaveFileDialog{FileName="经营账本_"+Prefix+".csv",Filter="CSV|*.csv"};
   if(dlg.ShowDialog()==true){File.WriteAllText(dlg.FileName,MonthExport(),new UTF8Encoding(true));Info("已导出至 "+dlg.FileName);}
  });
  Click("CopyBook",()=>{
   if(!test&&Cached(Ymd)!=null){Run(Day,false,true);Clipboard.SetText(File.ReadAllText(Path.Combine(Folder,Ymd+".txt")));Info("已复制保存的日报");return;}
   var entry=ReadEntry();
   if(entry==null||!ledger.ContainsKey(Ymd)||!entry.V.SequenceEqual(ledger[Ymd]))throw new InvalidDataException("请先保存完整的当日数据");
   Clipboard.SetText("直播间｜"+Ymd+" 营业日报\n净结算 "+Engine.Fmt(entry.Income)+" 元\n千川 "+Engine.Fmt(entry.V[3])+" 元，品广 "+Engine.Fmt(entry.V[4])+" 元\n投流合计 "+Engine.Fmt(entry.Spend)+" 元，其他成本 "+Engine.Fmt(entry.Cost)+" 元\n经营利润 "+Engine.Fmt(entry.Profit)+" 元\n"+summary);
   Info("日报已复制，未发送至外部。");
  });
 }
 string MonthExport(){
  var result=new StringBuilder("营业日,净结算,商品成本,运费包装,千川,品广,人工及其他,合计投流,经营利润\r\n");
  var totals=new decimal[8];int days=0;
  foreach(var pair in ledger.OrderBy(p=>p.Key).Where(p=>p.Key.StartsWith(Prefix+"-"))){
   var row=new Entry{Day=pair.Key,V=pair.Value};days++;
   var nums=pair.Value.Concat(new[]{row.Spend,row.Profit}).ToArray();
   for(int i=0;i<8;i++)totals[i]+=nums[i];
   result.AppendLine(row.Day+","+String.Join(",",nums.Select(n=>n.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture))));
  }
  result.AppendLine("已登记"+days+"天合计,"+String.Join(",",totals.Select(n=>n.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture))));
  return result.ToString();
 }
 Entry ReadEntry(){
  decimal[] v=new decimal[6];
  for(int i=0;i<6;i++)if(!decimal.TryParse(Box("V"+i).Text,out v[i])||v[i]!=Math.Round(v[i],2)||(i>0&&v[i]<0))return null;
  return new Entry{Day=Ymd,V=v};
 }
 void PreviewDay(){
  var e=ReadEntry();
  if(e==null&&Box("V4").Text==""&&Box("V3").Text!=""){
   decimal v;var sums=new List<decimal>();
   foreach(int i in new[]{0,1,2,3,5})if(decimal.TryParse(Box("V"+i).Text,out v)&&(i==0||v>=0))sums.Add(v);
   Label("Daily",sums.Count==5?"扣品广前利润 "+Yuan(sums[0]-sums.Skip(1).Sum())+"  ·  品广未计入":"缺结算或成本，暂不计算扣品广前利润");return;
  }
  Label("Daily",e==null?"结算、成本、千川和品广齐全后显示经营利润。":"当日投流  ¥ "+Engine.Fmt(e.Spend)+"      /      经营利润  ¥ "+Engine.Fmt(e.Profit)+(ledger.ContainsKey(e.Day)&&ledger[e.Day].SequenceEqual(e.V)?"    已保存":"    未保存"));
 }
 void ShowDay(){
  if(!UI<DatePicker>("Day").SelectedDate.HasValue)return;
  decimal[] old;ledger.TryGetValue(Ymd,out old);
  for(int i=0;i<6;i++)Box("V"+i).Text=old==null?"":old[i].ToString("0.00");
  var ad=Cached(Ymd);
  if(!test){
   Box("V3").Text=ad==null?"":ad.Total.ToString("0.00");
   Box("V4").Text=ad==null||!ad.Brand.HasValue?"":ad.Brand.Value.ToString("0.00");
   decimal[] finance;
   if(Finances().TryGetValue(Ymd,out finance))foreach(int i in new[]{0,1,2,5})Box("V"+i).Text=finance[i].ToString("0.00");
  }
  Label("AdStatus",ad==null?"未同步此营业日":"支付 "+Yuan(ad.Paid)+"    ROI "+Engine.Fmt(Engine.Ratio(ad.Paid,ad.Total))+"    净成交 "+Yuan(ad.Net)+"    净 ROI "+Engine.Fmt(Engine.Ratio(ad.Net,ad.Total))+"    "+ad.Note);
  PreviewDay();UpdateMonth();
 }
 void SaveDay(){
  if(!test&&Cached(Ymd)!=null){
   var values=new List<decimal>();
   foreach(int i in new[]{0,1,2,5}){
    decimal v;if(!decimal.TryParse(Box("V"+i).Text,System.Globalization.NumberStyles.AllowLeadingSign|System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.CurrentCulture,out v)||Math.Round(v,2)!=v||(i!=0&&v<0))throw new InvalidDataException("请检查净结算和三项成本");
    values.Add(v);
   }
   if(File.Exists(Finance)&&File.ReadLines(Finance).Any(x=>x.StartsWith(Ymd+",")))throw new InvalidDataException("该日由经营成本表维护，请在源表修正后重新计算");
   var path=Path.Combine(Folder,Ymd+".cost");
   if((File.Exists(path)||ledger.ContainsKey(Ymd))&&!Confirm("覆盖当日成本？","直播间 · "+Ymd,"覆盖"))return;
   Store(path,Engine.Json(values));Run(Day,false,true);ShowDay();Info("已保存成本并重算本地日报");return;
  }
  var e=ReadEntry();if(e==null)throw new InvalidDataException("请核对所有金额，缺失不能按零计算");
  if(!test&&ledger.ContainsKey(Ymd)&&!ledger[Ymd].SequenceEqual(e.V)&&!Confirm("更新经营数据？",Ymd+" 已有登记，确认更新？","更新"))return;
  var next=new Dictionary<string,decimal[]>(ledger);next[e.Day]=e.V;
  Directory.CreateDirectory(ReportRoot);File.WriteAllText(BookPath+".tmp",Engine.Json(next));
  if(File.Exists(BookPath))File.Replace(BookPath+".tmp",BookPath,BookPath+".bak");else File.Move(BookPath+".tmp",BookPath);
  ledger=next;PreviewDay();UpdateMonth();Info("已在本机保存 "+Ymd+" 营业数据。");
 }
 void UpdateMonth(){
  if(!test&&Directory.Exists(Folder)){
   var costs=Finances();
   var rows=Directory.GetFiles(Folder,Prefix+"-??.json").OrderByDescending(x=>x).Select(x=>{
    var a=Cached(Path.GetFileNameWithoutExtension(x));decimal[] v;
    bool ok=costs.TryGetValue(a.Date,out v)||ledger.TryGetValue(a.Date,out v);
    decimal? income=ok?v[0]:(decimal?)null,other=ok?v[1]+v[2]+v[5]:(decimal?)null;
    return new {Day=a.Date,Income=income,Spend=a.Total,Cost=other,Profit=income-other-a.Total};
   }).ToList();
   if(rows.Count>0){
    int ready=rows.Count(x=>x.Profit.HasValue);
    Label("Month",Prefix+"    全域消耗 "+Yuan(rows.Sum(x=>x.Spend))+"   ·   扣品广前利润 "+(ready>0?Yuan(rows.Sum(x=>x.Profit)):"暂无"));
    Label("Coverage","已同步 "+rows.Count+" 天    /    已核算 "+ready+" 天    ·    缺净结算或成本的日期不计利润");
    UI<DataGrid>("Days").ItemsSource=rows;
    for(int i=0;i<5;i++)UI<DataGrid>("Days").Columns[i].Header=new[]{"营业日","净结算","全域消耗","非广告成本","扣品广前利润"}[i];
    return;
   }
  }
  for(int i=0;i<5;i++)UI<DataGrid>("Days").Columns[i].Header=new[]{"营业日","净结算","合计投流","其他成本","经营利润"}[i];
  var list=ledger.Where(p=>p.Key.StartsWith(Prefix+"-")).OrderByDescending(p=>p.Key).Select(p=>new Entry{Day=p.Key,V=p.Value}).ToList();
  int count=DateTime.DaysInMonth(Day.Year,Day.Month);
  summary=Prefix+"   ·   "+list.Count+"/"+count+" 天已登记"+(list.Count==0?"":"     投流 ¥ "+Engine.Fmt(list.Sum(r=>r.Spend))+"     利润 ¥ "+Engine.Fmt(list.Sum(r=>r.Profit)));
  Label("Month",summary);Label("Coverage","按已保存日期汇总，未登记日期不计入。月度按营业日所在自然月归属。");
  UI<DataGrid>("Days").ItemsSource=list;
 }
 static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
 void Picture(string folder,string name){
  w.UpdateLayout();
  w.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
  var node=(FrameworkElement)w.Content;
  Plot();node.UpdateLayout();
  Capture(node,folder,name);
 }
 void Capture(FrameworkElement node,string folder,string name){
  var bmp=new RenderTargetBitmap((int)Math.Ceiling(node.ActualWidth),(int)Math.Ceiling(node.ActualHeight),96,96,PixelFormats.Pbgra32);bmp.Render(node);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
  using(var fs=File.Create(Path.Combine(folder,name+".png")))enc.Save(fs);
 }
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
 static extern IntPtr WindowIconMessage(IntPtr hwnd,uint msg,IntPtr size,IntPtr unused);
}
}
