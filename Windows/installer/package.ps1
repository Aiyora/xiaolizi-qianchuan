param([string]$Verify,[string]$Makensis="makensis.exe")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$nsis=$Makensis
$out=Join-Path $PSScriptRoot '../out/小梨子千川助手-通用版-0.11.3-安装.exe'
$argsNs=@('/V2','/DSUFFIX=')
$cs=@('/nologo','/target:winexe','/platform:x64','/r:Microsoft.CSharp.dll','/out:Route.exe')
if($Verify){
 $out=Join-Path $Verify 'Setup.exe'
 $argsNs=@('/V2','/DSUFFIX=ShareVerify0111',"/DVERIFY=$Verify")
 $cs+='/define:VERIFY'
}
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" @cs Route.cs
if($LASTEXITCODE){throw 'helper build failed'}
$build="0.11.3-"+(Get-FileHash '../out/小梨子千川助手.exe').Hash.Substring(0,12)
Set-Content -Path BuildDirectory.txt -Value $build -Encoding ascii -NoNewline
& $nsis @argsNs "/DBUILD=$build" "/DOUTPUT=$PSScriptRoot\Core.exe" setup.nsi
if($LASTEXITCODE){throw 'NSIS failed'}
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$flags=@('/nologo','/codepage:65001','/target:winexe','/platform:x64','/win32icon:..\Lantern.ico',"/out:$out",'/resource:BuildDirectory.txt,build','/resource:Core.exe,core','/resource:..\dusk.png,dusk.png','/resource:..\icon256.png,icon256.png','/resource:..\Companions.xaml,pair','/resource:..\安装界面提案\B1.xaml,B1','/resource:Progress.xaml,B2','/resource:..\安装界面提案\B3.xaml,B3','/r:System.Windows.Forms.dll','/r:System.Xaml.dll',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll")
if($Verify){$flags+='/define:VERIFY'}
& "$fx\csc.exe" @flags Inn.cs
if($LASTEXITCODE){throw 'installer failed'}
Get-Item $out|Select-Object FullName,Length
