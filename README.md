# YAYTD — Yet Another YouTube Downloader

**0.2b** · [Downloads](https://github.com/tulipzinha/YAYTD/releases/tag/v0.2-beta) · [Changelog / Novidades / Cambios](CHANGELOG.md)

[English](#english) · [Português](#português) · [Español](#español)

## English

YAYTD is a free Windows app by [tuli](https://github.com/tulipzinha) for downloading YouTube and Twitch videos and compressing local files. Save video and audio separately, choose up to 4K or the highest available resolution, or select multiple audio tracks for a single MKV file. You can also export each language as a separate MP3.

**Requirements** — Windows 10 or 11 with .NET Framework 4.8.

### Getting started

1. [Download YAYTD](https://github.com/tulipzinha/YAYTD/releases). Choose **Portable** to run it without installation, or **Setup** to install it for your Windows account. Setup adds a Start menu shortcut and an uninstaller. The desktop shortcut is optional.
2. Open **Tools** to install yt-dlp, FFmpeg, FFprobe and Deno. Neither download includes these tools.
3. Paste a YouTube or Twitch link, choose a format and select a download folder. Use the globe button to switch between English, Portuguese and Spanish.

Both editions have the same features. To transfer your preferences, close YAYTD and copy `settings.ini` from the folder containing the old executable to the folder containing the new one.

If yt-dlp, FFmpeg or FFprobe is missing, YAYTD opens **Tools** and disables downloads. Select **Install with WinGet**, then **Check again**. Deno is recommended.

### Twitch and compression

**Automatic** detects YouTube links and Twitch VODs, clips and channel links. For a VOD, leave both times blank for the full video or enter a range such as `00:01:00` to `00:01:30`. For a live channel, choose **Record live**, then **Stop and save**. Cancel discards the recording. Resolution and frame rate depend on the source. Only save material you have permission to use.

In **Compress**, drop one video into the window, choose a file or paste a video link. Set a limit in decimal MB and select **Compress**. Online videos are downloaded temporarily. Two-pass MP4 encoding uses H.264 and the first audio track (AAC), if present. Small limits can reduce resolution or require a shorter video. Record live streams before compressing. The original file is preserved.

Outputs are organized under the selected folder in `YouTube`, `Twitch/VODs`, `Twitch/Clips`, `Twitch/Lives` and `Compressed`.

### Updates

YAYTD checks the public GitHub API at startup. You can also select **About → Check for updates**. If a published release or pre-release has a higher version number, YAYTD offers to open GitHub. To update, close the app and run the new installer or replace the portable executable.

### Building and publishing a release

1. Run `src\Compilar.cmd` on Windows with .NET Framework 4.8 to build the app. To build the installer too, install [Inno Setup 6](https://jrsoftware.org/isinfo.php).
2. Change `Build.Number` in [src/Updates.cs](src/Updates.cs) only when tuli assigns a new version. Keep `AssemblyVersion` numeric (0.2.0.0 for 0.2b). The script never increments the version automatically.
3. Run `Gerar-release.cmd`. If needed, set the `ISCC` environment variable to the full path of `ISCC.exe`.
4. Test both executables in `dist` and attach **Portable** and **Setup** to the same GitHub release. Use `v0.2-beta` for 0.2b so version 0.1 can detect it. Changing the tag wording or replacing files without increasing the version number does not trigger an update alert.

See the [user guide](LEIA-ME.txt). Only download and use content as permitted by Google, YouTube and the rights holders.

---

## Português

O YAYTD é um aplicativo gratuito para Windows criado por [tuli](https://github.com/tulipzinha) para baixar vídeos e áudios do YouTube e da Twitch e comprimir vídeos locais. Você pode separar vídeo e áudio, escolher uma resolução até 4K ou a máxima disponível e reunir várias faixas de áudio em um único MKV. Também pode salvar um MP3 por idioma.

**Requisitos** — Windows 10 ou 11 com .NET Framework 4.8.

### Primeiros passos

1. [Baixe o YAYTD](https://github.com/tulipzinha/YAYTD/releases). Escolha **Portable** para executar sem instalar ou **Setup** para instalar no seu perfil do Windows. O instalador inclui um atalho no menu Iniciar e um desinstalador. O atalho na área de trabalho é opcional.
2. Abra **Ferramentas** para instalar yt-dlp, FFmpeg, FFprobe e Deno. Nenhuma das duas versões inclui essas ferramentas.
3. Cole um link do YouTube ou da Twitch, escolha o formato e selecione a pasta de download. Use o botão do globo para alternar entre inglês, português e espanhol.

As duas versões têm os mesmos recursos. Para transferir suas preferências, feche o YAYTD e copie o arquivo `settings.ini` da pasta do executável antigo para a pasta do novo.

Se faltar yt-dlp, FFmpeg ou FFprobe, o app abre Ferramentas e desativa os downloads. Clique em **Instalar com WinGet** e depois em **Verificar novamente**. Deno é recomendado.

### Twitch e compressão

**Automático** identifica links do YouTube e de VODs, clipes e canais da Twitch. Para baixar o VOD inteiro, deixe os tempos vazios. Para recortar, informe por exemplo `00:01:00` e `00:01:30`. Para uma live, use **Gravar ao vivo** e depois **Parar e salvar**. Cancelar descarta a gravação. A resolução e os quadros por segundo dependem da fonte. Baixe apenas material autorizado.

Em **Comprimir**, arraste um vídeo para a janela, escolha um arquivo ou cole um link. Defina o limite em MB decimais e clique em **Comprimir**. Vídeos online são baixados temporariamente. A conversão em duas etapas gera MP4 com H.264 e a primeira faixa de áudio em AAC, se houver. Limites pequenos podem reduzir a resolução ou exigir um vídeo mais curto. Grave a live antes de comprimi-la. O arquivo original é preservado.

Os resultados ficam nas subpastas `YouTube`, `Twitch/VODs`, `Twitch/Clips`, `Twitch/Lives` e `Compressed` da pasta escolhida.

### Atualizações

Ao iniciar, o YAYTD consulta a API pública do GitHub. Você também pode acessar **Sobre → Verificar atualizações**. Se houver uma versão publicada com número maior, inclusive uma prévia, o app oferece abrir o GitHub. Para atualizar, feche o app e execute o novo instalador ou substitua o executável portátil.

### Como compilar e publicar um release

1. Execute `src\Compilar.cmd` no Windows com .NET Framework 4.8 para compilar o app. Para gerar também o instalador, instale o [Inno Setup 6](https://jrsoftware.org/isinfo.php).
2. Altere `Build.Number` em [src/Updates.cs](src/Updates.cs) somente quando tuli definir uma nova versão. Mantenha `AssemblyVersion` numérica (0.2.0.0 para 0.2b). O script não incrementa a versão automaticamente.
3. Execute `Gerar-release.cmd`. Se necessário, defina a variável de ambiente `ISCC` com o caminho completo de `ISCC.exe`.
4. Teste os dois executáveis da pasta `dist` e anexe **Portable** e **Setup** ao mesmo release do GitHub. Use `v0.2-beta` para que a versão 0.1 reconheça a 0.2b. Alterar o texto da tag ou substituir arquivos sem aumentar o número da versão não dispara um alerta de atualização.

Consulte o [guia de uso](LEIA-ME.txt). Baixe e use conteúdo somente conforme as permissões do Google, do YouTube e dos titulares dos direitos.

---

## Español

YAYTD es una aplicación gratuita para Windows creada por [tuli](https://github.com/tulipzinha) para descargar videos y audio de YouTube y Twitch y comprimir videos locales. Puedes separar el video y el audio, elegir una resolución de hasta 4K o la máxima disponible y reunir varias pistas de audio en un solo archivo MKV. También puedes guardar un MP3 por idioma.

**Requisitos** — Windows 10 u 11 con .NET Framework 4.8.

### Primeros pasos

1. [Descarga YAYTD](https://github.com/tulipzinha/YAYTD/releases). Elige **Portable** para usar la aplicación sin instalarla o **Setup** para instalarla en tu cuenta de Windows. El instalador incluye un acceso directo en el menú Inicio y un desinstalador. El acceso directo en el escritorio es opcional.
2. Abre **Herramientas** para instalar yt-dlp, FFmpeg, FFprobe y Deno. Ninguna de las dos versiones incluye estas herramientas.
3. Pega un enlace de YouTube o Twitch, elige el formato y selecciona la carpeta de descarga. Usa el botón del globo para cambiar entre inglés, portugués y español.

Las dos versiones ofrecen las mismas funciones. Para transferir tus preferencias, cierra YAYTD y copia el archivo `settings.ini` de la carpeta del ejecutable anterior a la del nuevo.

Si falta yt-dlp, FFmpeg o FFprobe, YAYTD abre **Herramientas** y desactiva las descargas. Pulsa **Instalar con WinGet** y luego **Volver a comprobar**. Se recomienda Deno.

### Twitch y compresión

**Automático** detecta enlaces de YouTube y de VOD, clips y canales de Twitch. Para descargar el VOD completo, deja los tiempos vacíos. Para recortar, indica por ejemplo `00:01:00` y `00:01:30`. Para un directo, pulsa **Grabar en directo** y luego **Parar y guardar**. Cancelar descarta la grabación. La resolución y los fotogramas por segundo dependen de la fuente. Descarga solo material autorizado.

En **Comprimir**, arrastra un video a la ventana, elige un archivo o pega un enlace. Indica el límite en MB decimales y pulsa **Comprimir**. Los videos en línea se descargan temporalmente. La conversión en dos pasos genera MP4 con H.264 y la primera pista de audio en AAC, si existe. Los límites pequeños pueden reducir la resolución o requerir un video más corto. Graba el directo antes de comprimirlo. El original se conserva.

Los resultados se guardan en las subcarpetas `YouTube`, `Twitch/VODs`, `Twitch/Clips`, `Twitch/Lives` y `Compressed` de la carpeta elegida.

### Actualizaciones

Al iniciarse, YAYTD consulta la API pública de GitHub. También puedes ir a **Acerca de → Buscar actualizaciones**. Si hay una versión publicada con un número superior, incluso una versión preliminar, la aplicación te ofrece abrir GitHub. Para actualizar, cierra la aplicación y ejecuta el nuevo instalador o sustituye el ejecutable portátil.

### Cómo compilar y publicar una versión

1. Ejecuta `src\Compilar.cmd` en Windows con .NET Framework 4.8 para compilar la aplicación. Para generar también el instalador, instala [Inno Setup 6](https://jrsoftware.org/isinfo.php).
2. Cambia `Build.Number` en [src/Updates.cs](src/Updates.cs) solo cuando tuli defina una nueva versión. Mantén `AssemblyVersion` numérica (0.2.0.0 para 0.2b). El script no incrementa la versión automáticamente.
3. Ejecuta `Gerar-release.cmd`. Si es necesario, configura la variable de entorno `ISCC` con la ruta completa de `ISCC.exe`.
4. Prueba los dos ejecutables de la carpeta `dist` y adjunta **Portable** y **Setup** a la misma publicación de GitHub. Usa `v0.2-beta` para que la versión 0.1 detecte la 0.2b. Cambiar el texto de la etiqueta o sustituir archivos sin aumentar el número de versión no genera una alerta de actualización.

Consulta la [guía de uso](LEIA-ME.txt). Descarga y utiliza contenido solo conforme a los permisos de Google, YouTube y los titulares de los derechos.


