using System;
using System.Reflection;
using System.IO;
class Check {
 static void Main(string[] args){
 foreach(string f in args){
 var a=Assembly.Load(File.ReadAllBytes(f));
 var fn=a.GetType("Build").GetMethod("FindNewer",BindingFlags.Static|BindingFlags.NonPublic);
 foreach(string v in new[]{"v0.3-beta","v0.3b","v0.3.0","v0.3.0-beta.1","v0.3","rust-rewrite"})
 Console.WriteLine(f+" "+v+" => "+fn.Invoke(null,new object[]{"[{\"tag_name\":\"v0.2-beta\"},{\"tag_name\":\""+v+"\",\"draft\":false,\"prerelease\":true}]"}));
 }}}



