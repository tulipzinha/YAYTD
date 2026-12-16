using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Web.Script.Serialization;

internal sealed partial class App {
    TaskCompletionSource<Track[]> pending;
    bool? currentDark;
    bool? savedContainer, savedDubs;
    string theme;
    int Rate {get {return new[]{96,128,160,192,256,320}.First(i=>Checked("K"+i));}}
    bool Multi {get {return !Compression && !OnTwitch && !Checked("Separate") && !(Checked("Audio") && Checked("M4a")) && Find<CheckBox>("Dubs").IsChecked==true;}}
    void RefreshExtras(){
        bool a=Checked("Audio"), m=a && Checked("M4a"), s=Checked("Separate");
        Show("Rates",!m); Show("AacHint",m);
        Label("RateCaption").Text=L.S(m?"AudioFormat":"Rate");
        var option=Find<CheckBox>("Dubs");
        option.IsEnabled=!s&&!m;
        if(!option.IsEnabled && !savedDubs.HasValue){savedDubs=option.IsChecked;option.IsChecked=false;}
        else if(option.IsEnabled&&savedDubs.HasValue){option.IsChecked=savedDubs;savedDubs=null;}
        Label("DubHint").Text=L.S(s||m?"DubOff":a?"DubAudio":"DubVideo");
        Find<StackPanel>("Containers").IsEnabled=!Multi;
        if(Multi&&!a){
            if(!savedContainer.HasValue)savedContainer=Checked("Mkv");
            Find<RadioButton>("Mkv").IsChecked=true;
        }else if(savedContainer.HasValue){
            Find<RadioButton>(savedContainer.Value?"Mkv":"Mp4").IsChecked=true;
            savedContainer=null;
        }
    }
    void ApplyTheme(){
        bool dark=theme=="DarkTheme";
        if(theme=="SystemTheme")try{
            dark=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;
        }catch{}
        if(currentDark==dark)return;
        currentDark=dark;
        foreach(string pair in Palette.Split(' ')){
            string[] p=pair.Split('=');
            var b=(SolidColorBrush)Color("#"+p[dark?1:0]);
            Win.Resources["B"+p[0]]=b;
            Win.Resources["C"+p[0]]=b.Color;
        }
    }
    void InitExtras(){
        
        string[] names={"SystemTheme","LightTheme","DarkTheme"};
        theme=prefs.ReadSetting("Theme","SystemTheme");
        if(!names.Contains(theme)) theme=names[0];
        Find<RadioButton>(theme).IsChecked=true;
        ApplyTheme();
        foreach(string name in names)Find<RadioButton>(name).Checked+=delegate{
            theme=name;ApplyTheme();
            try{prefs.WriteSetting("Theme",theme);}catch(Exception e){Error(e.Message);}
        };
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
        timer.Tick+=delegate{if(theme=="SystemTheme")ApplyTheme();};timer.Start();
        Win.Closed+=delegate{timer.Stop();};
        foreach(string name in new[]{"Mp3","M4a"}) Find<RadioButton>(name).Checked+=delegate{RefreshExtras();};
        Find<CheckBox>("Dubs").Click+=delegate{RefreshExtras();Enter("DubHint",3);};
        Click("AcceptTracks",delegate{
            var selected=Find<StackPanel>("Tracks").Children.OfType<CheckBox>().Where(b=>b.IsChecked==true).Select(b=>(Track)b.Tag).ToArray();
            if(pending==null)return;
            if(selected.Length==0){MessageBox.Show(Win,L.S("OneTrack"),"YAYTD");return;}
            pending.TrySetResult(selected);HideOverlay();
        });
    }
    Track[] Review(Track[] tracks){
        var task=new TaskCompletionSource<Track[]>();
        Win.Dispatcher.Invoke(new Action(delegate{
            if(cancelRequested || closing){task.TrySetResult(null);return;}
            ShowPage("review");
            pending=task;
            var list=Find<StackPanel>("Tracks");list.Children.Clear();
            foreach(var t in tracks){
                var box=new CheckBox{Tag=t,Content=L.TrackName(t)+"  ·  "+t.Lang+"  ·  "+L.S(t.Original?"Original":"Verify"),
                    ToolTip=t.Note,IsChecked=t.Original,Margin=new Thickness(5,8,5,8),VerticalContentAlignment=VerticalAlignment.Center};
                box.SetResourceReference(Control.ForegroundProperty,"B2A2443");list.Children.Add(box);
            }
        }));
        var result=task.Task.Result;
        if(result==null)throw new OperationCanceledException();
        return result;
    }
}

internal sealed class Track {
    public string Lang,Id,Note,Name,Iso;
    public bool Original;
    public static Track[] Parse(string json){
        var data=new JavaScriptSerializer{MaxJsonLength=int.MaxValue}.DeserializeObject(json) as Dictionary<string,object>;
        if(data==null||!data.ContainsKey("formats")||!(data["formats"] is object[]))return new Track[0];
        var tracks=new Dictionary<string,Track>(StringComparer.OrdinalIgnoreCase);
        var blocked=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var f in ((object[])data["formats"]).OfType<Dictionary<string,object>>()){
            Func<string,string> get=k=>f.ContainsKey(k)?Convert.ToString(f[k]):"";
            string lang=get("language"),id=get("format_id"),note=get("format_note");
            if(get("vcodec")!="none" || string.IsNullOrEmpty(get("acodec"))||get("acodec")=="none" || !Regex.IsMatch(lang,@"^[a-zA-Z]{2,3}(-[A-Za-z0-9]{2,8})*$") || lang.Equals("und",StringComparison.OrdinalIgnoreCase) || lang.EndsWith("-desc",StringComparison.OrdinalIgnoreCase))continue;
            if(Regex.IsMatch(note,@"auto|descript|audiodescri|\b(ai|ia|synthetic|generated|synthesized)\b",RegexOptions.IgnoreCase)){
                if(!Regex.IsMatch(note,"descript|audiodescri",RegexOptions.IgnoreCase))blocked.Add(lang);
                continue;
            }
            if(!Regex.IsMatch(id,@"^[a-zA-Z0-9_-]+$"))continue;
            var t=new Track{Lang=lang,Id=id,Note=note,Name=lang,Iso="und",Original=Regex.IsMatch(note,@"\boriginal\b",RegexOptions.IgnoreCase)};
            try{var c=CultureInfo.GetCultureInfo(lang); t.Iso=c.ThreeLetterISOLanguageName;t.Name=c.DisplayName;}catch{}
            if(!tracks.ContainsKey(lang)||t.Original||!tracks[lang].Original)tracks[lang]=t;
        }
        return tracks.Values.Where(t=>t.Original||!blocked.Contains(t.Lang)).OrderByDescending(t=>t.Original).ThenBy(t=>t.Name).ToArray();
    }
}

internal sealed partial class Transfer {
    string[] MultiSave(Request req,string source,string folder){
        report("YSTATE|"+L.S("FetchingLanguages"));
        string runtime=tools.Deno==null?"":" --js-runtimes \"deno:"+tools.Deno+"\"";
        string common="--ignore-config --encoding utf-8 --no-playlist --no-cache-dir --windows-filenames --no-color --ffmpeg-location \""+tools.FF+"\""+runtime;
        Run(tools.Yt,common+" --skip-download --write-info-json --no-clean-info-json -o \"source.%(ext)s\" "+source,report);
        string info=Path.Combine(stage,"source.info.json");
        var available=Track.Parse(File.ReadAllText(info));
        if(available.Length==0)throw new InvalidDataException(L.S("NoLanguages"));
        Check();
        var tracks=req.Review(available);
        if(tracks==null||tracks.Length==0)throw new OperationCanceledException();
        Check();
        bool video=req.Mode==Mode.Video;
        string selector=(video?"bv*,":"")+string.Join(",",tracks.Select(t=>t.Id));
        string sort=req.Resolution==0?"res,fps":"res:"+req.Resolution+",fps";
        string opts=common+" --load-info-json source.info.json --no-simulate --newline --progress --progress-delta 0.3 "+
            "--progress-template \"download:YPROG|%(info.vcodec)s|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s\" "+
            "--print \"before_dl:YNAME|%(title).80S\" --print \"before_dl:YRES|%(width)s|%(height)s\" "+
            "--print \"after_move:PART|%(format_id)s|%(language)s|%(vcodec)s|%(filepath)s\" "+
            "-o \"stream-%(format_id)s.%(ext)s\" -S \""+sort+"\" -f \""+selector+"\"";
        string title="YAYTD", visual=null;
        bool named=false, sized=false;
        var parts=new Dictionary<string,string>();
        Run(tools.Yt,opts,delegate(string line){
            if(line.StartsWith("YNAME|")){
                if(named)return;
                named=true;title=SafeTitle(line.Substring(6));
            }
            if(line.StartsWith("YRES|")){
                if(!video||sized)return;
                sized=true;
            }
            if(line.StartsWith("PART|")){
                var p=line.Split('|');
                if(p.Length!=5)return;
                string name=Path.GetFileName(p[4]);
                if(!Regex.IsMatch(name,@"^stream-[\w.-]+$"))return;
                if(p[3]!="none")visual=name;
                else parts[p[1]+"|"+p[2]]=name;
            }else if(!line.StartsWith("YRES|NA")) report(line);
        });
        if((video&&visual==null)||tracks.Any(t=>!parts.ContainsKey(t.Id+"|"+t.Lang)))
            throw new InvalidDataException(L.S("MissingTrack"));
        var results=new List<string>();
        string inputs="",maps="",meta="";
        for(int i=0;i<tracks.Length;i++){
            Track t=tracks[i];string file=parts[t.Id+"|"+t.Lang];
            report(L.S("Track")+": "+t.Lang+" · "+t.Note);
            if(video){
                inputs+=" -i \""+file+"\""; maps+=" -map "+(i+1)+":a:0";
                meta+=" -metadata:s:a:"+i+" language="+t.Iso+" -metadata:s:a:"+i+" title="+t.Lang+" -disposition:a:"+i+(i==0?" default":" 0");
            }else{
                report("YSTATE|"+L.S("Converting",t.Lang));
                string output=t.Lang+".mp3";
                Run(tools.FF,"-nostdin -v error -n -i \""+file+"\" -map 0:a:0 -c:a libmp3lame -b:a "+req.Rate+"k "+output,report);
                results.Add(output);
            }
        }
        if(video){
            report("YSTATE|"+L.S("Merging",tracks.Length));
            Run(tools.FF,"-nostdin -v error -n -i \""+visual+"\""+inputs+" -map 0:v:0"+maps+" -c copy"+meta+" multi.mkv",report);
            results.Add("multi.mkv");
        }
        Check();
        string[] files=results.Select(f=>Path.Combine(stage,f)).ToArray();
        string[] endings=results.Select(f=>" - "+(video?L.S("MultiSuffix")+".mkv":f)).ToArray();
        return Publish(folder,title,files,endings);
    }
}
