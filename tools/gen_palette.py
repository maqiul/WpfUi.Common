#!/usr/bin/env python3
"""从 WinformUi 的 FluentPalette 源文件生成 WPF 侧的主题令牌代码。

用法:
    python tools/gen_palette.py [--source F:/winformUi/src/WinformUi/Theming/FluentPalette.cs]

产出（写入 src/WpfUi.Common/Theming/）:
    FluentPalette.cs                 令牌属性（Color）+ 画刷属性（Brush，冻结缓存）
    FluentPalette.ResourceProjection.cs  把令牌投影为 WPF 资源字典（{Token}Color / {Token}Brush）

生成的文件请勿手工编辑数值；需要新增令牌时改 WinformUi 源或本脚本的过滤规则后重新生成。
"""

import argparse
import os
import re
import sys

TOKEN_RE = re.compile(r"^\s*public\s+Color\s+(\w+)\s*\{\s*get;\s*internal set;\s*\}\s*$")
THEME_RE = re.compile(r"Theme\s*=\s*ApplicationTheme\.(\w+)")
ASSIGN_RE = re.compile(r"^\s*(\w+)\s*=\s*C\(\"(#[0-9A-Fa-f]+)\"\),\s*$")
METHOD_RE = re.compile(r"public static FluentPalette Create(Light|Dark)\(\)")

HEADER = """// 本文件由 tools/gen_palette.py 自动生成，请勿手工编辑。
// 令牌清单与取值与 WinformUi.Theming.FluentPalette 保持逐一对齐（同名同值），
// 区别仅在于颜色类型为 System.Windows.Media.Color，并额外提供冻结画刷与资源字典投影。

// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
"""


def parse(source_path):
    with open(source_path, "r", encoding="utf-8-sig") as handle:
        lines = handle.read().splitlines()

    tokens = []
    for line in lines:
        match = TOKEN_RE.match(line)
        if match and match.group(1) not in tokens:
            tokens.append(match.group(1))

    # 按 CreateLight / CreateDark 方法体拆分，提取每个令牌的十六进制取值
    palettes = {"Light": {}, "Dark": {}}
    current = None
    for line in lines:
        method = METHOD_RE.search(line)
        if method:
            current = method.group(1)
            continue
        if current is None:
            continue
        assign = ASSIGN_RE.match(line)
        if assign:
            palettes[current][assign.group(1)] = assign.group(2)

    if not tokens:
        sys.exit("未解析到任何 Color 令牌，请检查源文件格式：%s" % source_path)

    # 强调色相关令牌不在 CreateLight/CreateDark 中赋值，由 AccentColor.FillAccent 运行时派生
    computed = set()
    for name in palettes:
        computed |= {t for t in tokens if t not in palettes[name]}
    for name in palettes:
        for token in computed:
            palettes[name].setdefault(token, None)

    return tokens, palettes


def brush_prop(name):
    return (
        "        /// <summary><see cref=\"%s\"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>\n"
        "        public Brush %sBrush => GetOrAddBrush(\"%sBrush\", %s);\n"
        % (name, name, name, name)
    )


def emit_palette(tokens, palettes, out_dir):
    lines = [HEADER, "using System;", "using System.Collections.Generic;",
             "using System.Globalization;", "using System.Windows.Media;", "",
             "namespace WpfUi.Common.Theming", "{",
             "    /// <summary>",
             "    /// Fluent Design 颜色令牌（浅色 / 深色两套取值），与 WinformUi 的调色板一一对应。",
             "    /// 强调色相关令牌由 <see cref=\"AccentColor.FillAccent\" /> 在应用主题时计算填入。",
             "    /// </summary>",
             "    public sealed partial class FluentPalette",
             "    {",
             "        private readonly Dictionary<string, Brush> _brushCache = new Dictionary<string, Brush>();",
             "",
             "        public ApplicationTheme Theme { get; internal set; }",
             ""]

    for name in tokens:
        if name == "Theme":
            continue
        if palettes["Light"].get(name) is None:
            lines.append("        /// <summary>强调色派生令牌，由 <see cref=\"AccentColor.FillAccent\" /> 在应用主题时写入。</summary>")
        lines.append("        public Color %s { get; internal set; }" % name)
    lines.append("")
    lines.append("        /// <summary>当前主题名（Light / Dark），用于资源键前缀与调试输出。</summary>")
    lines.append("        public string ThemeName => Theme == ApplicationTheme.Dark ? \"Dark\" : \"Light\";")
    lines.append("")

    for name in tokens:
        lines.append(brush_prop(name).rstrip("\n"))

    lines += [
        "",
        "        /// <summary>",
        "        /// 按资源键缓存并冻结画刷。调色板实例每次 Apply 时重建，因此缓存无需失效逻辑。",
        "        /// </summary>",
        "        private Brush GetOrAddBrush(string key, Color color)",
        "        {",
        "            Brush brush;",
        "            if (!_brushCache.TryGetValue(key, out brush))",
        "            {",
        "                var paint = new SolidColorBrush(color);",
        "                paint.Freeze();",
        "                brush = paint;",
        "                _brushCache[key] = brush;",
        "            }",
        "",
        "            return brush;",
        "        }",
        "",
        "        internal static Color C(string hex)",
        "        {",
        "            // #AARRGGBB，或 #RRGGBB 表示完全不透明",
        "            string s = hex.TrimStart('#');",
        "            if (s.Length == 6)",
        "            {",
        "                s = \"FF\" + s;",
        "            }",
        "",
        "            uint v = uint.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);",
        "            return Color.FromArgb((byte)((v >> 24) & 0xFF), (byte)((v >> 16) & 0xFF), (byte)((v >> 8) & 0xFF), (byte)(v & 0xFF));",
        "        }",
        "",
    ]

    for theme in ("Light", "Dark"):
        lines.append("        public static FluentPalette Create%s()" % theme)
        lines.append("        {")
        lines.append("            return new FluentPalette")
        lines.append("            {")
        lines.append("                Theme = ApplicationTheme.%s," % theme)
        for name in tokens:
            if name == "Theme":
                continue
            value = palettes[theme].get(name)
            if value is None:
                continue
            lines.append("                %s = C(\"%s\")," % (name, value))
        lines.append("            };")
        lines.append("        }")
        lines.append("")

    lines += ["    }", "}"]
    path = os.path.join(out_dir, "FluentPalette.cs")
    with open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write("\n".join(lines) + "\n")
    return path


def emit_projection(tokens, out_dir):
    lines = [HEADER, "using System.Windows;", "using System.Windows.Media;", "",
             "namespace WpfUi.Common.Theming", "{",
             "    public sealed partial class FluentPalette",
             "    {",
             "        /// <summary>",
             "        /// 把全部令牌写入 WPF 资源字典：每个令牌同时提供 <c>{Token}Color</c>（<see cref=\"Color\"/>）",
             "        /// 与 <c>{Token}Brush</c>（冻结 <see cref=\"SolidColorBrush\"/>），以及一个 <c>Is{Theme}Theme</c> 布尔标记。",
             "        /// 控件样式通过 <c>{DynamicResource TextFillPrimaryBrush}</c> 引用，切换主题时整本字典替换，",
             "        /// 所有 DynamicResource 消费者自动重绘。",
             "        /// </summary>",
             "        internal void WriteResources(ResourceDictionary dictionary)",
             "        {",
                          "            dictionary[\"ThemeName\"] = ThemeName;",
             "            dictionary[\"IsLightTheme\"] = Theme == ApplicationTheme.Light;",
             "            dictionary[\"IsDarkTheme\"] = Theme == ApplicationTheme.Dark;",
             ""]
    for name in tokens:
        if name == "Theme":
            continue
        lines.append("            dictionary[\"%sColor\"] = %s;" % (name, name))
        lines.append("            dictionary[\"%sBrush\"] = %sBrush;" % (name, name))
    lines += ["", "        }", "", "    }", "}"]
    path = os.path.join(out_dir, "FluentPalette.ResourceProjection.cs")
    with open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write("\n".join(lines) + "\n")
    return path


def main():
    parser = argparse.ArgumentParser()
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    parser.add_argument("--source", default="F:/winformUi/src/WinformUi/Theming/FluentPalette.cs")
    parser.add_argument("--out", default=os.path.join(root, "src", "WpfUi.Common", "Theming"))
    args = parser.parse_args()

    tokens, palettes = parse(args.source)
    os.makedirs(args.out, exist_ok=True)
    print("令牌数: %d" % len([t for t in tokens if t != "Theme"]))
    print("生成:", emit_palette(tokens, palettes, args.out))
    print("生成:", emit_projection(tokens, args.out))


if __name__ == "__main__":
    main()
