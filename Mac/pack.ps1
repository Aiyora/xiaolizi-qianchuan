$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($arm in @($true,$false)){
 if($arm){$inzip='arm-second.zip';$cpu='arm64';$exe='pear-aarch64';$label='AppleSilicon'}else{$inzip='x64-mirror.zip';$cpu='x64';$exe='pear-x86_64';$label='Intel'}
 $name="小梨子千川助手-Mac-$label-0.11.3-预览版.zip"
 $dest=Join-Path $pwd $name
 $base='小梨子千川助手.app/Contents/'
 $src=[IO.Compression.ZipFile]::OpenRead("$pwd/$inzip")
 $z=[IO.Compression.ZipArchive]::new([io.file]::Create($dest),[IO.Compression.ZipArchiveMode]::Create)
 function Add-PearFile($path,$filename,$perm=33188){
 $e=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,"$pwd/$filename",$path)
 $e.ExternalAttributes=($perm -shl 16)
 }
 try{
 foreach($ent in $src.Entries){
 $e=$z.CreateEntry($base+'Frameworks/'+$ent.FullName,[IO.Compression.CompressionLevel]::Fastest)
 $e.ExternalAttributes=$ent.ExternalAttributes
 $r=$ent.Open();$w=$e.Open();try{$r.CopyTo($w)}finally{$r.Dispose();$w.Dispose()}
 }
 Add-PearFile ($base+'MacOS/Pear') $exe 33261
 Add-PearFile '安装说明.txt' 'Mac说明.txt'
 foreach($f in 'api.cjs','preload.cjs','server.cjs','index.html','ui.js','style.css','package.json','icon.png','town.png','bridge.png','guide.txt'){Add-PearFile ($base+'Resources/app/'+$f) $f}
 $xml='<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>CFBundleIdentifier</key><string>com.xiaolizi.qianchuan.shared</string><key>CFBundleName</key><string>小梨子千川助手</string><key>CFBundleShortVersionString</key><string>0.11.3</string><key>CFBundleVersion</key><string>113</string><key>CFBundleExecutable</key><string>Pear</string><key>CFBundlePackageType</key><string>APPL</string><key>LSMinimumSystemVersion</key><string>13.0</string></dict></plist>'
 $e=$z.CreateEntry($base+'Info.plist');$e.ExternalAttributes=(33188 -shl 16);$w=$e.Open();$data=[Text.Encoding]::UTF8.GetBytes($xml);$w.Write($data,0,$data.Length);$w.Dispose()
 }finally{$z.Dispose();$src.Dispose()}
 node fixzip.cjs $dest $cpu
 if($LASTEXITCODE){throw 'invalid zip'}
 Write-Output $dest
}
