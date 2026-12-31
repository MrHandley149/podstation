using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class App {
 static bool en,setting;
 static string home=Path.Combine(local,"PodStation Public");
 static Dictionary<string,D> profiles=new Dictionary<string,D>();
 static string L(string sv,string english){return en?english:sv;}
 static string Field(D p,string k,string other=""){return p.ContainsKey(k)?Convert.ToString(p[k]):other;}
 static string NameOf(string k){return profiles.ContainsKey(k)?Field(profiles[k],"name"):k;}
 static string Destination(string k){
 if(!profiles.ContainsKey(k))return k;
 string name=NameOf(k),remote=Field(profiles[k],"remote",name);
 return name==remote?name:name+" ("+remote+")";
 }
 static string TitleForAccount(string k){return profiles.ContainsKey(k)?Field(profiles[k],"account"):k;}
 static void LoadProfiles(){
 profiles.Clear();
 string file=Path.Combine(home,"podcasts.json");
 en=false;
 if(File.Exists(file)){
 var cfg=json.Deserialize<D>(File.ReadAllText(file));en=Field(cfg,"ui")=="en";
 foreach(var kv in (D)cfg["shows"])profiles[kv.Key]=(D)kv.Value;
 }
 }
 static string Choice(string n){
 return pod;
 }
 static void SetOptions(){
 var a=Get<ComboBox>("Account");var p=Get<ComboBox>("Preset");
 setting=true;a.Items.Clear();p.Items.Clear();
 if(pod!=null&&profiles.ContainsKey(pod)){
 var item=profiles[pod];
 a.Items.Add(Field(item,"account"));p.Items.Add(Field(item,"presetName"));a.SelectedIndex=p.SelectedIndex=0;
 Label("ShowLanguage").Text=Field(item,"language")=="en"?"English":"Svenska";
 }else Label("ShowLanguage").Text="";
 a.IsEnabled=p.IsEnabled=false;setting=false;
 }
 static void FillShows(string key){
 var box=Get<ComboBox>("Podcast");setting=true;box.Items.Clear();
 foreach(var pair in profiles)box.Items.Add(new ComboBoxItem{Tag=pair.Key,Content=Destination(pair.Key)});
 pod=key!=null&&profiles.ContainsKey(key)?key:null;
 box.SelectedIndex=profiles.Keys.ToList().IndexOf(pod);setting=false;SetOptions();
 Btn("Choose").IsEnabled=profiles.Count>0;
 if(profiles.Count==0)Label("Sub").Text=L("Börja med att lägga till din podd i Inställningar.","Add your podcast in Settings to get started.");
 }
 static async Task<D> Config(D q){
 q["ui"]=en?"en":"sv";string body=json.Serialize(q);
 return await Task.Run(()=>{
 var pi=new ProcessStartInfo(Path.Combine(root,@"python\python.exe"),"-B catalogue.py"){WorkingDirectory=root,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
 using(var proc=Process.Start(pi)){
 var bytes=Encoding.UTF8.GetBytes(body+"\n");proc.StandardInput.BaseStream.Write(bytes,0,bytes.Length);proc.StandardInput.Close();
 string output=proc.StandardOutput.ReadToEnd();proc.WaitForExit();
 var r=json.Deserialize<D>(output);if(r==null||proc.ExitCode!=0)throw new IOException();return r;}
 });
 }
 static void Options(){
 var d=(Window)XamlReader.Parse(File.ReadAllText(Path.Combine(root,"settings.xaml")));d.Owner=w;d.Height=Math.Min(760,SystemParameters.WorkArea.Height-20);
 Translate(d);
 Func<string,ComboBox> box=n=>(ComboBox)d.FindName(n);
 Func<string,TextBox> input=n=>(TextBox)d.FindName(n);
 Func<string,Button> button=n=>(Button)d.FindName(n);
 Func<string,PasswordBox> secret=n=>(PasswordBox)d.FindName(n);
 var note=(TextBlock)d.FindName("Note");
 var panel=(FrameworkElement)d.FindName("Options");
 var selector=box("List");string key="";bool running=false;
 Action<string,string,string> add=(n,id,title)=>box(n).Items.Add(new ComboBoxItem{Tag=id,Content=title});
 Func<string,string> pick=n=>box(n).SelectedItem==null?"":(string)((ComboBoxItem)box(n).SelectedItem).Tag;
 Action<string,string> select=(n,id)=>box(n).SelectedItem=box(n).Items.Cast<ComboBoxItem>().FirstOrDefault(x=>(string)x.Tag==id);
 Action<string,bool> show=(n,on)=>((UIElement)d.FindName(n)).Visibility=on?Visibility.Visible:Visibility.Collapsed;
 box("UI").SelectedIndex=en?1:0;
 add("List","",L("+ Lägg till podd","+ Add podcast"));
 foreach(var kv in profiles)add("List",kv.Key,NameOf(kv.Key));
 selector.SelectionChanged+=(s,e)=>{
 key=pick("List");var item=key==""?new D():profiles[key];note.Text="";
 input("NameField").Text=Field(item,"name");input("Rules").Text=Field(item,"rules");box("Lang").SelectedIndex=Field(item,"language")=="en"?1:0;
 foreach(string n in new[]{"Buzz","Presets"})box(n).Items.Clear();
 input("AccountName").Text=Field(item,"account");
 secret("AKey").Clear();secret("BKey").Clear();input("Intro").Clear();input("Outro").Clear();
 if(key!=""){
 add("Buzz",Field(item,"buzz"),Field(item,"remote"));add("Presets",Field(item,"preset"),Field(item,"presetName"));box("Buzz").SelectedIndex=box("Presets").SelectedIndex=0;
 var assets=(D)((D)item["profile"])["assets"];
 if(assets.ContainsKey("intro")){input("Intro").Text=Field((D)assets["intro"],"assetPath");input("Outro").Text=Field((D)assets["outro"],"assetPath");}
 }
 };
 select("List",pod??profiles.Keys.FirstOrDefault()??"");
 foreach(var n in new[]{"Intro","Outro"})button("Pick"+n).Click+=(s,e)=>{var f=new Microsoft.Win32.OpenFileDialog{Filter="MP3|*.mp3"};if(f.ShowDialog(d)==true)input(n).Text=f.FileName;};
 Func<string,Task> run=async cmd=>{
 if(running)return;running=true;panel.IsEnabled=false;note.Text=L("Kontrollerar…","Checking…");
 try{
 var q=new D{{"cmd",cmd},{"key",key}};
 if(cmd=="language")q["newUI"]=box("UI").SelectedIndex==1?"en":"sv";
 if(cmd=="connect")q["email"]=input("Email").Text;
 if(cmd=="discover"||cmd=="save"){
 q["auphonic"]=secret("AKey").Password;q["buzzsprout"]=secret("BKey").Password;
 q["buzz"]=pick("Buzz");q["name"]=input("NameField").Text;q["rules"]=input("Rules").Text;
 q["language"]=box("Lang").SelectedIndex==1?"en":"sv";
 q["account"]=input("AccountName").Text;
 q["preset"]=pick("Presets");
 q["intro"]=input("Intro").Text;q["outro"]=input("Outro").Text;
 }
 D result=await Config(q);
 if(result.ContainsKey("error")){note.Text=(string)result["error"];return;}
 if(cmd=="discover"){
 string saved=pick("Buzz"),pre=pick("Presets");
 foreach(string n in new[]{"Buzz","Presets"}){
 box(n).Items.Clear();foreach(var kv in (D)result[n=="Buzz"?"pods":"presets"])add(n,kv.Key,(string)kv.Value+"  ·  "+kv.Key);
 select(n,n=="Buzz"?saved:pre);if(box(n).Items.Count==1)box(n).SelectedIndex=0;}
 note.Text=L("Välj podd och preset. Kontrollera destinationen före sparande.","Select the show and preset. Check the destination before saving.");return;
 }
 if(cmd=="connect"){note.Text=L("ChatGPT är anslutet.","ChatGPT connected.");return;}
 if(cmd=="language"){Process.Start(Path.Combine(root,"Poddstation.exe"),demo?"--demo":"");running=false;d.Close();w.Close();return;}
 LoadProfiles();FillShows((string)result["key"]);running=false;d.Close();Preview();
 }catch(Exception){note.Text=L("Kunde inte läsa eller spara inställningarna.","Could not load or save settings.");}
 finally{running=false;panel.IsEnabled=true;}
 };
 foreach(string command in new[]{"discover","connect","language","save"})button(command).Click+=async(s,e)=>await run(command);
 d.Closing+=(s,e)=>{if(running)e.Cancel=true;};d.ShowDialog();
 }
}
