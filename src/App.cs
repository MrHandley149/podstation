using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Web.Script.Serialization;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using D=System.Collections.Generic.Dictionary<string,object>;
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.0")]
[assembly:System.Reflection.AssemblyCompany("Lilltorp Utveckling")]
[assembly:System.Reflection.AssemblyProduct("PodStation")]
[assembly:System.Reflection.AssemblyTitle("Poddstation / PodStation")]
partial class App {
 static string root=AppDomain.CurrentDomain.BaseDirectory,local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static Window w;static string path,id,pod,stage="",last,selected;static bool demo,busy,waiting,cancelUsage;static Process setupWindow;
 static object budget;static JavaScriptSerializer json=new JavaScriptSerializer();
 static T Get<T>(string n){return (T)w.FindName(n);}
 static Button Btn(string n){return Get<Button>(n);}
 static TextBlock Label(string n){return Get<TextBlock>(n);}
 static void Show(string n,bool on){Get<UIElement>(n).Visibility=on?Visibility.Visible:Visibility.Collapsed;}
 static readonly string[] steps={"Förkontroll","FLAC","Ladda upp till Auphonic","Bearbetning","Hämta ljud","Reklamkontroll","Transkribering","Buzzsprout-utkast","Redaktör","Granskning"};
 static readonly string[] details={"Kontroll av tid och abonnemang","Lokal kopia av inspelningen","Råljud till valt Auphonic-konto","Ljudbehandling med vald preset","Hämtning av mastern","Kontroll av vinjetter och reklam","Lokalt transkript","Privat ljudutkast","Titel och beskrivning","Granskning och sparande"};
 static int now=0,view=-1,percent=0;static bool stopped,finished;
 static string jobFolder;
 static string PreviousDetail(int n){
 string value=details[n];
 if(jobFolder==null)return value;
 try{
 var job=json.Deserialize<D>(File.ReadAllText(Path.Combine(jobFolder,"jobb.json")));
 string[] files={"","raw.flac","","","master.mp3","reklamkontroll.json","transcript.txt","","",""};
 if(n==0)value=Path.GetFileName((string)job["source"]);
 if(n==2||n==3)value+=(job.ContainsKey("account")?" · "+TitleForAccount((string)job["account"]):"")+(job.ContainsKey("fileSuffix")?" "+(string)job["fileSuffix"]:"");
 if(n==7)value+=" · "+Destination((string)job["pod"]);
 if(files[n]!=""){var file=new FileInfo(Path.Combine(jobFolder,files[n]));if(file.Exists)value=file.Name+" · "+file.Length.ToString("N0")+" byte";}
 }catch(Exception){}
 return value;
 }
 static void Draw(){
 var panel=Get<UniformGrid>("Chain");panel.Children.Clear();
 var green=System.Windows.Media.Brushes.DarkGreen;var red=System.Windows.Media.Brushes.DarkRed;
 for(int i=0;i<steps.Length;i++){
 bool done=finished||i<now,active=i==now&&!finished;
 var item=new TextBlock{Text=(done?"✓ ":active?(stopped?"! ":"▶ "):"○ ")+(i+1)+". "+steps[i],TextWrapping=TextWrapping.Wrap,FontSize=13,Margin=new Thickness(2),Foreground=done?green:active?(stopped?red:System.Windows.Media.Brushes.DarkBlue):System.Windows.Media.Brushes.DimGray,FontWeight=active?FontWeights.Bold:FontWeights.Normal};
 panel.Children.Add(item);}
 Label("Where").Text=finished?Tr(publishedOutcome?"Publicerat":"Privat utkast klart"):(stopped?Tr("Stopp · "):Tr("Steg "))+(now+1)+Tr(" av 10 · ")+steps[now]+(percent>0?" · "+percent+" %":"");
 Get<ProgressBar>("Overall").Value=finished?10:now+Math.Min(99,percent)/100.0;
 Show("History",now>0);Show("Folder",jobFolder!=null&&(stopped||view>=0));Show("Current",view>=0);
 Btn("Previous").IsEnabled=view!=0;
 Label("Detail").Text=view>=0?"✓ "+steps[view]+" · "+PreviousDetail(view)+Tr(". Klart."):stopped?Tr("Kontrollera meddelandet ovan."):Tr("Tillbaka visar tidigare steg utan att köra om dem.");
 }
 static void Step(int n){now=n==8?6:n>=5?n+2:n+1;percent=0;finished=stopped=false;Draw();}
 static void Update(){
 bool review=Get<StackPanel>("Review").IsVisible;
 foreach(string n in new[]{"Form","Review","Publish","Resume","Back"})Get<UIElement>(n).IsEnabled=!busy;
 Btn("Go").IsEnabled=!busy&&(review?selected!=null&&!String.IsNullOrWhiteSpace(Get<TextBox>("Description").Text):budget!=null&&!String.IsNullOrWhiteSpace(Get<TextBox>("Episode").Text));
 Btn("Publish").IsEnabled=Btn("Go").IsEnabled&&!demo;
 }
 static void Place(string name,string slot){
 var el=Get<FrameworkElement>(name);
 ((Panel)el.Parent).Children.Remove(el);
 el.Margin=new Thickness(0);
 Get<StackPanel>(slot).Children.Insert(0,el);
 }
 static void LayoutReview(){
 bool wide=w.ActualWidth>=800;
 var copy=Get<StackPanel>("Copy");
 Grid.SetColumn(copy,wide?1:0);Grid.SetRow(copy,wide?0:1);Grid.SetColumnSpan(copy,wide?1:2);
 Grid.SetColumnSpan(Get<StackPanel>("Choices"),wide?1:2);
 copy.Margin=new Thickness(0,wide?0:12,0,0);
 bool small=w.ActualWidth<730;
 Get<Grid>("Buttons").ColumnDefinitions[2].Width=small?new GridLength(0):GridLength.Auto;
 var other=Get<StackPanel>("NewSlot");
 Grid.SetColumn(other,small?0:2);Grid.SetColumnSpan(other,small?2:1);
 Grid.SetRow(other,small?1:0);other.Margin=new Thickness(0,small?4:0,0,0);
 foreach(string n in new[]{"Go","Publish","Back"}){Btn(n).FontSize=small?13:16;Btn(n).Height=small?34:42;}
 }
 static void SaveChanged(){
 if(!busy && finished && Get<StackPanel>("Review").IsVisible){
 finished=false;Draw();Show("SavedNotice",false);
 Label("Status").Text=Tr("Ändringar har inte sparats på Buzzsprout.");
 }
 }
 static void Review(D a){
 Get<StackPanel>("Page").MaxWidth=double.PositiveInfinity;
 Place("Go","SaveSlot");Place("Publish","PublishSlot");Place("Back","NewSlot");Place("Status","Feedback");
 Get<StackPanel>("Feedback").Style=(Style)w.Resources["ReviewFeedback"];
 Show("ReviewBar",true);Show("PublishSlot",!demo&&!(bool)a["test"]);
 if(w.WindowState==WindowState.Normal){
 var area=SystemParameters.WorkArea;
 w.Width=Math.Max(w.Width,area.Width-24);
 w.Height=Math.Max(w.Height,area.Height-12);
 w.Top=area.Top+(area.Height-w.Height)/2;
 w.Left=area.Left+(area.Width-w.Width)/2;
 }
 w.SizeChanged+=(sender,args)=>LayoutReview();LayoutReview();

 Show("Settings",false);Show("Go",true);Show("Form",false);Show("Review",true);Show("Resume",false);Show("Back",true);Show("Publish",!demo&&!(bool)a["test"]);
 Label("Heading").Text=Tr("Granska avsnittet");Label("Sub").Text=(demo?Tr("Simulering · "):Tr("Privat utkast · "))+Destination(pod)+L("  ·  Välj titel, granska texten och spara eller publicera.","  ·  Choose a title, review the description, then save or publish.");
 var ed=(D)a["editor"];var titles=Get<StackPanel>("Titles");titles.Children.Clear();selected=null;
 foreach(string title in (System.Collections.IEnumerable)ed["titlar"]){
 var rb=new RadioButton{Content=new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap},MinHeight=48,VerticalContentAlignment=VerticalAlignment.Center};
 rb.Checked+=(s,e)=>{selected=title;SaveChanged();Update();};titles.Children.Add(rb);rb.IsChecked=(string)a["saved"]==title||"TEST – "+title==(string)a["saved"];}
 Get<TextBox>("Description").Text=(string)(a["description"]??ed["beskrivning"]);Label("Facts").Text=(string)ed["faktakontroll"];
 Btn("Go").Content=Tr("Spara utkast på Buzzsprout");Btn("Publish").Content=Tr("Publicera nu…");if(demo)Label("SaveHint").Text=Tr("Simulering. Inget skickas till Buzzsprout.");Label("Status").Text="";Get<ScrollViewer>("Scroll").ScrollToTop();
 }
 static bool publishedOutcome;
 static void Finish(bool published){
 publishedOutcome=published;
 Show("SaveSlot",false);Show("PublishSlot",false);Show("Review",false);Show("Done",true);
 Show("Outcome",true);Label("Detail").Text=L("Klart. Du kan stänga appen.","Done. You can close the app.");Show("EditAgain",!published);
 Label("Heading").Text=published?L("Avsnittet är publicerat","Episode published"):L("Utkastet är sparat","Draft saved");
 Label("Sub").Text=Destination(pod);
 Label("OutcomeTitle").Text=selected;
 Label("OutcomeInfo").Text=demo?L("Simuleringen är klar. Inget har skickats.","Simulation complete. Nothing was sent."):published?
 L("Buzzsprout har bekräftat publiceringen. Du kan stänga appen eller börja på nästa avsnitt.","Buzzsprout confirmed publication. Close the app or start your next episode."):
 L("Ljud, titel och beskrivning är sparade privat på Buzzsprout. Inget är publicerat. Du kan stänga appen nu och fortsätta senare. Välj Fortsätt redigera om du vill ändra eller publicera avsnittet.","The audio, title and description are saved privately on Buzzsprout. Nothing has been published. You can close the app and return later. Choose Continue editing to make changes or publish.");
 Get<ScrollViewer>("Scroll").ScrollToTop();
 }
 static async Task Run(string action){
 if(busy)return;busy=true;Btn("Settings").IsEnabled=false;cancelUsage=false;Show("Usage",false);view=-1;stopped=false;Draw();Update();
 if(action=="save"||action=="publish"){Show("SavedNotice",false);finished=false;Draw();}
 var status=Label("Status");status.Text=action=="preview"?Tr("Hämtar tillgänglig tid…"):Tr("Arbetar…");
 try{
 var q=new D{{"suffix",Get<TextBox>("Suffix").Text},{"account",Choice("Account")},{"preset",Choice("Preset")},{"pod",pod},{"action",action},{"demo",demo},{"path",path},{"id",id},{"budget",budget},{"name",Get<TextBox>("Episode").Text},{"title",selected},{"text",Get<TextBox>("Description").Text}};
 if(action=="publish")q["confirmed"]=id;
 var pi=new ProcessStartInfo(Path.Combine(root,@"python\python.exe"),"-B studio.py"){WorkingDirectory=root,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
 using(var p=Process.Start(pi)){
 var bytes=Encoding.UTF8.GetBytes(json.Serialize(q)+"\n");p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);p.StandardInput.BaseStream.Flush();
 string line;bool received=false;
 while((line=await p.StandardOutput.ReadLineAsync())!=null){
 var a=json.Deserialize<D>(line);received=true;
 if(a.ContainsKey("usage")){
 int code=(int)a["usage"];
 waiting=code!=0&&!cancelUsage;
 Show("Usage",waiting);Show("CancelUsage",waiting);
 status.Text=cancelUsage?Tr("Avbryter kontrollen…"):Tr((string)a["status"])+(waiting?L("\nPoddstation fortsätter automatiskt när kontrollen är klar.","\nPodStation will continue automatically once verified."):"");
 if(waiting)Label("Where").Text=Tr("Väntar på ChatGPT · ")+steps[now];else Draw();
 Get<ScrollViewer>("Scroll").ScrollToBottom();
 var reply=Encoding.ASCII.GetBytes(cancelUsage?"cancel\n":"continue\n");
 p.StandardInput.BaseStream.Write(reply,0,reply.Length);p.StandardInput.BaseStream.Flush();
 continue;
 }
 if(a.ContainsKey("step")){Step((int)a["step"]);if(a.ContainsKey("episode")){Show("Settings",false);Get<ScrollViewer>("Scroll").ScrollToTop();Show("Usage",false);Label("Heading").Text=(string)a["episode"];Label("Sub").Text=Tr("Avsnittet sparas efter varje klart moment.");Show("Form",false);Show("Go",false);Show("Resume",false);}}
 if(a.ContainsKey("error")){view=-1;Get<ScrollViewer>("Scroll").ScrollToBottom();stopped=true;Draw();status.Text=ErrorText((string)a["error"]);Recover();return;}
 if(a.ContainsKey("budget")){budget=a["budget"];bool exists=((D)budget).ContainsKey("existing");Show("Usage",false);Show("AudioOptions",!exists);Show("SuffixBox",!exists);Btn("Go").Content=exists?Tr("Öppna sparat avsnitt"):Tr("Starta bearbetning och skapa privat utkast");status.Text=exists?Tr((string)a["info"]):Tr((string)a["info"])+L("\nLjud till Auphonic och Buzzsprout · Text till ChatGPT","\nAudio to Auphonic and Buzzsprout · Text to ChatGPT");Get<ScrollViewer>("Scroll").ScrollToBottom();}
 if(a.ContainsKey("id")){budget=null;id=(string)a["id"];jobFolder=Path.Combine(Path.GetDirectoryName(last),demo?"fixture-jobs":"Avsnitt",id);Directory.CreateDirectory(Path.GetDirectoryName(last));File.WriteAllText(last,pod+" "+id);Show("Resume",false);}
 if(a.ContainsKey("status"))status.Text=stage=Tr((string)a["status"]);
 if(a.ContainsKey("percent")){percent=(int)a["percent"];Draw();}
 if(a.ContainsKey("editor")){Step(7);Review(a);}
 }
 await Task.Run(()=>p.WaitForExit());if(!received||p.ExitCode!=0)throw new Exception();
 if(action=="save"||action=="publish"){finished=true;Draw();if(action=="publish")Label("Where").Text=Tr("Publicerat");}
 if(action=="save"){
 status.Text="";
 Label("SavedText").Text=demo?Tr("Simulering · Utkast sparat lokalt."):Tr("✓  Utkast sparat på Buzzsprout kl. ")+DateTime.Now.ToString("HH:mm:ss")+Tr("  ·  Avsnittet är privat.");
 Show("SavedNotice",true);
 }
 if(action=="publish"){try{File.Delete(last);}catch(IOException){}catch(UnauthorizedAccessException){}Show("Publish",false);Show("Go",false);}
 if(action=="save"||action=="publish")Finish(action=="publish");
 }
 }catch(Exception err){stopped=true;Draw();status.Text=Tr("Arbetet stannade. Kontrollera installationen och anslutningen. ")+err.GetType().Name;Recover();}
 finally{Btn("Settings").IsEnabled=true;waiting=false;Show("CancelUsage",false);busy=false;Update();}
 }
 static void Recover(){if(Get<StackPanel>("Review").IsVisible)return;bool resume=File.Exists(last)&&(path==null||id!=null);Show("Resume",resume);Show("Go",!resume&&path!=null);if(resume){Show("Back",true);Btn("Resume").Content=Tr("Fortsätt från sparat steg");}}
 static async void Preview(){jobFolder=null;Show("Usage",false);view=-1;Step(-1);Show("SuffixBox",true);Show("AudioOptions",true);budget=null;if(path==null){Label("Status").Text="";}if(path!=null){id=null;Show("Resume",false);Show("Go",true);Show("Back",false);}Btn("Go").Content=Tr("Starta bearbetning och skapa privat utkast");Update();if(pod!=null&&path!=null)await Run("preview");}
 [STAThread] static void Main(string[] args){
 demo=args.Contains("--demo");last=Path.Combine(local,"PodStation Public",demo?"demo.txt":"senaste.txt");
 LoadProfiles();ReadLanguage();
 w=(Window)XamlReader.Parse(File.ReadAllText(Path.Combine(root,"main.xaml")));
 Translate(w);
 w.Height=Math.Min(770,SystemParameters.WorkArea.Height-12);
 Btn("Folder").Click+=(s,e)=>{if(jobFolder!=null&&Directory.Exists(jobFolder))Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+jobFolder+"\"");};
 Btn("Previous").Click+=(s,e)=>{view=Math.Max(0,(view<0?now:view)-1);Draw();};
 Btn("Current").Click+=(s,e)=>{view=-1;Draw();};
 Draw();
 if(demo)w.Title=Tr("Poddstation · Simulering");
 var account=Get<ComboBox>("Account");var preset=Get<ComboBox>("Preset");
 var podcast=Get<ComboBox>("Podcast");
 podcast.SelectionChanged+=(s,e)=>{if(setting)return;var entry=podcast.SelectedItem as ComboBoxItem;pod=entry==null?null:(string)entry.Tag;SetOptions();Preview();};
 FillShows(null);
 Btn("Settings").Click+=(s,e)=>Options();
 account.SelectionChanged+=(s,e)=>{if(!setting)Preview();};
 preset.SelectionChanged+=(s,e)=>{if(!setting)Preview();};
 Btn("Done").Click+=(s,e)=>w.Close();
 Btn("EditAgain").Click+=(s,e)=>{Show("Outcome",false);Show("Done",false);Draw();Show("Review",true);Show("SaveSlot",true);Show("PublishSlot",Btn("Publish").Visibility==Visibility.Visible);Label("Heading").Text=L("Granska avsnittet","Review episode");Label("Sub").Text=L("Privat utkast · ","Private draft · ")+Destination(pod);Update();};
 Get<TextBox>("Episode").TextChanged+=(s,e)=>Update();Get<TextBox>("Description").TextChanged+=(s,e)=>{SaveChanged();Update();};
 Btn("CancelUsage").Click+=(s,e)=>{cancelUsage=true;Show("Usage",false);Show("CancelUsage",false);Label("Status").Text=Tr("Avbryter kontrollen…");};
 Btn("Usage").Click+=(s,e)=>{
 try{
 if(setupWindow!=null&&!setupWindow.HasExited){Label("Status").Text=Tr("Välj Poddstations inloggningsfönster i aktivitetsfältet. Kontrollera att du är inloggad på rätt konto.");return;}
 setupWindow=Process.Start(new ProcessStartInfo(Path.Combine(root,"Usage.exe"),"--setup"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root});
 Label("Status").Text=Tr("Logga in med samma ChatGPT-konto som redaktören. När reglagen stämmer fortsätter Poddstation automatiskt.");
 }catch{Label("Status").Text=Tr("Inloggningsfönstret gick inte att öppna. Kontrollera att Usage.exe finns i Poddstations mapp."); }};
 Btn("Choose").Click+=(s,e)=>{
 var d=new Microsoft.Win32.OpenFileDialog{Filter=L("Inspelning","Recording")+"|*.wav;*.flac"};if(d.ShowDialog(w)!=true)return;
 path=d.FileName;Label("File").Text=Path.GetFileName(path);Get<TextBox>("Episode").Text=Path.GetFileNameWithoutExtension(path);Preview();};
 Btn("Go").Click+=async(s,e)=>await Run(Get<StackPanel>("Review").IsVisible?"save":"start");
 Btn("Publish").Click+=async(s,e)=>{if(MessageBox.Show(w,Tr("Publicera ”")+selected+Tr("” i ")+Destination(pod)+Tr(" nu?"),Tr("Publicera"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)await Run("publish");};
 Btn("Resume").Click+=async(s,e)=>{if(!File.Exists(last))return;var pair=File.ReadAllText(last).Trim().Split(' ');if(pair.Length!=2||!profiles.ContainsKey(pair[0]))return;Show("Go",false);path=null;budget=null;pod=pair[0];id=pair[1];FillShows(pod);Label("File").Text=Tr("WAV eller FLAC");Get<TextBox>("Episode").Clear();Show("AudioOptions",false);Show("SuffixBox",false);await Run("resume");};
 Btn("Back").Click+=(s,e)=>{Process.Start(Path.Combine(root,"Poddstation.exe"),demo?"--demo":"");w.Close();};
 Show("Resume",File.Exists(last));
 if(File.Exists(last))try{
 var key=File.ReadAllText(last).Trim().Split(' ')[1];
 if(System.Text.RegularExpressions.Regex.IsMatch(key,"^[0-9a-f]{16}$")){
 var job=json.Deserialize<D>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(last),demo?"fixture-jobs":"Avsnitt",key,"jobb.json")));
 int savedStep=(int)job["stage"];
 if(savedStep>=0&&savedStep<=7){
 Btn("Resume").Content=Tr("Fortsätt · ")+NameOf((string)job["pod"])+" · "+job["title"]+" · "+steps[savedStep>=5?savedStep+2:savedStep+1];
 if(savedStep==4)Label("Status").Text=Tr("Auphonic är klart. Fortsätt med ljudkontroll och därefter privat utkast. Ingen ny Auphonic-körning.");
 if(savedStep==6&&!demo)Label("Status").Text=Tr("Välj Fortsätt. Poddstation kontrollerar abonnemang och extrakrediter i bakgrunden.");
 if(savedStep<7){
 jobFolder=Path.Combine(Path.GetDirectoryName(last),demo?"fixture-jobs":"Avsnitt",key);
 Step(savedStep);Label("Where").Text=Tr("Senaste avsnittet · Nästa steg är ")+steps[now];
 }
 }
 }
 }catch(IOException){}catch(ArgumentException){}catch(InvalidOperationException){}catch(IndexOutOfRangeException){}catch(KeyNotFoundException){}
 w.Closing+=(s,e)=>{if(waiting){cancelUsage=true;return;}if(busy){e.Cancel=true;w.WindowState=WindowState.Minimized;}};
 w.Title+=" 1.0";
 Btn("About").Click+=(s,e)=>About();
 new Application().Run(w);
 }}







