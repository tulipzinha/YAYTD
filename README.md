# YAYTD — Yet Another Youtube Downloader

Aplicativo gratuito de tuli para Windows 10 e 11 com .NET Framework 4.8. Interface em português, inglês e espanhol.

## Instalação

Na [página de releases](https://github.com/tulipzinha/YAYTD/releases), escolha **Portable** para executar sem instalar ou **Setup** para instalar no perfil do Windows, com atalho no menu Iniciar e desinstalador. O atalho na área de trabalho é opcional.

As duas versões usam os mesmos recursos e mantêm o arquivo `settings.ini` ao lado do programa. Para migrar suas preferências, feche o app e copie o INI para a pasta da nova cópia. O instalador não inclui yt-dlp, FFmpeg, FFprobe ou Deno. Para obtê-los, abra Ferramentas.

## Atualizações

Ao iniciar, o YAYTD consulta a API pública do GitHub. Também é possível abrir **Sobre → Verificar atualizações**. O app compara os números das tags de releases publicados, incluindo pré-releases, e oferece abrir o GitHub quando encontra uma versão superior. Ele não instala uma atualização sem sua intervenção. Para atualizar, feche o app e execute o novo Setup ou substitua o executável Portable.

## Compilar e preparar um release

1. Use Windows com .NET Framework 4.8 e [Inno Setup 6](https://jrsoftware.org/isinfo.php). Para compilar apenas o aplicativo, basta executar `src\Compilar.cmd` sem Inno Setup.
2. Só altere `Build.Number` em `src/Updates.cs` quando tuli definir uma nova versão. Use dois a quatro componentes numéricos. O script não incrementa a versão.
3. Execute `Gerar-release.cmd`. Se necessário, configure a variável ISCC com o caminho completo do ISCC.exe.
4. Verifique os dois arquivos de `dist` e anexe **Portable.exe e Setup.exe** ao mesmo release no GitHub. Use uma tag como `v0.1`, idêntica à versão compilada, com prefixo v. Alterar só o texto da tag ou os anexos de uma mesma versão não dispara um novo alerta.

Consulte o [guia de uso](LEIA-ME.txt) e respeite as permissões exigidas pelo Google, YouTube e pelos titulares dos direitos.
