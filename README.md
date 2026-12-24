<p align="center"><img src="assets/mascot-512.png" width="160" alt="冰淇淋怪兽"></p>

<h1 align="center">冰淇淋怪兽查词机 · Icecream Monster Dict</h1>

<p align="center">中文 · <a href="README_EN.md">English</a></p>

一只奶油像素风的冰淇淋小怪兽陪你查词：选中英文或中文，按快捷键，就会弹出一张马卡龙像素卡片，英文给中文意思，中文给英文说法，还能听英音 / 美音朗读。

## 预览

![Windows v3 查词卡与设置](assets/preview-windows.png)

![5 套马卡龙主题色](assets/preview-5themes.png)

![Linux v3 查词卡与设置](assets/preview-linux.png)

<p align="center"><img src="assets/melting-mascot-512.png" width="240" alt="底部融化的冰淇淋小怪兽"></p>

## 功能

- 选中英文查中文、选中中文查英文（释义来自有道词典网页接口）
- 奶油像素风界面：顶部探头的冰淇淋小怪兽、底部趴着融化的冰淇淋小怪兽、双层马卡龙像素框
- 左词右释义双栏排版，词性小胶囊 + 马卡龙小圆点
- 英音 / 美音小喇叭朗读
- 5 套马卡龙主题色：樱花粉、薄荷绿、奶油黄、晴空蓝、香芋紫
- 设置面板：查词快捷键、开机自启、默认发音、声音来源、音量、划词自动弹出、总是置顶、字体大小
- 点查词卡右上角的小齿轮打开设置

## Windows 安装

需要 Windows 10 / 11（自带 .NET Framework 4.x）。

```powershell
git clone https://github.com/ewaspring/icecream-monster-dict.git
cd icecream-monster-dict\windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\Cidian.exe
```

程序会安静地待在托盘里。默认快捷键是 `Ctrl+Alt+Q`，可以在设置里改。

## Linux 安装

需要 Python 3 和 GTK 3（`python3-gi`）。Wayland 下选词需要 `wl-clipboard`，X11 下需要 `xclip`；朗读需要 `mpv` 或 `ffplay`。

```bash
git clone https://github.com/ewaspring/icecream-monster-dict.git
cd icecream-monster-dict/linux
./install.sh
```

然后在系统「键盘 → 自定义快捷键」里添加一条：命令填 `~/.local/bin/yexian-cidian`，快捷键自选（例如 `Ctrl+Alt+Y`）。

也可以直接查一个词：`yexian-cidian went`。

## macOS

macOS 版已预留，计划中。见 [macos/README.md](macos/README.md)。

## 许可

[MIT License](LICENSE) · © 2026 夜弦星曜 × 白泽千夏
