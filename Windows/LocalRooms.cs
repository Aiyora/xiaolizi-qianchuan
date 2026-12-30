using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
namespace Pear {
partial class Desk {
 bool rebinding;
 bool Managing{get{return UI<Border>("AuthCard").Visibility==Visibility.Visible;}}
 void ListLocal(){
  var panel=UI<StackPanel>("LocalRooms");panel.Children.Clear();
  foreach(var g in guards){
   var status=g.Active?"托管中":g.Pending?"有未决操作":g==Current?"当前直播间":"";
   var item=new CheckBox{Tag=g,Content=RoomCard(g,status),Style=(Style)w.FindResource("RoomCheck"),
     ToolTip=g.R.Title,IsEnabled=!g.Active&&!g.Pending,Foreground=Color(g==Current?"#A73820":"#284634"),
     Margin=new Thickness(0),FontSize=13};
   item.Checked+=(s,e)=>CountLocal();item.Unchecked+=(s,e)=>CountLocal();
   panel.Children.Add(item);
  }
  CountLocal();
 }
 Guard[] LocalSelection(){
  return UI<StackPanel>("LocalRooms").Children.Cast<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(Guard)x.Tag).ToArray();
 }
 void CountLocal(){
  int n=LocalSelection().Length;
  B("Forget").Content=n==0?"移除所选":"移除所选（"+n+"）";B("Forget").IsEnabled=n>0;
  Label("LocalNote",guards.Count==0?"暂无本地直播间，可在下方读取授权。":"勾选后仅从本机列表移除，保留广告、授权、规则和记录。托管中或有未决操作的直播间不可移除。");
 }
 void RemoveLocal(Guard[] chosen){
  if(working&&!reading||chosen.Length==0||chosen.Any(x=>!guards.Contains(x)||x.Active||x.Pending))
   throw new InvalidDataException("列表或任务状态已变，请重新核对所选直播间");
  var keep=guards.Except(chosen).ToList();
  var previous=Current;
  Store(RoomsFile,Engine.Json(keep.Select(g=>g.R).ToArray()));
  guards=keep;
  if(previous!=null&&keep.Contains(previous)){
   rebinding=true;
   try{Combo("Rooms").ItemsSource=keep.Select(g=>g.R).ToArray();Combo("Rooms").SelectedItem=previous.R;}
   finally{rebinding=false;}
   RoomButtons();Modes();
  }else{
   BindRooms(false);
   if(Current==null)File.Delete(LastRoom);
  }
  ListLocal();Label("LocalNote","已从本机列表移除 "+chosen.Length+" 个直播间，剩余 "+keep.Count+" 个。重新读取授权可找回。");
 }
 void ReadControls(bool busy){
  foreach(string name in new[]{"RoomStrip","TaskArea","OnlineAccounts","ExtraActions"})UI<FrameworkElement>(name).IsEnabled=!busy;
 }
}
}
