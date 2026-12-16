# 0.3b (Rust Rewrite)

## English

> I know downloads can take a while to start. I’m working to make them as fast and smooth as possible. — tuli

- Paste a YouTube video, Twitch clip or VOD link, then choose **Trim**. Enter 22:00 and 55:00 for a 33-minute segment. Choose **Full video** to clear it.

- Restored the tool cards, signed About page and numbered terms. Added a PixGG support button and short tab transitions.

For repeated searches, choose **Tools → Enable fast yt-dlp**. The official Windows x64 folder build (2026.12.12, 24 MB download) is checked against a pinned SHA-256 before extraction. First use can still be slow. Switch back to the default to use WinGet updates. The optional copy stays in `tools/ytdlp-fast-2026.12.12` and can be removed while the app is closed.

- Release tag `v0.3-beta` works with the 0.2b updater. Startup checks run in parallel. The last non-live format list can be reused for three minutes. Selected tracks share one yt-dlp process.

- Rebuilt the Windows interface in Svelte and TypeScript with Tauri 2. Rust manages media tasks, tool detection, portable settings and update checks.
- Retained the YouTube and Twitch modes, automatic link recognition, video compression, three languages and light, dark and system themes.
- This beta uses WebView2. The Windows product version is 0.3.0-beta.1 and the app displays 0.3b.

## Português

> Sei que os downloads estão demorando para começar e estou otimizando o app para que tudo fique o mais ágil e fluido possível. — tuli

- Cole o link de um vídeo do YouTube, clipe ou VOD da Twitch e selecione **Recortar**. Use 22:00 e 55:00 para um trecho de 33 minutos. Selecione **Vídeo inteiro** para remover o recorte.

- Voltaram os cartões das ferramentas, a assinatura na página Sobre e os termos numerados. Adicionados o botão de apoio pelo PixGG e transições curtas entre abas.

Para buscas frequentes, escolha **Ferramentas → Ativar yt-dlp rápido**. O app verifica o SHA-256 da edição oficial em pasta para Windows x64 (2026.12.12, download de 24 MB) antes da extração. A primeira execução ainda pode demorar. Volte ao padrão para usar as atualizações do WinGet. A cópia opcional fica em `tools/ytdlp-fast-2026.12.12` e pode ser removida com o app fechado.

- A tag `v0.3-beta` é compatível com o atualizador da 0.2b. A abertura verifica ferramentas em paralelo. O app reaproveita a última lista de formatos por até três minutos, exceto em lives. As faixas selecionadas usam um único processo do yt-dlp.

- Interface para Windows reescrita em Svelte e TypeScript com Tauri 2. O Rust gerencia as tarefas de mídia, a detecção das ferramentas, o arquivo de configurações e a consulta de atualizações.
- Mantidos os modos YouTube e Twitch, a detecção automática, a compressão, os três idiomas e os temas claro, escuro e do sistema.
- Esta versão beta usa WebView2. O Windows mostra 0.3.0-beta.1 nas propriedades do produto e o app exibe 0.3b.

## Español

> Sé que las descargas tardan en empezar y estoy optimizando la aplicación para que todo sea lo más rápido y fluido posible. — tuli

- Pega el enlace de un vídeo de YouTube, un clip o un VOD de Twitch y elige **Recortar**. Usa 22:00 y 55:00 para un fragmento de 33 minutos. Elige **Vídeo completo** para quitar el recorte.

- Vuelven las tarjetas de herramientas, la firma en Acerca de y las condiciones numeradas. Se añadieron un botón de apoyo en PixGG y transiciones breves entre pestañas.

Para búsquedas frecuentes, elige **Herramientas → Activar yt-dlp rápido**. La versión oficial en carpeta para Windows x64 (2026.12.12, descarga de 24 MB) se verifica mediante SHA-256 antes de extraerla. El primer uso puede tardar. Vuelve al modo predeterminado para usar las actualizaciones de WinGet. La copia opcional queda en `tools/ytdlp-fast-2026.12.12` y se puede eliminar con la aplicación cerrada.

- La etiqueta `v0.3-beta` es compatible con el actualizador de 0.2b. Las comprobaciones iniciales se ejecutan en paralelo. La última lista de formatos se reutiliza hasta tres minutos, excepto en directos. Las pistas elegidas comparten un proceso de yt-dlp.

- Interfaz para Windows reescrita en Svelte y TypeScript con Tauri 2. Rust gestiona las tareas multimedia, la detección de herramientas, las preferencias portátiles y las consultas de actualizaciones.
- Se mantienen los modos YouTube y Twitch, la detección automática, la compresión, los tres idiomas y los temas claro, oscuro y del sistema.
- Esta versión beta usa WebView2. Windows muestra 0.3.0-beta.1 en las propiedades del producto y la aplicación indica 0.3b.

# YAYTD 0.2b · 2026-12-16

## English

- **Automatic** recognizes YouTube and Twitch links. Choose either platform manually if you prefer.
- **Twitch** supports clips, full VODs, optional start and end times, and live recording. Select **Stop and save** to keep a recording. Cancel discards it.
- **Compress** accepts a local video or a YouTube or Twitch video link. Pick a preset from 10 to 500 MB or enter a custom limit. YAYTD checks the final MP4 size and retries at a lower bitrate when needed.
- Downloads now use separate YouTube, Twitch and Compressed folders. Twitch files are grouped by VODs, Clips and Lives.

**Beta notes** — Quality depends on the source. Record a live stream before compressing it. Compression keeps the first audio track, if present. Local compression and simulated recording were tested. Downloads from Twitch and compression from links still need end-to-end verification.

## Português

- **Automático** identifica links do YouTube e da Twitch. Você também pode escolher a plataforma manualmente.
- **Twitch** permite baixar clipes, VODs inteiros ou trechos e gravar lives. Use **Parar e salvar** para manter a gravação. Cancelar descarta o arquivo.
- **Comprimir** aceita um vídeo do computador ou um link do YouTube ou da Twitch. Escolha um dos atalhos de 10 a 500 MB ou informe outro limite. O YAYTD confere o tamanho do MP4 e tenta uma taxa de bits menor se necessário.
- Os arquivos agora ficam nas pastas YouTube, Twitch e Compressed. Na Twitch, eles são separados em VODs, Clips e Lives.

**Notas da beta** — A qualidade depende da fonte. Grave a live antes de comprimi-la. A compressão mantém a primeira faixa de áudio, quando presente. A compressão local e a gravação simulada foram testadas. Ainda falta validar de ponta a ponta os downloads da Twitch e a compressão por link.

## Español

- **Automático** reconoce enlaces de YouTube y Twitch. También puedes elegir la plataforma manualmente.
- **Twitch** permite descargar clips, VOD completos o fragmentos y grabar directos. Pulsa **Parar y guardar** para conservar la grabación. Cancelar la descarta.
- **Comprimir** acepta un video local o un enlace de YouTube o Twitch. Elige un valor de 10 a 500 MB o escribe otro límite. YAYTD comprueba el tamaño del MP4 y vuelve a intentarlo con una tasa de bits menor si hace falta.
- Los archivos se organizan en las carpetas YouTube, Twitch y Compressed. Twitch separa los archivos en VODs, Clips y Lives.

**Notas de la beta** — La calidad depende de la fuente. Graba el directo antes de comprimirlo. La compresión conserva la primera pista de audio, si existe. Se probaron la compresión local y la grabación simulada. Queda pendiente verificar de principio a fin las descargas de Twitch y la compresión desde enlaces.
