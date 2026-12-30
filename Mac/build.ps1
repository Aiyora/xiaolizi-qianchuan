param([string]$Zig="zig")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
foreach($cpu in "arm64","x64"){
 if($cpu -eq "arm64"){$file="arm-second.zip";$target="aarch64";$sha="f7e3ed2cc34dd2eba3f2a95234b576fe8082d35fb133e482102c08105f298572"}
 else{$file="x64-mirror.zip";$target="x86_64";$sha="de5389b3a1a8803fa50e2a2c2a9a8816f1fd5d996ac66a217c04396109d42e6b"}
 if(!(Test-Path $file)){Invoke-WebRequest "https://github.com/electron/electron/releases/download/v39.8.10/electron-v39.8.10-darwin-$cpu.zip" -OutFile $file}
 if((Get-FileHash $file).Hash -ne $sha){throw "Unexpected checksum for $file"}
 & $Zig cc -target "$target-macos.13.0" -Os launch.c -o "pear-$target"
 if($LASTEXITCODE){throw "Zig failed: $target"}
}
& ./pack.ps1
