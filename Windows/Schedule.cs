using System;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Windows;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
namespace Pear {
partial class Desk {
 static string Binary{get{return Assembly.GetExecutingAssembly().Location;}}
 static string Link{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"小梨子千川助手 · 通用版报表.lnk");}}
 static string WorkerId{get{return @"Local\PearShareDaily-"+WindowsIdentity.GetCurrent().User.Value;}}
 static bool Running(){Mutex m;if(!Mutex.TryOpenExisting(WorkerId,out m))return false;m.Dispose();return true;}
 static dynamic Shortcut(){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));return shell.CreateShortcut(Link);
 }
 static bool Installed(){
  if(!File.Exists(Link))return false;
  dynamic s=Shortcut();
  if((string)s.Arguments!="--daily-worker"||(string)s.Description!="Pear.Qianchuan.ShareDay")throw new InvalidDataException("同名启动项非本软件所有");
  return (string)s.TargetPath==Binary;
 }
 static void SetDaily(bool enable){
  bool existing=Installed();
  if(!enable){if(File.Exists(Link))File.Delete(Link);return;}
  if(!existing&&Running())throw new InvalidDataException("旧版日报仍在运行，请先关闭后台，等 15 秒后再开启新版");
  if(!existing){
   dynamic link=Shortcut();link.TargetPath=Binary;link.Arguments="--daily-worker";link.WorkingDirectory=Path.GetDirectoryName(Binary);
   link.Description="Pear.Qianchuan.ShareDay";link.Save();
   if(!Installed())throw new InvalidDataException("未能保存日报启动项");
  }
  if(!Running())Process.Start(new ProcessStartInfo(Binary,"--daily-worker"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
 }
 static DateTime ReportDay(DateTime bj){return bj.Date.AddDays(bj.Hour>=8?-1:-2);}
 readonly Dictionary<string,Guard> monitors=new Dictionary<string,Guard>();
 void CheckRoomNotices(){
  try{
   var keys=Jobs().Where(j=>j.Subscribed).Select(j=>j.AlertKey).Distinct().ToArray();
   foreach(var k in monitors.Keys.Except(keys).ToArray())monitors.Remove(k);
   if(keys.Length==0)return;
   var rooms=new JavaScriptSerializer().Deserialize<Room[]>(File.ReadAllText(RoomsFile));
   foreach(var room in rooms.Where(r=>keys.Contains(r.Key))){
    Guard guard;
    if(!monitors.TryGetValue(room.Key,out guard)){
     guard=new Guard(room,root);
     guard.Notice=QueueNotice;
     monitors.Add(room.Key,guard);
    }
    try{guard.CheckNotices();}
    catch(Exception ex){Store(guard.FileAt("通知检查.txt"),Beijing.ToString("s")+" · 读取失败 · "+Error(ex));}
   }
  }catch(Exception ex){Store(Path.Combine(Folder,"通知异常.txt"),Beijing.ToString("s")+" · "+Error(ex));}
 }
 int Worker(){
  bool first;
  using(var mutex=new Mutex(true,WorkerId,out first)){
   if(!first)return 0;
   DateTime previous=DateTime.MinValue,nextCheck=DateTime.MinValue;
   Task scan=Task.FromResult(0);
   try{
    while(File.Exists(Link)){
     var bj=DateTime.UtcNow.AddHours(8);
     if(!Installed())return 0;
     if(File.Exists(Routes)){
      if(previous!=bj.Date&&bj.Hour>=8){
       previous=bj.Date;
       var end=ReportDay(bj);
       if(!File.Exists(Snapshot(end.ToString("yyyy-MM-dd"))))Batch(new[]{"--rebuild-online",end.ToString("yyyy-MM-dd")});
      }
      TickJobs(bj,PostGroup);
      try{foreach(var j in Jobs().Where(x=>!String.IsNullOrEmpty(x.AlertKey)))FlushChanges(j,bj,PostGroup);}
      catch(Exception ex){NoticeWarning("参数汇总异常 "+Error(ex));}
      if(bj>=nextCheck&&scan.IsCompleted){
       nextCheck=bj.AddMinutes(1);
       scan=Task.Run((Action)CheckRoomNotices);
      }
     }else if(previous!=bj.Date&&bj.Hour>=8){
      if(!Installed())return 0;
      previous=bj.Date;
      var day=ReportDay(bj);var sent=Path.Combine(Folder,day.ToString("yyyy-MM-dd")+".sent");
      var done=Path.Combine(Folder,day.ToString("yyyy-MM-dd")+".local");
      if(!File.Exists(sent)&&(!File.Exists(done)||File.Exists(Hook))){
       if(!File.Exists(Hook)&&File.Exists(Path.Combine(Folder,day.ToString("yyyy-MM-dd")+".txt")))Store(done,"已生成本地日报");
       else if(Batch(new[]{"--daily"})==0)Store(done,DateTime.UtcNow.ToString("o"));
      }
     }
     Thread.Sleep(15000);
    }
    return 0;
   }catch(Exception ex){Store(StatusPath,"日报后台已停止 · "+Error(ex));return 1;}
  }
 }
 void ScheduleLabel(){
  if(test||inspection){Label("MailState","隔离验收 · 后台关闭");return;}
  try{
   bool local=Installed();
   var state=local?(Running()?"后台运行中 · 按各群通知规则推送":"已设为登录启动 · 后台未运行，请点击开启"):"后台未开启 · 保存规则后请开启后台";
   Label("MailState",state+(File.Exists(Routes)?"":" · 尚未保存新规则")+(File.Exists(StatusPath)?"\n"+File.ReadAllText(StatusPath):""));
   Label("JobState",state+(File.Exists(StatusPath)?"\n"+File.ReadAllText(StatusPath):""));
  }catch(Exception e){Label("MailState","无法读取启动项");Label("JobState","无法读取启动项 "+Error(e));}
 }
 void ScheduleSetup(){
  Click("DayOn",()=>{if(Confirm("开启报表后台？","添加当前用户登录启动项，每天 08:00 生成本地日报。\n"+(File.Exists(Routes)?"将按消息中心规则发送，登录后可补最近到期的报表。":"未设置新规则，将沿用原飞书日报设置。")+"\n请避免其他日报任务重复发送。","开启后台")){SetDaily(true);ScheduleLabel();}});
  Click("DayOff",()=>{if(Ask("移除本机日报登录启动项，正在运行的后台将在本轮结束后退出。")){SetDaily(false);ScheduleLabel();}});
  Click("DayView",()=>{
   string file=Path.Combine(Folder,Ymd+".txt");
   if(!File.Exists(file)&&Cached(Ymd)!=null)Run(Day,false,true);
   if(!File.Exists(file))throw new InvalidDataException("该日还没有快照，请先同步千川");
   Notice(File.ReadAllText(file),"当前直播间经营日报");
  });
 }
}
}