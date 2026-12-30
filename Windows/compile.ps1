New-Item -ItemType Directory -Force -Path "$PSScriptRoot/out" -ErrorAction Stop | Out-Null
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$exe=Join-Path $PSScriptRoot "out/小梨子千川助手.exe"
& "$fx\csc.exe" /win32icon:Lantern.ico /nologo /codepage:65001 /target:winexe /optimize+ /platform:x64 "/out:$exe" /resource:town.png,town.png /resource:rail.png,rail.png /resource:river.png,river.png /resource:dusk.png,dusk.png /resource:street.png,street.png /resource:bridge.png,bridge.png /resource:post.png,post.png /resource:Main.xaml,Main.xaml /resource:Companions.xaml,Companions.xaml /resource:申请攻略.txt,keyguide /resource:使用说明.txt,help /resource:policy.json,policy.json /r:System.Web.Extensions.dll /r:System.Xaml.dll "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" /r:System.Security.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll    PearCard.cs Feishu.cs Alerts.cs Watch.cs Exit.cs Guide.cs Profile.cs Engine.cs Main.cs Ledger.cs Daily.cs Send.cs Trade.cs Guard.cs Ops.cs  Home.cs Schedule.cs Studio.cs Artwork.cs LocalRooms.cs Confirm.cs Dispatch.cs Messages.cs  Garden.cs Town.cs RoomSwitch.cs /r:Microsoft.CSharp.dll
if($LASTEXITCODE){throw "通用版编译失败"}
