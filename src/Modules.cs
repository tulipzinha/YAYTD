using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Globalization;

internal sealed partial class App {
    bool Compression {get{return Checked("CompressTab");}}
    string localFile;
    string Kind {get{return new Request{Url=url.Text,Local=Compression?localFile:null}.Kind;}}
    bool OnTwitch {get{return Checked("TwitchTab")||(!Checked("YoutubeTab")&&Kind!=""&&Kind!="Local"&&Kind!="YouTube");}}
    string Destination {
        get{
            string k=Kind;
            if(Compression)return Path.Combine(folder,"Compressed");
            if(!OnTwitch)return Path.Combine(folder,"YouTube");
            return Path.Combine(folder,"Twitch",k=="YouTube"?"":k);
        }
    }
    void SelectLocal(string file){
        if(!File.Exists(file)){Error(L.S("BadMedia"));return;}
        Find<RadioButton>("CompressTab").IsChecked=true;
        url.Text="";
        localFile=file;
        Label("Selected").Text=Path.GetFileName(file);
        Label("Selected").ToolTip=file;
        UpdateModule();Ready();
    }
    void InitModules(){
        foreach(string id in new[]{"AutoTab","YoutubeTab","TwitchTab","CompressTab"})
            Find<RadioButton>(id).Checked+=delegate{if(initialized){UpdateModule();Ready();Enter("UrlBorder",4);}};
        url.TextChanged+=delegate{if(initialized){localFile=null;Find<TextBox>("FromTime").Clear();Find<TextBox>("ToTime").Clear();UpdateModule();Ready();}};
        Click("Browse",delegate{
            var p=new Microsoft.Win32.OpenFileDialog{Filter="Video|*.mp4;*.webm;*.mkv;*.mov;*.avi;*.m4v;*.ts;*.flv;*.wmv;*.mpeg;*.mpg;*.mts;*.m2ts|*.*|*.*"};
            if(p.ShowDialog(Win)==true)SelectLocal(p.FileName);
        });
        Click("RemoveLocal",delegate{localFile=null;UpdateModule();Ready();url.Focus();});
        foreach(string size in new[]{"10","25","50","100","250","500"})
            Click("Size"+size,delegate{Find<TextBox>("LimitMB").Text=size;});
        Click("Finish",delegate{if(job!=null)job.Finish();});
        Win.AllowDrop=true;
        Win.PreviewDragOver+=delegate(object sender,DragEventArgs e){
            if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=job==null&&page==null?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;}
        };
        Win.PreviewDrop+=delegate(object sender,DragEventArgs e){
            if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
            e.Handled=true;
            if(job!=null||page!=null)return;
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null&&files.Length==1)SelectLocal(files[0]);else Error(L.S("BadMedia"));
        };
        UpdateModule();
    }
    bool CanRun {get{return tools.Ready||(Compression&&localFile!=null&&tools.FF!=null&&tools.Probe!=null);}}
    void UpdateModule(){
        bool t=OnTwitch,c=Compression;
        string k=Kind;
        Show("Formats",!c);Show("CompressPanel",c);Show("LocalRow",c&&localFile!=null);
        Show("DubBox",!c&&!t);Show("StreamBox",!c&&t);
        Show("RangeBox",!c&&t&&k=="VODs");
        Show("StreamHint",k!="VODs");
        Label("StreamHint").Text=L.S(k=="Lives"?"LiveHelp":k=="Clips"?"ClipHelp":"TwitchHelp");
        Label("SourceName").Text=c&&localFile!=null?L.S("ReplaceFile"):Checked("YoutubeTab")?"YouTube":k=="YouTube"&&!t?"YouTube":t?"Twitch  /  "+(k=="Lives"?L.S("LiveWord"):k=="Clips"?"Clip":k=="VODs"?"VOD":"VOD · Clip · Live"):Checked("YoutubeTab")?"YouTube":"YouTube  /  Twitch";
        Show("TQuality",t);Show("YQuality",!t);
        FormatChanged();RefreshFolder();
        Btn("Download").IsEnabled=Btn("Maximum").IsEnabled=CanRun;
    }
    void ActionText(){
        if(Compression){Show("Maximum",false); Label("DownloadText").Text=L.S("CompressNow");}
        else if(OnTwitch&&Kind=="Lives")Label("DownloadText").Text=L.S("Record");
    }
    void Validate(Request r){
        string k=r.Kind;
        if(k==""||(Checked("YoutubeTab")&&k!="YouTube")||(Checked("TwitchTab")&&k=="YouTube"))
            throw new InvalidDataException(L.S("InvalidLink"));
        if(Compression){
            if(k=="Lives")throw new InvalidDataException(L.S("LiveFirst"));
            decimal mb;
            if(!decimal.TryParse(Find<TextBox>("LimitMB").Text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out mb)||mb<1||mb>50000)
                throw new InvalidDataException(L.S("BadLimit"));
            r.Limit=(long)(mb*1000000);
            r.Mode=Mode.Video;r.Multi=false;r.Mkv=true;r.Resolution=0;
        }else if(k=="VODs")r.Section=Request.Range(Find<TextBox>("FromTime").Text,Find<TextBox>("ToTime").Text);
    }
}

