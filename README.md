<p align="center">
  <img src="thumb.png" alt="Plugin Import" width="300">
</p>

# Plugin Import

An [Emby Server](https://emby.media) plugin that lets administrators **upload plugin DLLs through the dashboard**
straight into the Emby plugins folder - no more copying files onto a NAS via FTP/SSH.

Plugin Import adds a dashboard page where you select one or more `.dll` files, see the DLLs that are already in
the plugins folder, and restart Emby so the new plugins are loaded.

<p align="center">
  <img src="assets/plugin-import-preview.webp" alt="Plugin Import dashboard page" width="755">
</p>

## Requirements

- Emby Server **4.9** or newer (built against SDK 4.9.1.90, tested on 4.10.3.0 and 4.11.0.27 Beta)
- An Emby **administrator** account

## Installation

1. Download `PluginImport.dll` from the [latest release](../../releases/latest).
2. Copy `PluginImport.dll` into the `plugins` folder of your Emby Server (`<programdata>/plugins`) - one last time.
3. Restart Emby Server.

The page appears in the dashboard under **Plugin Import**. From then on, new plugins (and updates of Plugin Import
itself) can be imported from there.

## Features

- Import one or more `.dll` files at once; an existing file with the same name is overwritten
- List of the DLLs in the plugins folder with version, size and date

## What it does not do

- **It does not check the DLL in any way.** There is no check whether the file is a real Emby plugin, compatible
  with your server version, or safe - it is just copied. Only import plugins from sources you trust.
- No ZIP support, only `.dll` files
- No uninstall or delete - use Emby's own plugin page for that

## Uninstall

Uninstall Plugin Import from Emby's plugin page. Its configuration file `plugins/configurations/PluginImport.xml`
is removed as well. Plugins you imported with it stay installed.

## Building from source

Requires the .NET SDK (8.0 or newer).

```bash
dotnet build -c Release
```

The plugin is `bin/Release/netstandard2.0/PluginImport.dll`.

The build is deterministic: the same sources produce a byte-identical DLL without local paths.

## API

All routes require an administrator.

| Method | Route | Purpose |
|---|---|---|
| GET | `/PluginImport/Files` | DLLs in the plugins folder (`FileName`, `Version`, `SizeBytes`, `LastModifiedUtc`) |
| POST | `/PluginImport/Upload` | Save a DLL (`FileName`, `ContentBase64`) into the plugins folder |

## License

[MIT](LICENSE) © SolisTVBox

## Built with AI assistance

Developed with the help of [Claude](https://claude.ai) (Anthropic).

## Support

If Plugin Import is useful to you, consider [buying me a coffee ☕](https://ko-fi.com/soliflix).

[![ko-fi](https://storage.ko-fi.com/cdn/kofi3.png?v=3)](https://ko-fi.com/soliflix)
