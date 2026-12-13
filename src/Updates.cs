using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using System.Reflection;

[assembly: AssemblyVersion(Build.Number)]
[assembly: AssemblyInformationalVersion(Build.Number)]
[assembly: AssemblyCompany("tuli")]

internal static class Build {
    // Change only when the maintainer assigns a new release number.
    public const string Number="0.1";
    public const string Releases="https://github.com/tulipzinha/YAYTD/releases";
    public const string Api="https://api.github.com/repos/tulipzinha/YAYTD/releases?per_page=100";
    internal static Version Parse(string tag) {
        var match=Regex.Match(tag??"", @"^[vV]?(\d+\.\d+(?:\.\d+){0,2})(?:[-+][A-Za-z0-9.-]+)?$");
        Version v;
        if(!match.Success || !Version.TryParse(match.Groups[1].Value,out v)) return null;
        return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
    }
    internal static string FindNewer(string json) {
        var list=new JavaScriptSerializer{MaxJsonLength=8388608}.DeserializeObject(json) as object[];
        if(list==null)throw new FormatException();
        Version best=Parse(Number);
        string newer=null;
        bool valid=false;
        foreach(var item in list.OfType<Dictionary<string,object>>()){
            object tag,draft;
            if(item.TryGetValue("draft",out draft)&&object.Equals(draft,true))continue;
            if(!item.TryGetValue("tag_name",out tag))continue;
            var v=Parse(tag as string);
            if(v==null)continue;
            valid=true;
            if(v>best){best=v; newer=(string)tag;}
        }
        if(!valid && list.Length>0)throw new FormatException();
        return newer;
    }
    internal static string Query(){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(Api);
        req.UserAgent="YAYTD/"+Number;
        req.Accept="application/vnd.github+json";
        req.Timeout=12000;req.ReadWriteTimeout=12000;
        req.AutomaticDecompression=DecompressionMethods.GZip | DecompressionMethods.Deflate;
        using(var response=req.GetResponse())
        using(var reader=new System.IO.StreamReader(response.GetResponseStream(),Encoding.UTF8))
            return FindNewer(reader.ReadToEnd());
    }
}

internal sealed partial class App {
    bool checking;
    string notified;
    void InitUpdates(){
        Label("Version").Text="v"+Build.Number+" beta";
        Click("CheckRelease",delegate{CheckRelease(true);});
        Click("ReleasesLink",delegate{Open(Build.Releases);});
    }
    void FirstRender(object sender,EventArgs e){
        Win.ContentRendered-=FirstRender;
        CheckRelease(false);
    }
    async void CheckRelease(bool manual){
        if(checking)return;
        checking=true;
        Btn("CheckRelease").IsEnabled=false;
        string newer=null;
        bool failed=false;
        try{newer=await Task.Run(()=>Build.Query());}catch(Exception){failed=true;}
        finally{checking=false;}
        if(!Win.IsVisible || closing)return;
        Btn("CheckRelease").IsEnabled=true;
        if(failed&&!manual){Btn("ReleasesLink").ToolTip=L.S("UpdateFail")+"\n"+Build.Releases;return;}
        if(!manual && (newer==null||newer==notified))return;
        notified=newer;
        string msg=failed?L.S("UpdateFail"):newer==null?L.S("CurrentVersion",Build.Number):L.S("NewRelease",newer,Build.Number);
        msg+="\n\n"+L.S("OpenReleases")+"\n"+Build.Releases;
        if(MessageBox.Show(Win,msg,"YAYTD",MessageBoxButton.YesNo,MessageBoxImage.Information,MessageBoxResult.No)==MessageBoxResult.Yes){
            try{Open(Build.Releases);}catch{MessageBox.Show(Win,Build.Releases,"YAYTD");}
        }
    }
}
