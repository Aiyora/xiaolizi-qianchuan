using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
namespace Pear {
partial class Desk {
 List<Dispatch> jobs;
 Dispatch currentJob;
 CheckBox[] fields;
 bool filling;
 static DateTime Beijing{get{return DateTime.UtcNow.AddHours(8);}}

 ComboBox[] rates;
 void FillRates(int[] values){
  for(int i=0;i<rates.Length;i++)rates[i].SelectedIndex=Array.IndexOf(Dispatch.Rates,values[i]);
 }
 void AlertSetup(){
  rates=Dispatch.Events.Select(label=>{
   var cell=new DockPanel{Margin=new Thickness(0,4,9,4)};
   var name=new TextBlock{Text=label,FontSize=13,VerticalAlignment=VerticalAlignment.Center,Foreground=Color("#23472F"),TextWrapping=TextWrapping.Wrap,Width=86};
   var picker=new ComboBox{Padding=new Thickness(5),FontSize=13,ItemsSource=Dispatch.Rates.Select(n=>n<0?"关闭":n==0?"即时":n<60?n+" 分钟":n/60+" 小时").ToArray()};
   System.Windows.Automation.AutomationProperties.SetName(picker,label);
   cell.Children.Add(name);cell.Children.Add(picker);
   UI<System.Windows.Controls.Primitives.UniformGrid>("AlertRates").Children.Add(cell);
   return picker;
  }).ToArray();
  Combo("NotifyRoom").SelectionChanged+=(s,e)=>UI<StackPanel>("AlertOptions").Visibility=Combo("NotifyRoom").SelectedIndex>0?Visibility.Visible:Visibility.Collapsed;
  Click("SaveAlertSettings",SaveJob);
  Click("DefaultAlerts",()=>FillRates(Dispatch.Defaults()));
  Click("InstantAlerts",()=>FillRates(new int[rates.Length]));
  Click("QuietAlerts",()=>FillRates(Enumerable.Repeat(-1,rates.Length).ToArray()));
 }
 void RouteSetup(){
  AlertSetup();
  Click("CardPreset",()=>{
   int[] ids=Combo("MailPeriod").SelectedIndex==1?new[]{15,16,4,10,0,7}:new[]{8,10,1,9,4,2,0,7};
   for(int i=0;i<fields.Length;i++)fields[i].IsChecked=ids.Contains(i);
   Info("已选择卡片指标，保存规则后生效");
  });
  Click("SampleAlert",()=>PreviewCard(Example("alert")));Click("SampleDay",()=>PreviewCard(Example("day")));Click("SampleMonth",()=>PreviewCard(Example("month")));
  var box=UI<WrapPanel>("Topics");
  fields=Topics.Select(t=>new CheckBox{Content=t,Width=144,Margin=new Thickness(0,6,0,7),Foreground=Color("#23472F")}).ToArray();
  foreach(var c in fields)box.Children.Add(c);
  Combo("MailPeriod").SelectionChanged+=(s,e)=>{Box("MonthDate").IsEnabled=Combo("MailPeriod").SelectedIndex==1;};
  Combo("Channel").SelectionChanged+=(s,e)=>{UI<StackPanel>("FeishuSettings").Visibility=Combo("Channel").SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;UI<PasswordBox>("RobotSign").IsEnabled=Combo("Channel").SelectedIndex==0;};
  Combo("JobList").SelectionChanged+=(s,e)=>{if(!filling&&Combo("JobList").SelectedItem!=null)EditJob((Dispatch)Combo("JobList").SelectedItem);};
  Click("NewJob",()=>{Combo("JobList").SelectedIndex=-1;EditJob(new Dispatch());});
  Click("CopyJob",()=>{var j=Draft(true);j.Id=Guid.NewGuid().ToString("N");j.Enabled=false;j.AlertKey=j.AlertName="";j.Monthly=!j.Monthly;Combo("JobList").SelectedIndex=-1;EditJob(j);});
  Click("SaveJob",SaveJob);
  Click("DropJob",()=>{
   if(!jobs.Any(x=>x.Id==currentJob.Id))throw new InvalidDataException("尚未保存");
   if(!Confirm("删除推送规则？",currentJob.Title+"\n不影响群机器人和历史回执。","删除规则"))return;
   Store(Routes,Engine.Json(jobs.Where(x=>x.Id!=currentJob.Id).ToArray()));OpenJobs(null);
  });
  Click("JobPreview",()=>{var j=Draft(false);var end=j.Monthly?new DateTime(Closed.Year,Closed.Month,1).AddDays(-1):Closed;
   if(j.Monthly&&Closed.AddDays(1).Day==1)end=Closed;
   DisplayPreview(j,end);
  });
  Click("JobTest",()=>Deliver(true));Click("JobRetry",()=>Deliver(false));
  Click("ShowLog",()=>{History();ScheduleLabel();});
  Click("StartService",()=>B("DayOn").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
  Click("StopService",()=>B("DayOff").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
  Click("GoCenter",()=>Navigate("Mail"));
 }
 void ShowNoticeRule(string id){
  if(page!="Mail"||currentJob==null||currentJob.Id!=id||currentJob.AlertKey==""){
   Info("未找到指定的直播间通知规则，请从群推送规则中选择。");return;
  }
  var panel=UI<StackPanel>("AlertOptions");
  w.UpdateLayout();panel.BringIntoView();w.UpdateLayout();
  if(panel.IsVisible&&Combo("JobList").SelectedItem==currentJob&&Combo("NotifyRoom").SelectedValue as string==currentJob.AlertKey){
   w.Title="小梨子 · 千川助手 | 消息中心 · "+currentJob.Group+" · "+currentJob.AlertName;
  }
 }
 void OpenJobs(string id){
  jobs=Jobs();filling=true;Combo("JobList").ItemsSource=jobs;
  var job=jobs.FirstOrDefault(j=>j.Id==id)??jobs.FirstOrDefault();
  Combo("JobList").SelectedItem=job;filling=false;
  EditJob(job??new Dispatch{Group=File.Exists(Hook)&&!File.Exists(Routes)?"原飞书群":"",Vault=File.Exists(Hook)&&!File.Exists(Routes)?File.ReadAllText(Hook):""});
  ScheduleLabel();
 }
 void EditJob(Dispatch j){
  var rooms=guards.Select(g=>new {Key=g.R.Key,Title=g.R.Title}).ToList();
  rooms.Insert(0,new {Key="",Title="关闭计划变动通知"});
  if(!rooms.Any(x=>x.Key==j.AlertKey))rooms.Add(new {Key=j.AlertKey,Title=j.AlertName+"（已移除）"});
  var picker=Combo("NotifyRoom");picker.SelectedValuePath="Key";picker.ItemsSource=rooms;picker.SelectedValue=j.AlertKey;
  FillRates(j.Frequencies);
  w.Title="小梨子 · 千川助手";Label("AlertHeading","计划变动通知"+(j.Group==""?"":"  ·  "+j.Group+" 群")+"  /  独立于定时报表");
  currentJob=j;Box("Dest").Text=j.Group;Combo("Channel").SelectedIndex=j.WeCom?1:0;Combo("MailPeriod").SelectedIndex=j.Monthly?1:0;
  Box("MonthDate").Text=j.Day.ToString();Box("MonthDate").IsEnabled=j.Monthly;Box("SendAt").Text=j.Time;
  UI<CheckBox>("JobEnabled").IsChecked=j.Enabled;UI<PasswordBox>("RobotUrl").Clear();UI<PasswordBox>("RobotSign").Clear();
  PreviewCard(null);Box("CardId").Clear();UI<PasswordBox>("CardSecret").Clear();UI<CheckBox>("ResetCard").IsChecked=false;Box("CardLink").Text=j.Details;
  Label("CardStatus",j.AppVault==""?"左侧 App ID，右侧 App Secret · 需图片上传权限":"应用凭证已加密 · 留空沿用");
  Label("VaultHint",j.Vault==""?"请填写群机器人 Webhook":"已加密保存 · 留空沿用，换群请重填");
  for(int i=0;i<fields.Length;i++)fields[i].IsChecked=j.Fields.Contains(i);
  Label("MsgPreview","选择指标后点击「预览报表」查看最近已结束周期。\n\n预览只读取本机记录。");History();
 }
 Dispatch Draft(bool require){
  var j=new Dispatch{Id=currentJob.Id,Group=Box("Dest").Text.Trim(),Vault=currentJob.Vault,WeCom=Combo("Channel").SelectedIndex==1,Monthly=Combo("MailPeriod").SelectedIndex==1,
   Time=Box("SendAt").Text.Trim(),Enabled=UI<CheckBox>("JobEnabled").IsChecked==true,Fields=Enumerable.Range(0,fields.Length).Where(i=>fields[i].IsChecked==true).ToArray()};
  j.Frequencies=rates.Select(p=>Dispatch.Rates[p.SelectedIndex]).ToArray();
  j.AlertKey=Combo("NotifyRoom").SelectedValue as string??"";
  var target=guards.FirstOrDefault(g=>g.R.Key==j.AlertKey);
  j.AlertName=target!=null?target.R.Name:j.AlertKey==""?"":currentJob.AlertName;
  if(j.Monthly)j.Day=Integer("MonthDate");
  if(!require&&j.Group=="")j.Group="预览";
  ValidateJob(j);
  if(!require){if(!j.WeCom)j.AppVault=currentJob.AppVault;return j;}
  string url=UI<PasswordBox>("RobotUrl").Password.Trim(),secret=j.WeCom?"":UI<PasswordBox>("RobotSign").Password.Trim();
  if(url!="")j.Vault=VaultFor(j.WeCom,url,secret);
  else if(j.Group!=currentJob.Group&&j.Vault!="")throw new InvalidDataException("群名称已变更，请重新填写对应群的机器人地址和签名");
  else if(j.Vault==""||j.WeCom!=currentJob.WeCom||secret!="")throw new InvalidDataException("请填写当前平台的机器人地址，更换签名时请一并输入地址");
  if(!j.WeCom){
   string id=Box("CardId").Text.Trim(),appSecret=UI<PasswordBox>("CardSecret").Password.Trim();
   if(UI<CheckBox>("ResetCard").IsChecked!=true)j.AppVault=id!=""||appSecret!=""?AppPair(id,appSecret):currentJob.AppVault;
   j.Details=Box("CardLink").Text.Trim();Uri uri;
   if(j.Details!=""&&(!Uri.TryCreate(j.Details,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.UserInfo!=""))throw new InvalidDataException("请填写 HTTPS 详情链接或留空");
  }
  Credentials(j);return j;
 }
 void SaveJob(){
  var j=Draft(true);var now=Beijing;
  j.Start=currentJob.Enabled&&j.Enabled&&currentJob.Time==j.Time&&currentJob.Monthly==j.Monthly&&currentJob.Day==j.Day&&currentJob.Vault==j.Vault?currentJob.Start:now;
  if(j.Enabled&&j.Start==DateTime.MinValue)j.Start=now;
  var other=jobs.Where(x=>x.Id!=j.Id).ToList();
  if(other.Any(x=>x.Enabled&&j.Enabled&&x.Monthly==j.Monthly&&x.WeCom==j.WeCom&&(string)Credentials(x)["url"]==(string)Credentials(j)["url"]))throw new InvalidDataException("同一机器人已启用该周期，请编辑已有规则");
  if(j.AlertKey!=""&&other.Any(x=>x.AlertKey==j.AlertKey&&(string)Credentials(x)["url"]==(string)Credentials(j)["url"]))throw new InvalidDataException("该群已订阅这个直播间，请在已有规则中编辑");
  bool legacy=File.Exists(Hook)&&!File.Exists(Routes);
  if(!Confirm("保存群消息设置？",j.Title+"\n"+(j.WeCom?"":j.AppVault==""?"飞书原生卡片\n":"飞书插画卡片 · 发送前上传报表或通知图片至飞书\n")+String.Join("、",j.Fields.Select(i=>Topics[i]))+"\n"+(legacy?"保存后本版改用消息中心，旧飞书定时发送停止。\n":"")+(j.Enabled?"开启后台后从下一次设定时间发送。":"定时报表关闭。")+"\n"+(!j.Subscribed?"本规则不发计划通知。":"即时 "+j.Frequencies.Count(x=>x==0)+" 类，定时汇总 "+j.Frequencies.Count(x=>x>0)+" 类，关闭 "+j.Frequencies.Count(x=>x<0)+" 类。"),"保存规则"))return;
  other.Add(j);Store(Routes,Engine.Json(other));OpenJobs(j.Id);Info("已保存 · "+j.Title);
 }
 void DisplayPreview(Dispatch j,DateTime end){Label("MsgPreview",ComposeText(j,end));PreviewCard(j.WeCom||j.AppVault==""?null:j.Card);}
 void History(){
  var files=Directory.Exists(Folder)?Directory.GetFiles(Folder,currentJob.Id+"_*.push").OrderByDescending(p=>p).Take(6).ToArray():new string[0];
  var events=Directory.Exists(Folder)?Directory.GetFiles(Folder,currentJob.Id+"_*.notice").OrderByDescending(p=>p).Take(8).Select(File.ReadAllText).ToArray():new string[0];
  Label("Receipts",String.Join("\n",events)+(events.Length>0?"\n":"")+(files.Length==0?"还没有推送记录":String.Join("\n",files.Select(p=>Path.GetFileNameWithoutExtension(p).Substring(33)+"   "+File.ReadAllText(p)))));
 }
 async void Deliver(bool ping){
  try{
   if(test||inspection)throw new InvalidDataException("验收模式不能发送");
   var j=Draft(true);var saved=jobs.FirstOrDefault(x=>x.Id==j.Id);
   if(saved==null||saved.Group!=j.Group||saved.Vault!=j.Vault||saved.WeCom!=j.WeCom||saved.Details!=j.Details||saved.AppVault!=j.AppVault||saved.Monthly!=j.Monthly||!saved.Fields.SequenceEqual(j.Fields))throw new InvalidDataException("请先保存规则并清空机器人输入框");
   var end=Closed;
   if(j.Monthly)end=new DateTime(Beijing.Year,Beijing.Month,1).AddDays(-1);
   if(end>Closed)throw new InvalidDataException("上月尚未结束");
   if(!ping){
    var mark=Mark(j,end);if(File.Exists(mark)&&File.ReadAllText(mark).StartsWith("成功"))throw new InvalidDataException("该周期已确认收到，已阻止重复发送");
    if(!File.Exists(Snapshot(end.ToString("yyyy-MM-dd"))))throw new InvalidDataException("请先在经营账本同步该日千川数据");
    DisplayPreview(j,end);
   }
   if(!Confirm(ping?"发送测试消息？":"立即发送这份报表？",j.Title+"\n"+(ping?"仅发送测试消息，飞书使用示例卡片，不含实际经营数据。":ComposeText(j,end)+"\n如上次结果不明，请先查群避免重复。"),"确认发送"))return;
   sendingGroup=true;UI<FrameworkElement>("MailPage").IsEnabled=false;
   try{
    await Task.Run(()=>{if(ping){if(!j.WeCom)j.Card=Example("alert");PostGroup(j,"小梨子 · 千川助手｜群机器人连接测试");}else DispatchOne(j,end,PostGroup,true);});
    Info("已收到平台成功回执");
   }finally{sendingGroup=false;UI<FrameworkElement>("MailPage").IsEnabled=true;History();}
  }catch(Exception ex){Info(ex is InvalidDataException?ex.Message:"发送未确认，请检查网络、机器人配置和群消息");}
 }
}
}