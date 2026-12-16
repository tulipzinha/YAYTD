using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Globalization;

// Run this harness only against copies of the two portable builds, never the user's installed copy.
class Measure {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Entry {
   public uint size,usage,id; public UIntPtr heap; public uint mod, threads, parent;
   public int priority; public uint flags;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string name;
 }
 [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint id);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool Process32First(IntPtr h,ref Entry e);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool Process32Next(IntPtr h,ref Entry e);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 static List<int> Tree(int id){
   var parents=new Dictionary<int,int>();
   IntPtr h=CreateToolhelp32Snapshot(2,0);
   if(h==new IntPtr(-1))throw new Exception("process snapshot failed");
   try{
     Entry e=new Entry();e.size=(uint)Marshal.SizeOf(e);
     if(Process32First(h,ref e))do{parents[(int)e.id]=(int)e.parent;}while(Process32Next(h,ref e));
   }finally{CloseHandle(h);}
   var result=new List<int>{id};
   for(int i=0;i<result.Count;i++)foreach(var x in parents)
       if(x.Value==result[i]&&!result.Contains(x.Key))result.Add(x.Key);
   return result;
 }
 static void Run(string name,int n){
    string exe=Path.GetFullPath(@"bench\"+name+@"\YAYTD.exe");
    var psi=new ProcessStartInfo(exe){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false};
    var watch=Stopwatch.StartNew();
    using(var p=Process.Start(psi)){
      try{
       while(watch.Elapsed.TotalSeconds<120&&!p.HasExited){
         p.Refresh();
         if(p.MainWindowHandle!=IntPtr.Zero&&p.MainWindowTitle.Contains("Youtube Downloader"))break;
         Thread.Sleep(8);
       }
       double delay=watch.Elapsed.TotalMilliseconds;
       if(p.HasExited||p.MainWindowHandle==IntPtr.Zero||!p.MainWindowTitle.Contains("Youtube Downloader"))throw new Exception("No visible main window: "+name);
       Thread.Sleep(5000);
       long priv=0,ws=0;int count=0;
       foreach(int id in Tree(p.Id)){
         try{using(var sub=Process.GetProcessById(id)){
           var a=sub.PrivateMemorySize64;var b=sub.WorkingSet64;
           priv+=a;ws+=b;count++;
         }}catch(ArgumentException){}catch(InvalidOperationException){}
       }
       var line=String.Format(CultureInfo.InvariantCulture,"{0},{1},{2:F1},{3:F2},{4:F2},{5},{6}",name,n,delay,priv/1048576.0,ws/1048576.0,count,new FileInfo(exe).Length);
       Console.WriteLine(line);File.AppendAllText("bench/results.csv",line+"\r\n");
      }finally{
        if(!p.HasExited){p.CloseMainWindow();if(!p.WaitForExit(10000))p.Kill();}
      }
    }
    Thread.Sleep(1200);
 }
 static void Main(string[] args){
   File.WriteAllText("bench/results.csv","app,trial,window_ms,private_MiB,sum_working_set_MiB,processes,exe_bytes\r\n");
   for(int i=0;i<=int.Parse(args[0]);i++){
    if(i%2==0){Run("csharp",i);Run("rust",i);}else{Run("rust",i);Run("csharp",i);}
   }
 }
}
