import { build } from "vite";
import { JSDOM } from "jsdom";
import { strict as assert } from "node:assert";
import { svelte } from "@sveltejs/vite-plugin-svelte";
import { readFileSync } from "node:fs";
const mock = {
  name: "ipc-fixture",
  enforce: "pre",
  resolveId(id) {
    if (id.startsWith("@tauri-apps/api/")) return "\0mock";
  },
  load(id) {
    if (id === "\0mock")
      return "export const invoke=window.invoke,listen=window.listen";
  },
};
const result = await build({
  configFile: false,
  logLevel: "error",
  plugins: [mock, svelte()],
  build: {
    write: false,
    minify: false,
    rollupOptions: { input: "src/main.ts", output: { format: "iife" } },
  },
});
const code = result.output.find((f) => f.type === "chunk").code;
const dictionary = Object.fromEntries(
  readFileSync("src/Strings.txt", "utf8")
    .trim()
    .split(/\r?\n/)
    .filter((x) => x.includes("|"))
    .map((x) => {
      let [k, ...a] = x.split("|");
      assert.equal(a.length, 3);
      return [k, a];
    }),
);
for (const language of ["en", "pt", "es"]) {
  const locale = ["pt", "en", "es"].indexOf(language);
  const t = (k) => dictionary[k]?.[locale] ?? k;
  const dom = new JSDOM('<!DOCTYPE html><div id="app"></div>', {
    runScripts: "outside-only",
    pretendToBeVisual: true,
    url: "https://tauri.localhost",
  });
  const w = dom.window,
    d = w.document,
    handlers = {},
    calls = [];
  let tools = [null, null, null, null],
    resolveJob;
  let dialog = ""; w.confirm = msg => {dialog=msg;return true};
  w.listen = async (k, f) => (handlers[k] = f);
  w.invoke = async (cmd, p) => {
    calls.push([cmd, p]);
    if (cmd === "init")
      return {
        prefs: {
          Theme: "Dark",
          Animations: "MotionOff",
          Language: language,
          DownloadFolder: "",
        },
        folder: "C:\\YAYTD",
        tools,
        version: "0.3b",
      };
    if (cmd === "update") return "v0.4-beta";
    if (cmd === "fast") tools[0]=p.enable ? "tools/ytdlp-fast-2026.12.12/yt-dlp.exe":"yt-dlp";
    if (cmd === "tools") return tools;
    if (cmd === "pick") return "C:\\movie.mp4";
    if (cmd === "run") return new Promise((resolve) => (resolveJob = resolve));
    if (cmd === "control" && p.action !== "tracks")
      resolveJob(["C:\\done.mp4"]);
  };
  const tick = () => new Promise((r) => setTimeout(r, 8));
  const btn = (k) =>
    [...d.querySelectorAll("button")].find(
      (b) => b.textContent.trim() === t(k) && !b.disabled,
    );
  const click = async (k) => {
    assert.ok(btn(k), language + " missing " + k);
    btn(k).click();
    await tick();
  };
  const input = async (value) => {
    const el = d.querySelector("input[type=text]");
    el.value = value;
    el.dispatchEvent(new w.Event("input", { bubbles: true }));
    await tick();
  };
  const req = () => calls.filter(([c]) => c === "run").at(-1)[1].req;
  w.eval(code);
  await tick();
  assert.equal(d.documentElement.lang, language);
  assert.ok(d.body.textContent.includes(t("SetupFirst")));
  tools = ["yt-dlp", "ffmpeg", "ffprobe", "deno"];
  assert.equal(d.querySelectorAll(".toolCard").length,4);
  await click("FastOn");
  await click("FastOff");
  await click("Continue");
  await input("https://www.twitch.tv/videos/1234");
  assert.ok(d.body.textContent.includes(t("Trim")));
  const trim = async () => {
    await click("CutButton");
    const [a,b]=d.querySelectorAll(".rangeForm input");
    const set=(el,v)=>{el.value=v;el.dispatchEvent(new w.Event("input",{bubbles:true}))};
    set(a,"22:00");set(b,"21:00");await tick();assert.ok(!btn("CutApply"));
    set(b,"00:55:00");await tick();assert.ok(d.body.textContent.includes("00:33:00"));
    await click("CutApply");
  };
  await trim();
  await click("GetMax");
  assert.equal(req().start,"00:22:00");assert.equal(req().end,"00:55:00");
  assert.equal(req().quality, 0);
  await click("Cancel");
  await input("https://clips.twitch.tv/slug");
  assert.ok(d.body.textContent.includes(t("ClipHelp")));
  await input("https://www.twitch.tv/example");
  await click("Record");
  handlers.job({ payload: { live: true } });
  await tick();
  await click("StopSave");
  await input("https://youtube.com/watch?v=abcdefghijk");
  await trim();
  d.querySelector("input[type=checkbox]").click();
  await tick();
  await click("GetVideo");
  assert.equal(req().multi, true);assert.equal(req().end,"00:55:00");
  handlers.job({
    payload: { tracks: [{ id: "140", lang: "en", original: true }] },
  });
  await tick();
  await click("AcceptTracks");
  assert.equal(calls.at(-1)[1].ids[0], "140");
  resolveJob(["C:\\multi.mkv"]);
  await tick();
  await click("CompressNow");
  d.querySelector(".rangeButton").click(); await tick();await click("CutClear");
  await click("25 MB");
  d.querySelector("button.primary").click();
  await tick();
  assert.equal(req().limit, 25);assert.equal(req().end,"");
  assert.equal(req().local, null);
  await click("Cancel");
  await click("Browse");
  d.querySelector("button.primary").click();
  await tick();
  assert.equal(req().local, "C:\\movie.mp4");
  await click("Cancel");
  await click("Tools");
  await click("Preferences");
  await click("Light");
  assert.equal(d.documentElement.dataset.theme, "Light");
  d.querySelector(".dismiss").click(); await tick();
  await click("About");
  assert.ok(d.querySelector(".autograph").textContent.includes("tuli"));
  await click("Support");
  assert.ok(calls.some(([cmd,p])=>cmd==="open" && p.target==="https://pixgg.com/tuli"));
  assert.ok(d.body.textContent.includes("tulipzinha"));
  await click("CheckRelease");
  assert.ok(dialog.includes("v0.4-beta"));
  assert.ok(calls.some(([cmd,p])=>cmd==="open" && p.target.endsWith("/YAYTD/releases")));
  await click("Terms");
  assert.equal(d.querySelectorAll(".rule").length,3);
  assert.ok(d.body.textContent.includes(t("Rules")));
  console.log(
    language,
    "OK — setup, detection, quality, cancel, recording, tracks, compression, settings and terms",
  );
  w.close();
}

