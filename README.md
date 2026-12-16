# YAYTD · 0.3b (Rust Rewrite)

[Portable (.exe)](https://github.com/tulipzinha/YAYTD/releases/download/v0.3-beta/YAYTD-0.3b-Portable.exe) · [Setup (.exe)](https://github.com/tulipzinha/YAYTD/releases/download/v0.3-beta/YAYTD-0.3b-Setup.exe) · [Changelog](CHANGELOG.md)

[English](#english) · [Português](#português) · [Español](#español)

## English

- Paste a YouTube video, Twitch clip or VOD link, then choose **Trim**. Enter 22:00 and 55:00 for a 33-minute segment. Choose **Full video** to clear it.

For repeated searches, choose **Tools → Enable fast yt-dlp**. The official Windows x64 folder build (2026.12.12, 24 MB download) is checked against a pinned SHA-256 before extraction. First use can still be slow. Switch back to the default to use WinGet updates. The optional copy stays in `tools/ytdlp-fast-2026.12.12` and can be removed while the app is closed.

YAYTD is a free Windows app by [tuli](https://github.com/tulipzinha). This beta uses Rust, Tauri 2, Svelte and TypeScript. It requires Windows x64 and the Microsoft Edge WebView2 Runtime. Use Portable from a writable folder or run Setup for your Windows account.

1. Open **Tools**. Install yt-dlp, FFmpeg, FFprobe and optionally Deno with WinGet or put the executables in a `tools` folder beside the app. Select **Check again**.
2. Paste a YouTube or Twitch link in **Automatic**. Choose video, audio or separate files. YouTube supports up to 4K and a best-quality option. Review dubbed tracks manually before exporting an MKV or one MP3 per language. The filter relies on metadata and cannot certify the origin of every track.
3. For a live channel, **Stop and save** keeps the recording. Cancel discards it.
4. In **Compress**, drop a video, browse or paste a link. Set a decimal MB limit. The two-pass encoder writes H.264 MP4 with the first audio stream in AAC, if present. Very small targets may require a shorter source. Record live streams before compressing.

Copy `settings.ini` beside the executable to transfer the language, theme, animations and base folder. Relative destinations are resolved from the app folder. Downloads are grouped in YouTube, Twitch and Compressed under Documents/YAYTD or your chosen folder. Only download material you are allowed to use. Public release checks use GitHub.

## Português

- Cole o link de um vídeo do YouTube, clipe ou VOD da Twitch e selecione **Recortar**. Use 22:00 e 55:00 para um trecho de 33 minutos. Selecione **Vídeo inteiro** para remover o recorte.

Para buscas frequentes, escolha **Ferramentas → Ativar yt-dlp rápido**. O app verifica o SHA-256 da edição oficial em pasta para Windows x64 (2026.12.12, download de 24 MB) antes da extração. A primeira execução ainda pode demorar. Volte ao padrão para usar as atualizações do WinGet. A cópia opcional fica em `tools/ytdlp-fast-2026.12.12` e pode ser removida com o app fechado.

O YAYTD é um aplicativo gratuito para Windows criado por [tuli](https://github.com/tulipzinha). Esta versão beta usa Rust, Tauri 2, Svelte e TypeScript. Requer Windows x64 e o Microsoft Edge WebView2 Runtime. Execute o portátil em uma pasta com permissão de escrita ou use o instalador.

1. Em **Ferramentas**, instale yt-dlp, FFmpeg, FFprobe e, opcionalmente, Deno pelo WinGet ou coloque os executáveis em `tools` ao lado do app. Clique em **Verificar novamente**.
2. Em **Automático**, cole o link do YouTube ou da Twitch. Escolha vídeo, áudio ou arquivos separados. O YouTube oferece opções até 4K e a máxima disponível. Revise as dublagens antes de gerar um MKV ou um MP3 por idioma. O filtro depende dos metadados e não comprova a origem de cada faixa.
3. Ao gravar uma live, use **Parar e salvar**. Cancelar descarta a gravação.
4. Em **Comprimir**, arraste um vídeo, escolha o arquivo ou cole um link. Informe o limite em MB decimais. A conversão em duas etapas gera MP4 H.264 com a primeira faixa de áudio em AAC, se houver. Limites muito pequenos podem exigir vídeos mais curtos. Grave a live antes de comprimi-la.

Copie o `settings.ini` ao lado do executável para trazer idioma, tema, animações e pasta padrão. Caminhos relativos partem da pasta do app. As subpastas YouTube, Twitch e Compressed ficam em Documentos/YAYTD ou na pasta escolhida. Baixe apenas conteúdo autorizado. A consulta de atualizações lê as versões públicas no GitHub.

## Español

- Pega el enlace de un vídeo de YouTube, un clip o un VOD de Twitch y elige **Recortar**. Usa 22:00 y 55:00 para un fragmento de 33 minutos. Elige **Vídeo completo** para quitar el recorte.

Para búsquedas frecuentes, elige **Herramientas → Activar yt-dlp rápido**. La versión oficial en carpeta para Windows x64 (2026.12.12, descarga de 24 MB) se verifica mediante SHA-256 antes de extraerla. El primer uso puede tardar. Vuelve al modo predeterminado para usar las actualizaciones de WinGet. La copia opcional queda en `tools/ytdlp-fast-2026.12.12` y se puede eliminar con la aplicación cerrada.

YAYTD es una aplicación gratuita para Windows creada por [tuli](https://github.com/tulipzinha). Esta versión beta usa Rust, Tauri 2, Svelte y TypeScript. Requiere Windows x64 y Microsoft Edge WebView2 Runtime. Ejecuta la versión portátil en una carpeta con permisos de escritura o utiliza el instalador.

1. En **Herramientas**, instala yt-dlp, FFmpeg, FFprobe y, si quieres, Deno mediante WinGet o coloca los ejecutables en `tools` junto a la aplicación. Pulsa **Volver a comprobar**.
2. En **Automático**, pega un enlace de YouTube o Twitch. Elige video, audio o archivos separados. YouTube ofrece hasta 4K y la máxima calidad disponible. Revisa los doblajes antes de guardar un MKV o un MP3 por idioma. El filtro depende de los metadatos y no garantiza el origen de cada pista.
3. Al grabar un directo, pulsa **Parar y guardar**. Cancelar descarta la grabación.
4. En **Comprimir**, arrastra un video, elige un archivo o pega un enlace. Escribe el límite en MB decimales. La conversión en dos pasos crea un MP4 H.264 con la primera pista de audio en AAC, si existe. Los límites muy bajos pueden requerir videos más cortos. Graba los directos antes de comprimirlos.

Copia `settings.ini` junto al ejecutable para transferir el idioma, el tema, las animaciones y la carpeta predeterminada. Las rutas relativas parten de la carpeta del programa. YouTube, Twitch y Compressed se crean en Documentos/YAYTD o en la carpeta elegida. Descarga solo contenido autorizado. La consulta de actualizaciones lee las versiones públicas en GitHub.

## Release

**0.3b (Rust Rewrite)** · branch `rust-rewrite` · tag `v0.3-beta`

## Build and test

On Windows x64 install Rust stable MSVC, Visual C++ Build Tools with Windows SDK, Node.js 20.19+ or 22.12+, WebView2 and Inno Setup 6. Run `Build.cmd`. Set `ISCC` to the compiler path if needed. The script uses the npm and Cargo lockfiles. Outputs go to `release`.

- `npm run check` checks Svelte and TypeScript. `npm test` exercises the UI with a simulated IPC bridge.
- `cargo test --release --manifest-path src-tauri/Cargo.toml` runs unit tests.
- Run individual integration tests with `-- --ignored offline_download` or `-- --ignored offline_tracks`. These use loopback HTTP. The full ignored suite also includes external downloads and optional online tests.
- Keep benchmark input and test executables outside the source package. The benchmark helpers in `tests` compare portable builds using copies in `bench/csharp` and `bench/rust`.


