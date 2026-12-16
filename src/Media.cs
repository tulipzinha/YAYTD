using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

internal sealed partial class Request {
    public string Local, Section="";
    public long Limit;
    public string Kind {get{
        string link=Normalize(Url)??"";
        return Local!=null?"Local":link.StartsWith("https://clips.twitch.tv/")?"Clips":
            link.StartsWith("https://www.twitch.tv/videos/")?"VODs":
            link.StartsWith("https://www.twitch.tv/")?"Lives":link==""?"":"YouTube";
    }}
    public static string Twitch(Uri u){
        string path=u.AbsolutePath.Trim('/');
        if(u.Host=="clips.twitch.tv"){
            if(path=="embed")path=Regex.Match(u.Query,@"[?&]clip=([\w-]+)").Groups[1].Value;
            return Regex.IsMatch(path,@"^[A-Za-z0-9_-]+$")?"https://clips.twitch.tv/"+path:null;
        }
        if(!new[]{"www.twitch.tv","twitch.tv","m.twitch.tv"}.Contains(u.Host))return null;
        var clip=Regex.Match(path,@"^[a-zA-Z0-9_]+/clip/([a-zA-Z0-9_-]+)$");
        if(clip.Success)return "https://clips.twitch.tv/"+clip.Groups[1].Value;
        if(Regex.IsMatch(path,@"^videos/[0-9]+$"))return "https://www.twitch.tv/"+path;
        if(!Regex.IsMatch(path,@"^[a-zA-Z0-9_]{1,25}$")||Regex.IsMatch(path,"^(directory|videos|settings|search|downloads|subscriptions|login|signup|inventory|wallet|friends|jobs|turbo|drops|following)$",RegexOptions.IgnoreCase))return null;
        return "https://www.twitch.tv/"+path.ToLowerInvariant();
    }
    static int Seconds(string value){
        if(!Regex.IsMatch(value,@"^(?:[0-9]{1,3}:)?[0-5]?[0-9]:[0-5][0-9]$"))throw new InvalidDataException(L.S("BadTime"));
        return value.Split(':').Aggregate(0,(n,x)=>n*60+int.Parse(x));
    }
    public static string Range(string a,string b){
        a=a.Trim();b=b.Trim();
        if(a+b=="")return "";
        int start=a==""?0:Seconds(a),end=Seconds(b);
        if(end<=start)throw new InvalidDataException(L.S("BadTime"));
        return " --download-sections \"*"+start+"-"+end+"\" --force-keyframes-at-cuts ";
    }
}

internal sealed partial class Transfer {
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    string ProbeValue(string input,string options){
        string v="";
        Run(tools.Probe,"-v error "+options+" -of default=nw=1:nk=1 \""+input+"\"",s=>{if(v=="")v=s.Trim();});
        return v;
    }
    string[] Compress(Request req,string input,string title,string folder){
        double duration;
        if(!double.TryParse(ProbeValue(input,"-show_entries format=duration"),NumberStyles.Float,Inv,out duration)||
           !(duration>0)||double.IsInfinity(duration)||ProbeValue(input,"-select_streams V:0 -show_entries stream=width")=="")
            throw new InvalidDataException(L.S("BadMedia"));
        int total=(int)Math.Min(16000,req.Limit*0.94*8/1000/duration);
        int audio=ProbeValue(input,"-select_streams a:0 -show_entries stream=index")==""?0:total>=800?128:total>=350?80:48;
        int rate=total-audio;
        for(int attempt=0;attempt<4 && rate>=60;attempt++){
            int side=rate>=4500?1920:rate>=1800?1280:rate>=850?960:rate>=400?640:rate>=180?480:320;
            string output="encode"+attempt+".mp4";
            string common="-nostdin -v error -y -progress pipe:1 -i \""+input+"\" -map 0:V:0 -map_metadata -1 -map_chapters -1 "+
                "-vf \"scale=w='min(iw,"+side+")':h='min(ih,"+side+")':force_original_aspect_ratio=decrease:force_divisible_by=2\" "+
                "-pix_fmt yuv420p -c:v libx264 -preset fast -b:v "+rate+"k -passlogfile stats"+attempt;
            for(int pass=1;pass<=2;pass++){
                string state=L.S("Encoding",pass,rate);
                report("YSTATE|"+state);
                Run(tools.FF,common+(pass==1?" -pass 1 -an -f null NUL":" -pass 2 "+(audio==0?"-an":"-map 0:a:0 -ac 2 -c:a aac -b:a "+audio+"k")+" -movflags +faststart "+output),s=>{
                    double us;
                    if(s.StartsWith("out_time_us=")&&double.TryParse(s.Substring(12),NumberStyles.Float,Inv,out us))
                        report("YMETER|"+Math.Min(100,Math.Max(0,(int)(50*(pass-1+us/1000000/duration)))));
                });
            }
            string path=Path.Combine(stage,output);
            long size=new FileInfo(path).Length;
            if(size<=req.Limit){
                report((size/1000000.0).ToString("0.###")+" MB");
                return Publish(folder,title,new[]{path},new[]{" - "+L.S("Compact")+".mp4"});
            }
            File.Delete(path);
            rate=(int)(rate*0.9*req.Limit/size);
        }
        throw new InvalidDataException(L.S("TooSmall"));
    }

    public void Finish(){
        lock(sync){
            try{if(current!=null&&current.StartInfo.RedirectStandardInput)current.StandardInput.WriteLine("q");}
            catch(IOException){}catch(InvalidOperationException){}
        }
    }
    string Record(Request req,string source){
        string stream="";
        Run(tools.Yt,"--ignore-config --no-playlist --no-cache-dir -f b -S \"res"+(req.Resolution==0?"":":"+req.Resolution)+",fps\" -g "+source,s=>stream=s.Trim());
        if(!Regex.IsMatch(stream,@"^https://[^\s""]+$"))throw new InvalidDataException(L.S("Offline"));
        return Capture(req,stream,"");
    }
    string Capture(Request req,string stream,string flags){
        Run(tools.FF,flags+"-v error -progress pipe:1 -i \""+stream+"\" -map 0:v:0 -map 0:a:0? -c copy capture.mkv",s=>{
            if(s.StartsWith("out_time="))report("YLIVE|"+s.Substring(9).Split('.')[0]);
        },true);
        report("YENDLIVE");
        string file="capture.mkv";
        if(req.Mode==Mode.Audio||(!req.Mkv&&req.Mode==Mode.Video)){
            file=req.Mode==Mode.Video?"capture.mp4":req.M4a?"capture.m4a":"capture.mp3";
            Run(tools.FF,"-nostdin -v error -i capture.mkv "+(req.Mode==Mode.Video?"-c copy":req.M4a?"-vn -c:a aac -b:a 192k":"-vn -c:a libmp3lame -b:a "+req.Rate+"k")+" "+file,report);
        }
        return file;
    }
}

