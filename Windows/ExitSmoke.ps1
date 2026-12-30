param([string]$exe)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$a=[Reflection.Assembly]::LoadFile((Resolve-Path $exe).Path)
$t=$a.GetType('Pear.Desk')
$flags=[Reflection.BindingFlags]'Instance,NonPublic,Public'
$dir=Join-Path $env:TEMP ('PearExit'+[guid]::NewGuid().ToString('N'))
function ReadField($k){$t.GetField($k,$flags).GetValue($d)}
function CallDesk($m){$t.GetMethod($m,$flags).Invoke($d,@())}
function ClickButton($btn){$btn.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))}
function Prompt($action){
 $script:action=$action;$script:seen=$false
 $t.GetField('checkPrompt',$flags).SetValue($d,[Action[Windows.Window,Windows.Controls.Button,Windows.Controls.Button,Windows.Controls.Button]]{
 param($dlg,$cancel,$keep,$quit)
 $script:seen=$true
 $dlg.Content.Child.Children[3].IsChecked=$true
 if($script:action -eq 'tray'){ClickButton $keep}elseif($script:action -eq 'quit'){ClickButton $quit}else{ClickButton $cancel}
 })
 CallDesk ChooseExit
 if(($action -ne 'silent') -ne $script:seen){throw "prompt mismatch $action"}
}
foreach($i in 1,2,3){
$d=[Activator]::CreateInstance($t,$true)
$t.GetField('root',$flags).SetValue($d,$dir)
$t.GetField('test',$flags).SetValue($d,$true)
CallDesk Init
$win=ReadField w
$win.WindowStartupLocation='Manual';$win.Left=-18000;$win.Top=-10000;$win.ShowActivated=$false;$win.ShowInTaskbar=$false;$win.Opacity=0;$win.Show()
if($i -eq 1){
 Prompt cancel
 if(Test-Path "$dir\关闭方式.txt"){throw 'cancel saved'}
 Prompt tray
 if($win.IsVisible -or !(ReadField tray).Visible){throw 'tray failed'}
 CallDesk RestoreTray
 if(!$win.IsVisible -or (ReadField tray).Visible){throw 'restore failed'}
 $t.GetField('forcePrompt',$flags).SetValue($d,$true)
 Prompt cancel
 $t.GetField('forcePrompt',$flags).SetValue($d,$true)
 $script:action='quit'
 $t.GetField('checkPrompt',$flags).SetValue($d,$null);$win.Close()
}elseif($i -eq 2){
 Prompt silent
 if($win.IsVisible -or !(ReadField tray).Visible){throw 'lost tray'}
 CallDesk RestoreTray
 ClickButton $win.FindName('ExitModes').Children[0]
 Prompt quit
 if(!(ReadField exitReady)){throw 'quit failed'}
}else{
 Prompt silent
 if(!(ReadField exitReady)){throw 'forgot quit'}
}
"cycle $i ok"
}