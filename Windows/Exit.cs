using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
namespace Pear {
partial class Desk {
 Forms.NotifyIcon tray;
 System.Drawing.Icon trayImage;
 bool closingPrompt,exitReady,finishing,syncingBook,sendingGroup;
 Action<Window,Button,Button,Button> checkPrompt;
 bool NeedsFinish{get{return (working&&!reading)||syncingBook||sendingGroup||!noticeTail.IsCompleted;}}
 string ExitFile{get{return Path.Combine(root,"关闭方式.txt");}}
 string exitMode="ask";
 bool forcePrompt;
 void SaveExitMode(string mode){
  Store(ExitFile,mode);
  exitMode=mode;PaintExitMode();
 }
 void PaintExitMode(){
  foreach(var b in UI<StackPanel>("ExitModes").Children.OfType<Button>()){
   bool selected=(string)b.Tag==exitMode;
   b.Background=Color(selected?"#26583F":"#F1E8D6");
   b.Foreground=selected?Brushes.White:Color("#193C2A");
  }
 }
 void SetupExit(){
  if(File.Exists(ExitFile))exitMode=File.ReadAllText(ExitFile).Trim();
  foreach(var b in UI<StackPanel>("ExitModes").Children.OfType<Button>()){
   b.Click+=(s,e)=>Safe(()=>{SaveExitMode((string)b.Tag);Info("已保存关闭方式 · "+b.Content);});
  }
  PaintExitMode();
  w.Closing+=(s,e)=>{
   if(exitReady||inspection||(test&&checkPrompt==null))return;
   e.Cancel=true;
   if(closingPrompt)return;
   closingPrompt=true;
   w.Dispatcher.BeginInvoke(new Action(()=>Safe(ChooseExit)));
  };
  w.Closed+=(s,e)=>{
   StopTimer();pulse.Stop();
   if(tray!=null){tray.Visible=false;tray.Dispose();trayImage.Dispose();}
   if(!test&&!inspection)w.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
  };
 }
 void ToTray(){
  if(tray==null){
   trayImage=System.Drawing.Icon.ExtractAssociatedIcon(typeof(Desk).Assembly.Location);
   tray=new Forms.NotifyIcon{Icon=trayImage,Text="千川助手 · 左键打开，右键退出选项"};
   tray.MouseClick+=(s,e)=>w.Dispatcher.BeginInvoke(new Action(()=>{
    if(exitReady||w.IsVisible)return;
    RestoreTray();
    if(e.Button==Forms.MouseButtons.Right){forcePrompt=true;w.Close();}
   }));
  }
  tray.Visible=true;
  w.Hide();
 }
 void RestoreTray(){
  w.Show();if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
  if(!test)w.Activate();
  tray.Visible=false;
 }
 void ChooseExit(){
  try{
   SetChooser(false);
   bool ask=forcePrompt;forcePrompt=false;
   if(!ask&&exitMode=="tray"){ToTray();return;}
   bool autoQuit=!ask&&exitMode=="quit";
   if(autoQuit&&!NeedsFinish){exitReady=true;w.Close();return;}
   var dlg=new Window{Owner=w,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
    Width=480,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
    Background=Brushes.Transparent,AllowsTransparency=true,ShowInTaskbar=false,FontFamily=w.FontFamily,FontSize=14};
   var body=new StackPanel();
   body.Children.Add(ScenicHeader(106));
   var title=new TextBlock{Text="关闭千川助手？",FontSize=23,FontWeight=FontWeights.Bold,Foreground=Color("#193C2A"),Margin=new Thickness(23,18,18,8)};
   body.Children.Add(title);
   int active=guards.Count(g=>g.Active);
   var msg=new TextBlock{Margin=new Thickness(24,0,22,14),FontSize=14,LineHeight=25,TextWrapping=TextWrapping.Wrap,Foreground=Color("#425541"),
    Text=(active>0?"当前有 "+active+" 个直播间正在托管。\n":"")+"最小化到托盘后，左键点击右下角的梨子图标可返回。\n彻底退出会停止本次托管，不会暂停千川广告。"+(guards.Any(g=>g.Automatic)?"\n重开软件将恢复已开启的智能托管。":"")+(Running()?"\n独立报表后台仍会按计划运行。":"")};
   body.Children.Add(msg);
   var remember=new CheckBox{Name="RememberExit",Content="记住我的选择，下次不再询问",Style=(Style)w.FindResource(typeof(CheckBox)),Margin=new Thickness(24,0,20,18),Cursor=System.Windows.Input.Cursors.Hand,ToolTip="可在「数据源」的关闭方式中修改"};
   body.Children.Add(remember);
   var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(15,2,20,20)};
   var style=(Style)w.FindResource(typeof(Button));
   var cancel=new Button{Content="取消",Style=style,IsCancel=true,MinWidth=74};
   var keep=new Button{Content="最小化到托盘",Style=style,MinWidth=140,Margin=new Thickness(10,0,10,0),Background=Color("#26583F"),Foreground=Brushes.White};
   var quit=new Button{Content="彻底退出",Style=style,MinWidth=106,Background=Color("#B44C2D"),Foreground=Brushes.White};
   buttons.Children.Add(cancel);buttons.Children.Add(keep);buttons.Children.Add(quit);body.Children.Add(buttons);
   dlg.Content=new Border{CornerRadius=new CornerRadius(16),BorderThickness=new Thickness(1),BorderBrush=Color("#CCB38E"),Background=paper,Child=body};
   bool hide=false;
   keep.Click+=(s,e)=>Safe(()=>{if(remember.IsChecked==true)SaveExitMode("tray");hide=true;dlg.DialogResult=true;});
   cancel.Click+=(s,e)=>dlg.DialogResult=false;
   var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
   wait.Tick+=(s,e)=>{if(!NeedsFinish){wait.Stop();exitReady=true;dlg.DialogResult=true;}};
   dlg.Closing+=(s,e)=>{if(finishing&&!exitReady)e.Cancel=true;};
   Action finish=()=>{
    if(remember.IsChecked==true)SaveExitMode("quit");
    remember.Visibility=Visibility.Collapsed;
    finishing=true;pulse.Stop();StopTimer();
    if(!NeedsFinish){exitReady=true;dlg.DialogResult=true;return;}
    title.Text="正在完成当前操作";
    msg.Text="正在核对已提交的操作或保存报表，完成后会自动退出。";
    buttons.Visibility=Visibility.Collapsed;wait.Start();
   };
   quit.Click+=(s,e)=>Safe(finish);
   if(autoQuit)dlg.Loaded+=(s,e)=>finish();
   else if(test&&checkPrompt!=null)dlg.ContentRendered+=(s,e)=>checkPrompt(dlg,cancel,keep,quit);
   dlg.ShowDialog();wait.Stop();
   if(hide)ToTray();else if(exitReady)w.Close();
  }finally{closingPrompt=false;}
 }
}
}