using System;
using System.IO;
using System.Windows;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
class Balance{
 [STAThread] static int Main(string[] args){
 if(args.Length!=1||!Regex.IsMatch(args[0],@"^[1-9][0-9]{0,15}$"))return 2;
 var id=args[0];
 var target="https://www.buzzsprout.com/admin/"+id+"/allowance";
 var app=new Application();
 var view=new WebView2();
 var w=new Window{Content=view,Title="Logga in på Buzzsprout",Width=850,Height=600,WindowStartupLocation=WindowStartupLocation.Manual,Left=-32000,Top=-32000,Opacity=0,ShowInTaskbar=false,ShowActivated=false};
 int code=1;
 w.Loaded+=async(s,e)=>{
 try{
 var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PodStation Public","Webb"));
 await view.EnsureCoreWebView2Async(env);
 w.Hide();var web=view.CoreWebView2;
 web.Settings.AreDevToolsEnabled=false;
 web.NavigationStarting+=(o,n)=>{var u=new Uri(n.Uri);if(u.Scheme!="https"||u.Host!="www.buzzsprout.com")n.Cancel=true;};
 web.Navigate(target);
 bool retry=false;int atTarget=0;
 for(int i=0;i<900;i++){
 await System.Threading.Tasks.Task.Delay(500);
 if(web.Source==target){atTarget++;
 var data=await web.ExecuteScriptAsync(@"(()=>{if(location.href!=='"+target+@"'||![...document.links].some(a=>a.origin===location.origin&&a.pathname==='/admin/"+id+@"/dashboard'))return null;const t=[...document.querySelectorAll('h2,h3')].map(e=>e.innerText.trim());if(t[0]!=='Time Remaining This Cycle')return null;return t[1]?.match(/^(?:(\d+)h\s*)?(\d+)m$/i)?.slice(1)??null})()");
 var m=Regex.Match(data,@"^\[(?:null|""(\d+)""),""(\d+)""\]$");
 if(m.Success&&int.Parse(m.Groups[2].Value)<60){
 int seconds=checked((m.Groups[1].Success?int.Parse(m.Groups[1].Value):0)*3600+int.Parse(m.Groups[2].Value)*60);
 Console.WriteLine(seconds);code=0;break;}
 if(atTarget>35)break; }else if(i>5&&(web.Source.StartsWith("https://www.buzzsprout.com/"))){
 if((web.Source.Contains("/dashboard"))&&!retry){retry=true;web.Navigate(target);}
 else if(w.Opacity==0){var area=SystemParameters.WorkArea;w.Left=area.Left+(area.Width-w.Width)/2;w.Top=area.Top+(area.Height-w.Height)/2;w.Opacity=1;w.Show();w.ShowInTaskbar=true;w.Activate();}
 }
 }
 }catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name);code=1;}finally{view.Dispose();w.Close();}
 };
 app.Run(w);return code;
 }}







