using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("Yet Another Youtube Downloader")]
[assembly: AssemblyProduct("YAYTD")]


internal sealed partial class App
{
    internal readonly Window Win;
    const string Palette = "E8DFFF=171423 F5F3FC=171423 EFE9FC=171423 FFFFFE=282339 BCF4EC=294353 2A2443=F3EFFD 37215F=F3EFFD 312743=F3EFFD 3A3453=F3EFFD 4F4864=F3EFFD 4D4462=F3EFFD 554874=C7BFD9 665F7A=C7BFD9 746C87=C7BFD9 6E6583=C7BFD9 574F6F=C7BFD9 605777=C7BFD9 5A506E=C7BFD9 655C78=C7BFD9 706583=C7BFD9 7B738F=C7BFD9 533E87=D3BDFF 6036C3=D3BDFF 6C46C3=D3BDFF 6536C4=D3BDFF 6940CC=D3BDFF 6135BA=D3BDFF 6436C4=D3BDFF 6E51A6=D3BDFF 8267BB=D3BDFF 8462C4=D3BDFF 6434DD=D3BDFF FCFBFF=201C30 FAF9FE=201C30 F5F2FB=201C30 F6F3FE=201C30 E4E0EF=4F4665 DFD9EB=4F4665 EBE7F3=4F4665 EBE6F6=4F4665 DCCBFF=4F4665 F1EBFF=40335E ECE7FA=40335E F0E9FF=40335E EDE8F9=40335E F0ECFC=40335E EAE2FC=40335E EEE9FA=40335E BBFFFFFF=40335E EDE5FF=40335E 8763E9=A782FF 26785F=77DEC1 27806A=77DEC1 00D6F7F1=00294353 65332654=AE0A0812";
    readonly Preferences prefs;
    readonly TextBox url, log;
    string folder, preferred, actualSize;
    Tools tools;
    Transfer job;
    bool closing, cancelRequested, hasHistory;
    readonly BrushConverter brushes = new BrushConverter();

    [STAThread]
    static void Main()
    {
        var application = new Application();
        try {
            var app = new App(new Preferences(Preferences.Data));
            app.Win.ContentRendered+=app.FirstRender;
            application.Run(app.Win);
        } catch (Exception e) {
            MessageBox.Show(e.GetBaseException().Message, "YAYTD", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    internal T Find<T>(string name) where T : FrameworkElement { return (T)Win.FindName(name); }
    Button Btn(string name) { return Find<Button>(name); }
    TextBlock Label(string name) { return Find<TextBlock>(name); }
    bool Checked(string name) { return Find<RadioButton>(name).IsChecked == true; }
    void Show(string name, bool visible) { Find<FrameworkElement>(name).Visibility = visible ? Visibility.Visible : Visibility.Collapsed; }
    void Click(string name, Action run) {
        Btn(name).Click += delegate {
            try { run(); } catch (Exception e) { Error(e.Message); }
        };
    }
    Brush Color(string value) { return (Brush)brushes.ConvertFromString(value); }
    void Status(string text, string color = "#38AA90") {
        Label("Status").Text = text;
        Label("Status").ToolTip = text;
        Find<System.Windows.Shapes.Ellipse>("StatusLight").Fill = Color(color);
    }
    void Error(string text) {
        Status(text, "#DA536B");
        Append(text);
        if (Find<Grid>("Overlay").IsVisible) MessageBox.Show(Win, text, "YAYTD", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    void Append(string line) {
        if (log.Text.Length > 30000) log.Text = log.Text.Substring(log.Text.Length - 18000);
        log.AppendText(line + Environment.NewLine); log.ScrollToEnd();
    }

    internal App(Preferences prefs)
    {
        this.prefs = prefs;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Janela.xaml"))
            Win = (Window)XamlReader.Load(stream);
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("YAYTD.ico")) {
            var decode = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Win.Icon = decode.Frames.OrderByDescending(x => x.PixelWidth).First();
            Find<Image>("Logo").Source = Win.Icon;
        }
        double scale = Math.Min(1, Math.Min((SystemParameters.WorkArea.Height - 8)/Win.Height, (SystemParameters.WorkArea.Width - 8)/Win.Width));
        Win.Width *= scale; Win.Height *= scale;
        url = Find<TextBox>("Url"); log = Find<TextBox>("Log");
        Win.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
            if (job == null) return;
            e.Cancel = true;
            if (closing || MessageBox.Show(Win, L.S("ConfirmClose"), L.S("InProgress"),
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            if (job == null) { e.Cancel = false; return; }
            closing = true; if(pending!=null)HideOverlay(); Cancel();
        };
        Win.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.Key == Key.Escape && Find<Grid>("Overlay").IsVisible) { HideOverlay(); e.Handled = true; }
        };
        Find<Grid>("Header").MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) {
            if (e.ButtonState == MouseButtonState.Pressed && e.ChangedButton==MouseButton.Left) {
                try { Win.DragMove(); } catch (InvalidOperationException) { }
            }
        };
        Click("Exit", Win.Close);
        Click("Minimize", delegate { Win.WindowState = WindowState.Minimized; });
        Click("Paste", delegate {
            string link = Clipboard.GetText().Trim();
            if (link.Length == 0) { Status(L.S("Empty"), "#DA8645"); return; }
            if (link.Length > url.MaxLength) { Status(L.S("InvalidLink"), "#DA8645"); return; }
            url.Text = link; url.Focus(); url.CaretIndex = url.Text.Length;
            if (Request.Normalize(link) == null) Status(L.S("Invalid"), "#DA8645");
        });
        Click("Clear", delegate { url.Clear(); url.Focus(); });
        Click("ViewOnline", delegate {
            string link = Request.Normalize(url.Text); if (link != null) Open(link);
        });
        url.TextChanged += delegate {
            Show("Hint", url.Text.Length == 0); Show("Clear", url.Text.Length > 0);
            Show("ViewOnline", Request.Normalize(url.Text) != null);
            if (job == null) Ready();
        };
        url.KeyDown += delegate(object s, KeyEventArgs e) {
            if (e.Key == Key.Enter) { Start(false); e.Handled = true; }
        };
        url.GotKeyboardFocus += delegate { Find<Border>("UrlBorder").BorderBrush = Color("#9365E9"); };
        url.LostKeyboardFocus += delegate { Find<Border>("UrlBorder").SetResourceReference(Border.BorderBrushProperty, "BDFD9EB"); };
        foreach (string name in new [] { "Video", "Audio", "Separate" })
            Find<RadioButton>(name).Checked += delegate { FormatChanged(); };
        Click("Choose", delegate { Choose(false); });
        Click("OpenFolder", delegate { Directory.CreateDirectory(Destination); Open(Destination); });
        Click("MakeDefault", delegate { UseDefault(folder); });
        Click("SetDefault", delegate { Choose(true); });
        Click("Reset", delegate { UseDefault(Preferences.DefaultFolder); });
        Click("Download", delegate { Start(false); });
        Click("Maximum", delegate { Start(true); });
        Click("Cancel", Cancel);
        Click("ToolsButton", delegate { ShowPage("settings"); });
        Click("Details", delegate { ShowPage("log"); });
        Click("Back", HideOverlay);
        
        Click("CheckTools", delegate {
            CheckTools(); Ready();
            if(tools.Ready){ HideOverlay(); url.Focus(); return; }
            string missing=String.Join(", ",new[]{tools.Yt==null?"yt-dlp":null,tools.FF==null?"FFmpeg":null,tools.Probe==null?"FFprobe":null}.Where(s=>s!=null));
            MessageBox.Show(Win,L.S("StillMissing",missing),"YAYTD",MessageBoxButton.OK,MessageBoxImage.Information);
        });
        Click("Install", Install);
        Click("SiteYt", delegate { Open("https://github.com/yt-dlp/yt-dlp/releases/latest"); });
        Click("SiteFF", delegate { Open("https://www.gyan.dev/ffmpeg/builds/"); });
        Click("SiteProbe", delegate { Open("https://ffmpeg.org/ffprobe.html"); });
        Click("SiteDeno", delegate { Open("https://deno.com/"); });
        Click("Copy", delegate { Clipboard.SetText(log.Text); Btn("Copy").Content = L.S("Copied"); });
        InitLanguage();
        InitUpdates();
        InitExtras();
        FormatChanged();
        CheckTools();
        Ready();
        try { preferred = prefs.Load(); }
        catch (Exception e) { preferred = Preferences.DefaultFolder; Error(L.S("ReadError")+" " + e.Message); }
        folder = preferred;
        RefreshFolder();
        initialized=true; InitModules();
        Win.Loaded+=delegate { if(!tools.Ready) ShowPage("settings"); };
        Win.Activated+=delegate {
            if(job==null && !tools.Ready){ CheckTools(); if(tools.Ready)Ready(); }
        };
        if(prefs.StorageError)Error(L.S("IniError"));
        Append(L.S("Destination")+": " + folder);
    }

    static void Open(string path) { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
    void FormatChanged() {
        bool audio = Checked("Audio"), separate = Checked("Separate");
        Show("MusicQuality", audio); Show("VideoQuality", !audio); Show("Maximum", !audio);
        Show("Containers", !separate); RefreshExtras(); Show("SplitHint", separate);
        if(initialized)Enter(audio?"MusicQuality":"VideoQuality",4);
        Label("DownloadText").Text = audio ? L.S("GetAudio") : separate ? L.S("GetBoth") : L.S("GetVideo"); ActionText();
    }
    void RefreshFolder() {
        bool same = String.Equals(folder, preferred, StringComparison.OrdinalIgnoreCase);
        Label("PathText").Text = Destination; Label("PathText").ToolTip = Destination;
        Label("DefaultPath").Text = preferred;
        Show("IsDefault", same); Show("MakeDefault", !same);
        Btn("Reset").IsEnabled = !String.Equals(preferred, Preferences.DefaultFolder, StringComparison.OrdinalIgnoreCase);
    }
    void Choose(bool save) {
        using (var picker = new System.Windows.Forms.FolderBrowserDialog()) {
            picker.Description = save ? L.S("PickDefault") : L.S("PickFolder");
            picker.SelectedPath = save ? preferred : folder;
            if (picker.ShowDialog(new Owner(Win)) != System.Windows.Forms.DialogResult.OK) return;
            if (save) UseDefault(picker.SelectedPath);
            else { folder = picker.SelectedPath; RefreshFolder(); if(folder==preferred)Ready(); else Status(L.S("Changed")); }
        }
    }
    sealed class Owner : System.Windows.Forms.IWin32Window {
        public IntPtr Handle { get; private set; }
        public Owner(Window w) { Handle = new System.Windows.Interop.WindowInteropHelper(w).Handle; }
    }
    internal void UseDefault(string path) {
        prefs.Save(path);
        folder = preferred = path;
        RefreshFolder();
        Status(L.S("SavedFolder"));
        Append(L.S("SavedFolder")+" " + preferred);
    }
    void HideOverlay() {
        string previous=page;
        page=null;
        if(pending!=null){pending.TrySetResult(null);pending=null;}
        Show("Overlay", false); Find<Grid>("MainPage").IsEnabled = true;
        if (previous=="settings") Btn("ToolsButton").Focus();
        else if(previous=="about") Btn("AboutButton").Focus();
        else if (job == null) url.Focus();
    }
    void CheckTools() {
        tools = new Tools();
        Show("Intro",!tools.Ready);
        Btn("Download").IsEnabled=Btn("Maximum").IsEnabled=CanRun;
        Btn("CheckTools").Content=L.S(tools.Ready?"Continue":"Check");
        SetTool("Yt",tools.Yt);
        SetTool("FF",tools.FF);
        SetTool("Probe",tools.Probe);
        SetTool("Deno",tools.Deno,false);
    }
    void Ready() {
        if (CanRun) Status(L.S(Compression?"CompressHelp":"Ready"));
        else Status(L.S("NeedTools"), "#E38B3F");
    }
    void Install() {
        string winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
        if (!File.Exists(winget)) {
            if (MessageBox.Show(Win, L.S("NoWinget"), "YAYTD",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes) Open("https://apps.microsoft.com/detail/9NBLGGH4NNS1");
            return;
        }
        if (MessageBox.Show(Win, L.S("ConfirmInstall"),
            "YAYTD", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        Process.Start(new ProcessStartInfo(cmd, @"/d /k winget.exe install -e --id yt-dlp.yt-dlp & winget.exe install -e --id Gyan.FFmpeg & winget.exe install -e --id DenoLand.Deno") {
            UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(winget)
        });
    }

    internal Request Read(bool maximum) {
        return new Request {
            Url = url.Text, Folder = Destination, Local=Compression?localFile:null, Multi = Multi, Rate = Rate, Review = Review,
            Mode = Checked("Video") ? Mode.Video : Checked("Audio") ? Mode.Audio : Mode.Separate,
            Mkv = Multi || Checked("Mkv"), M4a = Checked("M4a"),
            Resolution = maximum ? 0 : OnTwitch ? (Checked("T360")?360:Checked("T480")?480:Checked("T720")?720:1080) : Checked("R720") ? 720 : Checked("R1080") ? 1080 : Checked("R1440") ? 1440 : 2160
        };
    }
    void IsBusy(bool active) {
        Find<StackPanel>("Options").IsEnabled = !active;
        Btn("ToolsButton").IsEnabled = !active;
        Btn("LocaleButton").IsEnabled = !active;
        Show("Finish",false); Btn("Cancel").IsEnabled = true;
        Show("Actions", !active); Show("BusyPanel", active);
        SetProgress(0);
        Enter(active?"BusyPanel":"Actions",4);
    }
    void Cancel() {
        Transfer active = job;
        if (active == null || cancelRequested) return;
        cancelRequested=true;
        if(pending!=null)HideOverlay();
        Btn("Cancel").IsEnabled = false;
        Label("Activity").Text = L.S("Canceling");
        Task.Run(delegate { active.Cancel(); });
    }
    void Report(string line) {
        if(line.StartsWith("YMETER|"))SetProgress(5.26*int.Parse(line.Substring(7)));
        else if(line.StartsWith("YLIVE|")){Show("Finish",true);Label("Activity").Text=L.S("Recording")+"  "+line.Substring(6);}
        else if(line=="YENDLIVE"){Show("Finish",false);Label("Activity").Text=L.S("Preparing");}
        else if (line.StartsWith("YPROG|")) {
            string[] parts = line.Split('|');
            if (parts.Length < 5) return;
            double value;
            if (!double.TryParse(parts[2].Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return;
            SetProgress(526 * Math.Min(1, Math.Max(0, value / 100)));
            string type = parts[1] == "none" ? L.S("AudioWord") : L.S("VideoWord");
            string speed = Regex.IsMatch(parts[3], @"\d") ? "   ·   " + parts[3].Trim() : "";
            Label("Activity").Text = value >= 100 ? L.S("Processing",type) :
                L.S("Downloading",type) + "   ·   " + parts[2].Trim() + speed +
                (parts[4].Contains(":") ? "   ·   " + L.S("Left",parts[4].Trim()) : "");
        } else if (line.StartsWith("YNAME|")) {
            Status(line.Substring(6), "#8556D9"); Append(L.S("Title")+": " + line.Substring(6));
        } else if (line.StartsWith("YRES|")) {
            string[] parts = line.Split('|');
            int width, height;
            if (!Checked("Audio") && parts.Length == 3 && int.TryParse(parts[1], out width) && int.TryParse(parts[2], out height)) {
                actualSize = width + " × " + height;
                Append(L.S("Resolution")+": " + actualSize);
                Status(actualSize + "   ·   " + Label("Status").Text, "#8556D9");
            }
        } else if (line.StartsWith("YSTATE|")) {
            Label("Activity").Text = line.Substring(7); Append(line.Substring(7));
        } else if (!line.StartsWith("YFILE|")) Append(line);
    }
    async void Start(bool maximum) {
        if (job != null || page!=null) return;
        Request req = Read(maximum);
        try{Validate(req);}catch(InvalidDataException e){Status(e.Message,"#D55864");return;}
        CheckTools();
        if (!CanRun) { Ready(); ShowPage("settings"); return; }
        log.Clear(); actualSize = ""; cancelRequested=false; hasHistory=true;
        Append(L.S("Destination")+": " + req.Folder);
        if(Compression)Append(L.S("CompressNow")+" · "+req.Limit/1000000.0+" MB");else Append(req.Mode == Mode.Audio ? (req.M4a ? L.S("MusicM4a") : L.S("MusicMp3")+", " + Rate + " kbps") :
            (req.Mode == Mode.Separate ? L.S("SeparateFiles") : req.Mkv ? L.S("VideoMKV") : L.S("VideoMP4")) +
            (maximum ? " · "+L.S("Best") : " · " + req.Resolution + "p"));
        IsBusy(true);
        Label("Activity").Text = L.S("Fetching");
        Status(maximum ? L.S("Best") : L.S("Preparing"), "#8556D9");
        Transfer active = null;
        active = new Transfer(tools, delegate(string line) {
            Win.Dispatcher.BeginInvoke(new Action(delegate { if (job == active && !cancelRequested) Report(line); }));
        });
        job = active;
        try {
            string[] result = await Task.Run(delegate { return active.Save(req); });
            foreach (string path in result) Append(L.S("Saved")+": " + path);
            Status((req.Limit>0?(new FileInfo(result[0]).Length/1000000.0).ToString("0.###")+" MB   ·   ":"")+(actualSize == "" ? "" : actualSize + "   ·   ") +
                (result.Length>1 && req.Multi ? L.S("SavedCount",result.Length) : result.Length == 2 ? L.S("SeparateDone") : L.S("Saved")+": " + Path.GetFileName(result[0])));
        } catch (OperationCanceledException) { Status(L.S("Canceled"), "#D88642"); Append(L.S("Canceled")); }
        catch (Exception e) {
            Append(e.Message);
            string msg = e.Message.ToLowerInvariant();
            Status(req.Kind=="Lives" && e is InvalidOperationException ? L.S("Offline") : msg.Contains("sign in") || msg.Contains("age-restricted") ? L.S("SignIn") :
                msg.Contains("format is not available") ? L.S("Unavailable") :
                e is InvalidDataException ? e.Message : e is PathTooLongException ? L.S("LongPath") : e is UnauthorizedAccessException ? L.S("NoPermission") :
                L.S("Failed"), "#D55864");
        } finally {
            job = null;
            IsBusy(false);
            if (closing) Win.Close();
        }
    }
}
