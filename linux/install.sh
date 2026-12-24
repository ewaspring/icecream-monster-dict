#!/usr/bin/env bash
# 冰淇淋怪兽查词机 · Linux 安装脚本
# 安装到 ~/.local/bin/yexian-cidian，像素素材放到 ~/.local/share/icecream-monster-dict/
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
BIN="$HOME/.local/bin"
DATA="$HOME/.local/share/icecream-monster-dict"
mkdir -p "$BIN" "$DATA"
if [ -f "$BIN/yexian-cidian" ]; then
  cp -p "$BIN/yexian-cidian" "$BIN/yexian-cidian.bak-$(date +%Y%m%d%H%M%S)"
fi
install -m 755 "$HERE/yexian-cidian" "$BIN/yexian-cidian"
install -m 644 "$HERE"/assets/*.png "$DATA"/
echo "已安装：$BIN/yexian-cidian"
echo "请在系统「键盘 → 自定义快捷键」里添加一条，命令填 $BIN/yexian-cidian，快捷键自选（例如 Ctrl+Alt+Y）。"
