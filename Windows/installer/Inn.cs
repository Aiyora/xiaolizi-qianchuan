using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Shapes;
using Path=System.IO.Path;
[assembly:AssemblyVersion("0.11.3.0")]
[assembly:AssemblyTitle("小梨子千川助手 · 汤屋安装")]
class Inn:Window {
 static Stream Asset(string key){return Assembly.GetExecutingAssembly().GetManifestResourceStream(key);}
 static string Read(string k){using(var r=new StreamReader(Asset(k)))return r.ReadToEnd();}
 static BitmapImage Pic(string k){using(var s=Asset(k)){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=s;b.EndInit();b.Freeze();return b;}}
 static Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 static void Loop(Animatable a,DependencyProperty p,double x,double y,double t){
 a.BeginAnimation(p,new DoubleAnimation(x,y,TimeSpan.FromSeconds(t)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});}
 static void Pulse(UIElement a,double t){a.BeginAnimation(OpacityProperty,new DoubleAnimation(.52,1,TimeSpan.FromSeconds(t)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});}
 Canvas c; Grid panel;TextBlock progress,status,info;Canvas[] lamps;
 bool desktop=true,busy;int current,goal,exit;string dir;Process child;
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(34)};
 BitmapImage scenery=Pic("dusk.png"),logo=Pic("icon256.png");
 string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\PearQianchuanShare",Read("build"));
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 [STAThread] static int Main(){
 bool first;
 using(var m=new System.Threading.Mutex(true,@"Local\PearInnSetupShare",out first)){
 if(!first)return 2;
 var w=new Inn();new Application().Run(w);return w.exit;}}
 Inn(){
 Width=820;Height=500;Title="小梨子 · 千川助手";Icon=logo;WindowStyle=WindowStyle.None;AllowsTransparency=true;ResizeMode=ResizeMode.NoResize;Background=Brushes.Transparent;WindowStartupLocation=WindowStartupLocation.CenterScreen;
#if VERIFY
 home=Path.Combine(root,"App-"+Read("build"));WindowStartupLocation=WindowStartupLocation.Manual;Left=-12000;Top=-12000;ShowInTaskbar=false;ShowActivated=false;
 Loaded+=delegate{Shot(1);Sheet(null);if(Environment.GetEnvironmentVariable("PEAR_TEST_FOLDER")!=null)SelectFolder(Environment.GetEnvironmentVariable("PEAR_TEST_FOLDER"));Shot(4);Dismiss();Start();};
#endif
 Closing+=(s,e)=>{if(busy)e.Cancel=true;};
 KeyDown+=(s,e)=>{if(e.Key==Key.Escape&&panel!=null)Dismiss();};
 timer.Tick+=Tick;Page(1);}
 void Place(FrameworkElement el,double x,double y){Canvas.SetLeft(el,x);Canvas.SetTop(el,y);c.Children.Add(el);}
 TextBlock Label(string text,double x,double y,int size){var l=new TextBlock{Text=text,Foreground=ColorOf("#FFE6B9"),FontSize=size};Place(l,x,y);return l;}
 Border Hit(double x,double y,double w,double h,Action run,bool gold=false){
 var b=new Border{Width=w,Height=h,Background=Brushes.Transparent,CornerRadius=new CornerRadius(h/2),Cursor=Cursors.Hand};
 b.MouseEnter+=delegate{b.Background=ColorOf(gold?"#33FFDD70":"#22FFFFFF");if(gold)b.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=26,ShadowDepth=0,Color=Colors.Gold,Opacity=.85};};
 b.MouseLeave+=delegate{b.Background=Brushes.Transparent;b.Effect=null;};
 b.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;b.CaptureMouse();};
 b.MouseLeftButtonUp+=(s,e)=>{if(b.IsMouseCaptured){b.ReleaseMouseCapture();if(b.IsMouseOver)run();}};
 Place(b,x,y);return b;}
 void Page(int n){
 var xml=System.Text.RegularExpressions.Regex.Replace(Read("B"+n),"Source=\"[^\"]*?([^/\" ]+\\.png)\"","Tag=\"$1\"").Replace("PAIR",Read("pair"));
 c=(Canvas)System.Windows.Markup.XamlReader.Parse(xml);Content=c;panel=null;info=null;
 var all=c.Children.Cast<FrameworkElement>().ToArray();
 foreach(var im in all.OfType<Image>())im.Source=(string)im.Tag=="dusk.png"?scenery:logo;
 int i=0;
 foreach(var e in all.OfType<Ellipse>()){
 if(e.Width==14){var dot=all[Array.IndexOf(all,e)+1];var a=new TranslateTransform();dot.RenderTransform=e.RenderTransform=a;
 Loop(a,TranslateTransform.YProperty,-4,6+i%6,2+i*.19);Loop(a,TranslateTransform.XProperty,-3,4,3+i*.12);Pulse(dot,1+i*.11);i++;}
 Pulse(e,1.6+i*.07);}
 for(i=0;i<13;i++){
 var ripple=new Rectangle{Width=9+i%5*4,Height=1.4,RadiusX=1,RadiusY=1,Fill=ColorOf("#65FFC372"),IsHitTestVisible=false};
 var scale=new ScaleTransform();ripple.RenderTransformOrigin=new Point(.5,.5);ripple.RenderTransform=scale;Loop(scale,ScaleTransform.ScaleXProperty,.2,1.3,1.7+i*.13);Pulse(ripple,1+i*.2);
 Place(ripple,365+i*49%155,340+i*31%102);}

 c.MouseLeftButtonDown+=(s,e)=>{if(e.GetPosition(c).Y<74)DragMove();};
 Hit(721,10,44,34,()=>WindowState=WindowState.Minimized);
 Hit(765,10,42,34,()=>{if(!busy)Close();else if(n==2)Details();});
 if(n==1){Hit(51,288,246,58,Start,true);Hit(43,435,106,38,()=>Sheet(null));}
 if(n==2){
 lamps=all.OfType<Canvas>().Where(a=>(string)a.Tag=="lit").ToArray();
 foreach(var a in lamps){a.Visibility=Visibility.Hidden;Pulse(a.Children[0],1.2+Array.IndexOf(lamps,a)*.15);}
 progress=all.OfType<TextBlock>().First(t=>t.Text=="68%");status=all.OfType<TextBlock>().First(t=>t.Text.StartsWith("正在安装"));ShowProgress();
 Hit(42,434,110,38,Details);}
 if(n==3){if(!desktop)all.OfType<TextBlock>().First(t=>t.Text.StartsWith("下次")).Text="下次可从开始菜单打开";
 foreach(var a in all.OfType<Ellipse>().Where(e=>e.Width==57))Pulse(a,1.6);}
 }
 void Details(){if(info!=null){c.Children.Remove(info);info=null;}else info=Label("安装过程中请勿退出",52,401,13);}
 void Dismiss(){if(panel!=null)c.Children.Remove(panel);panel=null;}
 class PickerOwner:System.Windows.Forms.IWin32Window{
 public IntPtr Handle{get;private set;}
 public PickerOwner(Window w){Handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;}
 }
 string defaultHome;
 TextBlock pathPreview;
 void SelectFolder(string folder){
 home=Path.Combine(folder,"PearQianchuanShare",Read("build"));
 pathPreview.Text=home;
 }
 Border FolderButton(string text,Action action){
 var b=new Border{Background=ColorOf("#275054"),CornerRadius=new CornerRadius(10),Padding=new Thickness(16,8,16,8),Margin=new Thickness(0,0,10,0),Cursor=Cursors.Hand,Child=new TextBlock{Text=text,Foreground=Brushes.FloralWhite,FontSize=15}};
 b.MouseLeftButtonUp+=delegate{action();};return b;
 }
 void Sheet(string msg){
 if(defaultHome==null)defaultHome=home;
 Dismiss();panel=new Grid{Background=ColorOf("#99051920"),Width=820,Height=500};
 var box=new StackPanel{Margin=new Thickness(28)};
 panel.Children.Add(new Border{Width=480,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,CornerRadius=new CornerRadius(18),Background=ColorOf("#123237"),BorderBrush=ColorOf("#BD9864"),BorderThickness=new Thickness(1),Child=box});
 box.Children.Add(new TextBlock{Text=msg==null?"安装选项":"安装提示",FontSize=23,Foreground=ColorOf("#FFDE9D")});
 if(msg==null){
 box.Children.Add(new TextBlock{Text="实际安装路径",Foreground=Brushes.FloralWhite,Margin=new Thickness(0,14,0,6),FontSize=15});
 pathPreview=new TextBlock{Text=home,TextWrapping=TextWrapping.Wrap,Foreground=ColorOf("#FFDE9D"),FontSize=14};
 box.Children.Add(new ScrollViewer{Content=pathPreview,MaxHeight=80,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,14)};
 row.Children.Add(FolderButton("自定义路径…",delegate{
 using(var picker=new System.Windows.Forms.FolderBrowserDialog{Description="选择安装位置，程序会自动创建独立子目录",ShowNewFolderButton=true}){
 if(picker.ShowDialog(new PickerOwner(this))==System.Windows.Forms.DialogResult.OK)SelectFolder(picker.SelectedPath);}
 }));
 row.Children.Add(FolderButton("恢复默认",delegate{home=defaultHome;pathPreview.Text=home;}));
 box.Children.Add(row);}
 box.Children.Add(new TextBlock{Text=msg??"保留本机账号、通知规则和经营数据。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,16),Foreground=Brushes.FloralWhite,FontSize=15});
 if(msg==null){var check=new TextBlock{FontSize=16,Foreground=ColorOf("#F8CA7C"),Cursor=Cursors.Hand};Action update=()=>check.Text=(desktop?"●  ":"○  ")+"创建桌面快捷方式";update();check.MouseLeftButtonUp+=delegate{desktop=!desktop;update();};box.Children.Add(check);}
 var ok=new Border{Background=ColorOf("#F8CA7C"),CornerRadius=new CornerRadius(19),Width=112,Height=38,Margin=new Thickness(0,18,0,0),HorizontalAlignment=HorizontalAlignment.Right,Cursor=Cursors.Hand,Child=new TextBlock{Text="确定",FontSize=16,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center}};
 ok.MouseLeftButtonUp+=delegate{Dismiss();};box.Children.Add(ok);Place(panel,0,0);}

 void Start(){
 if(busy)return;exit=0;
#if !VERIFY
 System.Threading.Mutex active;
 if(System.Threading.Mutex.TryOpenExisting(@"Local\PearQCControlsShare",out active)){active.Dispose();Sheet("请先彻底退出千川助手，再点击进入汤屋。退出会停止软件托管，广告仍会投放。独立通知后台无需手动关闭。");return;}
#endif
 if(home.Length>220){Sheet("安装路径过长，请在安装选项里选择较短的文件夹。");return;}current=0;goal=10;busy=true;Page(2);
 try{
 dir=Path.Combine(Path.GetTempPath(),"PearInn-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
 string file=Path.Combine(dir,"core.exe");
 using(var s=Asset("core"))using(var f=File.Create(file))s.CopyTo(f);
 if(!desktop)File.WriteAllText(Path.Combine(dir,"skipdesk"),"1");
 child=Process.Start(new ProcessStartInfo(file,"/S /D="+home){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir});timer.Start();
 }catch(Exception e){Fail(e.Message);}
 }
 void Fail(string msg){timer.Stop();busy=false;exit=1;
#if VERIFY
 File.WriteAllText(Path.Combine(root,"failure.txt"),msg);Close();
#else
 Page(1);Sheet(msg);
#endif
 }
 void ShowProgress(){
 progress.Text=current+"%";
 for(int i=0;i<lamps.Length;i++)lamps[i].Visibility=current>=(i==6?100:8+i*15)?Visibility.Visible:Visibility.Hidden;
 status.Text=current<10?"正在准备安装…":current<=68?"正在安装程序文件…":current<80?"正在创建快捷方式…":current<90?"正在登记应用…":current<100?"正在核对通知后台…":"安装完成";
 if(info!=null)info.Text="安装进度  "+current+"%    ·    "+status.Text+"   请勿退出";
 }
 void Tick(object sender,EventArgs e){
 if(child!=null){
 if(child.HasExited){
 int code=child.ExitCode;child.Dispose();child=null;
 try{Directory.Delete(dir,true);}catch(IOException ex){Trace.WriteLine(ex);}catch(UnauthorizedAccessException ex){Trace.WriteLine(ex);}
 if(code!=0){Fail(code==5?"通知后台切换未完成，请检查消息中心的后台状态。":code==71?"写入程序文件失败，请检查安装目录权限和剩余空间。":code==72?"写入卸载程序或快捷方式失败，请检查桌面与开始菜单权限。":code==73?"登记应用失败，请检查当前用户的注册表权限。":"安装未完成，错误码 "+code);return;}
 goal=100;
 }else{
 try{int v;if(int.TryParse(File.ReadAllText(Path.Combine(dir,"stage")),out v)&&v<=92)goal=Math.Max(goal,v);}catch(IOException){/* stage 文件仅在安装节点写入 */}}
 }
 if(current<goal)current++;ShowProgress();
#if VERIFY
 if(current==68)Shot(2);
#endif
 if(current<100)return;
 timer.Stop();Page(3);
#if VERIFY
 Shot(3);busy=false;Close();
#else
 var wait=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.85)};
 wait.Tick+=delegate{wait.Stop();
 try{Process.Start(new ProcessStartInfo(Path.Combine(home,"小梨子千川助手.exe"),"--from-installer"){WorkingDirectory=home,UseShellExecute=false});}
 catch(Exception ex){Fail("文件已安装，打开失败。"+ex.Message);return;}
 var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(680));fade.Completed+=delegate{busy=false;exit=0;Close();};BeginAnimation(OpacityProperty,fade);};wait.Start();
#endif
 }
#if VERIFY
 void Shot(int n){c.Measure(new Size(820,500));c.Arrange(new Rect(0,0,820,500));c.UpdateLayout();var bmp=new RenderTargetBitmap(1230,750,144,144,PixelFormats.Pbgra32);bmp.Render(c);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(Path.Combine(root,"preview"+n+".png")))enc.Save(f);}
#endif
}