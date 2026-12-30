using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
namespace Pear {
partial class Desk {
 Guard[] pendingRooms;
 void Garden(){
  UI<Border>("Street").Background=new ImageBrush(Painting("street.png")){Stretch=Stretch.UniformToFill};
  var post=UI<Border>("PostArt").Background.Clone();
  post.RelativeTransform=new ScaleTransform(-1,1,.5,.5);
  UI<Border>("MailArt").Background=post;
  UI<Border>("Stationery").Background=UI<Border>("Landscape").Background;
  System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(B("DismissRemoval"),true);
  PrepareTown();
  var letters=(ImageBrush)UI<Border>("PostArt").Background;
  var layers=new DrawingGroup();
  var bounds=new Rect(0,0,1,1);
  using(var dc=layers.Open()){
   dc.DrawRectangle(Color("#EAF2DF"),null,bounds);
   dc.PushOpacity(.60);
   dc.DrawImage(letters.ImageSource,new Rect(.35,0,.65,.40));
   dc.Pop();
   dc.DrawRectangle(new LinearGradientBrush(System.Windows.Media.Color.FromArgb(160,236,244,226),System.Windows.Media.Color.FromArgb(0,236,244,226),0),null,bounds);
  }
  layers.Freeze();UI<Border>("Letters").Background=new DrawingBrush(layers){Stretch=Stretch.Fill};
  SetupRoomSwitch();
  Click("PrevTasks",()=>MovePage(-1));Click("NextTasks",()=>MovePage(1));
  GridOps.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((o,e)=>{if(e.OriginalSource is ScrollViewer&&e.VerticalChange!=0)PageInfo();}));
  Click("CancelRemoval",CloseRemoval);Click("DismissRemoval",CloseRemoval);
  Click("ApplyRemoval",()=>{var items=pendingRooms;CloseRemoval();if(items!=null)RemoveLocal(items);});
  w.PreviewKeyDown+=(s,e)=>{if(pendingRooms!=null&&e.Key==System.Windows.Input.Key.Escape){CloseRemoval();e.Handled=true;}};
 }
 readonly System.Collections.Generic.Dictionary<string,ImageSource> landscapes=new System.Collections.Generic.Dictionary<string,ImageSource>();
 void SetLandscape(string target){
  var scene=UI<Image>("Scenery");
  string file;double opacity;
  switch(target){
   case "Ops":file="rail.png";opacity=.83;break;
   case "Rules":file="river.png";opacity=.49;break;
   case "Detail":file="river.png";opacity=.65;break;
   case "Mail":file="bridge.png";opacity=.82;break;
   case "Accounts":file="bridge.png";opacity=.56;break;
   case "WatchCenter":file="dusk.png";opacity=.44;break;
   case "Trend":file="bridge.png";opacity=.78;break;
   case "Ledger":file="rail.png";opacity=.85;break;
   default:file="rail.png";opacity=.70;break;
  }
  ImageSource art;
  if(!landscapes.TryGetValue(file,out art)){
   art=file=="bridge.png"?((ImageBrush)UI<Border>("Landscape").Background).ImageSource:Painting(file);
   landscapes.Add(file,art);
  }
  scene.Source=art;scene.Opacity=opacity;
 }
 void GardenPage(string target){
  SetLandscape(target);
  SetChooser(false);
  CloseRemoval();
  bool manage=target=="Accounts";
  UI<Border>("AuthCard").Visibility=manage?Visibility.Visible:Visibility.Collapsed;
  UI<Grid>("MainPane").Visibility=Visibility.Visible;
  if(manage){ListLocal();UI<Expander>("ConnectMore").IsExpanded=guards.Count==0;}
  foreach(var b in UI<StackPanel>("HeadMenu").Children.OfType<Button>())b.Tag=b.Name==target?"current":null;
  UI<StackPanel>("RoomStrip").Visibility=target=="Ops"?Visibility.Visible:Visibility.Collapsed;
 }
 void GardenSize(){
  double width=w.ActualWidth;
  bool confirm=pendingRooms!=null;
  double drawer=confirm?Math.Min(475,width*.355):0;
  UI<Border>("Removal").Width=drawer;
  UI<Grid>("DeskSurface").Margin=new Thickness(0,0,drawer,0);
  var rail=UI<Grid>("Rail");rail.Width=Math.Round(Math.Min(236,Math.Min(width*.154,w.ActualHeight*.249)));
  if(width<1200||confirm)rail.Width=confirm&&width<1150?105:142;
  UI<Border>("Forest").Height=rail.Width*1.78;
  if(friends!=null)friends.Height=Math.Max(0,Math.Min(rail.Width*1.115,w.ActualHeight-rail.Width*2.86));
  UI<Border>("AuthCard").Margin=new Thickness(0,UI<Grid>("Mast").Height,0,0);
 }
 void CloseRemoval(){
  pendingRooms=null;UI<Border>("Removal").Visibility=Visibility.Collapsed;
  UI<Border>("AuthCard").IsEnabled=UI<ScrollViewer>("Console").IsEnabled;
  if(w.ActualWidth>0)GardenSize();
 }
 void PreviewRemoval(Guard[] items){
  pendingRooms=items;var list=UI<StackPanel>("RemovePreview");list.Children.Clear();
  foreach(var g in items)list.Children.Add(new Border{Background=Color("#D9FBFBF1"),CornerRadius=new CornerRadius(14),Padding=new Thickness(12),Margin=new Thickness(0,4,0,6),Child=RoomCard(g,"")});
  Label("RemoveTitle","移除 "+items.Length+" 个直播间？");
  UI<Border>("AuthCard").IsEnabled=false;
  UI<Border>("Removal").Visibility=Visibility.Visible;GardenSize();B("CancelRemoval").Focus();
 }
 FrameworkElement RoomCard(Guard g,string status){
  int i=guards.IndexOf(g);
  var panel=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
  var art=(ImageBrush)UI<Border>(i%3==0?"Street":i%3==1?"Landscape":"PostArt").Background;
  var brush=new ImageBrush(art.ImageSource){Stretch=Stretch.UniformToFill,Viewbox=i%3==1?new Rect(.54,.59,.16,.39):i%3==2?new Rect(.59,.08,.39,.84):new Rect(.25,.36,.35,.19)};
  panel.Children.Add(new System.Windows.Shapes.Ellipse{Fill=brush,Width=49,Height=49,Margin=new Thickness(0,0,15,0)});
  var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  stack.Children.Add(new TextBlock{Text=g.R.Name,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=FontWeights.SemiBold,FontSize=18,Foreground=Color("#1D3927")});
  stack.Children.Add(new TextBlock{Text="计划 "+g.R.Plan+"   "+status,FontSize=12,Margin=new Thickness(0,4,0,0),Foreground=Color("#637460"),TextWrapping=TextWrapping.Wrap});
  panel.Children.Add(stack);return panel;
 }
}
}