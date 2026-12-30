$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$a=[Reflection.Assembly]::LoadFile((Resolve-Path 'out/小梨子千川助手.exe').Path)
$t=$a.GetType('Pear.Desk')
$flags=[Reflection.BindingFlags]'Instance,NonPublic,Public'
$dir=Join-Path $env:TEMP ('PearShare'+[guid]::NewGuid().ToString('N'))
function Check-Blank{
$d=[Activator]::CreateInstance($t,$true)
if(!$t.GetField('root',$flags).GetValue($d).EndsWith('QianchuanShare')){throw 'isolation'}
$t.GetField('root',$flags).SetValue($d,$dir)
foreach($m in 'InitBilling','Init'){$t.GetMethod($m,$flags).Invoke($d,@())}
$win=$t.GetField('w',$flags).GetValue($d)
foreach($n in 'Ops','Detail','Trend','Rules','WatchCenter','Accounts','Setup','Mail','Ledger','Ops'){
$t.GetMethod('Navigate',$flags).Invoke($d,@($n,$null))
"$n -> "+$t.GetField('page',$flags).GetValue($d)
}
if($t.GetField('guards',$flags).GetValue($d).Count -or $t.GetField('billing',$flags).GetValue($d)){throw 'not empty'}
$win.WindowStartupLocation='Manual';$win.Left=-18000;$win.Top=-10000;$win.ShowActivated=$false;$win.ShowInTaskbar=$false;$win.Show()
$nav=$win.FindName("HeadMenu").Children
if($nav[$nav.Count-1].Name -ne "HelpGuide" -or $nav[$nav.Count-2].Name -ne "Setup"){throw "navigation order"}
$pop=$t.GetMethod('MakeGuide',$flags).Invoke($d,@())
$node=$pop.Content
$node.Measure([Windows.Size]::new(710,670));$node.Arrange([Windows.Rect]::new(0,0,710,670));$node.UpdateLayout()
$bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(710,670,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bmp.Render($node)
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$stream=[IO.File]::Create("$PSScriptRoot\guide.png");$enc.Save($stream);$stream.Dispose()
$node.Child.Children[1].Children[2].RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
if(!$win.FindName('KeyPanel').IsExpanded -or !$win.FindName('ConnectMore').IsExpanded){throw 'guide failure'}
$win.FindName('KeySteps').IsExpanded=$true
$win.UpdateLayout()
if(!$win.FindName('KeyInstructions').IsVisible -or !$win.FindName('KeyInstructions').Text.Contains('未找到直播计划')){throw 'key guide'}
$script:keyLaunch=$null
$t.GetField('launchKeyPage',$flags).SetValue($d,[Action[Diagnostics.ProcessStartInfo]]{param($request) $script:keyLaunch=$request})
$apply=$win.FindName('ApplyApiKey')
if(!$apply.IsVisible -or !$apply.IsEnabled){throw 'key button not available'}
$apply.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
if(!$script:keyLaunch.UseShellExecute -or $script:keyLaunch.FileName -cne 'https://open.oceanengine.com/api-key' -or $script:keyLaunch.Arguments){throw 'bad key launch'}
'empty profile + guide + API Key official launch request OK'
}
try{Check-Blank}catch{$e=$_.Exception;while($e){$e.Message;$e.StackTrace;$e=$e.InnerException};exit 1}
$room=@{Account="100001";Plan="200002";Aweme="300003";Anchor="400004";Name="QA";File="missing.dpapi"}
[IO.Directory]::CreateDirectory($dir)|Out-Null
ConvertTo-Json -InputObject @($room)|Set-Content "$dir\直播间.json" -Encoding UTF8
$room|ConvertTo-Json|Set-Content "$dir\报表绑定.json" -Encoding UTF8
$d=[Activator]::CreateInstance($t,$true)
$t.GetField('root',$flags).SetValue($d,$dir)
$t.GetField('inspection',$flags).SetValue($d,$true)
foreach($m in 'InitBilling','Init'){$t.GetMethod($m,$flags).Invoke($d,@())}
foreach($n in 'Setup','Mail','Ledger'){
$t.GetMethod('Navigate',$flags).Invoke($d,@($n,$null))
if($n -ne $t.GetField('page',$flags).GetValue($d)){throw "page $n"}
}
if($t.GetField('adv',$flags).GetValue($d) -ne '100001'){throw 'wrong adv'}
foreach($mode in 'alert','day','month'){
$ex=$t.GetMethod('Example',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($mode))
if($ex.Render().Length -lt 10000){throw 'card'}
}
'Bound profile + card rendering OK'
