using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
partial class App{
 static Dictionary<string,string> translations=new Dictionary<string,string>();
 static string Tr(string value){
 if(!en||value==null)return value;
 string v;if(translations.TryGetValue(value,out v))return v;
 if(value.StartsWith("Inspelningen finns redan i "))return "Recording already saved in "+value.Substring("Inspelningen finns redan i ".Length);
 if(value.StartsWith("Auphonic "))return value.Replace("min kvar","min left");
 return value;
 }
 static string ErrorText(string s){
 if(!en||translations.ContainsKey(s))return Tr(s);
 if(s.StartsWith("Leverantören avvisade"))return "The service rejected the request. Check the account and draft.";
 if(s.StartsWith("Arbetet stannade"))return "Processing stopped. Check your file and connection.";
 return "Processing stopped. Check this step before retrying.\n"+s;
 }
 static void Translate(FrameworkElement node){
 if(!en)return;
 var window=node as Window;if(window!=null)window.Title=Tr(window.Title);
 var tb=node as TextBlock;if(tb!=null&&tb.Text.Length>0)tb.Text=Tr(tb.Text);
 var cc=node as ContentControl;if(cc!=null&&cc.Content is string)cc.Content=Tr((string)cc.Content);
 var head=node as HeaderedContentControl;if(head!=null&&head.Header is string)head.Header=Tr((string)head.Header);
 if(node.ToolTip is string)node.ToolTip=Tr((string)node.ToolTip);
 foreach(var obj in LogicalTreeHelper.GetChildren(node))if(obj is FrameworkElement)Translate((FrameworkElement)obj);
 }
 static void ReadLanguage(){
 if(!en)return;
 foreach(string line in File.ReadAllLines(Path.Combine(root,"locale.txt"))){
 int i=line.IndexOf('|');if(i>0)translations[line.Substring(0,i)]=line.Substring(i+1);
 }
 for(int i=0;i<steps.Length;i++){steps[i]=Tr(steps[i]);details[i]=Tr(details[i]);}
 }
}
