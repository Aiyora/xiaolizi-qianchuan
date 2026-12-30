using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
namespace Pear {
partial class Desk {
 bool choosing;
 Border Chooser {get{return UI<Border>("Chooser");}}
 void SetupRoomSwitch(){
  B("SelectRoom").MouseEnter+=(s,e)=>ArrowFeedback();
  B("SelectRoom").MouseLeave+=(s,e)=>ArrowFeedback();
  Click("SelectRoom",()=>SetChooser(!choosing));
  Click("RoomSettings",()=>{SetChooser(false);Navigate("Accounts");});
  w.Deactivated+=(s,e)=>SetChooser(false);
  w.SizeChanged+=(s,e)=>SetChooser(false);
  B("SelectRoom").IsEnabledChanged+=(s,e)=>{if(!B("SelectRoom").IsEnabled)SetChooser(false);};
  w.PreviewMouseDown+=(s,e)=>{
   if(choosing&&!Chooser.IsMouseOver&&!B("SelectRoom").IsMouseOver)SetChooser(false);
  };
  w.PreviewKeyDown+=(s,e)=>{
   if(!choosing&&e.Key==Key.Down&&B("SelectRoom").IsKeyboardFocused){SetChooser(true);e.Handled=true;return;}
   if(!choosing)return;
   if(e.Key==Key.Escape){SetChooser(false);B("SelectRoom").Focus();e.Handled=true;}
   else if(e.Key==Key.Up||e.Key==Key.Down){
    var active=Keyboard.FocusedElement as UIElement;
    if(active!=null)active.MoveFocus(new TraversalRequest(e.Key==Key.Down?FocusNavigationDirection.Next:FocusNavigationDirection.Previous));
    e.Handled=true;
   }
  };
 }
 void ArrowFeedback(){
  bool highlight=choosing||B("SelectRoom").IsMouseOver;
  UI<Border>("ArrowWell").Background=Color(highlight?"#254B35":"#DBFFF4D9");
  UI<Path>("RoomArrow").Stroke=Color(highlight?"#FFF6DD":"#264932");
 }
 void RoomButtons(){
  Label("RoomText",Current==null?"连接直播间":Current.R.Name);
  System.Windows.Automation.AutomationProperties.SetName(B("SelectRoom"),"切换直播间 "+UI<TextBlock>("RoomText").Text);
 }
 void BuildChoices(){
  var items=UI<StackPanel>("RoomChoices");items.Children.Clear();
  foreach(var g in guards){
   var item=new Button{Style=(Style)w.FindResource("RoomChoice"),ToolTip=g.R.Title,Tag=g==Current?"current":""};
   var row=new DockPanel();
   if(g==Current){
    var tick=new Path{Data=Geometry.Parse("M1 7 L6 12 L15 2"),Stroke=Color("#286144"),StrokeThickness=2,VerticalAlignment=VerticalAlignment.Center};
    DockPanel.SetDock(tick,Dock.Right);row.Children.Add(tick);
   }
   var name=new StackPanel{Margin=new Thickness(0,0,10,0)};
   name.Children.Add(new TextBlock{Text=g.R.Name,FontSize=15,FontWeight=g==Current?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis});
   name.Children.Add(new TextBlock{Text="计划 "+g.R.Plan+(g.Active?"  ·  托管中":""),FontSize=12,Foreground=Color("#677665"),Margin=new Thickness(0,3,0,0)});
   row.Children.Add(name);item.Content=row;
   item.Click+=(s,e)=>Safe(()=>{
    SetChooser(false);
    if(!working&&guards.Contains(g)&&g!=Current)Combo("Rooms").SelectedItem=g.R;
    B("SelectRoom").Focus();
   });
   items.Children.Add(item);
  }
 }
 static DoubleAnimation Slide(double from,double to,int ms){
  return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
 }
 void SetChooser(bool open){
  if(open==choosing)return;
  var panel=Chooser;var b=B("SelectRoom");
  if(open){
   if(!b.IsEnabled||page!="Ops")return;
   BuildChoices();
   var p=b.TranslatePoint(new Point(0,b.ActualHeight),UI<Grid>("ShellRoot"));
   panel.Margin=new Thickness(p.X,p.Y+7,0,0);panel.Visibility=Visibility.Visible;
  }
  choosing=open;ArrowFeedback();panel.IsHitTestVisible=open;
  var arrow=(RotateTransform)UI<Path>("RoomArrow").RenderTransform;
  var offset=(TranslateTransform)panel.RenderTransform;
  int ms=SystemParameters.ClientAreaAnimation?(open?175:135):0;
  arrow.BeginAnimation(RotateTransform.AngleProperty,Slide(arrow.Angle,open?180:0,ms));
  offset.BeginAnimation(TranslateTransform.YProperty,Slide(offset.Y,open?0:-6,ms));
  var fade=Slide(panel.Opacity,open?1:0,ms);
  if(!open)fade.Completed+=(s,e)=>{if(!choosing)panel.Visibility=Visibility.Collapsed;};
  panel.BeginAnimation(UIElement.OpacityProperty,fade);
  if(open){
   panel.UpdateLayout();
   var selected=UI<StackPanel>("RoomChoices").Children.OfType<Button>().FirstOrDefault(x=>(string)x.Tag=="current")??B("RoomSettings");
   selected.BringIntoView();selected.Focus();
  }
 }
 void CaptionState(bool big){
  UI<Path>("SizeGlyph").Data=Geometry.Parse(big?"M4 3 V1 H13 V10 H11 M1 4 H10 V13 H1Z":"M3 1 H11 Q13 1 13 3 V11 Q13 13 11 13 H3 Q1 13 1 11 V3 Q1 1 3 1Z");
  var b=B("MaxApp");b.ToolTip=big?"还原":"最大化";
  System.Windows.Automation.AutomationProperties.SetName(b,(string)b.ToolTip);
 }
}
}