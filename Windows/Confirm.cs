using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace Pear {
partial class Desk {
 static void StartupNotice(string text){
  var alert=(Window)System.Windows.Markup.XamlReader.Parse(@"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Title='千川助手' WindowStyle='None' WindowStartupLocation='CenterScreen' ResizeMode='NoResize' AllowsTransparency='True' Background='Transparent' Width='410' SizeToContent='Height' FontFamily='Microsoft YaHei UI'>
  <Border CornerRadius='16' Background='#FFF9EC' BorderBrush='#C9B493' BorderThickness='1' Padding='24'>
   <StackPanel><TextBlock Text='小梨子  ·  千川助手' FontSize='20' Foreground='#1D412C' FontWeight='Bold'/>
   <TextBlock Name='Message' Margin='0,14,0,22' TextWrapping='Wrap' LineHeight='25' Foreground='#374D39' FontSize='15'/>
   <Button IsCancel='True' IsDefault='True' Name='Dismiss' Cursor='Hand' HorizontalAlignment='Right'><Button.Template><ControlTemplate TargetType='Button'>
    <Border Name='Face' CornerRadius='9' Background='#25523B' Padding='24,9'><TextBlock Text='知道了' Foreground='#FFF9EF' FontSize='14'/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Face' Property='Background' Value='#477750'/></Trigger></ControlTemplate.Triggers>
   </ControlTemplate></Button.Template></Button></StackPanel></Border></Window>");
  ((TextBlock)alert.FindName("Message")).Text=text;
  ((Button)alert.FindName("Dismiss")).Click+=(s,e)=>alert.Close();
  alert.ShowDialog();
 }
 void Notice(string text,string title){Confirm(title,text,null);}
 bool Confirm(string title,string text,string action,FrameworkElement custom=null,string preview=null){
  var dlg=new Window{Owner=w,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,Width=Math.Min(w.ActualWidth-40,custom==null?565:720),SizeToContent=SizeToContent.Height,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dlg.Resources.MergedDictionaries.Add(w.Resources);
  var panel=new StackPanel();
  var top=ScenicHeader(116);
  panel.Children.Add(top);panel.Children.Add(new TextBlock{Text=title,Foreground=Color("#163622"),FontFamily=new FontFamily("Noto Serif SC, SimSun"),FontWeight=FontWeights.Bold,FontSize=23,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(22,16,16,0),TextWrapping=TextWrapping.Wrap});
  panel.Children.Add(new ScrollViewer{MaxHeight=Math.Max(130,Math.Min(w.ActualHeight-260,390)),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=custom??new TextBlock{Text=text,FontSize=15,LineHeight=26,Foreground=Color("#303F2F"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(22,18,22,18)}});
  var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,0,18,16)};
  var back=new Button{Content="取消",Style=(Style)w.FindResource(typeof(Button)),MinWidth=94,IsCancel=true,IsDefault=true};
  var ok=new Button{Content=action,Style=back.Style,MinWidth=110,Margin=new Thickness(10,0,0,0),Background=Color("#B64A2D"),Foreground=Brushes.White};
  ok.Click+=(s,e)=>dlg.DialogResult=true;back.Click+=(s,e)=>dlg.DialogResult=false;
  if(action!=null)bar.Children.Add(back);else{ok.Content="关闭";ok.IsCancel=true;}bar.Children.Add(ok);panel.Children.Add(bar);
  dlg.Content=new Border{Background=paper,CornerRadius=new CornerRadius(16),BorderBrush=Color("#CAAD82"),BorderThickness=new Thickness(1),Child=panel};
  if(preview!=null&&test){
   dlg.WindowStartupLocation=WindowStartupLocation.Manual;dlg.Left=-4600;dlg.Top=-4500;dlg.ShowActivated=false;dlg.Opacity=0;dlg.Show();dlg.UpdateLayout();Capture((FrameworkElement)dlg.Content,preview,"弹窗090");dlg.Close();return false;
  }
  var before=asking;asking=before||action!=null;try{return dlg.ShowDialog()==true;}finally{asking=before;}
 }
}
}