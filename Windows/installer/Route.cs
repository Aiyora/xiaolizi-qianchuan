using System;
using System.IO;
using System.Diagnostics;
using System.Security.Principal;
using System.Threading;
class Route {
 [STAThread] static int Main(string[] args){
  try {
   string link=args[1],exe=args[2];
   if(!File.Exists(link))return 0;
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
   dynamic s=shell.CreateShortcut(link);
   if((string)s.Arguments!="--daily-worker"||(string)s.Description!="Pear.Qianchuan.ShareDay")return 2;
   bool same=String.Equals((string)s.TargetPath,exe,StringComparison.OrdinalIgnoreCase);
   if(args[0]=="remove"){
    if(!same)return 0;
    File.Delete(link);
   }else if(!same){
    s.TargetPath=exe;s.WorkingDirectory=Path.GetDirectoryName(exe);s.Save();
   }
#if VERIFY
   return 0;
#else
   if(!same||args[0]=="remove"){
    string id=@"Local\PearShareDaily-"+WindowsIdentity.GetCurrent().User.Value;
    for(int i=0;i<120;i++){
     Mutex m;
     if(!Mutex.TryOpenExisting(id,out m))break;
     m.Dispose();if(i==119)return 3;
     Thread.Sleep(500);
    }
   }
   if(args[0]=="remove")return 0;
   using(var p=Process.Start(new ProcessStartInfo(exe,"--install-daily"){UseShellExecute=false,CreateNoWindow=true})){
    if(!p.WaitForExit(10000))return 4;
    return p.ExitCode;
   }
#endif
  } catch {return 1;}
 }
}
