using System;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using System.Globalization;
class Compression {
 static void Main(string[] args){
   // Exercise the public C# transfer method in the same portable binary that ships to users.
   var assembly=Assembly.Load(File.ReadAllBytes(Path.GetFullPath("bench/csharp/YAYTD.exe")));
   var request=assembly.GetType("Request");
   var transfer=assembly.GetType("Transfer");
   var tools=Activator.CreateInstance(assembly.GetType("Tools"),true);
   object r=Activator.CreateInstance(request,true);
   request.GetField("Local").SetValue(r,Path.GetFullPath(args[0]));
   request.GetField("Limit").SetValue(r,1000000L);
   request.GetField("Folder").SetValue(r,Path.GetFullPath("bench/csharp/files"));
   var job=Activator.CreateInstance(transfer,tools,new Action<string>(s=>{}));
   var save=transfer.GetMethod("Save");
   var t=Stopwatch.StartNew();
   var output=(string[])save.Invoke(job,new object[]{r});
   t.Stop();
   Console.WriteLine("csharp,{0},{1},{2}",args[1],t.ElapsedMilliseconds,new FileInfo(output[0]).Length);
 }
}
