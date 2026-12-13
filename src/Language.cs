using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

internal static class L {
    internal static readonly string[] Codes={"pt","en","es"};
    static readonly Dictionary<string,string[]> Strings = new Dictionary<string,string[]>();
    static volatile int language=1;
    internal static string Resolve(string mode,CultureInfo windows){
        string code=Array.IndexOf(Codes,mode)>=0?mode:(windows==null?"en":windows.TwoLetterISOLanguageName);
        return Array.IndexOf(Codes,code)>=0?code:"en";
    }
    public static string Code {get{return Codes[language];}}
    public static string Locale {get{return language==0?"pt-BR":language==1?"en":"es";}}
    static L(){
        using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Strings.txt"))
        using(var reader=new StreamReader(input,Encoding.UTF8)){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0||line.StartsWith("#"))continue;
                string[] fields=line.Replace("\\n","\n").Split('|');
                if(fields.Length!=4)throw new FormatException(line);
                Strings.Add(fields[0],new[]{fields[1],fields[2],fields[3]});
            }
        }
    }
    public static string S(string key,params object[] values){
        string str=Strings[key][language];
        return values.Length==0?str:String.Format(CultureInfo.CurrentCulture,str,values);
    }
    public static void Apply(Window w,string code){
        language=Array.IndexOf(Codes,Resolve(code,CultureInfo.CurrentUICulture));
        w.Language=System.Windows.Markup.XmlLanguage.GetLanguage(Locale);
        foreach(string key in Strings.Keys)w.Resources["T."+key]=S(key);
    }

    // Show familiar names in the interface language, independently of the Windows language.
    static readonly Dictionary<string,string> names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
        {"en","Inglês|English|Inglés"},{"pt","Português|Portuguese|Portugués"},{"es","Espanhol|Spanish|Español"},
        {"fr","Francês|French|Francés"},{"de","Alemão|German|Alemán"},{"it","Italiano|Italian|Italiano"},
        {"ja","Japonês|Japanese|Japonés"},{"ko","Coreano|Korean|Coreano"},{"zh","Chinês|Chinese|Chino"},
        {"ar","Árabe|Arabic|Árabe"},{"ru","Russo|Russian|Ruso"},{"hi","Hindi|Hindi|Hindi"},
        {"id","Indonésio|Indonesian|Indonesio"},{"tr","Turco|Turkish|Turco"},{"pl","Polonês|Polish|Polaco"},
        {"nl","Holandês|Dutch|Neerlandés"},{"ta","Tâmil|Tamil|Tamil"},{"th","Tailandês|Thai|Tailandés"},
        {"vi","Vietnamita|Vietnamese|Vietnamita"},{"uk","Ucraniano|Ukrainian|Ucraniano"},{"bn","Bengali|Bengali|Bengalí"},
        {"sv","Sueco|Swedish|Sueco"},{"fil","Filipino|Filipino|Filipino"},{"fa","Persa|Persian|Persa"},
        {"el","Grego|Greek|Griego"},{"he","Hebraico|Hebrew|Hebreo"},{"ur","Urdu|Urdu|Urdu"}
    };
    public static string TrackName(Track track){
        string label;
        if(names.TryGetValue(track.Lang.Split('-')[0],out label))return label.Split('|')[language];
        try{return CultureInfo.GetCultureInfo(track.Lang).NativeName;}catch(CultureNotFoundException){return track.Name;}
    }
}

internal sealed partial class App {
    bool initialized;
    string page;
    string motion;
    bool Animate { get { return motion=="MotionOn" || (motion=="MotionAuto" && SystemParameters.ClientAreaAnimation); } }
    static DoubleAnimation Ease(double start,double end,int ms){
        return new DoubleAnimation(start,end,TimeSpan.FromMilliseconds(ms)){
            FillBehavior=FillBehavior.Stop,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
    }
    void Enter(string name,int offset=8){
        if(!Animate)return;
        var c=Find<FrameworkElement>(name);
        var shift=new TranslateTransform();
        c.RenderTransform=shift;
        shift.BeginAnimation(TranslateTransform.YProperty,Ease(offset,0,190));
        c.BeginAnimation(UIElement.OpacityProperty,Ease(0.3,1,180));
    }
    void SetProgress(double value){
        var bar=Find<Border>("Progress");
        double prev=bar.Width;
        bar.BeginAnimation(FrameworkElement.WidthProperty,null);
        bar.Width=value;
        if(Animate && value>prev)bar.BeginAnimation(FrameworkElement.WidthProperty,Ease(prev,value,130));
    }
    void SetupMotion(DependencyObject parent){
        foreach(object child in LogicalTreeHelper.GetChildren(parent)){
            var element=child as FrameworkElement;
            if(element==null)continue;
            var button=element as ButtonBase;
            if(button!=null){
                var shift=new TranslateTransform();
                button.RenderTransform=shift;
                button.MouseEnter+=delegate{
                    if(!Animate || !button.IsEnabled)return;
                    shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-1.5,TimeSpan.FromMilliseconds(110)));
                };
                button.MouseLeave+=delegate{
                    shift.BeginAnimation(TranslateTransform.YProperty,Animate ? Ease(shift.Y,0,100) : null);
                };
                button.PreviewMouseLeftButtonDown+=delegate{
                    if(Animate)shift.BeginAnimation(TranslateTransform.YProperty,Ease(1.5,0,150));
                };
            }else SetupMotion(element);
        }
    }
    void InitLanguage(){
        string code=prefs.ReadSetting("Language","auto").ToLowerInvariant();
        if(Array.IndexOf(L.Codes,code)<0)code="auto";
        L.Apply(Win,code);
        Label("LangCode").Text=L.Code.ToUpperInvariant();
        Find<RadioButton>("Choose_"+code).IsChecked=true;
        foreach(string id in new[]{"auto","pt","en","es"}){
            Find<RadioButton>("Choose_"+id).Checked+=delegate{
                if(!initialized)return;
                L.Apply(Win,id);
                Label("LangCode").Text=L.Code.ToUpperInvariant();
                FormatChanged();
                CheckTools();
                Ready();
                if(page=="settings")Label("ModalTitle").Text=L.S("Settings");
                if(job==null && !hasHistory){log.Clear(); Append(L.S("Destination")+": "+folder);}
                Btn("CheckTools").Content=L.S("Check");
                try{prefs.WriteSetting("Language",id);}catch(Exception ex){Error(ex.Message);}
            };
        }
        Click("AboutButton",delegate{ShowPage("about",false);});
        Click("LocaleButton",delegate{ShowPage("settings",true);});
        Click("TwitterLink",delegate{Open("https://x.com/tulipzinha");});
        Click("InstagramLink",delegate{Open("https://instagram.com/tulipzinhaa");});
        Click("DiscordLink",delegate{Open("https://discord.gg/JnJE3UCqKB");});
        Click("PolicyGoogle",delegate{Open("https://policies.google.com/terms?hl="+L.Locale);});
        Click("PolicyYoutube",delegate{Open("https://www.youtube.com/static?template=terms&hl="+L.Locale);});
        Click("PolicyFairUse",delegate{Open("https://support.google.com/youtube/answer/9783148?hl="+L.Locale);});
        foreach(string id in new[]{"ToolsTab","PrefsTab","BioTab","TermsTab"}){
            Find<RadioButton>(id).Checked+=delegate{SelectPanel(id);};
        }
        var options=new[]{"MotionAuto","MotionOn","MotionOff"};
        motion=prefs.ReadSetting("Animations","MotionAuto");
        if(Array.IndexOf(options,motion)<0)motion="MotionAuto";
        Find<RadioButton>(motion).IsChecked=true;
        foreach(string value in options){
            Find<RadioButton>(value).Checked+=delegate{
                motion=value;
                try{prefs.WriteSetting("Animations",motion);}catch(Exception ex){Error(ex.Message);}
                Enter("PreferencesPanel",4);
            };
        }
        SetupMotion(Win);
        Win.Loaded+=delegate{Enter("Logo",8);Enter("Body",9);};
    }
    void SelectPanel(string tab){
        string panel=tab=="ToolsTab"?"ToolList":tab=="PrefsTab"?"PreferencesPanel":tab=="BioTab"?"BioPanel":"TermsPanel";
        foreach(string id in new[]{"ToolList","PreferencesPanel","BioPanel","TermsPanel"})Show(id,id==panel);
        Find<ScrollViewer>("SectionScroll").ScrollToTop();
        Enter(panel,5);
    }
    void ShowPage(string target,bool second=false){
        page=target;
        bool settings=target=="settings", about=target=="about", review=target=="review";
        if(settings)CheckTools();
        Label("ModalTitle").Text=settings?L.S("Settings"):about?"YAYTD":review?L.S("ChooseTracks"):L.S("Log");
        Btn("Copy").Content=L.S("Copy");
        Btn("CheckTools").Content=L.S("Check");
        Show("Version",about); Show("UpdateBar",about);
        Show("SettingsTabs",settings);
        Show("AboutTabs",about);
        Show("SectionScroll",settings||about);
        Show("Languages",review);
        Show("DetailPanel",target=="log");
        Find<Grid>("MainPage").IsEnabled=false;
        Show("Overlay",true);
        if(settings||about){
            string tab=settings?(second?"PrefsTab":"ToolsTab"):(second?"TermsTab":"BioTab");
            var radio=Find<RadioButton>(tab);
            if(radio.IsChecked==true)SelectPanel(tab);
            else radio.IsChecked=true;
        }
        Btn("Back").Focus();
        Enter("Dialog",12);
        if(target=="log")log.ScrollToEnd();
    }
    void SetTool(string name,string path,bool required=true){
        var badge=Label(name+"Badge");
        badge.Text=L.S(path!=null?"Available":required?"Required":"Recommended");
        badge.SetResourceReference(Control.ForegroundProperty,path!=null?"B26785F":"B6940CC");
        badge.ToolTip=path;
    }
}
