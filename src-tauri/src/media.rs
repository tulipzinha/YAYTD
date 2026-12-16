use super::*;
use regex::Regex;
use std::time::Instant;
use std::{
    collections::{BTreeMap, HashSet},
    io::{BufRead, BufReader},
    process::Stdio,
    thread,
    time::{Duration, SystemTime, UNIX_EPOCH},
};
use url::Url;

// Signed media URLs are short-lived. Reuse only the most recent non-live item.
struct Formats {
    url: String,
    time: Instant,
    bytes: Vec<u8>,
}
static LAST: Mutex<Option<Formats>> = Mutex::new(None);
fn cached(url: &str) -> Option<Vec<u8>> {
    let mut slot = LAST.lock().ok()?;
    if slot.as_ref()?.time.elapsed() >= Duration::from_secs(180) {
        *slot = None;
        return None;
    }
    slot.as_ref()
        .filter(|v| v.url == url)
        .map(|v| v.bytes.clone())
}
fn remember(url: &str, path: &Path) {
    if path.metadata().map_or(true, |m| m.len() > 8 * 1024 * 1024) {
        return;
    }
    let Ok(bytes) = fs::read(path) else { return };
    let Ok(v) = serde_json::from_slice::<Value>(&bytes) else {
        return;
    };
    if v["is_live"] == true
        || matches!(
            v["live_status"].as_str(),
            Some("is_live" | "is_upcoming" | "post_live")
        )
        || !v["formats"].as_array().is_some_and(|a| !a.is_empty())
    {
        return;
    }
    *LAST.lock().unwrap() = Some(Formats {
        url: url.into(),
        time: Instant::now(),
        bytes,
    });
}

#[derive(serde::Deserialize, Clone, Default)]
#[serde(default)]
pub struct Request {
    pub url: String,
    pub folder: PathBuf,
    pub local: Option<PathBuf>,
    pub mode: String,
    pub container: String,
    pub quality: u32,
    pub rate: u32,
    pub multi: bool,
    pub start: String,
    pub end: String,
    pub limit: f64,
}
pub fn normalize(raw: &str) -> Option<(String, &'static str)> {
    let s = raw.trim();
    let u = Url::parse(&if s.contains("://") {
        s.to_owned()
    } else {
        format!("https://{s}")
    })
    .ok()?;
    if !matches!(u.scheme(), "http" | "https")
        || !u.username().is_empty()
        || u.password().is_some()
        || u.port().is_some()
    {
        return None;
    }
    let path = u.path().trim_matches('/');
    let parts: Vec<_> = path.split('/').collect();
    let query = |key: &str| {
        u.query_pairs()
            .find(|(k, _)| k == key)
            .map(|(_, v)| v.to_string())
    };
    let safe = |s: &str| {
        !s.is_empty()
            && s.bytes()
                .all(|c| c.is_ascii_alphanumeric() || c == b'-' || c == b'_')
    };
    let clip = |s: &str| safe(s).then(|| (format!("https://clips.twitch.tv/{s}"), "Clips"));
    let id = match u.host_str()? {
        "clips.twitch.tv" => {
            return if path == "embed" {
                clip(&query("clip")?)
            } else {
                clip(path)
            }
        }
        "twitch.tv" | "www.twitch.tv" | "m.twitch.tv" => {
            return match parts.as_slice() {
                ["videos", id] if !id.is_empty() && id.bytes().all(|x| x.is_ascii_digit()) => {
                    Some((format!("https://www.twitch.tv/videos/{id}"), "VODs"))
                }
                [name, "clip", id] if safe(name) => clip(id),
                [n] if safe(n)
                    && n.len() <= 25
                    && !n.contains('-')
                    && ![
                        "directory",
                        "videos",
                        "settings",
                        "search",
                        "downloads",
                        "subscriptions",
                        "login",
                        "signup",
                        "inventory",
                        "wallet",
                        "friends",
                        "jobs",
                        "turbo",
                        "drops",
                        "following",
                    ]
                    .contains(&n.to_ascii_lowercase().as_str()) =>
                {
                    Some((
                        format!("https://www.twitch.tv/{}", n.to_ascii_lowercase()),
                        "Lives",
                    ))
                }
                _ => None,
            }
        }
        "youtu.be" | "www.youtu.be" => path.into(),
        "youtube.com" | "www.youtube.com" | "music.youtube.com" | "m.youtube.com" => {
            match parts.as_slice() {
                ["watch"] => query("v")?,
                ["shorts" | "embed" | "live", id] => id.to_string(),
                _ => return None,
            }
        }
        _ => return None,
    };
    (id.len() == 11 && safe(&id))
        .then(|| (format!("https://www.youtube.com/watch?v={id}"), "YouTube"))
}
fn seconds(s: &str) -> R<u32> {
    if !Regex::new(r"^(?:[0-9]{1,3}:)?[0-5]?[0-9]:[0-5][0-9]$")
        .unwrap()
        .is_match(s)
    {
        return Err("BadTime".into());
    }
    Ok(s.split(':')
        .fold(0, |n, x| n * 60 + x.parse::<u32>().unwrap()))
}
fn section(r: &Request) -> R<Option<String>> {
    if r.start.is_empty() && r.end.is_empty() {
        return Ok(None);
    }
    let from = if r.start.is_empty() {
        0
    } else {
        seconds(&r.start)?
    };
    let to = seconds(&r.end)?;
    if to <= from {
        return Err("BadTime".into());
    }
    Ok(Some(format!("*{from}-{to}")))
}
fn safe_title(s: &str) -> String {
    let name: String = s
        .chars()
        .take(74)
        .map(|c| {
            if c.is_control() || "\\/:*?\"<>|".contains(c) {
                '_'
            } else {
                c
            }
        })
        .collect();
    let name = name.trim_matches([' ', '.']);
    if name.is_empty() {
        "YAYTD".into()
    } else if Regex::new(r"(?i)^(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³]) *(?:\.|$)")
        .unwrap()
        .is_match(name)
    {
        format!("_{name}")
    } else {
        name.into()
    }
}
fn tracks(data: &Value) -> Vec<Value> {
    let mut by_lang = BTreeMap::new();
    let mut excluded = HashSet::new();
    let lang_re = Regex::new(r"(?i)^[a-z]{2,3}(-[a-z0-9]{2,8})*$").unwrap();
    let id_re = Regex::new(r"^[a-zA-Z0-9_-]+$").unwrap();
    let ai = Regex::new(r"(?i)auto|\b(ai|ia|synthetic|generated|synthesized)\b").unwrap();
    for f in data["formats"].as_array().into_iter().flatten() {
        let get = |key: &str| f[key].as_str().unwrap_or("");
        let lang = get("language");
        let note = get("format_note").to_lowercase();
        let id = get("format_id");
        if get("vcodec") != "none"
            || matches!(get("acodec"), "" | "none")
            || !lang_re.is_match(lang)
            || lang == "und"
            || lang.ends_with("-desc")
            || note.contains("descript")
            || note.contains("audiodescri")
        {
            continue;
        }
        if ai.is_match(&note) {
            excluded.insert(lang);
            continue;
        }
        if !id_re.is_match(id) {
            continue;
        }
        let orig = note
            .split_whitespace()
            .any(|x| x.trim_matches(['(', ')', ',']) == "original");
        if orig
            || !by_lang
                .get(lang)
                .is_some_and(|x: &Value| x["original"] == true)
        {
            by_lang.insert(
                lang,
                json!({"lang":lang,"id":id,"original":orig,"note":get("format_note")}),
            );
        }
    }
    let mut v: Vec<_> = by_lang
        .into_iter()
        .filter(|(l, t)| t["original"] == true || !excluded.contains(l))
        .map(|(_, t)| t)
        .collect();
    v.sort_by_key(|t| t["original"] != true);
    v
}
fn check() -> R<()> {
    if CANCEL.load(Ordering::SeqCst) {
        Err("Canceled".into())
    } else {
        Ok(())
    }
}
fn io(e: std::io::Error) -> String {
    e.to_string()
}
struct Job {
    app: Option<AppHandle>,
    dir: PathBuf,
    tools: Vec<Option<PathBuf>>,
}
impl Drop for Job {
    fn drop(&mut self) {
        let _ = fs::remove_dir_all(&self.dir);
    }
}
impl Job {
    fn send(&self, v: Value) {
        if let Some(a) = &self.app {
            let _ = a.emit("job", v);
        }
    }
    fn state(&self, s: &str) {
        self.send(json!({"key":s}))
    }
    fn command(&self, idx: usize, args: &[&str], kind: &str) -> R<Vec<String>> {
        check()?;
        let live = kind == "live";
        let mut cmd = hidden(self.tools[idx].as_ref().ok_or("NeedTools")?);
        cmd.args(args)
            .current_dir(&self.dir)
            .stdin(if live { Stdio::piped() } else { Stdio::null() })
            .stdout(Stdio::piped())
            .stderr(Stdio::piped());
        let mut child = cmd.spawn().map_err(io)?;
        let stderr = child.stderr.take().unwrap();
        let errors = thread::spawn(move || {
            let mut msg = String::new();
            for line in BufReader::new(stderr).lines().map_while(Result::ok) {
                if !line.trim().is_empty() {
                    msg = line.chars().take(500).collect()
                }
            }
            msg
        });
        let out = child.stdout.take().unwrap();
        let (tx, rx) = std::sync::mpsc::channel();
        let reader = thread::spawn(move || {
            for l in BufReader::new(out).lines().map_while(Result::ok) {
                if tx.send(l).is_err() {
                    break;
                }
            }
        });
        let mut lines = Vec::new();
        let mut stopped = false;
        let mut handle = |s: String| {
            if let Some(v) = s.strip_prefix("PROG:") {
                self.send(json!({"download":v}));
            } else if let Some(v) = s.strip_prefix("out_time=") {
                self.send(json!({"time":v,"live":live}));
            } else if s.starts_with("TITLE:") || s.starts_with("SIZE:") {
                self.send(json!({"log":&s}));
                lines.push(s)
            } else if matches!(kind, "url" | "probe") || s.starts_with("FILE:") {
                lines.push(s)
            }
        };
        let status = loop {
            while let Ok(s) = rx.try_recv() {
                handle(s)
            }
            if CANCEL.load(Ordering::SeqCst) {
                let _ = hidden(sys("taskkill.exe"))
                    .args(["/T", "/F", "/PID", &child.id().to_string()])
                    .output();
                let _ = child.kill();
                let _ = child.wait();
                return Err("Canceled".into());
            }
            if live && !stopped && STOP.load(Ordering::SeqCst) {
                if let Some(stdin) = child.stdin.as_mut() {
                    let _ = stdin.write_all(b"q\n");
                }
                stopped = true;
            }
            if let Some(code) = child.try_wait().map_err(io)? {
                break code;
            }
            match rx.recv_timeout(Duration::from_millis(75)) {
                Ok(line) => handle(line),
                Err(std::sync::mpsc::RecvTimeoutError::Timeout) => {}
                Err(std::sync::mpsc::RecvTimeoutError::Disconnected) => {
                    // An encoder usually closes the progress pipe just before exiting.
                    thread::sleep(Duration::from_millis(2));
                }
            }
        };
        let _ = reader.join();
        for line in rx {
            handle(line)
        }
        let err = errors.join().unwrap_or_default();
        check()?;
        if !status.success() {
            if live || kind == "url" {
                return Err("Offline".into());
            }
            if !err.is_empty() {
                self.send(
                    json!({"log":Regex::new(r"https?://\S+").unwrap().replace_all(&err,"[URL]")}),
                )
            }
            return Err(if err.contains("Sign in") {
                "SignIn"
            } else if err.contains("format is not available") {
                "Unavailable"
            } else if kind == "probe" {
                "BadMedia"
            } else {
                "Failed"
            }
            .into());
        }
        Ok(lines)
    }
    fn ff(&self, args: &[&str]) -> R<()> {
        self.command(
            1,
            &[
                &[
                    "-nostdin",
                    "-hide_banner",
                    "-v",
                    "error",
                    "-y",
                    "-progress",
                    "pipe:1",
                ][..],
                args,
            ]
            .concat(),
            "ff",
        )?;
        Ok(())
    }
    fn probe(&self, input: &str) -> R<Value> {
        let data=self.command(2,&["-v","error","-show_entries","format=duration:stream=codec_name,codec_type,width,height:stream_disposition=attached_pic","-of","json",input],"probe")?;
        serde_json::from_str(&data.join("\n")).map_err(|_| "BadMedia".into())
    }
    fn compress(&self, input: &str, mb: f64) -> R<String> {
        if !(1.0..=50000.).contains(&mb) {
            return Err("BadLimit".into());
        }
        let info = self.probe(input)?;
        let dur = info["format"]["duration"]
            .as_str()
            .and_then(|s| s.parse::<f64>().ok())
            .filter(|x| x.is_finite() && *x > 0.)
            .ok_or("BadMedia")?;
        let streams = info["streams"].as_array().ok_or("BadMedia")?;
        if !streams
            .iter()
            .any(|s| s["codec_type"] == "video" && s["disposition"]["attached_pic"] != 1)
        {
            return Err("BadMedia".into());
        }
        let limit = (mb * 1e6) as u64;
        let total = (mb * 7520. / dur).min(16000.) as i64;
        let audio = if !streams.iter().any(|s| s["codec_type"] == "audio") {
            0
        } else if total >= 800 {
            128
        } else if total >= 350 {
            80
        } else {
            48
        };
        let mut rate = total - audio;
        for attempt in 0..4 {
            if rate < 60 {
                break;
            }
            let side = match rate {
                4500.. => 1920,
                1800.. => 1280,
                850.. => 960,
                400.. => 640,
                180.. => 480,
                _ => 320,
            };
            let scale=format!("scale=w='min(iw,{side})':h='min(ih,{side})':force_original_aspect_ratio=decrease:force_divisible_by=2");
            let log = format!("stats{attempt}");
            let br = format!("{rate}k");
            let ab = format!("{audio}k");
            for pass in ["1", "2"] {
                self.send(json!({"pass":pass,"rate":rate,"duration":dur}));
                let mut a = vec![
                    "-i",
                    input,
                    "-map",
                    "0:V:0",
                    "-map_metadata",
                    "-1",
                    "-map_chapters",
                    "-1",
                    "-vf",
                    &scale,
                    "-pix_fmt",
                    "yuv420p",
                    "-c:v",
                    "libx264",
                    "-preset",
                    "fast",
                    "-b:v",
                    &br,
                    "-passlogfile",
                    &log,
                    "-pass",
                    pass,
                ];
                if pass == "1" {
                    a.extend(["-an", "-f", "null", "NUL"])
                } else {
                    if audio > 0 {
                        a.extend(["-map", "0:a:0", "-ac", "2", "-c:a", "aac", "-b:a", &ab])
                    }
                    a.extend(["-movflags", "+faststart", "compressed.mp4"])
                }
                self.ff(&a)?;
            }
            let size = self
                .dir
                .join("compressed.mp4")
                .metadata()
                .map_err(io)?
                .len();
            if size > 0 && size <= limit {
                self.send(json!({"size":size}));
                return Ok("compressed.mp4".into());
            }
            rate = (rate as f64 * 0.90 * limit as f64 / size as f64) as i64;
        }
        Err("TooSmall".into())
    }
    fn yt(&self, args: &[&str], kind: &str) -> R<Vec<String>> {
        let ff = self.tools[1].as_ref().ok_or("NeedTools")?.to_string_lossy();
        let mut a = vec![
            "--ignore-config",
            "--socket-timeout",
            "12",
            "--extractor-retries",
            "1",
            "--no-playlist",
            "--no-color",
            "--windows-filenames",
            "--encoding",
            "utf-8",
            "--ffmpeg-location",
            &ff,
        ];
        let runtime;
        if let Some(deno) = &self.tools[3] {
            runtime = format!("deno:{}", deno.display());
            a.extend(["--js-runtimes", &runtime])
        }
        if kind == "download" {
            a.extend(["--no-simulate","--progress","--newline","--progress-delta","0.3","--progress-template","download:PROG:%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s","--print","before_dl:TITLE:%(title).80S","--print","before_dl:SIZE:%(width)sx%(height)s","--print","after_move:FILE:%(filepath)s"])
        }
        a.extend_from_slice(args);
        self.command(0, &a, kind)
    }
    fn filename(&self, lines: &[String]) -> R<String> {
        let p = lines
            .iter()
            .rev()
            .find_map(|s| s.strip_prefix("FILE:"))
            .ok_or("MissingFile")?;
        let name = Path::new(p)
            .file_name()
            .and_then(|s| s.to_str())
            .ok_or("NoFile")?;
        if !self.dir.join(name).is_file() {
            return Err("NoFile".into());
        }
        Ok(name.to_string())
    }
    fn publish(&self, title: &str, files: Vec<(String, String)>) -> R<Vec<PathBuf>> {
        let folder = self.dir.parent().ok_or("InvalidFolder")?;
        for (file, _) in &files {
            if self.dir.join(file).metadata().map_err(io)?.len() == 0 {
                return Err("EmptyFile".into());
            }
        }
        let name = safe_title(title);
        for i in 1..10000 {
            check()?;
            let suffix = if i == 1 {
                String::new()
            } else {
                format!(" ({i})")
            };
            let paths: Vec<_> = files
                .iter()
                .map(|(_, e)| folder.join(format!("{name}{suffix}{e}")))
                .collect();
            if paths.iter().any(|p| p.exists()) {
                continue;
            }
            let mut made = 0;
            for ((file, _), target) in files.iter().zip(&paths) {
                let src = self.dir.join(file);
                let result = check().and_then(|_| {
                    if fs::hard_link(&src, target).is_ok() {
                        return Ok(());
                    }
                    let mut input = fs::File::open(&src).map_err(io)?;
                    let mut output = fs::File::create_new(target).map_err(io)?;
                    if let Err(e) = std::io::copy(&mut input, &mut output) {
                        drop(output);
                        let _ = fs::remove_file(target);
                        return Err(io(e));
                    }
                    Ok(())
                });
                if let Err(e) = result {
                    for p in &paths[..made] {
                        let _ = fs::remove_file(p);
                    }
                    return Err(e);
                }
                made += 1;
            }
            return Ok(paths);
        }
        Err("InvalidFolder".into())
    }
    fn multitrack(&self, r: &Request, url: &str, sort: &str) -> R<Vec<PathBuf>> {
        let cut = section(r)?;
        self.state("FetchingLanguages");
        let source = self.dir.join("source.info.json");
        if let Some(bytes) = cached(url) {
            fs::write(&source, bytes).map_err(io)?;
        } else {
            self.yt(
                &[
                    "--skip-download",
                    "--write-info-json",
                    "--no-clean-info-json",
                    "-o",
                    "source.%(ext)s",
                    "--",
                    url,
                ],
                "metadata",
            )?;
            remember(url, &source);
        }
        let data: Value =
            serde_json::from_slice(&fs::read(self.dir.join("source.info.json")).map_err(io)?)
                .map_err(|_| "NoLanguages")?;
        let all = tracks(&data);
        if all.is_empty() {
            return Err("NoLanguages".into());
        }
        self.send(json!({"tracks":all}));
        let ids = loop {
            check()?;
            if let Some(ids) = CHOICE.lock().unwrap().take() {
                break ids;
            }
            thread::sleep(Duration::from_millis(80))
        };
        let picked: Vec<_> = all
            .iter()
            .filter(|t| ids.iter().any(|s| t["id"] == *s))
            .collect();
        if picked.is_empty() {
            return Err("Canceled".into());
        }
        let video = r.mode == "video";
        let mut out = vec![];
        let mut args = vec!["-i".to_string()];
        let mut mappings = vec!["-map".to_string(), "0:v:0".to_string()];
        // Ask yt-dlp for every selected stream in one invocation.
        let mut selectors = Vec::new();
        if video {
            selectors.push("(bv/b)");
        }
        selectors.extend(picked.iter().map(|t| t["id"].as_str().unwrap()));
        let selection = selectors.join(",");
        let mut params = vec![
            "--load-info-json",
            "source.info.json",
            "-f",
            &selection,
            "-S",
            sort,
            "-o",
            "stream-%(format_id)s.%(ext)s",
        ];
        if let Some(range) = cut.as_deref() {
            params.extend(["--download-sections", range, "--force-keyframes-at-cuts"]);
        }
        let result = self.yt(&params, "download")?;
        let files: Vec<String> = result
            .iter()
            .filter(|s| s.starts_with("FILE:"))
            .map(|s| self.filename(std::slice::from_ref(s)))
            .collect::<R<_>>()?;
        if files.len() != selectors.len() {
            return Err("MissingFile".into());
        }
        if video {
            args.push(files[0].clone());
        }
        for (i, t) in picked.iter().enumerate() {
            let lang = t["lang"].as_str().unwrap();
            let id = t["id"].as_str().unwrap();
            let audio = files
                .iter()
                .find(|f| f.starts_with(&format!("stream-{id}.")))
                .ok_or("MissingFile")?
                .clone();
            if video {
                args.extend(["-i".into(), audio]);
                let iso = match lang.split('-').next().unwrap_or("") {
                    "en" => "eng",
                    "pt" => "por",
                    "es" => "spa",
                    "fr" => "fra",
                    "de" => "deu",
                    "it" => "ita",
                    "ja" => "jpn",
                    "zh" => "zho",
                    "ko" => "kor",
                    "hi" => "hin",
                    "ru" => "rus",
                    "ar" => "ara",
                    "nl" => "nld",
                    "tr" => "tur",
                    "pl" => "pol",
                    "id" => "ind",
                    "sv" => "swe",
                    "uk" => "ukr",
                    "vi" => "vie",
                    "th" => "tha",
                    "fa" => "fas",
                    "bn" => "ben",
                    "el" => "ell",
                    "he" => "heb",
                    "ur" => "urd",
                    l if l.len() == 3 => l,
                    _ => "und",
                };
                mappings.extend([
                    "-map".into(),
                    format!("{}:a:0", i + 1),
                    format!("-metadata:s:a:{i}"),
                    format!("language={iso}"),
                    format!("-metadata:s:a:{i}"),
                    format!("title={lang}"),
                    format!("-disposition:a:{i}"),
                    if i == 0 { "default" } else { "0" }.into(),
                ]);
            } else {
                let name = format!("{lang}.mp3");
                self.ff(&[
                    "-i",
                    &audio,
                    "-map",
                    "0:a:0",
                    "-c:a",
                    "libmp3lame",
                    "-b:a",
                    &format!("{}k", r.rate),
                    &name,
                ])?;
                out.push((name.clone(), format!(" - {name}")));
            }
        }
        if video {
            args.extend(mappings);
            args.extend(["-c".into(), "copy".into(), "multi.mkv".into()]);
            self.ff(&args.iter().map(String::as_str).collect::<Vec<_>>())?;
            out.push(("multi.mkv".into(), " - Multi.mkv".into()));
        }
        self.publish(data["title"].as_str().unwrap_or("YAYTD"), out)
    }
    fn separate(&self, input: &str, title: &str) -> R<Vec<PathBuf>> {
        self.state("Separating");
        let info = self.probe(input)?;
        let codec = info["streams"]
            .as_array()
            .and_then(|s| s.iter().find(|v| v["codec_type"] == "audio"))
            .and_then(|v| v["codec_name"].as_str())
            .ok_or("NoAudio")?;
        let ext = match codec {
            "aac" => "m4a",
            "opus" => "opus",
            "mp3" => "mp3",
            _ => "mka",
        };
        let audio = format!("audio.{ext}");
        self.ff(&[
            "-i",
            input,
            "-map",
            "0:V:0",
            "-an",
            "-c:v",
            "copy",
            "video.mkv",
            "-map",
            "0:a:0",
            "-vn",
            "-c:a",
            "copy",
            &audio,
        ])?;
        self.publish(
            title,
            vec![
                ("video.mkv".into(), " - Video.mkv".into()),
                (audio, format!(" - Audio.{ext}")),
            ],
        )
    }
    fn record(&self, url: &str, sort: &str) -> R<String> {
        let urls = self.yt(&["-f", "b", "-S", sort, "-g", "--", url], "url")?;
        let stream = urls
            .iter()
            .find(|s| s.starts_with("https://"))
            .ok_or("Offline")?;
        self.send(json!({"live":true}));
        let result = self.command(
            1,
            &[
                "-v",
                "error",
                "-progress",
                "pipe:1",
                "-i",
                stream,
                "-map",
                "0:v:0",
                "-map",
                "0:a:0?",
                "-c",
                "copy",
                "capture.mkv",
            ],
            "live",
        );
        self.send(json!({"live":false}));
        check()?;
        if result.is_err()
            && self
                .dir
                .join("capture.mkv")
                .metadata()
                .map(|m| m.len() > 4096)
                .unwrap_or(false)
        {
            self.state("Offline")
        } else {
            result?;
        }
        Ok("capture.mkv".into())
    }
    fn process(&self, r: Request, url: &str, kind: &str) -> R<Vec<PathBuf>> {
        let compress = r.mode == "compress";
        let sort = if r.quality == 0 || compress {
            "res,fps".into()
        } else {
            format!("res:{},fps", r.quality)
        };
        if r.multi && kind == "YouTube" && !compress && r.mode != "split" {
            return self.multitrack(&r, url, &sort);
        }
        let (title, file) = if let Some(p) = r.local {
            if !compress || !p.is_file() || !p.is_absolute() {
                return Err("BadMedia".into());
            }
            (
                p.file_stem()
                    .unwrap_or_default()
                    .to_string_lossy()
                    .into_owned(),
                p.to_string_lossy().into_owned(),
            )
        } else if kind == "Lives" {
            if compress {
                return Err("LiveFirst".into());
            }
            (
                url.rsplit('/').next().unwrap_or("Twitch").to_owned(),
                self.record(url, &sort)?,
            )
        } else {
            let mut a = vec!["-o", "media.%(ext)s"];
            let cut = section(&r)?;
            if let Some(range) = cut.as_deref() {
                a.extend(["--download-sections", range, "--force-keyframes-at-cuts"]);
            }
            let ext = if r.container == "mp4" && !compress && r.mode == "video" {
                "mp4"
            } else {
                "mkv"
            };
            let sort = if ext == "mp4" {
                format!("{sort},vext:mp4,aext:m4a")
            } else {
                sort
            };
            let bitrate = format!("{}K", r.rate);
            if r.mode == "audio" {
                a.extend(["-f", "ba/b", "-x", "--audio-format"]);
                if r.container == "m4a" {
                    a.extend(["m4a", "-S", "aext:m4a"])
                } else {
                    a.extend(["mp3", "--audio-quality", &bitrate])
                }
            } else {
                a.extend([
                    "-S",
                    &sort,
                    "-f",
                    "bv*+ba/b",
                    "--merge-output-format",
                    ext,
                    "--remux-video",
                    ext,
                ]);
            }
            let source = self.dir.join("source.info.json");
            let hit = cached(url);
            if let Some(bytes) = &hit {
                fs::write(&source, bytes).map_err(io)?;
                a.extend(["--load-info-json", "source.info.json"]);
            } else {
                a.extend([
                    "--write-info-json",
                    "-o",
                    "infojson:source.%(ext)s",
                    "--",
                    url,
                ]);
            }
            let lines = self.yt(&a, "download")?;
            if hit.is_none() {
                remember(url, &source);
            }
            let title = lines
                .iter()
                .find_map(|l| l.strip_prefix("TITLE:"))
                .unwrap_or("YAYTD")
                .to_string();
            (title, self.filename(&lines)?)
        };
        if compress {
            let name = self.compress(&file, r.limit)?;
            return self.publish(&title, vec![(name, " - Compressed.mp4".into())]);
        }
        if r.mode == "split" {
            return self.separate(&file, &title);
        }
        let mut result = file;
        if kind == "Lives" {
            if r.mode == "audio" {
                if r.container == "m4a" {
                    self.ff(&[
                        "-i",
                        &result,
                        "-vn",
                        "-c:a",
                        "aac",
                        "-b:a",
                        "192k",
                        "audio.m4a",
                    ])?;
                    result = "audio.m4a".into()
                } else {
                    self.ff(&[
                        "-i",
                        &result,
                        "-vn",
                        "-c:a",
                        "libmp3lame",
                        "-b:a",
                        &format!("{}k", r.rate),
                        "audio.mp3",
                    ])?;
                    result = "audio.mp3".into()
                }
            } else if r.container == "mp4" {
                self.ff(&["-i", &result, "-c", "copy", "live.mp4"])?;
                result = "live.mp4".into()
            }
        }
        let extension = Path::new(&result)
            .extension()
            .and_then(|s| s.to_str())
            .ok_or("MissingFile")?;
        if !["mp4", "mkv", "mp3", "m4a"].contains(&extension) {
            return Err("MissingFile".into());
        }
        self.publish(&title, vec![(result.clone(), format!(".{extension}"))])
    }
}
pub fn execute(app: Option<AppHandle>, r: Request) -> R<Vec<PathBuf>> {
    if r.mode == "compress" && !(1.0..=50000.0).contains(&r.limit) {
        return Err("BadLimit".into());
    }
    if !r.folder.is_absolute() || r.folder.is_file() {
        return Err("InvalidFolder".into());
    }
    let (url, kind) = if r.local.is_some() {
        (String::new(), "Local")
    } else {
        normalize(&r.url).ok_or("InvalidLink")?
    };
    let mut folder = r.folder.clone();
    if r.mode == "compress" {
        folder.push("Compressed")
    } else if kind == "YouTube" {
        folder.push(kind)
    } else {
        folder.push("Twitch");
        folder.push(kind)
    }
    let tools = tools();
    if tools[1].is_none() || tools[2].is_none() || (tools[0].is_none() && r.local.is_none()) {
        return Err("NeedTools".into());
    }
    fs::create_dir_all(&folder).map_err(io)?;
    let dir = folder.join(format!(
        ".yaytd-{}",
        SystemTime::now()
            .duration_since(UNIX_EPOCH)
            .unwrap()
            .as_nanos()
    ));
    fs::create_dir(&dir).map_err(io)?;
    let result = Job { app, dir, tools }.process(r, &url, kind);
    if matches!(&result, Err(e) if e!="Canceled") {
        *LAST.lock().unwrap() = None;
    }
    result
}
#[cfg(test)]
#[path = "tests.rs"]
mod tests;
