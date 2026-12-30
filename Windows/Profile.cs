using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Controls;
using System.Web.Script.Serialization;
namespace Pear {
partial class Desk {
 Room billing;
 string BindingPath { get{return Path.Combine(root,"报表绑定.json");} }
 string ReportRoot { get{return test?root:Path.Combine(root,"经营",billing==null?"未连接":billing.Key+"_"+billing.Aweme);} }
 Room BoundRoom(){
  if(billing==null||!File.Exists(RoomsFile))return null;
  return new JavaScriptSerializer().Deserialize<Room[]>(File.ReadAllText(RoomsFile)).SingleOrDefault(r=>r.Key==billing.Key&&r.Anchor==billing.Anchor);
 }
 void InitBilling(){
#if QA
  if(test){billing=new Room{Account="1000000",Plan="2000000",Aweme="3000000",Name="隔离验证"};return;}
#endif
  if(!File.Exists(BindingPath))return;
  billing=new JavaScriptSerializer().Deserialize<Room>(File.ReadAllText(BindingPath));
  if(BoundRoom()==null)billing=null;
  else Directory.CreateDirectory(ReportRoot);
 }
 void SelectProfile(){StopTimer();frames.Clear();byDay.Clear();data.Clear();online=false;var g=Current;adv=g==null?"":g.R.Account;plan=g==null?"":g.R.Plan;keyfile=g==null?"":g.R.File;}
 void SetupProfile(){
  Click("BindReports",()=>{
   var r=GetGuard().R;
   if(Running())throw new InvalidDataException("请先在消息中心关闭报表后台再绑定");
   var id=Box("AuthorId").Text.Trim();Trade.Id(id);
   if(!String.IsNullOrEmpty(r.Aweme)&&id!=r.Aweme)throw new InvalidDataException("与授权返回的作者 ID 不符");
   var ids=Box("BrandPlans").Text.Split(new[]{',','，',' '},StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
   foreach(var x in ids)Trade.Id(x);
   if(!Confirm("绑定经营报表？",r.Name+"  /  作者 "+id+"\n请核对作者及品广归属。重启后生效，切换投放账号不会改变报表。","绑定"))return;
   Store(BindingPath,Engine.Json(new Room{Account=r.Account,Plan=r.Plan,Name=r.Name,Anchor=r.Anchor,Aweme=id,BrandIds=String.Join(",",ids)}));
   Label("Binding","已保存 "+r.Name+" 的绑定，重启生效。");
  });
 }
}
}