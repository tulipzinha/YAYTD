use super::*;
#[test]
fn links() {
    for (s, k) in [
        ("youtu.be/abcd12efghi", "YouTube"),
        (
            "https://music.youtube.com/watch?v=abcd12efghi&list=23",
            "YouTube",
        ),
        ("youtube.com/shorts/abc01234567", "YouTube"),
        ("www.youtube.com/live/abc01234567", "YouTube"),
        ("m.twitch.tv/videos/123?t=1s", "VODs"),
        ("clips.twitch.tv/embed?clip=My-Clip", "Clips"),
        ("clips.twitch.tv/Slug_1", "Clips"),
        ("www.twitch.tv/example/clip/Slug?x=3", "Clips"),
        ("twitch.tv/some_channel", "Lives"),
    ] {
        assert_eq!(normalize(s).unwrap().1, k)
    }
    for s in [
        "",
        "https://twitch.tv.evil.com/a",
        "https://someone@twitch.tv/a",
        "file:///video.mp4",
        "twitch.tv/directory",
        "youtube.com/watch?v=abc",
        "clips.twitch.tv/a/b",
        "https://twitch.tv/videos/xx",
        "twitch.tv:123/a",
    ] {
        assert!(normalize(s).is_none(), "{s}")
    }
}
#[test]
fn times() {
    let mut r = Request {
        start: "00:22:00".into(),
        end: "00:55:00".into(),
        ..Default::default()
    };
    assert_eq!(section(&r).unwrap().as_deref(), Some("*1320-3300"));
    r.end = "21:00".into();
    assert!(section(&r).is_err());
    r.start.clear();
    assert_eq!(section(&r).unwrap().as_deref(), Some("*0-1260"));
    r.end.clear();
    assert!(section(&r).unwrap().is_none());
    assert_eq!(seconds("12:10:30"), Ok(43830));
    assert_eq!(seconds("00:31"), Ok(31));
    for s in ["20", "-1:00", "60:00", "00:00:60", "10:00;"] {
        assert!(seconds(s).is_err())
    }
}
#[test]
fn filenames() {
    assert_eq!(safe_title("CON"), "_CON");
    assert_eq!(safe_title("../a*b."), "_a_b");
    assert_eq!(safe_title(".."), "YAYTD")
}
#[test]
fn releases() {
    assert_eq!(version("v0.2-beta"), version("0.2b"));
    assert!(version("0.3b") > version("0.2b"));
    assert_eq!(version("v0.3.0-beta.1"), version(VERSION));
    assert!(version("v1.0") > version(VERSION));
    assert!(version("rust-rewrite").is_none());
}
#[test]
fn dubs() {
    let item = |id: &str, lang: &str, note: &str| json!({"language":lang,"format_id":id,"format_note":note,"vcodec":"none","acodec":"aac"});
    let got = tracks(
        &json!({"formats":[item("en1","en","English original"),item("en2","en","English"),item("es1","es","Español"),item("fr","fr","auto-dubbed"),item("fr2","fr","French"),item("desc","pt-desc","Português"),item("??","de","Deutsch"),item("ai","it","AI"),item("xx","nl","audio description")]}),
    );
    assert_eq!(got.len(), 2);
    assert_eq!(got[0]["id"], "en1");
    assert_eq!(got[1]["lang"], "es");
}
fn test_job() -> Job {
    let dir = std::env::temp_dir().join(format!(
        "yaytd-tests-{}-{}",
        std::process::id(),
        SystemTime::now()
            .duration_since(UNIX_EPOCH)
            .unwrap()
            .as_nanos()
    ));
    fs::create_dir_all(&dir).unwrap();
    Job {
        dir,
        app: None,
        tools: tools(),
    }
}
#[test]
fn keep_existing() {
    let parent = test_job();
    let stage = parent.dir.join("stage");
    fs::create_dir(&stage).unwrap();
    let j = Job {
        dir: stage,
        app: None,
        tools: tools(),
    };
    fs::write(parent.dir.join("movie.mp4"), b"first").unwrap();
    fs::write(j.dir.join("temp"), b"second").unwrap();
    let result = j
        .publish("movie", vec![("temp".into(), ".mp4".into())])
        .unwrap();
    assert_eq!(result[0], parent.dir.join("movie (2).mp4"));
    assert_eq!(fs::read(parent.dir.join("movie.mp4")).unwrap(), b"first");
}
#[test]
#[ignore = "requires ffmpeg and ffprobe"]
fn media_pipeline() {
    let j = test_job();
    j.ff(&[
        "-f",
        "lavfi",
        "-i",
        "testsrc2=size=640x360:rate=30",
        "-f",
        "lavfi",
        "-i",
        "sine=frequency=550",
        "-t",
        "9",
        "-c:v",
        "libx264",
        "-preset",
        "ultrafast",
        "-c:a",
        "aac",
        "café sample.mp4",
    ])
    .unwrap();
    let file = j.dir.join("café sample.mp4");
    let req = Request {
        folder: j.dir.clone(),
        mode: "compress".into(),
        local: Some(file.clone()),
        limit: 1.,
        ..Default::default()
    };
    let original = fs::read(&file).unwrap();
    let r = execute(None, req.clone()).unwrap();
    assert!(r[0].metadata().unwrap().len() <= 1000000);
    assert_eq!(fs::read(&file).unwrap(), original);
    let info = j.probe(r[0].to_str().unwrap()).unwrap();
    assert_eq!(info["streams"][0]["codec_name"], "h264");
    assert_eq!(info["streams"][1]["codec_name"], "aac");
    let duration = info["format"]["duration"]
        .as_str()
        .unwrap()
        .parse::<f64>()
        .unwrap();
    assert!((duration - 9.).abs() < 0.15);
    let stage = j.dir.join("split");
    fs::create_dir(&stage).unwrap();
    let split = Job {
        dir: stage,
        app: None,
        tools: tools(),
    };
    let files = split.separate(file.to_str().unwrap(), "sample").unwrap();
    assert_eq!(files.len(), 2);
    assert_eq!(
        j.probe(files[0].to_str().unwrap()).unwrap()["streams"]
            .as_array()
            .unwrap()
            .len(),
        1
    );
    assert_eq!(
        j.probe(files[1].to_str().unwrap()).unwrap()["streams"][0]["codec_type"],
        "audio"
    );
    j.ff(&["-i", "café sample.mp4", "-an", "-c", "copy", "silent.mp4"])
        .unwrap();
    let f = j.compress("silent.mp4", 1.).unwrap();
    assert_eq!(j.probe(&f).unwrap()["streams"].as_array().unwrap().len(), 1);
    assert_eq!(j.compress("silent.mp4", 0.), Err("BadLimit".into()));
    assert!(j.separate("silent.mp4", "noaudio").is_err());
    assert_eq!(
        execute(
            None,
            Request {
                local: None,
                url: "twitch.tv/channel".into(),
                ..req
            }
        ),
        Err("LiveFirst".into())
    );
}
#[test]
#[ignore = "requires ffmpeg, serial test"]
fn save_and_cancel() {
    let j = test_job();
    let trigger = thread::spawn(|| {
        thread::sleep(Duration::from_secs(3));
        STOP.store(true, Ordering::SeqCst);
    });
    j.command(
        1,
        &[
            "-v",
            "error",
            "-progress",
            "pipe:1",
            "-re",
            "-f",
            "lavfi",
            "-i",
            "testsrc2=size=320x240:rate=25",
            "-t",
            "15",
            "-c:v",
            "libx264",
            "-preset",
            "ultrafast",
            "live.mkv",
        ],
        "live",
    )
    .unwrap();
    trigger.join().unwrap();
    STOP.store(false, Ordering::SeqCst);
    let d = j.probe("live.mkv").unwrap()["format"]["duration"]
        .as_str()
        .unwrap()
        .parse::<f64>()
        .unwrap();
    assert!(d > 0. && d < 12.);
    let trigger = thread::spawn(|| {
        thread::sleep(Duration::from_millis(900));
        CANCEL.store(true, Ordering::SeqCst);
    });
    let result = j.ff(&[
        "-re", "-f", "lavfi", "-i", "color", "-t", "12", "-f", "null", "NUL",
    ]);
    trigger.join().unwrap();
    CANCEL.store(false, Ordering::SeqCst);
    assert_eq!(result, Err("Canceled".into()));
}
#[test]
#[ignore = "local extraction fixture requires yt-dlp and ffmpeg"]
fn offline_download() {
    loopback(false);
}
#[test]
#[ignore = "real yt-dlp and ffmpeg, synthetic tracks"]
fn offline_tracks() {
    loopback(true);
}
fn loopback(multi: bool) {
    let j = test_job();
    j.ff(&[
        "-f",
        "lavfi",
        "-i",
        "testsrc2=size=640x360:rate=30",
        "-f",
        "lavfi",
        "-i",
        "sine=frequency=550",
        "-t",
        "6",
        "-c:v",
        "libx264",
        "-c:a",
        "aac",
        "fixture.mp4",
    ])
    .unwrap();
    // A loopback server exercises yt-dlp's actual HTTP range path without an external service.
    use std::net::TcpListener;
    let server = TcpListener::bind("127.0.0.1:0").unwrap();
    let url = format!("http://{}/fixture.mp4", server.local_addr().unwrap());
    let bytes = fs::read(j.dir.join("fixture.mp4")).unwrap();
    server.set_nonblocking(true).unwrap();
    let (done, quit) = std::sync::mpsc::channel::<()>();
    let worker = thread::spawn(move || {
        while matches!(quit.try_recv(), Err(std::sync::mpsc::TryRecvError::Empty)) {
            let Ok((mut sock, _)) = server.accept() else {
                thread::sleep(Duration::from_millis(10));
                continue;
            };
            sock.set_read_timeout(Some(Duration::from_secs(3))).unwrap();
            sock.set_write_timeout(Some(Duration::from_secs(5)))
                .unwrap();
            let mut from = None;
            for line in BufReader::new(&sock).lines().map_while(Result::ok) {
                if line.is_empty() {
                    break;
                }
                if let Some(s) = line.to_lowercase().strip_prefix("range: bytes=") {
                    from = s.split('-').next().and_then(|x| x.parse::<usize>().ok())
                }
            }
            let start = from.unwrap_or(0).min(bytes.len());
            let status = if from.is_some() {
                format!(
                    "206 Partial Content\r\nContent-Range: bytes {start}-{}/{}",
                    bytes.len() - 1,
                    bytes.len()
                )
            } else {
                "200 OK".into()
            };
            let _=write!(sock,"HTTP/1.1 {status}\r\nContent-Type: video/mp4\r\nAccept-Ranges: bytes\r\nContent-Length: {}\r\nConnection: close\r\n\r\n",bytes.len()-start);
            let _ = sock.write_all(&bytes[start..]);
        }
    });

    if multi {
        let data = json!({"id":"test","title":"Synthetic tracks","extractor":"generic","extractor_key":"Generic","duration":6,"formats":[
            {"format_id":"360","url":url,"width":640,"height":360,"vcodec":"avc1","acodec":"aac","ext":"mp4"},
            {"format_id":"140-en","url":format!("{url}?en"),"language":"en","format_note":"original","vcodec":"none","acodec":"aac","ext":"mp4"},
            {"format_id":"140-pt","url":format!("{url}?pt"),"language":"pt","format_note":"dubbed","vcodec":"none","acodec":"aac","ext":"mp4"}]});
        let source = j.dir.join("source.info.json");
        fs::write(&source, data.to_string()).unwrap();
        remember("test", &source);
        *CHOICE.lock().unwrap() = Some(vec!["140-en".into(), "140-pt".into()]);
        let output = j
            .multitrack(
                &Request {
                    mode: "video".into(),
                    start: "00:01".into(),
                    end: "00:04".into(),
                    ..Default::default()
                },
                "test",
                "res,fps",
            )
            .unwrap();
        done.send(()).unwrap();
        worker.join().unwrap();
        let raw = j
            .command(
                2,
                &[
                    "-v",
                    "error",
                    "-show_streams",
                    "-of",
                    "json",
                    output[0].to_str().unwrap(),
                ],
                "probe",
            )
            .unwrap();
        let info: Value = serde_json::from_str(&raw.join("\n")).unwrap();
        let langs: Vec<_> = info["streams"]
            .as_array()
            .unwrap()
            .iter()
            .filter(|s| s["codec_type"] == "audio")
            .map(|s| s["tags"]["language"].as_str().unwrap())
            .collect();
        assert_eq!(langs, ["eng", "por"]);
        let probe = j.probe(output[0].to_str().unwrap()).unwrap();
        let duration = probe["format"]["duration"]
            .as_str()
            .unwrap()
            .parse::<f64>()
            .unwrap();
        assert!((duration - 3.).abs() < 0.3);
        fs::remove_file(&output[0]).unwrap();
        return;
    }
    let data = json!({"id":"test","title":"Synthetic video","extractor":"generic","extractor_key":"Generic","duration":6,"formats":[{"format_id":"360","url":url.as_str(),"width":640,"height":360,"vcodec":"avc1","acodec":"aac","ext":"mp4"}]});
    fs::write(j.dir.join("source.info.json"), data.to_string()).unwrap();
    let lines = j
        .yt(
            &[
                "--load-info-json",
                "source.info.json",
                "--download-sections",
                "*1-4",
                "--force-keyframes-at-cuts",
                "-f",
                "bv*+ba/b",
                "-o",
                "cut.%(ext)s",
            ],
            "download",
        )
        .unwrap();
    done.send(()).unwrap();
    worker.join().unwrap();
    let cut = j.filename(&lines).unwrap();
    let info = j.probe(&cut).unwrap();
    let d = info["format"]["duration"]
        .as_str()
        .unwrap()
        .parse::<f64>()
        .unwrap();
    assert!((d - 3.).abs() < 0.2);
    let compressed = j.compress(&cut, 1.).unwrap();
    assert!(j.dir.join(compressed).metadata().unwrap().len() <= 1000000);
}
#[test]
#[ignore = "manual measurement, requires YAYTD_SAMPLE"]
fn compression_benchmark() {
    let Some(file) = env::var_os("YAYTD_SAMPLE") else {
        return;
    };
    let j = test_job();
    let req = Request {
        mode: "compress".into(),
        folder: j.dir.clone(),
        local: Some(PathBuf::from(file)),
        limit: 1.0,
        ..Default::default()
    };
    let timer = std::time::Instant::now();
    let output = execute(None, req).unwrap();
    let elapsed = timer.elapsed().as_millis();
    let bytes = output[0].metadata().unwrap().len();
    assert!(bytes > 0 && bytes <= 1_000_000);
    println!(
        "rust,{},{},{}",
        env::var("YAYTD_TRIAL").unwrap_or_default(),
        elapsed,
        bytes
    );
}

#[test]
fn cached_formats() {
    let j = test_job();
    let p = j.dir.join("source.info.json");
    let sample = br#"{"formats":[{"format_id":"1"}]}"#;
    fs::write(&p, sample).unwrap();
    remember("a", &p);
    assert_eq!(cached("a").unwrap(), sample);
    assert!(cached("b").is_none());
    fs::write(&p, br#"{"is_live":true,"formats":[{}]}"#).unwrap();
    remember("b", &p);
    assert!(cached("b").is_none());
    LAST.lock().unwrap().as_mut().unwrap().time -= Duration::from_secs(181);
    assert!(cached("a").is_none());
}
#[test]
fn update_feed() {
    assert_eq!(newer(br#"[{"tag_name":"v0.3-beta"},{"tag_name":"v0.2-beta"},{"tag_name":"v2.0","draft":true}]"#).unwrap(),"");
    assert_eq!(
        newer(br#"[{"tag_name":"v0.4-beta","prerelease":true}]"#).unwrap(),
        "v0.4-beta"
    );
    assert!(newer(b"error").is_err());
}

#[test]
#[ignore = "serial format cache measurement"]
fn format_timing() {
    let j = test_job();
    let source = j.dir.join("source.info.json");
    let formats:Vec<_>=(0..150).map(|i|json!({"format_id":i.to_string(),"language":if i%2==0{"en"}else{"es"},"vcodec":"none","acodec":"aac","format_note":"Dubbed","url":"a".repeat(2048)})).collect();
    let bytes = serde_json::to_vec(&json!({"formats":formats})).unwrap();
    fs::write(&source, &bytes).unwrap();
    remember("test", &source);
    let mut samples = Vec::new();
    for _ in 0..31 {
        let now = Instant::now();
        fs::write(&source, cached("test").unwrap()).unwrap();
        let v: Value = serde_json::from_slice(&fs::read(&source).unwrap()).unwrap();
        assert_eq!(tracks(&v).len(), 2);
        samples.push(now.elapsed().as_micros());
    }
    samples.sort();
    println!(
        "{} bytes, median {} us over 31 cache hits including temporary file and language filtering",
        bytes.len(),
        samples[15]
    );
}

#[test]
#[ignore = "optional sanitized multilingual fixture, YAYTD_TRACKS"]
fn public_tracks() {
    let Some(path) = env::var_os("YAYTD_TRACKS") else {
        return;
    };
    let data: Value = serde_json::from_slice(&fs::read(path).unwrap()).unwrap();
    let found = tracks(&data);
    let languages: Vec<_> = found.iter().map(|t| t["lang"].as_str().unwrap()).collect();
    println!("{} tracks: {:?}", languages.len(), languages);
    assert_eq!(found[0]["original"], true);
    for expected in ["en", "pt", "es"] {
        assert!(languages
            .iter()
            .any(|lang| lang.split('-').next() == Some(expected)));
    }
}

#[test]
fn rejects_wrong_hash() {
    assert!(!verified(b"bad archive"));
}
#[test]
#[ignore = "downloads the pinned official build into an isolated test folder"]
fn fast_install() {
    let j = test_job();
    activate(&j.dir, true).unwrap();
    let dir = j.dir.join(FAST_DIR);
    assert!(fast_valid(&dir) && dir.join("enabled").is_file());
    activate(&j.dir, false).unwrap();
    assert!(!dir.join("enabled").exists());
    activate(&j.dir, true).unwrap();
    assert!(dir.join("enabled").is_file());
}

#[test]
#[ignore = "optional public format check, YAYTD_VIDEO"]
fn public_formats() {
    let Some(link) = env::var("YAYTD_VIDEO").ok() else {
        return;
    };
    let j = test_job();
    let (url, _) = normalize(&link).unwrap();
    let started = Instant::now();
    j.yt(
        &[
            "--skip-download",
            "--write-info-json",
            "-o",
            "source.%(ext)s",
            "--",
            &url,
        ],
        "metadata",
    )
    .unwrap();
    let source = j.dir.join("source.info.json");
    remember(&url, &source);
    let data: Value = serde_json::from_slice(&cached(&url).unwrap()).unwrap();
    let found = tracks(&data);
    println!(
        "metadata {}ms {} formats {} languages",
        started.elapsed().as_millis(),
        data["formats"].as_array().unwrap().len(),
        found.len()
    );
    assert!(found.len() > 1);
}
#[test]
#[ignore = "optional short Twitch samples, YAYTD_VOD and YAYTD_CLIP"]
fn public_twitch() {
    let j = test_job();
    for key in ["YAYTD_VOD", "YAYTD_CLIP"] {
        let Ok(url) = env::var(key) else { continue };
        let mut req = Request {
            url,
            folder: j.dir.clone(),
            mode: "video".into(),
            container: "mp4".into(),
            quality: 360,
            ..Default::default()
        };
        if key == "YAYTD_VOD" {
            req.start = "00:00:01".into();
            req.end = "00:00:05".into();
        }
        let out = execute(None, req).unwrap();
        let info = j.probe(out[0].to_str().unwrap()).unwrap();
        println!("{key} {} seconds", info["format"]["duration"]);
        assert!(info["streams"]
            .as_array()
            .unwrap()
            .iter()
            .any(|s| s["codec_type"] == "video"));
    }
}

#[test]
#[ignore = "optional public short video sample"]
fn youtube_trim() {
    let Ok(url) = env::var("YAYTD_VIDEO") else {
        return;
    };
    let j = test_job();
    let req = Request {
        url,
        folder: j.dir.clone(),
        mode: "video".into(),
        quality: 360,
        container: "mp4".into(),
        start: "00:00:22".into(),
        end: "00:00:27".into(),
        ..Default::default()
    };
    let files = execute(None, req).unwrap();
    let v = j.probe(files[0].to_str().unwrap()).unwrap();
    let length = v["format"]["duration"]
        .as_str()
        .unwrap()
        .parse::<f64>()
        .unwrap();
    println!("length {length}");
    assert!((length - 5.).abs() < 0.3);
}
