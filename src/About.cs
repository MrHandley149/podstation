using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
partial class App {
 static void About(){
 var name=Tr("Poddstation");
 var panel=new StackPanel{Margin=new Thickness(26,20,26,22)};
 var dialog=new Window{Owner=w,Title=L("Om ","About ")+name,Width=460,MaxWidth=SystemParameters.WorkArea.Width,MaxHeight=SystemParameters.WorkArea.Height-20,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=w.Background,Foreground=w.Foreground,FontFamily=w.FontFamily,FontSize=15,Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
 var green=new SolidColorBrush(Color.FromRgb(18,97,79));
 Action<string,int,bool> line=(text,size,bold)=>panel.Children.Add(new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,3),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=bold?green:w.Foreground});
 line(name+"  1.1",27,true);
 line(L("Från inspelning till färdigt poddavsnitt.","From recording to finished podcast episode."),15,false);
 panel.Children.Add(new Separator{Margin=new Thickness(0,16,0,10)});
 line("Lilltorp Utveckling",19,true);
 line(L("Lilltorp Utveckling identifierar vardagsproblem och använder kunskap från förr tillsammans med smarta lösningar av idag för att göra vardagen enklare.","Lilltorp Utveckling identifies everyday problems and combines knowledge from the past with smart solutions from today to make daily life easier."),15,false);
 line(L("Kontakt","Contact"),17,true);
 Action<string,string> addLink=(label,url)=>{
 var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(label)){Foreground=green,ToolTip=url};
 link.Click+=(s,e)=>{try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception){MessageBox.Show(dialog,label,dialog.Title);}};
 var contact=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)};
 contact.Inlines.Add(link);panel.Children.Add(contact);
 };
 addLink("lilltorp.nu/utveckling","https://lilltorp.nu/utveckling");
 line(L("Bygg vidare på Poddstation","Continue developing PodStation"),17,true);
 line(L("På GitHub finns källkoden och en överlämningsprompt för din AI med en rensad version av 1.0.","GitHub includes the source code and an AI handover prompt with a sanitized copy of version 1.0."),14,false);
 addLink(L("Öppna överlämningen på GitHub","Open the handover on GitHub"),"https://github.com/MrHandley149/podstation/blob/main/HANDOVER.md");
 var close=new Button{Content=L("Stäng","Close"),IsCancel=true,IsDefault=true,MinWidth=104,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0),Style=(Style)w.Resources[typeof(Button)],Background=green,Foreground=Brushes.White};
 close.Click+=(s,e)=>dialog.Close();
 panel.Children.Add(close);
 dialog.ShowDialog();
 }
}
