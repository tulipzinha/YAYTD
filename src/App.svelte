<script lang="ts">
  import { onMount } from "svelte";
  import { invoke } from "@tauri-apps/api/core";
  import { listen } from "@tauri-apps/api/event";
  import {
    ArrowUpRight,
    Film,
    Search,
    Braces,
    Heart,
    Scissors,
    Globe,
    Settings,
    Minus,
    X,
    Link,
    Clipboard,
    Video,
    Music,
    Split,
    Folder,
    FolderOpen,
    Download,
    Sparkles,
    Info,
    ExternalLink,
    Check,
    ChevronRight,
    FileVideo,
    Radio,
    Minimize2,
    Copy,
    ArrowRight,
    Square,
    RefreshCw,
    CheckCircle2,
  } from "lucide-svelte";
  import {
    text,
    source,
    sites,
    releases,
    labels,
    policy,
    social,
    locales,
    choices,
    type Boot,
    type Prefs,
  } from "./model";
  import "./theme.css";
  let prefs: Prefs = {
    Language: "auto",
    Theme: "SystemTheme",
    Animations: "MotionAuto",
    DownloadFolder: "",
  };
  let paths: (string | null)[] = [null, null, null, null],
    base = "",
    folder = "",
    version = "0.3b",
    modal = "",
    tab = "AutoMode",
    mode = "video",
    url = "",
    local = "",
    container = "mp4",
    audio = "mp3",
    quality = 1080,
    tq = 1080,
    rate = 192,
    limit = 10,
    dub = false,
    start = "",
    end = "";
  let busy = false,
    installing = false,
    checking = false,
    live = false,
    closing = false,
    cancelled = false;
  let logs: string[] = [],
    status = "",
    error = false,
    activity = "",
    progress = 0,
    pass = 0,
    duration = 0,
    size = 0,
    tracks: any[] = [],
    chosen: string[] = [],
    logbox: HTMLPreElement;
  const frame = (action: string) => invoke("frame", { action });
  const control = (action: string, ids: string[] = []) =>
    invoke("control", { action, ids });
  let sys = navigator.language.substring(0, 2);
  const fmt = [
    ["video", "Video", "WithAudio", Video],
    ["audio", "Audio", "MusicTypes", Music],
    ["split", "Split", "SplitSub", Split],
  ] as const;
  $: lang = ["en", "es", "pt"].includes(prefs.Language)
    ? prefs.Language
    : ["pt", "es"].includes(sys)
      ? sys
      : "en";
  $: t = text(lang);
  $: compress = tab === "CompressNow";
  $: kind = compress && local ? "Local" : source(url.trim());
  $: twitch =
    tab === "Twitch" ||
    (tab !== "YouTube" && ["VODs", "Clips", "Lives"].includes(kind));
  $: valid =
    !!kind &&
    !(
      (tab === "Twitch" && kind === "YouTube") ||
      (tab === "YouTube" && kind !== "YouTube")
    );
  let draftStart = "",
    draftEnd = "";
  function parseTime(v: string) {
    if (!/^(?:[0-9]{1,3}:)?[0-5]?[0-9]:[0-5][0-9]$/.test(v.trim())) return NaN;
    return v
      .trim()
      .split(":")
      .reduce((n, x) => n * 60 + Number(x), 0);
  }
  function stamp(n: number) {
    return [Math.floor(n / 3600), Math.floor(n / 60) % 60, n % 60]
      .map((x) => String(x).padStart(2, "0"))
      .join(":");
  }
  $: trimmable = valid && ["YouTube", "VODs", "Clips"].includes(kind);
  $: first = draftStart.trim() ? parseTime(draftStart) : 0;
  $: last = parseTime(draftEnd);
  function setRange(clear = false) {
    if (!clear && !(last > first)) return;
    start = clear ? "" : stamp(first);
    end = clear ? "" : stamp(last);
    modal = "";
    reset();
  }
  $: recording = kind === "Lives" && !compress && valid;
  $: music = mode === "audio";
  $: allowDubs =
    !compress && !twitch && mode !== "split" && (!music || audio === "mp3");
  $: multi = allowDubs && dub;
  $: ready = paths.slice(0, 3).every(Boolean);
  $: canRun = ready || (compress && !!local && !!paths[1] && !!paths[2]);
  $: dest =
    folder.replace(/[\\/]+$/, "") +
    "\\" +
    (compress
      ? "Compressed"
      : twitch
        ? "Twitch" + (valid ? "\\" + kind : "")
        : "YouTube");
  $: prefFolder = prefs.DownloadFolder || base;
  $: document.documentElement.lang = lang;
  $: document.documentElement.dataset.theme = prefs.Theme;
  $: document.documentElement.dataset.motion = prefs.Animations;
  function languageName(code: string, id: string) {
    try {
      return new Intl.DisplayNames([code], { type: "language" }).of(id) || id;
    } catch {
      return id;
    }
  }
  function append(line: string) {
    logs = [...logs.slice(-300), line];
    if (logbox)
      requestAnimationFrame(() => {
        if (logbox) logbox.scrollTop = logbox.scrollHeight;
      });
  }
  function fail(e: unknown) {
    error = true;
    status = t(String(e));
    append(status);
  }
  function reset() {
    if (!busy) {
      error = false;
      status = "";
    }
  }
  function link(target: string, folder = false) {
    invoke("open", { target, folder }).catch(fail);
  }
  function switchTab(s: string) {
    tab = s;
    reset();
  }
  function edit() {
    local = "";
    start = end = "";
    reset();
  }
  async function paste() {
    try {
      const v = (await navigator.clipboard.readText()).trim();
      if (!v) return fail("Empty");
      url = v;
      edit();
    } catch {
      fail("Empty");
    }
  }
  async function save() {
    try {
      await invoke("save", { p: prefs });
      reset();
    } catch {
      fail("IniError");
    }
  }
  function setDefault(v: string) {
    folder = v || base;
    prefs.DownloadFolder = v === base ? "" : v;
    save();
  }
  function chooseLocal(v: string) {
    if (!busy && v) {
      edit();
      url = "";
      tab = "CompressNow";
      local = v;
    }
  }
  async function pick(isFolder: boolean, persist = false) {
    try {
      const path = await invoke<string>("pick", { folder: isFolder });
      if (!path) return;
      if (!isFolder) chooseLocal(path);
      else if (persist) setDefault(path);
      else {
        folder = path;
        reset();
      }
    } catch (e) {
      fail(e);
    }
  }
  async function refresh(exit = false) {
    paths = await invoke("tools");
    if (exit) {
      if (paths.slice(0, 3).every(Boolean)) modal = "";
      else
        alert(
          t(
            "StillMissing",
            labels.filter((_, i) => i < 3 && !paths[i]).join(", "),
          ),
        );
    }
  }
  $: fastActive = paths[0]?.includes("ytdlp-fast-") ?? false;
  async function toggleFast() {
    if (!fastActive && !confirm(t("FastConfirm"))) return;
    installing = true;
    try {
      await invoke("fast", { enable: !fastActive });
      await refresh();
    } catch {
      alert(t("FastError"));
    } finally {
      installing = false;
    }
  }
  async function install() {
    if (!confirm(t("ConfirmInstall"))) return;
    installing = true;
    try {
      await invoke("install");
    } catch (e) {
      if (e === "NoWinget") {
        if (confirm(t("NoWinget")))
          link("https://apps.microsoft.com/detail/9NBLGGH4NNS1");
      } else alert(t(String(e)));
    } finally {
      installing = false;
      refresh();
    }
  }
  async function updates(manual: boolean) {
    if (checking) return;
    checking = true;
    let message = "";
    try {
      const next = await invoke<string>("update");
      if (next) message = t("NewRelease", next, version);
      else if (manual) message = t("CurrentVersion", version);
    } catch {
      if (manual) message = t("UpdateFail");
    } finally {
      checking = false;
    }
    if (!busy && message && confirm(message + "\n\n" + t("OpenReleases")))
      link(releases);
  }
  function cancel() {
    cancelled = true;
    modal = "";
    activity = t("Canceling");
    control("cancel");
  }
  function exit() {
    if (!busy) frame("close");
    else if (confirm(t("ConfirmClose"))) {
      closing = true;
      cancel();
    }
  }
  function dismiss() {
    if (modal === "tracks") cancel();
    else modal = "";
  }
  function choose() {
    if (!chosen.length) return;
    modal = "";
    control("tracks", chosen);
  }
  function clock(s: string) {
    return s.split(":").reduce((a, b) => a * 60 + Number(b), 0) || 0;
  }
  function event(v: any) {
    if (!busy || cancelled) return;
    if (v.key) {
      activity = t(v.key);
      append(activity);
      if (v.key === "Offline") error = true;
    }
    if (v.log) {
      append(v.log);
      if (v.log.startsWith("TITLE:")) status = v.log.slice(6);
    }
    if (v.download) {
      const [pct, speed, eta] = v.download
        .split("|")
        .map((x: string) => x.trim());
      progress = parseFloat(pct) || 0;
      activity = [pct, speed, eta.includes(":") ? t("Left", eta) : ""]
        .filter((x) => x && !x.includes("NA"))
        .join("  ·  ");
    }
    if (v.pass) {
      pass = Number(v.pass);
      duration = v.duration;
      activity = t("Encoding", pass, v.rate);
      append(activity);
      progress = 50 * (pass - 1);
    }
    if (v.live !== undefined) {
      live = v.live;
      activity = live
        ? t("Recording") + "  " + (v.time || "00:00:00").split(".")[0]
        : t("Preparing");
    }
    if (v.time && pass)
      progress = Math.min(100, 50 * (pass - 1 + clock(v.time) / duration));
    if (v.size) size = v.size;
    if (v.tracks) {
      tracks = v.tracks;
      chosen = tracks.filter((x) => x.original).map((x) => x.id);
      modal = "tracks";
    }
  }
  async function go(max = false) {
    if (busy || modal) return;
    if (!valid) return fail("InvalidLink");
    if (!canRun) {
      modal = "Tools";
      return;
    }
    if (compress && kind === "Lives") return fail("LiveFirst");
    if (compress && !(limit >= 1 && limit <= 50000)) return fail("BadLimit");
    reset();
    busy = true;
    cancelled = false;
    pass = progress = size = 0;
    activity = t("Preparing");
    logs = [t("Destination") + " · " + dest];
    try {
      const files = await invoke<string[]>("run", {
        req: {
          url,
          local: compress && local ? local : null,
          folder,
          mode: compress ? "compress" : mode,
          quality: max ? 0 : twitch ? tq : quality,
          rate,
          container: music && !compress ? audio : multi ? "mkv" : container,
          multi,
          start: trimmable ? start : "",
          end: trimmable ? end : "",
          limit: limit || 0,
        },
      });
      files.forEach((f) => append(t("Saved") + " · " + f));
      status =
        (size ? (size / 1e6).toFixed(3) + " MB · " : "") +
        (files.length > 1
          ? t("SavedCount", files.length)
          : t("Saved") + " · " + files[0].split("\\").pop());
    } catch (e) {
      fail(e);
    } finally {
      busy = live = false;
      if (modal === "tracks") modal = "";
      if (closing) frame("close");
    }
  }
  onMount(() => {
    (async () => {
      try {
        const [b] = await Promise.all([
          invoke<Boot>("init"),
          listen("job", (e) => event(e.payload)),
          listen("close-request", exit),
          listen<string[]>("drop-files", (e) => {
            if (!modal && !busy) {
              if (e.payload.length === 1) chooseLocal(e.payload[0]);
              else fail("BadMedia");
            }
          }),
        ]);
        sys = b.language || sys;
        prefs = b.prefs;
        paths = b.tools;
        base = b.folder;
        folder = prefs.DownloadFolder || base;
        version = b.version;
        if (!paths.slice(0, 3).every(Boolean)) modal = "Tools";
        if (b.error) fail("IniError");
      } catch (e) {
        fail(e);
      } finally {
        await frame("ready");
        setTimeout(() => updates(false), 1500);
      }
    })();
  });
</script>

<svelte:window
  on:keydown={(e) => {
    if (e.key === "Escape" && modal) dismiss();
  }}
  on:focus={() => {
    if (modal === "Tools" && !installing) refresh();
  }}
/>
<header inert={!!modal}>
  <div
    class="drag"
    role="presentation"
    on:mousedown={(e) => {
      if (e.button === 0) frame("drag");
    }}
  ></div>
  <img src="/YAYTD.ico" alt="" />
  <div class="brand">
    <b>YAYTD</b><small>Yet Another Youtube Downloader</small>
  </div>
  <div class="art"><i>▶</i><em>♫</em><b>✦</b></div>
  <div class="spacer"></div>
  <button
    on:click={() => (modal = "Preferences")}
    disabled={busy}
    title={t("Language")}><Globe size={17} />{lang.toUpperCase()}</button
  >
  <button on:click={() => (modal = "Tools")} disabled={busy}
    ><Settings size={17} />{t("Tools")}</button
  >
  <div class="controls">
    <button aria-label={t("Minimize")} on:click={() => frame("min")}
      ><Minus /></button
    ><button aria-label={t("Close")} on:click={exit}><X /></button>
  </div>
</header>
<main inert={!!modal}>
  <fieldset disabled={busy || !!modal}>
    <nav>
      {#each ["AutoMode", "YouTube", "Twitch", "CompressNow"] as v}<button
          class:on={tab === v}
          on:click={() => switchTab(v)}>{t(v)}</button
        >{/each}
    </nav>
    <div class="line">
      <strong
        >{compress && local
          ? t("ReplaceFile")
          : !valid
            ? tab === "Twitch" || tab === "YouTube"
              ? tab
              : "YouTube / Twitch"
            : twitch
              ? "Twitch  /  " +
                (kind === "Lives"
                  ? t("LiveWord")
                  : kind === "Clips"
                    ? "Clip"
                    : "VOD")
              : "YouTube"}</strong
      >
      <div class="flex">
        {#if trimmable}<button
            class="rangeButton"
            class:on={!!end}
            title={t("Trim")}
            on:click={() => {
              draftStart = start;
              draftEnd = end;
              modal = "Trim";
            }}
            ><Scissors size={15} />{end
              ? start + " – " + end
              : t("CutButton")}</button
          >{/if}
        {#if valid && kind !== "Local"}<button
            class="link"
            on:click={() => link(url)}
            >{t("OpenOnline")} <ExternalLink size={15} /></button
          >{/if}
      </div>
    </div>
    <div class="field">
      <Link size={21} /><input
        type="text"
        maxlength="4096"
        placeholder={t("LinkHint")}
        bind:value={url}
        on:input={edit}
        on:keydown={(e) => {
          if (e.key === "Enter") go();
        }}
      />
      {#if url}<button
          class="link"
          title={t("ClearLink")}
          on:click={() => {
            url = "";
            edit();
          }}><X size={17} /></button
        >{/if}
      <button on:click={paste}><Clipboard size={16} />{t("Paste")}</button>
    </div>
    {#key compress}
      {#if compress}
        <div class="group compressor">
          <div class="drop">
            <FileVideo size={34} />
            <div class="grow">
              {#if local}<strong title={local}>{local.split("\\").pop()}</strong
                >{:else}<strong>{t("DropVideo")}</strong><small
                  >{t("DropHint")}</small
                >{/if}
            </div>
            <button on:click={() => (local ? edit() : pick(false))}
              >{local ? t("RemoveLocal") : t("Browse")}</button
            >
          </div>
          <div class="flex">
            <strong>{t("SizeLimit")}</strong><input
              type="number"
              min="1"
              max="50000"
              step="0.1"
              bind:value={limit}
            />
            MB <span class="green">MP4 · H.264 / AAC</span>
          </div>
          <nav>
            {#each [10, 25, 50, 100, 250, 500] as n}<button
                class:on={n === limit}
                on:click={() => (limit = n)}>{n} MB</button
              >{/each}
          </nav>
          <p>{t("SizeHelp")}</p>
        </div>
      {:else}
        <div class="group">
          <strong>{t("Format")}</strong>
          <nav class="formats">
            {#each fmt as f, i}
              <button class:on={mode === f[0]} on:click={() => (mode = f[0])}>
                <span class={"badge b" + i}
                  ><svelte:component this={f[3]} size={21} /></span
                >
                <span>{t(f[1])}<small>{t(f[2])}</small></span
                >{#if mode === f[0]}<CheckCircle2 size={17} />{/if}</button
              >
            {/each}
          </nav>
          <div class="line">
            <strong title={t("QualityInfo")}
              >{t(
                music
                  ? audio === "mp3"
                    ? "Rate"
                    : "AudioFormat"
                  : "VideoQuality",
              )}</strong
            >
            {#if mode === "split"}<small>{t("SplitHint")}</small>{:else}<div
                class="flex mini"
              >
                {t("File")}
                {#each music ? ["mp3", "m4a"] : ["mp4", "mkv"] as v}
                  <button
                    class:on={(music ? audio : multi ? "mkv" : container) === v}
                    disabled={!music && multi}
                    on:click={() => {
                      if (music) audio = v;
                      else container = v;
                    }}>{v.toUpperCase()}</button
                  >
                {/each}
              </div>{/if}
          </div>
          <nav class="rates">
            {#if music && audio === "m4a"}<span>{t("AacHint")}</span>{:else}
              {#each music ? [96, 128, 160, 192, 256, 320] : twitch ? [360, 480, 720, 1080] : [720, 1080, 1440, 2160] as n}
                <button
                  class:on={(music ? rate : twitch ? tq : quality) === n}
                  on:click={() => {
                    if (music) rate = n;
                    else if (twitch) tq = n;
                    else quality = n;
                  }}
                >
                  {music
                    ? n
                    : n === 2160
                      ? "4K"
                      : n === 1440
                        ? "2.5K"
                        : n + "p"}
                  <small
                    >{music
                      ? "kbps"
                      : twitch
                        ? n === 1080
                          ? "60 fps"
                          : ""
                        : n === 720
                          ? "HD"
                          : n === 1080
                            ? "Full HD"
                            : n + "p"}</small
                  >
                </button>{/each}{/if}
          </nav>
          <div class="strip">
            {#if twitch}
              {#if kind === "VODs"}<span>{t("Trim")}</span>{:else}<span
                  >{t(
                    recording
                      ? "LiveHelp"
                      : kind === "Clips"
                        ? "ClipHelp"
                        : "TwitchHelp",
                  )}</span
                >{/if}
            {:else}
              <label
                ><input
                  type="checkbox"
                  checked={multi}
                  disabled={!allowDubs}
                  on:change={(e) => (dub = e.currentTarget.checked)}
                />
                {t("Dubs")}</label
              >
              <small
                >{t(
                  !allowDubs ? "DubOff" : music ? "DubAudio" : "DubVideo",
                )}</small
              >
            {/if}
          </div>
        </div>
      {/if}
    {/key}
    <div class="line folder">
      <strong>{t("Folder")}</strong>{#if folder === prefFolder}<span
          class="green"><Check size={15} />{t("FolderHeading")}</span
        >{:else}<button class="link" on:click={() => setDefault(folder)}
          >{t("DefaultSet")}</button
        >{/if}
    </div>
    <div class="field">
      <Folder size={21} /><span class="grow" title={dest}>{dest}</span><button
        on:click={() => pick(true)}>{t("Change")}</button
      ><button title={t("OpenFolder")} on:click={() => link(dest, true)}
        ><FolderOpen size={19} /></button
      >
    </div>
  </fieldset>
  <div class="actions">
    {#if busy}<div class="grow">
        <strong>{activity}</strong><progress max="100" value={progress}
        ></progress>
      </div>
      {#if live}<button class="primary" on:click={() => control("finish")}
          ><Square size={15} />{t("StopSave")}</button
        >{/if}
      <button class="cancel" disabled={cancelled} on:click={cancel}
        >{t("Cancel")}</button
      >
    {:else}<button class="primary grow" disabled={!canRun} on:click={() => go()}
        >{#if compress}<Minimize2 />{:else if recording}<Radio
          />{:else}<Download />{/if}
        {t(
          compress
            ? "CompressNow"
            : recording
              ? "Record"
              : music
                ? "GetAudio"
                : mode === "split"
                  ? "GetBoth"
                  : "GetVideo",
        )}</button
      >
      {#if !compress && !music}<button
          class="best"
          disabled={!canRun}
          title={t("GetMaxHint")}
          on:click={() => go(true)}><Sparkles />{t("GetMax")}</button
        >{/if}{/if}
  </div>
</main>
<footer inert={!!modal}>
  <i class:error></i><span class="grow" title={status}
    >{status ||
      t(!canRun ? "NeedTools" : compress ? "CompressHelp" : "Ready")}</span
  >
  <button class="link" on:click={() => (modal = "About")}
    ><Info size={16} />{t("About")}</button
  ><button class="link" on:click={() => (modal = "Log")}>{t("Details")}</button>
</footer>
{#if modal}
  <div class="shade">
    <div
      class="modal-drag"
      role="presentation"
      on:mousedown={() => frame("drag")}
    ></div>
    <div class="modal" role="dialog" aria-modal="true" aria-label={t(modal)}>
      <div class="panelTitle">
        {#if modal === "Tools" || modal === "Preferences"}
          <b>{t("Settings")}</b>
        {:else}
          <b>YAYTD <small>v{version}</small></b>
          {#if modal === "About" || modal === "Terms"}
            <button disabled={checking} on:click={() => updates(true)}
              >{t("CheckRelease")}</button
            >
            <button class="link" on:click={() => link(releases)}
              >GitHub ↗</button
            >
          {/if}
        {/if}
        <button
          class="dismiss"
          aria-label={t("Close")}
          title={t("Close")}
          on:click={dismiss}><X size={19} /></button
        >
      </div>
      {#if ["Tools", "Preferences", "About", "Terms"].includes(modal)}
        <nav class="panelTabs">
          {#each modal === "Tools" || modal === "Preferences" ? ["Tools", "Preferences"] : ["About", "Terms"] as id}
            <button
              class:on={modal === id}
              aria-pressed={modal === id}
              on:click={() => (modal = id)}>{t(id)}</button
            >
          {/each}
        </nav>
      {/if}
      {#key modal}
        <div class="panelBody">
          {#if modal === "Tools"}
            {#if !ready}<div class="notice">{t("SetupFirst")}</div>{/if}
            {#each labels as label, i}
              <div class="toolCard">
                <span class={"tile hue" + i}
                  ><svelte:component
                    this={[Download, Film, Search, Braces][i]}
                    size={19}
                    strokeWidth={1.5}
                  /></span
                >
                <div>
                  <div class="line">
                    <button class="link" on:click={() => link(sites[i])}
                      >{label} <ExternalLink size={14} /></button
                    >
                    <small class:green={!!paths[i]} title={paths[i] || ""}
                      >{paths[i] ? "✓ " : ""}{t(
                        paths[i]
                          ? "Available"
                          : i === 3
                            ? "Recommended"
                            : "Required",
                      )}</small
                    >
                  </div>
                  <small
                    >{t(
                      ["YtInfo", "FFInfo", "ProbeInfo", "DenoInfo"][i],
                    )}</small
                  >
                </div>
              </div>
            {/each}
            <p class="hint">{t("InstallHelp")}</p>
            <button
              class="link fastAction"
              on:click={toggleFast}
              disabled={installing || busy}
              ><Sparkles size={15} />{t(
                fastActive ? "FastOff" : "FastOn",
              )}{installing ? "…" : ""}</button
            >
            <div class="flex">
              <button
                class="primary grow"
                disabled={installing}
                on:click={install}>{t("Install")}{installing ? "…" : ""}</button
              >
              <button
                class="grow"
                on:click={() => refresh(true)}
                disabled={installing}>{t(ready ? "Continue" : "Check")}</button
              >
            </div>
          {:else if modal === "Preferences"}
            {#each Object.keys(choices) as k}
              {@const key = k as keyof typeof choices}
              <strong>{t(key)}</strong>
              <nav>
                {#each choices[key] as opt}
                  <button
                    class:on={prefs[key] === opt}
                    on:click={() => {
                      prefs[key] = opt;
                      save();
                    }}
                    >{(
                      {
                        auto: t("AutoLanguage"),
                        en: "English",
                        pt: "Português",
                        es: "Español",
                      } as Record<string, string>
                    )[opt] || t(opt)}</button
                  >
                {/each}
              </nav>
            {/each}
            <strong>{t("FolderHeading")}</strong>
            <p>{t("FolderDesc")}</p>
            <div class="notice">{prefFolder}</div>
            <div class="flex">
              <button on:click={() => pick(true, true)}
                >{t("ChangeDefault")}</button
              ><button on:click={() => setDefault("")}
                >{t("ResetDefault")}</button
              >
            </div>
            {#if error}<small>{status}</small>{/if}
          {:else if modal === "About"}
            <section class="bioCard">
              <h2>{t("AboutTitle")}</h2>
              <p>{t("Bio")}</p>
              <div class="autograph">
                tuli <Heart size={17} fill="currentColor" />
              </div>
            </section>
            <div class="socialList">
              {#each social as site, i}
                <button class="socialRow" on:click={() => link(site)}>
                  <span class={"tile hue" + [0, 4, 1][i]}
                    ><ArrowUpRight size={20} /></span
                  >
                  {t(["Twitter", "Instagram", "Discord"][i])}<span>{site}</span>
                </button>
              {/each}
            </div>
            <button
              class="support"
              on:click={() => link("https://pixgg.com/tuli")}
              ><Heart size={16} fill="currentColor" />{t(
                "Support",
              )}<ArrowUpRight size={16} /></button
            >
            <blockquote>{t("Signature")}</blockquote>
            <small>{t("Note")}</small>
          {:else if modal === "Terms"}
            {#each ["Rules", "DownloadsRule", "RightsRule"] as k, i}
              <section class="rule">
                <span>0{i + 1}</span>
                <div>
                  <h2>
                    {t(
                      ["RulesHeading", "DownloadsHeading", "RightsHeading"][i],
                    )}
                  </h2>
                  <p>{t(k)}</p>
                </div>
              </section>
            {/each}
            <section class="docs">
              <strong>{t("Sources")}</strong>
              <div class="flex wrap">
                {#each policy as site, i}<button
                    class="link"
                    on:click={() => link(site)}
                    >{t(["GoogleTerms", "YoutubeTerms", "FairUse"][i])}</button
                  >{/each}
              </div>
            </section>
          {:else if modal === "Trim"}
            <h2>{t("Trim")}</h2>
            <p>{t("CutHelp")}</p>
            <div class="rangeForm">
              <label
                >{t("CutStart")}<input
                  placeholder="00:00:00"
                  maxlength="9"
                  bind:value={draftStart}
                /></label
              >
              <ArrowRight size={18} />
              <label
                >{t("CutEnd")}<input
                  placeholder="00:55:00"
                  maxlength="9"
                  bind:value={draftEnd}
                  on:keydown={(e) => {
                    if (e.key === "Enter") setRange();
                  }}
                /></label
              >
            </div>
            <div class="notice" aria-live="polite">
              {last > first
                ? t("CutLength") + " · " + stamp(last - first)
                : draftEnd
                  ? t("BadTime")
                  : t("CutExample")}
            </div>
            <div class="flex">
              <button class="grow" on:click={() => setRange(true)}
                >{t("CutClear")}</button
              ><button
                class="primary grow"
                disabled={!(last > first)}
                on:click={() => setRange()}>{t("CutApply")}</button
              >
            </div>
          {:else if modal === "Log"}
            <strong>{t("Log")}</strong>
            <pre bind:this={logbox}>{logs.join("\n") ||
                status ||
                t("Ready")}</pre>
            <button
              on:click={() =>
                navigator.clipboard
                  .writeText(logs.join("\n"))
                  .then(() => alert(t("Copied")))
                  .catch(fail)}><Copy size={17} />{t("Copy")}</button
            >
          {:else if modal === "tracks"}
            <strong>{t("ChooseTracks")}</strong>
            <p>{t("TrackHelp")}</p>
            <div class="tracks">
              {#each tracks as track}
                <label
                  ><input
                    type="checkbox"
                    bind:group={chosen}
                    value={track.id}
                  />{languageName(lang, track.lang)} · {track.lang}
                  <small title={track.note}
                    >{t(track.original ? "Original" : "Verify")}</small
                  ></label
                >
              {/each}
            </div>
            <button class="primary" disabled={!chosen.length} on:click={choose}
              >{t("AcceptTracks")}</button
            >
          {/if}
        </div>
      {/key}
    </div>
  </div>
{/if}
