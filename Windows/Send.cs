using System;
using System.Net;
using System.Text;
using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
partial class Desk {
 static string Protect(string url,string secret){
  if(!Regex.IsMatch(url,@"\Ahttps://open\.feishu\.cn/open-apis/bot/v2/hook/[a-zA-Z0-9_-]+\z"))throw new InvalidDataException("请核对飞书自定义机器人地址");
  return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Engine.Json(new {url,secret})),null,DataProtectionScope.CurrentUser));
 }
 static Map Payload(string text,string secret,string timestamp){
  var p=new Map{{"msg_type","text"},{"content",new {text}}};
  if(secret.Length>0){
   p["timestamp"]=timestamp;
   using(var h=new HMACSHA256(Encoding.UTF8.GetBytes(timestamp+"\n"+secret)))p["sign"]=Convert.ToBase64String(h.ComputeHash(new byte[0]));
  }
  return p;
 }
 void Send(string text){
  var cfg=Engine.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(Hook)),null,DataProtectionScope.CurrentUser)));
  var req=(HttpWebRequest)WebRequest.Create((string)cfg["url"]);
  req.Method="POST";req.AllowAutoRedirect=false;req.ContentType="application/json";req.Timeout=req.ReadWriteTimeout=15000;
  var buf=Encoding.UTF8.GetBytes(Engine.Json(Payload(text,(string)cfg["secret"],DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())));
  using(var s=req.GetRequestStream())s.Write(buf,0,buf.Length);
  using(var resp=(HttpWebResponse)req.GetResponse())
  using(var r=new StreamReader(resp.GetResponseStream())){
   var result=Engine.Parse(r.ReadToEnd());
   if(resp.StatusCode!=HttpStatusCode.OK||!result.ContainsKey("code")||Convert.ToString(result["code"])!="0")throw new InvalidDataException("飞书未确认成功，请检查机器人安全设置");
  }
 }
 static DateTime Closed{get{return DateTime.UtcNow.AddHours(2).Date.AddDays(-1);}}
 string StatusPath{get{return Path.Combine(Folder,"运行状态.txt");}}
 void Run(DateTime day,bool push,bool local=false){
  Directory.CreateDirectory(Folder);
  using(var guard=new FileStream(Path.Combine(Folder,"run.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   string date=day.ToString("yyyy-MM-dd"),sent=Path.Combine(Folder,date+".sent");
   if(push&&File.Exists(sent))return;
   var room=BoundRoom();if(room==null)throw new InvalidDataException("请重新绑定报表直播间");
   if(!File.Exists(Finance))Store(Finance,Header+Environment.NewLine);
   string origin="";
   AdDay ad;
   try{ad=local?Cached(date):AdDay.Read(day,room.File,billing);}
   catch(InvalidDataException ex){
    if(!push||!ex.Message.EndsWith("40100"))throw;
    ad=Cached(date);
    if(ad==null||ad.Proof==null||ad.Proof.Count==0)throw;
    origin="千川限流，使用 "+date+" 已核对的 24 小时快照（本机 "+File.GetLastWriteTime(Snapshot(date)).ToString("MM-dd HH:mm")+" 保存）";
   }
   if(ad==null)throw new InvalidDataException("未找到该营业日快照");
   if(!local&&origin=="")Store(Snapshot(date),Engine.Json(ad));
   string report=RenderDay(ad,day)+(origin==""?"":"\n"+origin);
   Store(Path.Combine(Folder,date+".txt"),report);
   string status="本地日报已生成";
   if(push&&!File.Exists(Routes)&&File.Exists(Hook)){
    Send(report);
    Store(sent,DateTime.UtcNow.ToString("o"));status="飞书已确认接收";
   }else if(push)status+=File.Exists(Routes)?"，推送由消息中心管理":"，未绑定飞书";
   Store(StatusPath,DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd HH:mm")+"  "+date+" "+status+(origin==""?"":" · "+origin));
  }
 }
 int Batch(string[] args){
  try{
   bool push=args[0]=="--daily";
   Run(push?Closed:DateTime.ParseExact(args[1],"yyyy-MM-dd",CultureInfo.InvariantCulture),push,args[0]=="--rebuild");
   return 0;
  }catch(Exception ex){Store(StatusPath,DateTime.UtcNow.AddHours(8).ToString("s")+" 未完成 · "+Error(ex));return 1;}
 }
 async void Sync(){
  var d=Day;
  syncingBook=true;B("Sync").IsEnabled=B("SaveBook").IsEnabled=false;
  Info("正在核对当前直播间分时消耗…");
  try{
   await Task.Run(()=>Run(d,false));
   if(File.Exists(BookPath))ledger=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,decimal[]>>(File.ReadAllText(BookPath));
   ShowDay();Info(File.ReadAllText(StatusPath));
  }catch(Exception ex){Info(Error(ex));}
  finally{syncingBook=false;B("Sync").IsEnabled=B("SaveBook").IsEnabled=true;}
 }
 void SetupDaily(){
  ScheduleSetup();
  Click("Sync",Sync);
  Click("OpenDaily",()=>{Directory.CreateDirectory(ReportRoot);System.Diagnostics.Process.Start("explorer.exe","\""+ReportRoot+"\"");});
  Click("Bind",()=>{
   var url=UI<PasswordBox>("HookUrl");var secret=UI<PasswordBox>("HookSecret");
   Store(Hook,Protect(url.Password.Trim(),secret.Password.Trim()));url.Clear();secret.Clear();
   Label("Delivery","已保存 · 下次运行日报时发送到此群");Info("机器人已加密保存，未发送测试消息");
  });
  Click("Unbind",()=>{File.Delete(Hook);Label("Delivery","未绑定 · 仅保留本地日报");});
  Label("Delivery","请到消息中心管理企业微信和飞书群报表");
 }
}
}