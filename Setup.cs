using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
[assembly:AssemblyVersion("1.1.0.0")]
[assembly:AssemblyProduct("PodStation Setup")]
[assembly:AssemblyCompany("Lilltorp Utveckling")]
class Setup {
 static string Hash(string file){
  using(var h=SHA256.Create())using(var f=File.OpenRead(file))
   return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
 }
 static void Verify(string file,string expected){
  if(!Hash(file).Equals(expected,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("SHA-256 mismatch: "+Path.GetFileName(file));
 }
 static void Run(string cwd,string exe,string args){
  var si=new ProcessStartInfo(Path.Combine(cwd,exe),args){UseShellExecute=false,WorkingDirectory=cwd};
  si.EnvironmentVariables["PIP_CONFIG_FILE"]="nul";
  si.EnvironmentVariables["PSModulePath"]=Path.Combine(cwd,@"shell\Modules");
  using(var p=Process.Start(si)){p.WaitForExit();if(p.ExitCode!=0)throw new Exception("Failed: "+exe);}
 }
 static int Main(string[] args){
  bool test=args.Length==1 && args[0]=="--test";
  try{
   if(args.Length==1 && args[0]=="--self-test"){
    string self=Assembly.GetExecutingAssembly().Location;
    Verify(self,Hash(self));
    try{Verify(self,new string('0',64));}catch(InvalidDataException){Console.WriteLine("SHA-256 rejection OK");return 0;}
    return 1;
   }
   if(!Environment.Is64BitOperatingSystem||Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE")!="AMD64")throw new Exception("Windows x64 required.");
   Console.WriteLine("PodStation 1.1 | Lilltorp Utveckling\nWindows x64, WebView2 Runtime, VC++ x64 runtime. Internet required.\nDownloads Python, PowerShell, Python packages and two speech models (~1.3 GB).\nAllow at least 4 GB of free space. Existing recordings are left in place.");
   if(!test){Console.Write("Install for this user? [y/N] ");if(!String.Equals(Console.ReadLine(),"y",StringComparison.OrdinalIgnoreCase))return 1;}
   string parent=test?Path.GetFullPath("test-install"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","PodStation");
   Directory.CreateDirectory(parent);
   if((File.GetAttributes(parent)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected link.");
   string dest=Path.Combine(parent,"1.1");
   if(Directory.Exists(dest))throw new IOException("Already installed: "+dest);
   string work=Path.Combine(parent,"stage-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(work);
   Console.WriteLine(work);
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
   using(var archive=new ZipArchive(stream,ZipArchiveMode.Read))archive.ExtractToDirectory(work);
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   foreach(string row in File.ReadAllLines(Path.Combine(work,"downloads.txt"))){
    var a=row.Split(' ');string file=Path.Combine(work,a[0]);
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    Console.WriteLine(a[0]);
    using(var client=new WebClient()){client.Headers["User-Agent"]="PodStation-Setup/1.1";client.DownloadFile(a[2],file);}
    Verify(file,a[1]);
    if(a[0].EndsWith(".zip")){ZipFile.ExtractToDirectory(file,Path.ChangeExtension(file,null));File.Delete(file);}
   }
   File.Move(Path.Combine(work,"pip.whl"),Path.Combine(work,@"python\pip.whl"));
   string paths=Path.Combine(work,@"python\python314._pth");
   File.WriteAllText(paths,"python314.zip\n.\n..\npackages\npip.whl\n",Encoding.ASCII);
   Run(work,@"python\python.exe",@"-B -m pip --isolated --disable-pip-version-check install --index-url https://pypi.org/simple --no-cache-dir --no-compile --require-hashes --only-binary=:all: --target python\packages -r requirements.txt");
   File.WriteAllText(paths,"python314.zip\n.\n..\npackages\n",Encoding.ASCII);
   File.Delete(Path.Combine(work,@"python\pip.whl"));
   Run(work,@"python\python.exe","-B -c \"import engine,studio,faster_whisper,numpy,av,onnxruntime,io,wave; from faster_whisper.audio import decode_audio; b=io.BytesIO(); w=wave.open(b,'wb'); w.setparams((1,2,16000,0,'NONE','')); w.writeframes(bytes(32000)); w.close(); b.seek(0); assert len(decode_audio(b))==16000\"");
   Run(work,@"shell\pwsh.exe","-NoLogo -NoProfile -File redaktor.ps1 -Action SelfTest");
   Directory.Move(work,dest);
   string app=Path.Combine(dest,"Poddstation.exe");
   if(!test){
    var link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"PodStation 1.1.lnk");
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
    dynamic shortcut=shell.CreateShortcut(link);shortcut.TargetPath=app;shortcut.WorkingDirectory=dest;shortcut.Save();
   }
   Console.WriteLine("Installed: "+app);
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
  finally{if(args.Length==0){Console.WriteLine("Press Enter to close.");Console.ReadLine();}}
 }
}
