using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Pear {partial class Desk {
 const string ApiKeyUrl="https://open.oceanengine.com/api-key";
 Action<System.Diagnostics.ProcessStartInfo> launchKeyPage=start=>System.Diagnostics.Process.Start(start);
 void SetupGuide(){
  Click("ApplyApiKey",()=>launchKeyPage(new System.Diagnostics.ProcessStartInfo(ApiKeyUrl){UseShellExecute=true}));
  UI<TextBlock>("KeyInstructions").Text=Engine.Resource("keyguide");
  Click("HelpGuide",Guide);
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.F1){e.Handled=true;Guide();}};
 }
 Window MakeGuide(){
  var pop=new Window{Title="操作指南  ·  小梨子千川助手",Width=710,Height=Math.Min(670,SystemParameters.WorkArea.Height-40),Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,FontFamily=new FontFamily("Microsoft YaHei UI")};
  var layout=new DockPanel();
  pop.Content=new Border{Background=Color("#FFF9ED"),BorderBrush=Color("#CDA76B"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(18),Child=layout};
  var header=new Border{Height=92,Background=new ImageBrush(Painting("bridge.png")){Stretch=Stretch.UniformToFill},CornerRadius=new CornerRadius(17,17,0,0),Child=new TextBlock{Text="千川助手   /   操作指南",FontWeight=FontWeights.Bold,FontSize=24,Foreground=Color("#173929"),Margin=new Thickness(30,28,0,0)}};
  header.MouseLeftButtonDown+=(s,e)=>pop.DragMove();DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);
  var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(14)};
  DockPanel.SetDock(bar,Dock.Bottom);layout.Children.Add(bar);
  string[] labels={"关闭指南","绑定报表","连接千川  →"};
  for(int k=0;k<3;k++){int j=k;var b=new Button{Content=labels[k],Background=Color(k==2?"#205540":"#EFE5CD"),Foreground=Color(k==2?"#FFFFFF":"#203C32"),BorderThickness=new Thickness(0),Padding=new Thickness(18,10,18,10),Margin=new Thickness(5,0,5,0),FontSize=15,Cursor=Cursors.Hand};
  b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='10'><ContentPresenter/></Border></ControlTemplate>");
  b.Click+=(s,e)=>{pop.Close();if(j==1)Navigate("Setup");if(j==2){Navigate("Accounts");UI<Expander>("ConnectMore").IsExpanded=true;UI<Expander>("KeyPanel").IsExpanded=true;UI<PasswordBox>("NewKey").BringIntoView();}};bar.Children.Add(b);}
  var body=new StackPanel{Margin=new Thickness(28,16,23,8)};
  foreach(var line in Engine.Resource("help").Replace("\r","").Split('\n')){
   if(line.Length==0)continue;bool title=line.Length>2&&line[0]=='0';
   body.Children.Add(new TextBlock{Text=line,TextWrapping=TextWrapping.Wrap,FontSize=title?19:15,FontWeight=title?FontWeights.Bold:FontWeights.Normal,Foreground=Color(title?"#8F442D":"#25473E"),LineHeight=26,Margin=new Thickness(0,title?16:4,0,2)});
  }
  layout.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  pop.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)pop.Close();};return pop;
 }
 void Guide(){MakeGuide().ShowDialog();}
}}
