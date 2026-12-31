using System;
using System.IO;
using System.Windows;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
class Usage {
 const string Target="https://chatgpt.com/settings/usage";
 const string Account="https://chatgpt.com/#settings/Account";
 const string Identity=@"(()=>{
 if(location.origin!=='https://chatgpt.com')return 8;
 const visible=x=>x.getClientRects().length&&getComputedStyle(x).visibility!=='hidden';
 const dialogs=[...document.querySelectorAll('[role=dialog],dialog')].filter(visible);
 const scope=dialogs.length===1?dialogs[0]:location.pathname==='/settings/account'?document.querySelector('main'):null;
 if(!scope)return 8;
 const emails=new Set((scope.innerText.toLowerCase().match(/[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}/g)||[]));
 if(!emails.size)return 8;
 return emails.size===1&&emails.has('__USER__')?0:10;
 })()";
 const string Read=@"(()=>{
 if(location.href.split(/[?#]/)[0].replace(/\/$/,'')!=='https://chatgpt.com/settings/usage')return 8;
 const visible=x=>x.getClientRects().length&&getComputedStyle(x).visibility!=='hidden'&&!x.closest('[aria-hidden=true]');
 const nodes=[...document.querySelectorAll('[role=switch],[role=checkbox],input[type=checkbox],button[aria-pressed]')].filter(visible);
 const labels=x=>[x.getAttribute('aria-label'),(x.getAttribute('aria-labelledby')||'').split(' ').map(id=>document.getElementById(id)?.innerText).join(' '),...[...(x.labels||[])].map(y=>y.innerText),x.innerText].filter(Boolean).map(s=>s.trim().replace(/\s+/g,' '));
 const state=x=>x.indeterminate?'unknown':x.getAttribute('aria-checked')??x.getAttribute('aria-pressed')??(x.type==='checkbox'?String(x.checked):'unknown');
 if(!nodes.length)return 3;
 const credits=nodes.filter(x=>labels(x).some(s=>/^(Tillåt andra appar att använda krediter|Allow other apps to use credits)\b/i.test(s)));
 if(credits.length!==1)return 4;
 if(state(credits[0])!=='false')return state(credits[0])==='true'?7:4;
 const pod=nodes.filter(x=>labels(x).some(s=>/\bPoddstation\b/i.test(s)&&/abonnemang|\bplan\b/i.test(s)));
 if(!pod.length||pod.includes(credits[0]))return 6;
 return pod.every(x=>state(x)==='true')?0:pod.some(x=>state(x)==='false')?5:6;
 })()";
 static async Task<int> ReadPage(CoreWebView2 web,string url,string script){
 var ready=new TaskCompletionSource<bool>();
 EventHandler<CoreWebView2NavigationCompletedEventArgs> done=(s,e)=>{if(e.IsSuccess)ready.TrySetResult(true);};
 web.NavigationCompleted+=done;
 try{
 web.Navigate(url);
 if(await Task.WhenAny(ready.Task,Task.Delay(10000))!=ready.Task||!ready.Task.Result)return 9;
 int last=-1;
 for(int i=0;i<16;i++){
 await Task.Delay(400);
 int value;
 if(!int.TryParse(await web.ExecuteScriptAsync(script),out value))return 9;
 if(value==0&&last==0)return 0;
 if(value==7)return 7;
 last=value;
 }
 return last==0?9:last;
 }finally{web.NavigationCompleted-=done;}
 }
 [STAThread] static int Main(string[] args){
 bool setup=args.Length==1&&args[0]=="--setup";
 var app=new Application();var view=new WebView2();
 var w=new Window{Content=view,Title="Poddstation · Logga in i ChatGPT och stäng sedan fönstret",Width=920,Height=690,ShowInTaskbar=setup,ShowActivated=setup};
 if(setup)w.WindowStartupLocation=WindowStartupLocation.CenterScreen;
 else{w.Left=-32000;w.Top=-32000;w.Opacity=0;}
 int code=9;
 w.Loaded+=async(s,e)=>{
 try{
 var profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PodStation Public","PlanWebb");
 var env=await CoreWebView2Environment.CreateAsync(null,profile);
 await view.EnsureCoreWebView2Async(env);
 var web=view.CoreWebView2;
 web.Settings.AreDevToolsEnabled=false;
 web.Settings.IsPasswordAutosaveEnabled=false;
 web.NewWindowRequested+=(a,b)=>{b.Handled=true;};
 web.NavigationStarting+=(a,b)=>{
 Uri u;
 if(!Uri.TryCreate(b.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||!(u.Host=="chatgpt.com"||u.Host=="auth.openai.com"||u.Host=="accounts.google.com"||u.Host=="accounts.youtube.com"||u.Host=="login.live.com"||u.Host=="login.microsoftonline.com"||u.Host=="appleid.apple.com")){b.Cancel=true;if(setup)w.Title="Poddstation · Stoppad omdirigering till "+(u==null?"okänd adress":u.Host);}
 };
 if(setup){web.NavigationCompleted+=(a,b)=>{if(!b.IsSuccess&&b.WebErrorStatus!=CoreWebView2WebErrorStatus.ConnectionAborted)w.Title="Poddstation · Anslutningsfel "+b.WebErrorStatus;};web.Navigate(Target);return;}
 w.Hide();
 var email=Environment.GetEnvironmentVariable("PODSTATION_CHECK_EMAIL");
 if(String.IsNullOrEmpty(email))throw new InvalidOperationException();
 var encoded=Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(email.ToLowerInvariant()));
 code=await ReadPage(web,Account,Identity.Replace("'__USER__'","atob('"+encoded+"')"));
 if(code==0)code=await ReadPage(web,Target,Read);
 if(code==0)Console.WriteLine("OK");
 }catch{code=9;if(setup)MessageBox.Show("Kunde inte öppna ChatGPT. Kontrollera Microsoft Edge WebView2 och internetanslutningen.");}
 if(!setup){view.Dispose();w.Close();}
 };
 app.Run(w);return code;
 }
}



