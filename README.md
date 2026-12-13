# YAYTD — Yet Another YouTube Downloader

[English](#english) · [Português](#português) · [Español](#español)

## English

YAYTD is a free Windows app by [tuli](https://github.com/tulipzinha) for downloading YouTube videos and audio. Save video and audio separately, choose up to 4K or the highest available resolution, or select multiple audio tracks for a single MKV file. You can also export each language as a separate MP3.

**Requirements** — Windows 10 or 11 with .NET Framework 4.8.

### Getting started

1. [Download YAYTD](https://github.com/tulipzinha/YAYTD/releases). Choose **Portable** to run it without installation, or **Setup** to install it for your Windows account. Setup adds a Start menu shortcut and an uninstaller. The desktop shortcut is optional.
2. Open **Tools** to install yt-dlp, FFmpeg, FFprobe and Deno. Neither download includes these tools.
3. Paste a YouTube link, choose a format and select a download folder. Use the globe button to switch between English, Portuguese and Spanish.

Both editions have the same features. To transfer your preferences, close YAYTD and copy `settings.ini` from the folder containing the old executable to the folder containing the new one.

If yt-dlp, FFmpeg or FFprobe is missing, YAYTD opens **Tools** and disables downloads. Select **Install with WinGet**, then **Check again**. Deno is recommended.

### Updates

YAYTD checks the public GitHub API at startup. You can also select **About → Check for updates**. If a published release or pre-release has a higher version number, YAYTD offers to open GitHub. To update, close the app and run the new installer or replace the portable executable.

### Building and publishing a release

1. Run `src\Compilar.cmd` on Windows with .NET Framework 4.8 to build the app. To build the installer too, install [Inno Setup 6](https://jrsoftware.org/isinfo.php).
2. Change `Build.Number` in [src/Updates.cs](src/Updates.cs) only when tuli assigns a new version. Use two to four numeric components. The script never increments the version automatically.
3. Run `Gerar-release.cmd`. If needed, set the `ISCC` environment variable to the full path of `ISCC.exe`.
4. Test both executables in `dist` and attach **Portable** and **Setup** to the same GitHub release. Prefix the compiled version with `v`, as in `v0.1`. Changing the tag wording or replacing files without increasing the version number does not trigger an update alert.

See the [user guide](LEIA-ME.txt). Only download and use content as permitted by Google, YouTube and the rights holders.

---

## Português

O YAYTD é um aplicativo gratuito para Windows criado por [tuli](https://github.com/tulipzinha) para baixar vídeos e áudios do YouTube. Você pode separar vídeo e áudio, escolher uma resolução até 4K ou a máxima disponível e reunir várias faixas de áudio em um único MKV. Também pode salvar um MP3 por idioma.

**Requisitos** — Windows 10 ou 11 com .NET Framework 4.8.

### Primeiros passos

1. [Baixe o YAYTD](https://github.com/tulipzinha/YAYTD/releases). Escolha **Portable** para executar sem instalar ou **Setup** para instalar no seu perfil do Windows. O instalador inclui um atalho no menu Iniciar e um desinstalador. O atalho na área de trabalho é opcional.
2. Abra **Ferramentas** para instalar yt-dlp, FFmpeg, FFprobe e Deno. Nenhuma das duas versões inclui essas ferramentas.
3. Cole um link do YouTube, escolha o formato e selecione a pasta de download. Use o botão do globo para alternar entre inglês, português e espanhol.

As duas versões têm os mesmos recursos. Para transferir suas preferências, feche o YAYTD e copie o arquivo `settings.ini` da pasta do executável antigo para a pasta do novo.

Se faltar yt-dlp, FFmpeg ou FFprobe, o app abre Ferramentas e desativa os downloads. Clique em **Instalar com WinGet** e depois em **Verificar novamente**. Deno é recomendado.

### Atualizações

Ao iniciar, o YAYTD consulta a API pública do GitHub. Você também pode acessar **Sobre → Verificar atualizações**. Se houver uma versão publicada com número maior, inclusive uma prévia, o app oferece abrir o GitHub. Para atualizar, feche o app e execute o novo instalador ou substitua o executável portátil.

### Como compilar e publicar um release

1. Execute `src\Compilar.cmd` no Windows com .NET Framework 4.8 para compilar o app. Para gerar também o instalador, instale o [Inno Setup 6](https://jrsoftware.org/isinfo.php).
2. Altere `Build.Number` em [src/Updates.cs](src/Updates.cs) somente quando tuli definir uma nova versão. Use de dois a quatro componentes numéricos. O script não incrementa a versão automaticamente.
3. Execute `Gerar-release.cmd`. Se necessário, defina a variável de ambiente `ISCC` com o caminho completo de `ISCC.exe`.
4. Teste os dois executáveis da pasta `dist` e anexe **Portable** e **Setup** ao mesmo release do GitHub. Use o prefixo `v` antes da versão compilada, como em `v0.1`. Alterar o texto da tag ou substituir arquivos sem aumentar o número da versão não dispara um alerta de atualização.

Consulte o [guia de uso](LEIA-ME.txt). Baixe e use conteúdo somente conforme as permissões do Google, do YouTube e dos titulares dos direitos.

---

## Español

YAYTD es una aplicación gratuita para Windows creada por [tuli](https://github.com/tulipzinha) para descargar videos y audio de YouTube. Puedes separar el video y el audio, elegir una resolución de hasta 4K o la máxima disponible y reunir varias pistas de audio en un solo archivo MKV. También puedes guardar un MP3 por idioma.

**Requisitos** — Windows 10 u 11 con .NET Framework 4.8.

### Primeros pasos

1. [Descarga YAYTD](https://github.com/tulipzinha/YAYTD/releases). Elige **Portable** para usar la aplicación sin instalarla o **Setup** para instalarla en tu cuenta de Windows. El instalador incluye un acceso directo en el menú Inicio y un desinstalador. El acceso directo en el escritorio es opcional.
2. Abre **Herramientas** para instalar yt-dlp, FFmpeg, FFprobe y Deno. Ninguna de las dos versiones incluye estas herramientas.
3. Pega un enlace de YouTube, elige el formato y selecciona la carpeta de descarga. Usa el botón del globo para cambiar entre inglés, portugués y español.

Las dos versiones ofrecen las mismas funciones. Para transferir tus preferencias, cierra YAYTD y copia el archivo `settings.ini` de la carpeta del ejecutable anterior a la del nuevo.

Si falta yt-dlp, FFmpeg o FFprobe, YAYTD abre **Herramientas** y desactiva las descargas. Pulsa **Instalar con WinGet** y luego **Volver a comprobar**. Se recomienda Deno.

### Actualizaciones

Al iniciarse, YAYTD consulta la API pública de GitHub. También puedes ir a **Acerca de → Buscar actualizaciones**. Si hay una versión publicada con un número superior, incluso una versión preliminar, la aplicación te ofrece abrir GitHub. Para actualizar, cierra la aplicación y ejecuta el nuevo instalador o sustituye el ejecutable portátil.

### Cómo compilar y publicar una versión

1. Ejecuta `src\Compilar.cmd` en Windows con .NET Framework 4.8 para compilar la aplicación. Para generar también el instalador, instala [Inno Setup 6](https://jrsoftware.org/isinfo.php).
2. Cambia `Build.Number` en [src/Updates.cs](src/Updates.cs) solo cuando tuli defina una nueva versión. Usa entre dos y cuatro componentes numéricos. El script no incrementa la versión automáticamente.
3. Ejecuta `Gerar-release.cmd`. Si es necesario, configura la variable de entorno `ISCC` con la ruta completa de `ISCC.exe`.
4. Prueba los dos ejecutables de la carpeta `dist` y adjunta **Portable** y **Setup** a la misma publicación de GitHub. Añade el prefijo `v` a la versión compilada, como en `v0.1`. Cambiar el texto de la etiqueta o sustituir archivos sin aumentar el número de versión no genera una alerta de actualización.

Consulta la [guía de uso](LEIA-ME.txt). Descarga y utiliza contenido solo conforme a los permisos de Google, YouTube y los titulares de los derechos.
