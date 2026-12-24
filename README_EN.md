<p align="center"><img src="assets/mascot-512.png" width="160" alt="Icecream monster"></p>

<h1 align="center">Icecream Monster Dict · 冰淇淋怪兽查词机</h1>

<p align="center"><a href="README.md">中文</a> · English</p>

A little cream-colored pixel ice cream monster helps you look up words. Select English or Chinese text and press the hotkey: a macaron pixel card pops up, giving the Chinese meaning of English or the English wording of Chinese, with UK / US pronunciation.

## Preview

![Windows v3 lookup card and settings](assets/preview-windows.png)

![Five macaron themes](assets/preview-5themes.png)

![Linux v3 lookup card and settings](assets/preview-linux.png)

<p align="center"><img src="assets/melting-mascot-512.png" width="240" alt="Melting ice cream monster"></p>

## Features

- Look up English to Chinese and Chinese to English from selected text (definitions from the Youdao dictionary web API)
- Cream pixel-art UI: a peeking ice cream monster on top, a melting ice cream monster lying at the bottom, and a double macaron pixel frame
- Two-column layout with the word on the left and definitions on the right, plus part-of-speech pills and macaron dots
- UK / US speaker buttons
- Five macaron themes: Sakura Pink, Mint Green, Butter Yellow, Sky Blue, Taro Purple
- Settings panel: lookup hotkey, launch at startup, default accent, sound source, volume, popup on selection, always on top, font size
- Click the little gear at the top-right of the lookup card to open settings

## Install on Windows

Requires Windows 10 / 11 (.NET Framework 4.x is built in).

```powershell
git clone https://github.com/ewaspring/icecream-monster-dict.git
cd icecream-monster-dict\windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\Cidian.exe
```

The app stays quietly in the tray. The default hotkey is `Ctrl+Alt+Q` and can be changed in settings.

## Install on Linux

Requires Python 3 and GTK 3 (`python3-gi`). Reading the selection needs `wl-clipboard` on Wayland or `xclip` on X11; pronunciation needs `mpv` or `ffplay`.

```bash
git clone https://github.com/ewaspring/icecream-monster-dict.git
cd icecream-monster-dict/linux
./install.sh
```

Then add a custom shortcut under your system keyboard settings: set the command to `~/.local/bin/yexian-cidian` and pick a key (for example `Ctrl+Alt+Y`).

You can also look up a word directly: `yexian-cidian went`.

## macOS

The macOS version is reserved and planned. See [macos/README.md](macos/README.md).

## License

[MIT License](LICENSE) · © 2026 夜弦星曜 × 白泽千夏
