#![windows_subsystem = "windows"]
mod media;
use serde_json::{json, Value};
use std::{
    env, fs,
    io::Write,
    os::windows::process::CommandExt,
    path::{Path, PathBuf},
    process::Command,
    sync::{
        atomic::{AtomicBool, Ordering},
        Mutex,
    },
};
use tauri::{AppHandle, Emitter, Manager, Window};
type R<T> = Result<T, String>;
const VERSION: &str = "0.3b";
const REPO: &str = "https://github.com/tulipzinha/YAYTD/releases";
const TOOLS: [&str; 4] = ["yt-dlp", "ffmpeg", "ffprobe", "deno"];
const HIDDEN: u32 = 0x08000000;
fn root() -> PathBuf {
    env::current_exe().unwrap().parent().unwrap().to_owned()
}

const FAST_DIR: &str = "tools/ytdlp-fast-2026.12.12";
const FAST_SHA: &str = "838224680e56894d2873fad6441c29a6f52641d96f7ecfd03dd3c799be53a9d7";
fn fast_valid(folder: &Path) -> bool {
    folder.join("yt-dlp.exe").is_file() && folder.join("_internal").is_dir()
}
fn verified(bytes: &[u8]) -> bool {
    use sha2::{Digest, Sha256};
    Sha256::digest(bytes)
        .iter()
        .map(|b| format!("{b:02x}"))
        .collect::<String>()
        == FAST_SHA
}
fn activate(base: &Path, enable: bool) -> R<()> {
    let dest = base.join(FAST_DIR);
    let marker = dest.join("enabled");
    let fail = |_: std::io::Error| "FastError".to_string();
    if !enable {
        return fs::remove_file(marker).map_err(fail);
    }
    if !fast_valid(&dest) {
        if dest.exists() {
            return Err("FastError".into());
        }
        let parent = dest.parent().unwrap();
        fs::create_dir_all(parent).map_err(fail)?;
        let temp = parent.join(format!(
            ".fast-{}-{}",
            std::process::id(),
            std::time::SystemTime::now()
                .duration_since(std::time::UNIX_EPOCH)
                .unwrap()
                .as_nanos()
        ));
        fs::create_dir(&temp).map_err(fail)?;
        let result = (|| -> R<()> {
            let zip = temp.join("download.zip");
            let status = hidden(sys("curl.exe"))
                .args([
                    "-q",
                    "-fsSL",
                    "--proto",
                    "=https",
                    "--max-time",
                    "120",
                    "--max-filesize",
                    "30000000",
                    "-o",
                ])
                .arg(&zip)
                .arg("https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp_win.zip")
                .status()
                .map_err(fail)?;
            if !status.success() || !verified(&fs::read(&zip).map_err(fail)?) {
                return Err("FastError".into());
            }
            let extracted = hidden(sys("tar.exe"))
                .arg("-xf")
                .arg(&zip)
                .arg("-C")
                .arg(&temp)
                .status()
                .map_err(fail)?;
            if !extracted.success() || !fast_valid(&temp) {
                return Err("FastError".into());
            }
            fs::remove_file(zip).map_err(fail)?;
            fs::rename(&temp, &dest).map_err(fail)
        })();
        if result.is_err() {
            let _ = fs::remove_dir_all(&temp);
        }
        result?;
    }
    fs::write(marker, b"1").map_err(fail)
}
#[tauri::command]
async fn fast(enable: bool) -> R<()> {
    tauri::async_runtime::spawn_blocking(move || activate(&root(), enable))
        .await
        .map_err(|_| "FastError".to_string())?
}
fn locate(tool: &str) -> Option<PathBuf> {
    if tool == "yt-dlp" {
        let folder = root().join(FAST_DIR);
        if folder.join("enabled").is_file() && fast_valid(&folder) {
            return Some(folder.join("yt-dlp.exe"));
        }
    }
    let exe = format!("{tool}.exe");
    let local = PathBuf::from(env::var_os("LOCALAPPDATA")?).join(r"Microsoft\WinGet\Links");
    let deno = PathBuf::from(env::var_os("USERPROFILE")?).join(r".deno\bin");
    [root().join("tools"), root(), local, deno]
        .into_iter()
        .chain(env::split_paths(&env::var_os("PATH").unwrap_or_default()))
        .filter(|d| d.is_absolute())
        .map(|d| d.join(&exe))
        .find(|p| p.is_file())
}
fn sys(name: &str) -> PathBuf {
    PathBuf::from(env::var_os("SystemRoot").unwrap())
        .join("System32")
        .join(name)
}
fn hidden(exe: impl AsRef<Path>) -> Command {
    let mut c = Command::new(exe.as_ref());
    c.creation_flags(HIDDEN);
    c
}
#[tauri::command]
fn tools() -> Vec<Option<PathBuf>> {
    TOOLS.map(locate).to_vec()
}
fn ini() -> PathBuf {
    root().join("settings.ini")
}
fn prefs() -> Value {
    let mut p = json!({"Language":"auto","Theme":"SystemTheme","Animations":"MotionAuto","DownloadFolder":""});
    for line in fs::read_to_string(ini()).unwrap_or_default().lines() {
        if let Some((k, v)) = line.split_once('=') {
            if p.get(k.trim()).is_some() {
                p[k.trim()] = json!(v.trim());
            }
        }
    }
    let folder = p["DownloadFolder"].as_str().unwrap_or("");
    if !folder.is_empty() {
        p["DownloadFolder"] = json!(root().join(folder));
    }
    p
}
#[tauri::command]
fn save(p: Value) -> R<()> {
    let mut out = String::from("\u{feff}[YAYTD]\r\n");
    for k in ["Language", "Theme", "Animations", "DownloadFolder"] {
        let v = p[k].as_str().ok_or("IniError")?;
        if v.contains(['\n', '\r', '\0']) {
            return Err("IniError".into());
        }
        let mut value = v.to_owned();
        if k == "DownloadFolder" && !v.is_empty() {
            let path = Path::new(v);
            if !path.is_absolute() || path.is_file() {
                return Err("InvalidFolder".into());
            }
            if let Ok(rel) = path.strip_prefix(root()) {
                value = format!(".\\{}", rel.display());
            }
        }
        out.push_str(&format!("{k}={value}\r\n"));
    }
    let tmp = ini().with_extension(format!("{}.tmp", std::process::id()));
    fs::write(&tmp, out)
        .and_then(|_| fs::rename(&tmp, ini()))
        .map_err(|_| "IniError".into())
}
type StartupTools = std::sync::OnceLock<Vec<Option<PathBuf>>>;
static STARTUP_TOOLS: StartupTools = StartupTools::new();
#[tauri::command]
fn init(app: AppHandle) -> R<Value> {
    let p = prefs();
    // Use the Windows display language rather than the regional date/number format.
    #[link(name = "kernel32")]
    extern "system" {
        fn GetUserDefaultUILanguage() -> u16;
    }
    // SAFETY: no arguments, pointers or ownership transfer.
    let language = match unsafe { GetUserDefaultUILanguage() } & 0x3ff {
        0x16 => "pt",
        0x0a => "es",
        _ => "en",
    };
    let err = !ini().exists() && save(p.clone()).is_err();
    let folder = app
        .path()
        .document_dir()
        .map_err(|_| "InvalidFolder")?
        .join("YAYTD");
    Ok(
        json!({"language":language,"prefs":p,"folder":folder,"tools":STARTUP_TOOLS.get_or_init(tools),"version":VERSION,"error":err}),
    )
}
#[tauri::command]
fn frame(win: Window, action: String) {
    match action.as_str() {
        "ready" => {
            if let Ok(Some(m)) = win.current_monitor() {
                let area = m.work_area().size;
                let scale = m.scale_factor();
                let w = 770.0f64.min(area.width as f64 / scale);
                let h = 794.0f64.min(area.height as f64 / scale);
                if w < 770. || h < 794. {
                    let _ = win.set_size(tauri::LogicalSize::new(w, h));
                    let _ = win.center();
                }
            }
            let _ = win.show();
            let _ = win.set_focus();
        }
        "drag" => {
            let _ = win.start_dragging();
        }
        "min" => {
            let _ = win.minimize();
        }
        "close" => {
            let _ = win.destroy();
        }
        _ => {}
    }
}
#[tauri::command]
async fn pick(folder: bool) -> Option<PathBuf> {
    tauri::async_runtime::spawn_blocking(move || {
        let d = rfd::FileDialog::new();
        if folder {
            d.pick_folder()
        } else {
            d.add_filter(
                "Video",
                &[
                    "mp4", "webm", "mkv", "mov", "avi", "m4v", "ts", "flv", "wmv", "mpeg", "mpg",
                    "mts", "m2ts", "ogv",
                ],
            )
            .add_filter("All", &["*"])
            .pick_file()
        }
    })
    .await
    .ok()
    .flatten()
}
#[tauri::command]
fn open(target: String, folder: bool) -> R<()> {
    if folder {
        let p = Path::new(&target);
        if !p.is_absolute() || target.contains('"') {
            return Err("InvalidFolder".into());
        }
        fs::create_dir_all(p).map_err(|_| "InvalidFolder")?;
    } else if ![
        REPO,
        "https://github.com/yt-dlp/yt-dlp/releases/latest",
        "https://www.gyan.dev/ffmpeg/builds/",
        "https://ffmpeg.org/ffprobe.html",
        "https://deno.com/",
        "https://x.com/tulipzinha",
        "https://pixgg.com/tuli",
        "https://instagram.com/tulipzinhaa",
        "https://discord.gg/JnJE3UCqKB",
        "https://policies.google.com/terms",
        "https://www.youtube.com/static?template=terms",
        "https://support.google.com/youtube/answer/9783148",
        "https://apps.microsoft.com/detail/9NBLGGH4NNS1",
    ]
    .contains(&target.as_str())
        && media::normalize(&target).is_none()
    {
        return Err("InvalidLink".into());
    }
    let arg = if folder {
        target
    } else {
        media::normalize(&target).map(|x| x.0).unwrap_or(target)
    };
    Command::new(PathBuf::from(env::var_os("SystemRoot").unwrap()).join("explorer.exe"))
        .arg(arg)
        .spawn()
        .map(|_| ())
        .map_err(|e| e.to_string())
}
#[tauri::command]
async fn install() -> R<()> {
    tauri::async_runtime::spawn_blocking(|| {
        let winget = PathBuf::from(env::var_os("LOCALAPPDATA").ok_or("NoWinget")?)
            .join(r"Microsoft\WindowsApps\winget.exe");
        if !winget.exists() {
            return Err("NoWinget".to_owned());
        }
        let mut ok = true;
        for pkg in ["yt-dlp.yt-dlp", "Gyan.FFmpeg", "DenoLand.Deno"] {
            let result = Command::new(&winget)
                .args(["install", "-e", "--id", pkg])
                .creation_flags(0x10)
                .status()
                .map_err(|e| e.to_string())?;
            ok &= result.success();
        }
        if !ok && tools()[..3].contains(&None) {
            return Err("NeedTools".into());
        }
        Ok(())
    })
    .await
    .map_err(|e| e.to_string())?
}
fn version(tag: &str) -> Option<[u32; 4]> {
    let v = tag
        .trim_start_matches(['v', 'V'])
        .split(['-', '+'])
        .next()?
        .trim_end_matches(['b', 'B']);
    let mut out = [0; 4];
    if !v.contains('.') {
        return None;
    }
    for (i, x) in v.split('.').enumerate() {
        *out.get_mut(i)? = x.parse().ok()?
    }
    Some(out)
}
#[tauri::command]
async fn update() -> R<String> {
    tauri::async_runtime::spawn_blocking(|| {
        let bytes = hidden(sys("curl.exe"))
            .args([
                "-fsS",
                "--max-time",
                "12",
                "-A",
                "YAYTD/0.3b",
                "https://api.github.com/repos/tulipzinha/YAYTD/releases?per_page=100",
            ])
            .output()
            .map_err(|_| "UpdateFail")?;
        if !bytes.status.success() {
            return Err("UpdateFail".into());
        }
        newer(&bytes.stdout)
    })
    .await
    .map_err(|e| e.to_string())?
}
static BUSY: AtomicBool = AtomicBool::new(false);
static CANCEL: AtomicBool = AtomicBool::new(false);
static STOP: AtomicBool = AtomicBool::new(false);
static CHOICE: Mutex<Option<Vec<String>>> = Mutex::new(None);
#[tauri::command]
fn control(action: String, ids: Vec<String>) {
    match action.as_str() {
        "cancel" => CANCEL.store(true, Ordering::SeqCst),
        "finish" => STOP.store(true, Ordering::SeqCst),
        "tracks" => *CHOICE.lock().unwrap() = Some(ids),
        _ => {}
    }
}
#[tauri::command]
async fn run(app: AppHandle, req: media::Request) -> R<Vec<PathBuf>> {
    if BUSY.swap(true, Ordering::SeqCst) {
        return Err("InProgress".into());
    }
    CANCEL.store(false, Ordering::SeqCst);
    STOP.store(false, Ordering::SeqCst);
    *CHOICE.lock().unwrap() = None;
    let result = tauri::async_runtime::spawn_blocking(move || media::execute(Some(app), req)).await;
    BUSY.store(false, Ordering::SeqCst);
    result.map_err(|e| e.to_string())?
}
fn main() {
    // Overlap filesystem checks with WebView2 startup. Manual refresh always rescans.
    std::thread::spawn(|| STARTUP_TOOLS.get_or_init(tools));
    tauri::Builder::default()
        .on_window_event(|w, e| match e {
            tauri::WindowEvent::CloseRequested { api, .. } if BUSY.load(Ordering::SeqCst) => {
                api.prevent_close();
                let _ = w.emit("close-request", ());
            }
            tauri::WindowEvent::DragDrop(tauri::DragDropEvent::Drop { paths, .. }) => {
                let _ = w.emit("drop-files", paths);
            }
            _ => {}
        })
        .invoke_handler(tauri::generate_handler![
            init, tools, save, frame, open, pick, install, fast, update, run, control
        ])
        .run(tauri::generate_context!())
        .expect("YAYTD");
}

fn newer(bytes: &[u8]) -> R<String> {
    let data: Vec<Value> = serde_json::from_slice(bytes).map_err(|_| "UpdateFail")?;
    let latest = data
        .iter()
        .filter(|v| v["draft"] != true)
        .filter_map(|v| {
            let tag = v["tag_name"].as_str()?;
            Some((
                version(tag).or_else(|| {
                    version(
                        v["name"]
                            .as_str()?
                            .split_whitespace()
                            .find(|s| version(s).is_some())?,
                    )
                })?,
                tag,
            ))
        })
        .filter(|(v, _)| *v > version(VERSION).unwrap())
        .max();
    Ok(latest.map(|(_, s)| s.to_string()).unwrap_or_default())
}
