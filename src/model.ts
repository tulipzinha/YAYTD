import data from "./Strings.txt?raw";
const strings = new Map(
  data
    .split(/\r?\n/)
    .filter((x) => x.includes("|") && !x.startsWith("#"))
    .map((x) => {
      const [k, ...v] = x.replaceAll("\\n", "\n").split("|");
      return [k, v] as const;
    }),
);
export const text =
  (lang: string) =>
  (key: string, ...v: (string | number)[]) => {
    const s = strings.get(key)?.[["pt", "en", "es"].indexOf(lang)] || key;
    return s.replace(/\{(\d+)\}/g, (_, i) => String(v[i] ?? ""));
  };
export function source(link: string) {
  try {
    let u = new URL(link.includes("://") ? link : "https://" + link);
    if (!/^https?:$/.test(u.protocol) || u.username || u.password || u.port)
      return "";
    const path = u.pathname.replace(/^\/+|\/+$/g, "");
    const host = u.hostname;
    if (host === "clips.twitch.tv")
      return /^[\w-]+$/.test(
        path === "embed" ? u.searchParams.get("clip") || "" : path,
      )
        ? "Clips"
        : "";
    if (/^(www\.|m\.)?twitch\.tv$/.test(host)) {
      if (/^videos\/\d+$/.test(path)) return "VODs";
      if (/^\w+\/clip\/[\w-]+$/.test(path)) return "Clips";
      if (
        /^\w{1,25}$/.test(path) &&
        !/^(directory|videos|settings|search|downloads|subscriptions|login|signup|inventory|wallet|friends|jobs|turbo|drops|following)$/i.test(
          path,
        )
      )
        return "Lives";
    }
    const id = /^(www\.)?youtu\.be$/.test(host)
      ? path
      : /^(www\.|music\.|m\.)?youtube\.com$/.test(host)
        ? path === "watch"
          ? u.searchParams.get("v")
          : path.match(/^(?:shorts|live|embed)\/([^/]+)$/)?.[1]
        : "";
    return /^[\w-]{11}$/.test(id || "") ? "YouTube" : "";
  } catch {
    return "";
  }
}
export const sites = [
  "https://github.com/yt-dlp/yt-dlp/releases/latest",
  "https://www.gyan.dev/ffmpeg/builds/",
  "https://ffmpeg.org/ffprobe.html",
  "https://deno.com/",
];
export const releases = "https://github.com/tulipzinha/YAYTD/releases";
export const labels = ["yt-dlp", "FFmpeg", "FFprobe", "Deno"];
export const policy = [
  "https://policies.google.com/terms",
  "https://www.youtube.com/static?template=terms",
  "https://support.google.com/youtube/answer/9783148",
];
export const social = [
  "https://x.com/tulipzinha",
  "https://instagram.com/tulipzinhaa",
  "https://discord.gg/JnJE3UCqKB",
];
export const locales = ["auto", "en", "pt", "es"];
export const choices = {
  Language: locales,
  Theme: ["SystemTheme", "Light", "Dark"],
  Animations: ["MotionAuto", "MotionOn", "MotionOff"],
};
export type Prefs = {
  Language: string;
  Theme: string;
  Animations: string;
  DownloadFolder: string;
};
export type Boot = {
  language: string;
  prefs: Prefs;
  folder: string;
  version: string;
  tools: (string | null)[];
  error: boolean;
};
