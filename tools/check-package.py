#!/usr/bin/env python3
"""核对 dotnet pack 产出的 nupkg：目标框架目录、XML 文档、中英手册条目、版本号与更新说明。

包内漏带 docs/en 是 1.0.0 真踩过的坑（英文手册是打包之后才补的），所以这条固化成门禁。
"""
import io
import os
import re
import sys
import zipfile

# Windows 控制台默认代码页装不下中文，门禁脚本的输出必须自己定成 UTF-8
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.environ.get("WPFUI_ROOT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LIB_DIR = os.path.join(ROOT, "src", "WpfUi.Common", "bin", "Release")
TFMS = ["net46", "net472", "net6.0-windows7.0", "net8.0-windows7.0",
        "net9.0-windows7.0", "net10.0-windows7.0", "net11.0-windows7.0"]
DOCS_ZH = 12
DOCS_EN = 13  # 12 篇镜像 + docs/en/README.en.md
problems = []


def props_version():
    with io.open(os.path.join(ROOT, "Directory.Build.props"), encoding="utf-8") as fh:
        m = re.search(r"<Version>([^<]+)</Version>", fh.read())
    if not m:
        problems.append("Directory.Build.props 里找不到 <Version>")
        return None
    return m.group(1).strip()


def find_package(version):
    name = "WpfUi.Common.%s.nupkg" % version
    path = os.path.join(LIB_DIR, name)
    if not os.path.exists(path):
        problems.append("找不到包 %s（先跑 dotnet pack）" % path)
        return None
    return path


def main():
    version = props_version()
    if version is None:
        return report()
    path = find_package(version)
    if path is None:
        return report()

    with zipfile.ZipFile(path) as zf:
        names = [n for n in zf.namelist() if not n.endswith("/")]
        nuspec = [n for n in names if n.endswith(".nuspec")]
        if len(nuspec) != 1:
            problems.append("nuspec 应恰好一份，实为 %d 份" % len(nuspec))
            return report()
        spec = zf.read(nuspec[0]).decode("utf-8")

    lib_dirs = sorted({n.split("/")[1] for n in names if n.startswith("lib/")})
    if lib_dirs != sorted(TFMS):
        problems.append("lib/ 目录不齐：期望 %s，实为 %s" % (sorted(TFMS), lib_dirs))
    for tfm in lib_dirs:
        prefix = "lib/%s/" % tfm
        have = {os.path.basename(n) for n in names if n.startswith(prefix)}
        for need in ("WpfUi.Common.dll", "WpfUi.Common.xml"):
            if need not in have:
                problems.append("lib/%s 缺 %s" % (tfm, need))

    docs = [n for n in names if n.startswith("docs/") and n.endswith(".md")]
    zh = [n for n in docs if not n.startswith("docs/en/")]
    en = [n for n in docs if n.startswith("docs/en/")]
    if len(zh) != DOCS_ZH:
        problems.append("中文手册期望 %d 篇，实为 %d 篇" % (DOCS_ZH, len(zh)))
    if len(en) != DOCS_EN:
        problems.append("英文手册期望 %d 篇（含 README.en.md），实为 %d 篇" % (DOCS_EN, len(en)))
    for name in zh:
        mirror = "docs/en/" + os.path.basename(name)
        if mirror not in docs:
            problems.append("英文镜像缺失：%s" % mirror)

    for required in ("README.md", "THIRD-PARTY-NOTICES.md"):
        if required not in names:
            problems.append("包根缺 %s" % required)

    m = re.search(r"<version>([^<]+)</version>", spec)
    if not m or m.group(1).strip() != version:
        problems.append("nuspec 版本 %r 与 Directory.Build.props 的 %r 不一致"
                        % (m.group(1).strip() if m else None, version))
    notes = re.search(r"<releaseNotes>([^<]*)", spec)
    head = notes.group(1).strip() if notes else ""
    if not head.startswith(version + ":"):
        problems.append("releaseNotes 未以 %r 开头，可能忘了补本版说明" % (version + ":"))

    print("包: %s" % os.path.basename(path))
    print("条目: %d  lib 目录: %d  中文手册: %d  英文手册: %d"
          % (len(names), len(lib_dirs), len(zh), len(en)))
    return report()


def report():
    if problems:
        print("\n包体问题 %d 条:" % len(problems))
        for p in problems:
            print("  - " + p)
        return 1
    print("\n包体核对通过")
    return 0


if __name__ == "__main__":
    sys.exit(main())
