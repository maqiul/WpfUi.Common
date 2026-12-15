#!/usr/bin/env python3
"""最终定稿语言行：H1 / 空行 / 语言行 / 空行 / 正文，并处理两个 README。

`--check` 只校验不写盘，给 CI 当门禁用。
"""
import io
import os
import sys
# Windows 控制台默认代码页装不下中文，门禁脚本的输出必须自己定成 UTF-8
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.environ.get("WPFUI_ROOT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ZH = os.path.join(ROOT, "docs")
EN = os.path.join(ZH, "en")
MARK = "<!--lang-->"

ZH_TPL = "> Language: [English](en/{name}) | 简体中文"
EN_TPL = "> Language: English | [简体中文](../{name})"


def read_lines(path):
    with io.open(path, encoding="utf-8") as fh:
        return fh.read().splitlines()


def normalize(path, nav):
    lines = read_lines(path)
    # 只重建语言行本身；行内 `<!--lang-->` 注记是 verify-en-docs.py 放行中英混排的依据，必须原样保留
    lines = [t for t in lines if not t.startswith("> Language:")]
    while lines and not lines[0].strip():
        lines.pop(0)
    pos = next(i for i, t in enumerate(lines) if t.startswith("# "))
    body = lines[pos + 1:]
    while body and not body[0].strip():
        body.pop(0)
    out = lines[:pos + 1] + ["", nav + " " + MARK, ""] + body
    with io.open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(out) + "\n")


def check(path, nav, problems):
    name = os.path.relpath(path, ROOT).replace(os.sep, "/")
    want = nav + " " + MARK
    lines = read_lines(path)
    marked = [t for t in lines if t.startswith("> Language:")]
    if len(marked) != 1:
        problems.append("%s: 语言行应恰好一条，实为 %d 条" % (name, len(marked)))
        return
    if marked[0] != want:
        problems.append("%s: 语言行内容不符，期望 %r，实为 %r" % (name, want, marked[0]))
        return
    head = 0
    while head < len(lines) and not lines[head].strip():
        head += 1
    if head >= len(lines) or not lines[head].startswith("# "):
        problems.append("%s: 首个非空行不是 H1" % name)
        return
    if lines[head + 1:head + 4] != ["", want, ""]:
        problems.append("%s: 语言行位置不符，应为「H1 / 空行 / 语言行 / 空行」" % name)


def targets():
    yield ZH, ZH_TPL
    yield EN, EN_TPL


def walk():
    for directory, tpl in targets():
        for name in sorted(os.listdir(directory)):
            if name.endswith(".md"):
                yield os.path.join(directory, name), tpl.format(name=name)
    yield os.path.join(ROOT, "README.md"), "> Language: [English](README.en.md) | 简体中文"
    yield os.path.join(ROOT, "README.en.md"), "> Language: English | [简体中文](README.md)"


if "--check" in sys.argv[1:]:
    bad = []
    n = 0
    for path, nav in walk():
        n += 1
        check(path, nav, bad)
    print("检查文件数: %d" % n)
    if bad:
        print("\n语言行问题 %d 条:" % len(bad))
        for p in bad:
            print("  - " + p)
        sys.exit(1)
    print("\n语言行全部就位")
    sys.exit(0)

zh = en = 0
for path, nav in walk():
    normalize(path, nav)
    directory = os.path.dirname(path)
    if directory == ZH:
        zh += 1
    elif directory == EN:
        en += 1
print("zh=%d en=%d" % (zh, en))
print("语言行定稿完成")
sys.exit(0)
