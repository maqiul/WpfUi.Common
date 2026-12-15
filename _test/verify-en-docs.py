#!/usr/bin/env python3
"""机械校验 docs/en 与 docs 中文版结构是否 1:1。"""
import os
import re
import sys
# Windows 控制台默认代码页装不下中文，门禁脚本的输出必须自己定成 UTF-8
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.environ.get("WPFUI_ROOT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ZH = os.path.join(ROOT, "docs")
EN = os.path.join(ROOT, "docs", "en")
CJK = re.compile(r"[\u3000-\u303f\u3400-\u4dbf\u4e00-\u9fff\uff00-\uffef]")
HEAD = re.compile(r"^#{1,6} ")
FENCE = re.compile(r"^```")
ROW = re.compile(r"^\s*\|")
MARK = "<!--lang-->"
LINK = re.compile(r"\]\(([^)#\s]+\.md)\)")

FILES = sorted(f for f in os.listdir(ZH) if f.endswith(".md"))
problems = []


def split_blocks(lines):
    """把文件切成 (in_code, line) 序列，代码围栏内的行标记出来。"""
    out, in_fence = [], False
    for ln in lines:
        if FENCE.match(ln):
            out.append((True, ln))
            in_fence = not in_fence
            continue
        out.append((in_fence, ln))
    return out


def stats(path):
    with open(path, encoding="utf-8") as fh:
        lines = fh.read().splitlines()
    blocks = split_blocks(lines)
    prose = [t for in_fence, t in blocks if not in_fence]
    code = [t for in_fence, t in blocks if in_fence]
    return {
        "lines": len(lines),
        "heads": sum(1 for t in lines if HEAD.match(t)),
        "fences": sum(1 for t in lines if FENCE.match(t)),
        "rows": sum(1 for t in prose if ROW.match(t)),
        "cjk_prose": [t for t in prose if CJK.search(t)],
        "cjk_code": [t for t in code if CJK.search(t)],
        "h1": next((t for t in lines if t.startswith("# ")), ""),
    }


for name in FILES:
    zh = os.path.join(ZH, name)
    en = os.path.join(EN, name)
    if not os.path.exists(en):
        problems.append("%s: 英文镜像缺失" % name)
        continue
    a, b = stats(zh), stats(en)
    for key, label in (("heads", "标题数"), ("fences", "围栏数"), ("rows", "表格行")):
        if a[key] != b[key]:
            problems.append("%s: %s 不一致 zh=%d en=%d" % (name, label, a[key], b[key]))
    if a["fences"] % 2:
        problems.append("%s: 英文围栏数为奇数" % name)
    if b["cjk_prose"]:
        # 允许刻意保留的中文字面量（库的默认值就是中文串），须带 "literal Chinese" 注解
        leftover = [t for t in b["cjk_prose"]
                      if "literal Chinese" not in t and MARK not in t]
        if leftover:
            problems.append("%s: 英文正文残留中文 %d 行，例如 %s"
                            % (name, len(leftover), leftover[0][:70]))
    # 代码块内的中文示例文案允许保留（有些示例刻意演示中文），只做提示不当错误
    diff = a["lines"] - b["lines"]
    if abs(diff) > max(6, a["lines"] * 0.06):
        problems.append("%s: 行数偏离过大 zh=%d en=%d" % (name, a["lines"], b["lines"]))
    # 链接必须能在 docs/en 目录里解析
    with open(en, encoding="utf-8") as fh:
        text = fh.read()
    for target in LINK.findall(text):
        if target.startswith(("http", "file:")):
            continue
        if not os.path.exists(os.path.normpath(os.path.join(EN, target))):
            problems.append("%s: 链接无法解析 -> %s" % (name, target))

print("对照文件数: %d" % len(FILES))
for name in FILES:
    if os.path.exists(os.path.join(EN, name)):
        a, b = stats(os.path.join(ZH, name)), stats(os.path.join(EN, name))
        print("  %-28s zh %4d 行 / en %4d 行  (H %d/%d, fence %d/%d, row %d/%d)"
              % (name, a["lines"], b["lines"], a["heads"], b["heads"],
                 a["fences"], b["fences"], a["rows"], b["rows"]))

if problems:
    print("\n问题 %d 条:" % len(problems))
    for p in problems:
        print("  - " + p)
    sys.exit(1)
print("\n结构校验全部通过")
