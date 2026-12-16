using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

internal enum Mode { Video, Audio, Separate }

internal sealed class Preferences
{
    static string Documents {
        get {
            string path=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments,Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrWhiteSpace(path) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Documents") : path;
        }
    }
    public static readonly string DefaultFolder = Path.Combine(Documents,"YAYTD");
    public static readonly string Data=AppDomain.CurrentDomain.BaseDirectory;
    readonly string ini;
    readonly Dictionary<string,string> values=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
        {"Language","auto"},{"Theme","SystemTheme"},{"Animations","MotionAuto"},{"DownloadFolder",""}
    };
    public bool StorageError {get;private set;}
    public Preferences(string directory):this(directory,directory==Data?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YAYTD"):null){}
    internal Preferences(string directory,string previous){
        ini=Path.Combine(directory,"settings.ini");
        try{
            if(File.Exists(ini)){ReadIni();return;}
            if(previous!=null){
                foreach(var item in new[]{"tema.txt:Theme","animacoes.txt:Animations","destino.txt:DownloadFolder"}){
                    var parts=item.Split(':');
                    string old=Path.Combine(previous,parts[0]);
                    if(!File.Exists(old))continue;
                    string v=File.ReadAllText(old).Trim();
                    if(parts[1]=="DownloadFolder" && (!Absolute(v)||Same(v,DefaultFolder)))continue;
                    if(v.IndexOfAny(new[]{'\r','\n'})<0)values[parts[1]]=v;
                }
            }
            Directory.CreateDirectory(directory);
            Flush();
        }catch(IOException){StorageError=true;}catch(UnauthorizedAccessException){StorageError=true;}
    }
    static bool Absolute(string path){
        return !string.IsNullOrWhiteSpace(path)&&Regex.IsMatch(path,@"^(?:[a-zA-Z]:[\\/]|\\\\[^\\]+\\[^\\]+)")&&path.IndexOfAny(Path.GetInvalidPathChars())<0;
    }
    static bool Same(string a,string b){return string.Equals(a.TrimEnd('\\'),b.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);}
    void ReadIni(){
        foreach(string line in File.ReadAllLines(ini,Encoding.UTF8)){
            int eq=line.IndexOf('=');
            if(eq<1)continue;
            string key=line.Substring(0,eq).Trim();
            if(values.ContainsKey(key))values[key]=line.Substring(eq+1).Trim();
        }
    }
    void Flush(){
        string tmp=ini+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            var lines=new[]{"[YAYTD]","; Language: auto, pt, en, es","; Empty DownloadFolder = Documents\\YAYTD. Relative example: .\\Downloads"};
            File.WriteAllLines(tmp,lines.Concat(values.Select(p=>p.Key+"="+p.Value)),new UTF8Encoding(true));
            if(File.Exists(ini)){
                try{File.Replace(tmp,ini,null);}
                catch(IOException){File.Copy(tmp,ini,true);}
            }else File.Move(tmp,ini);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    public string ReadSetting(string name,string fallback){
        string text;
        return values.TryGetValue(name,out text)&&text.Length!=0?text:fallback;
    }
    public void WriteSetting(string name,string value){
        if(File.Exists(ini))ReadIni();
        values[name]=value;
        try{Flush();StorageError=false;}
        catch(IOException){throw new IOException(L.S("IniError"));}
        catch(UnauthorizedAccessException){throw new IOException(L.S("IniError"));}
    }
    public string Load(){
        string path=ReadSetting("DownloadFolder",DefaultFolder);
        if(!Path.IsPathRooted(path))path=Path.Combine(Path.GetDirectoryName(ini),path);
        if(!Absolute(path)||File.Exists(path))return DefaultFolder;
        return Path.GetFullPath(path);
    }
    public void Save(string folder){
        if(!Absolute(folder)||File.Exists(folder))throw new ArgumentException(L.S("InvalidFolder"));
        string full=Path.GetFullPath(folder);
        string root=Path.GetDirectoryName(ini).TrimEnd('\\')+"\\";
        string value=Same(full,DefaultFolder)?"":Same(full,root)?".":full.StartsWith(root,StringComparison.OrdinalIgnoreCase)?@".\"+full.Substring(root.Length):full;
        WriteSetting("DownloadFolder",value);
    }
}


internal sealed class Tools
{
    public readonly string Yt = Locate("yt-dlp"), FF = Locate("ffmpeg"), Probe = Locate("ffprobe"), Deno = Locate("deno");
    public bool Ready { get { return Yt != null && FF != null && Probe != null; } }
    static string Locate(string name)
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string paths = Environment.GetEnvironmentVariable("PATH") + ";" +
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) + ";" +
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine);
        string[] known = { Path.Combine(dir, "tools"), dir, Path.Combine(local, @"Microsoft\WinGet\Links"),
            Path.Combine(home, @".deno\bin") };
        foreach (string p in known.Concat(paths.Split(';'))) {
            try {
                string obtain = Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'));
                if (!Regex.IsMatch(obtain, @"^(?:[A-Za-z]:[\\/]|\\\\)")) continue;
                string path = Path.Combine(obtain, name + ".exe");
                if (File.Exists(path)) return path;
            } catch (ArgumentException) { } catch (NotSupportedException) { } catch (PathTooLongException) { }
        }
        return null;
    }
}

internal sealed partial class Request
{
    public Mode Mode;
    public int Resolution;
    public bool Mkv, M4a, Multi;
    public int Rate=192;
    public Func<Track[],Track[]> Review;
    public string Url, Folder;
    public static string Normalize(string input)
    {
        string raw = (input ?? "").Trim();
        if (!raw.Contains("://")) raw = "https://" + raw;
        Uri u;
        if (!Uri.TryCreate(raw, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http") ||
            u.UserInfo.Length > 0) return null;
        if(u.Host=="twitch.tv"||u.Host.EndsWith(".twitch.tv",StringComparison.Ordinal))return Twitch(u);
        string id = "";
        if (u.Host == "youtu.be" || u.Host=="www.youtu.be") id = u.AbsolutePath.Trim('/');
        else if (u.Host == "youtube.com" || u.Host == "www.youtube.com" ||
                 u.Host == "music.youtube.com" || u.Host == "m.youtube.com") {
            id = u.AbsolutePath.TrimEnd('/') == "/watch" ? Regex.Match(u.Query, @"[?&]v=([^&]+)").Groups[1].Value
                : Regex.Match(u.AbsolutePath, @"^/(?:shorts|live|embed)/([^/]+)/?$").Groups[1].Value;
        }
        return Regex.IsMatch(id, @"^[a-zA-Z0-9_-]{11}$") ? "https://www.youtube.com/watch?v=" + id : null;
    }

    // Use the shorter dimension for both landscape and portrait videos.
    public string Options(Tools tools)
    {
        string opt = "--ignore-config --no-playlist --no-simulate --windows-filenames --no-color --encoding utf-8 " +
            "--newline --progress --progress-delta 0.3 --no-cache-dir --no-overwrites " +
            "--progress-template \"download:YPROG|%(info.vcodec)s|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s\" " +
            "--print \"before_dl:YNAME|%(title).86S\" --print \"before_dl:YRES|%(width)s|%(height)s\" " +
            "--print \"after_move:YFILE|%(filepath)s\" " +
            "-o \"media.%(ext)s\" --ffmpeg-location \"" + tools.FF + "\" ";
        if (tools.Deno != null) opt += "--js-runtimes \"deno:" + tools.Deno + "\" ";
        opt+=Section;
        if (Mode == Mode.Audio)
            return opt + (M4a ? "-f ba/b -S \"aext:m4a\" -x --audio-format m4a" :
                "-f ba/b -x --audio-format mp3 --audio-quality " + Rate + "K");
        string sort = Resolution == 0 ? "res,fps" : "res:" + Resolution + ",fps";
        bool mp4 = Mode == Mode.Video && !Mkv;
        if (mp4) sort += ",vext:mp4,aext:m4a";
        string container = mp4 ? "mp4" : "mkv";
        return opt + "-S \"" + sort + "\" -f \"bv*+ba/b\" --merge-output-format " + container +
            " --remux-video " + container;
    }
}

internal sealed partial class Transfer
{
    readonly Tools tools;
    readonly Action<string> report;
    readonly object sync = new object();
    volatile bool cancelled;
    Process current;
    string stage;

    public Transfer(Tools tools, Action<string> report) { this.tools = tools; this.report = report; }

    public void Cancel()
    {
        lock (sync) {
            cancelled = true;
            if (current == null || current.HasExited) return;
            try {
                using (var kill = Process.Start(new ProcessStartInfo(
                    Path.Combine(Environment.SystemDirectory, "taskkill.exe"), "/T /F /PID " + current.Id) {
                        UseShellExecute = false, CreateNoWindow = true
                    })) { kill.WaitForExit(1500); }
            } catch { }
            try { if (!current.HasExited) current.Kill(); } catch (InvalidOperationException) { } catch(System.ComponentModel.Win32Exception e){report(e.Message);}
        }
    }

    void Check() { if (cancelled) throw new OperationCanceledException(); }

    void Run(string exe, string args, Action<string> read,bool recording=false)
    {
        string error = "";
        Exception outputError=null;
        using (var p = new Process()) {
            var info = new ProcessStartInfo(exe, args) {
                RedirectStandardInput=recording, WorkingDirectory = stage, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardError = true, RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            info.EnvironmentVariables["PATH"] = Path.GetDirectoryName(tools.FF) + ";" +
                Path.GetDirectoryName(tools.Probe) + ";" + info.EnvironmentVariables["PATH"];
            p.StartInfo = info;
            p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) {
                if (!String.IsNullOrEmpty(e.Data)&&outputError==null) {
                    try{read(e.Data);}catch(Exception ex){outputError=ex;}
                }
            };
            p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) {
                if (String.IsNullOrWhiteSpace(e.Data)) return;
                if(recording){error=L.S("Offline");return;}
                if (e.Data.StartsWith("ERROR") || error.Length == 0) error = e.Data;
                report(e.Data);
            };
            lock (sync) { Check(); p.Start(); current = p; }
            try {
                p.BeginErrorReadLine(); p.BeginOutputReadLine(); p.WaitForExit();
                Check();
                if(outputError!=null)throw new InvalidDataException(L.S("NoFile"),outputError);
                if (p.ExitCode != 0)
                    throw new InvalidOperationException(error.Length == 0 ? L.S("ToolFailed",Path.GetFileName(exe)) : error);
            } finally { lock (sync) { current = null; } }
        }
    }

    // Copy the streams from the same selection so even a source with only a combined format works.
    string[] Separate(string media)
    {
        report("YSTATE|"+L.S("Separating"));
        string codec = "";
        Run(tools.Probe, "-v error -select_streams a:0 -show_entries stream=codec_name -of csv=p=0 \"" + media + "\"",
            delegate(string s) { codec = s.Trim().ToLowerInvariant(); });
        if (codec.Length == 0) throw new InvalidDataException(L.S("NoAudio"));
        string ext = codec == "opus" ? "opus" : codec == "aac" ? "m4a" : codec == "mp3" ? "mp3" : "mka";
        Run(tools.FF, "-nostdin -loglevel error -n -i \"" + media + "\" -map 0:v:0 -an -c:v copy video.mkv " +
            "-map 0:a:0 -vn -c:a copy audio." + ext, report);
        return new [] {Path.Combine(stage, "video.mkv"), Path.Combine(stage, "audio." + ext)};
    }

    internal static string SafeTitle(string title, int limit=86)
    {
        if(limit<6)throw new PathTooLongException(L.S("LongPath"));
        foreach (char c in Path.GetInvalidFileNameChars()) title=title.Replace(c,'_');
        title=title.Trim(' ','.');
        if(Regex.IsMatch(title,@"^(?:CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?: *\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            title="_"+title;
        if(title.Length>limit)title=title.Substring(0,limit);
        if(title.Length>0 && char.IsHighSurrogate(title[title.Length-1]))title=title.Substring(0,title.Length-1);
        title=title.TrimEnd(' ','.');
        return title.Length==0?"YAYTD":title;
    }

    // Reserve a common suffix for each group. Never overwrite a previous download.
    internal string[] Publish(string folder,string title,string[] files,string[] endings)
    {
        if(files.Length==0||files.Length!=endings.Length||endings.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=files.Length)
            throw new InvalidDataException(L.S("MissingTrack"));
        foreach(string full in files)if(!File.Exists(full)||new FileInfo(full).Length==0)
            throw new InvalidDataException(L.S("EmptyFile"));
        int budget=Math.Min(86,258-folder.Length-endings.Max(s=>s.Length));
        string[] paths;
        int n=1;
        do{
            Check();
            string serial=n==1?"":" ("+n+")";
            string stem=Path.Combine(folder,SafeTitle(title,budget-serial.Length)+serial);
            paths=endings.Select(e=>stem+e).ToArray();
            n++;
        }while(paths.Any(p=>File.Exists(p)||Directory.Exists(p)));
        int count=0;
        try {
            for(;count<files.Length;count++){
                Check();
                File.Move(files[count],paths[count]);
            }
            return paths;
        } catch {
            while(count>0){
                count--;
                try{File.Move(paths[count],files[count]);}catch(IOException){report(L.S("Saved")+": "+paths[count]);}
                catch(UnauthorizedAccessException){report(L.S("Saved")+": "+paths[count]);}
            }
            throw;
        }
    }


    public string[] Save(Request req)
    {
        if(req.Local!=null&&req.Limit>0)return Execute(req,"");
        string url = Request.Normalize(req.Url);
        if (url == null) throw new ArgumentException(L.S("Invalid"));
        return Execute(req, "-- " + url);
    }

    internal string[] Execute(Request req, string source)
    {
        if (!tools.Ready && (req.Local==null||tools.FF==null||tools.Probe==null)) throw new InvalidOperationException(L.S("NeedTools"));
        Check();
        string folder = Path.GetFullPath(req.Folder);
        stage = Path.Combine(folder, ".yaytd-" + Guid.NewGuid().ToString("N").Substring(0, 12));
        Directory.CreateDirectory(stage);
        try {
            if(req.Local!=null)return Compress(req,req.Local,Path.GetFileNameWithoutExtension(req.Local),folder);
            if(req.Multi)return MultiSave(req,source,folder);
            string title = "YAYTD", file = "";
            if(req.Kind=="Lives"){title=Request.Normalize(req.Url).Split('/').Last()+" "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");file=Record(req,source);}
            else Run(tools.Yt, req.Options(tools) + " " + source, delegate(string line) {
                if (line.StartsWith("YNAME|")) title = SafeTitle(line.Substring(6));
                if (line.StartsWith("YFILE|")) file = line.Substring(6);
                report(line);
            });
            Check();
            if (String.IsNullOrEmpty(file)) throw new InvalidDataException(L.S("MissingFile"));
            string media = Path.GetFullPath(Path.Combine(stage, file));
            if (!String.Equals(Path.GetDirectoryName(media), stage, StringComparison.OrdinalIgnoreCase) || !File.Exists(media))
                throw new InvalidDataException(L.S("NoFile"));
            if(req.Limit>0)return Compress(req,media,title,folder);
            bool split = req.Mode == Mode.Separate;
            string[] files = split ? Separate(media) : new [] { media };
            string[] endings=files.Select((f,i)=>(split?" - "+L.S(i==0?"VideoWord":"AudioWord"):"")+Path.GetExtension(f)).ToArray();
            return Publish(folder,title,files,endings);
        } finally {
            try {
                foreach (var f in Directory.GetFiles(stage)) File.Delete(f);
                Directory.Delete(stage, false);
            } catch (Exception e) { report(L.S("Temp")+": " + e.Message); }
        }
    }
}
