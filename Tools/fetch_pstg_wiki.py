#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
抓取 probablystolenguide.com（《深空当铺 / Probably Stolen》爱好者 Wiki）
简体中文站正文，转成 Markdown 存本地。

用途约束（重要）:
  本脚本产出仅用于 G:\\AIGame_Proj01 项目【内部】竞品研究，不外传、不发布、
  不进入任何对外产物。正文著作权归该站原作者；游戏名称/文本/美术归
  Questing Goose Studio 与 tinyBuild。产出目录已写入 .gitignore。

技术说明:
  - robots.txt 为 User-agent: * / Allow: /，站点主动提供 sitemap
  - 只取 <article> 区域，天然排除侧栏「知识目录」、AI 向导、反馈弹窗
  - 默认限速 1 req/s + 固定 UA，避免给静态站造成压力

用法:
  python Tools/fetch_pstg_wiki.py --limit 3 --out _probe   # 试抓 3 篇
  python Tools/fetch_pstg_wiki.py                          # 全量
"""

import argparse
import hashlib
import html as htmlmod
import io
import json
import os
import re
import sys
import time
import urllib.request
import urllib.error
import xml.etree.ElementTree as ET
from html.parser import HTMLParser

BASE = "https://probablystolenguide.com"
UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) DSH-internal-research/1.0"
SITEMAP = BASE + "/sitemap-0.xml"
PREFIX = "/zh-hans/"
# 纯列表页，无正文价值
SKIP_SEGMENTS = ("/tags/", "/recent/")

FETCHED_AT = time.strftime("%Y-%m-%d")

VOID = {"br", "hr", "img", "input", "meta", "link", "source", "area",
        "base", "col", "embed", "param", "track", "wbr"}
SKIP = {"script", "style", "template", "svg", "noscript", "iframe",
        "button", "form", "select", "option", "video", "audio"}
TRANSPARENT = {"div", "section", "article", "main", "aside", "header",
               "footer", "figure", "figcaption", "span", "label", "details"}


# ---------------------------------------------------------------- 极简 DOM
class Node:
    __slots__ = ("tag", "attrs", "children", "parent", "text")

    def __init__(self, tag, attrs=None, parent=None, text=None):
        self.tag = tag
        self.attrs = dict(attrs or {})
        self.children = []
        self.parent = parent
        self.text = text

    def cls(self):
        return self.attrs.get("class", "")


class DOM(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.root = Node("#root")
        self.cur = self.root

    def handle_starttag(self, tag, attrs):
        n = Node(tag, attrs, self.cur)
        self.cur.children.append(n)
        if tag not in VOID:
            self.cur = n

    def handle_startendtag(self, tag, attrs):
        self.cur.children.append(Node(tag, attrs, self.cur))

    def handle_endtag(self, tag):
        if tag in VOID:
            return
        node = self.cur
        while node is not self.root and node.tag != tag:
            node = node.parent
        if node is not self.root:
            self.cur = node.parent

    def handle_data(self, data):
        if data.strip():
            self.cur.children.append(Node("#text", parent=self.cur, text=data))


def walk(node):
    yield node
    for c in node.children:
        for d in walk(c):
            yield d


def find_first(node, tag):
    for n in walk(node):
        if n.tag == tag and n is not node:
            return n
    return None


def abs_url(u, page_url):
    if not u:
        return u
    if u.startswith("//"):
        return "https:" + u
    if u.startswith("/"):
        return BASE + u
    if u.startswith(("http://", "https://", "#", "mailto:")):
        return u
    return page_url.rsplit("/", 1)[0] + "/" + u


def node_text(n):
    return "".join(c.text or "" for c in walk(n) if c.tag == "#text")


def detach(n):
    if n.parent is None:
        return
    while n in n.parent.children:
        n.parent.children.remove(n)


def strip_noise(article):
    """去掉广告位、面包屑、脚本残留、空容器。"""
    drop = []
    for n in walk(article):
        if n is article:
            continue
        if n.tag in SKIP:
            drop.append(n)
        elif "data-adsterra-slot" in n.attrs:
            drop.append(n)
        elif n.tag == "div" and "adsterra" in n.cls().lower():
            drop.append(n)
        elif n.tag == "nav" and n.attrs.get("aria-label") in ("当前位置", "本文目录"):
            drop.append(n)
        elif n.tag in ("span", "div", "p") and node_text(n).strip() == "广告":
            drop.append(n)
        elif n.tag == "span" and "tracking-wider" in n.cls():
            # 顶部「深空当铺 Wiki」分类小标，页面主体已有 h1
            drop.append(n)
    for n in drop:
        detach(n)

    # 清掉空壳。注意：#text 只在非空白时才建节点，所以「无子节点」== 无内容。
    # 每轮 O(n)、最多 depth 轮；不要在里面调 node_text（那是 O(子树)，会炸成 O(n^3)）。
    while True:
        removed = 0
        for n in list(walk(article)):
            if n is article or n.tag not in (
                    "div", "section", "span", "p", "figure",
                    "header", "footer", "aside", "ul", "ol", "li"):
                continue
            if n.children:
                continue
            detach(n)
            removed += 1
        if not removed:
            break
    return article


# ---------------------------------------------------------------- 渲染
WS = re.compile(r"[ \t\r\n\u3000]+")


def inline(nodes):
    out = []
    for n in nodes:
        if n.tag == "#text":
            out.append(WS.sub(" ", n.text))
            continue
        if n.tag in SKIP:
            continue
        if n.tag == "br":
            out.append("\n")
        elif n.tag in ("strong", "b"):
            t = inline(n.children).strip()
            out.append("**%s**" % t if t else "")
        elif n.tag in ("em", "i"):
            t = inline(n.children).strip()
            out.append("*%s*" % t if t else "")
        elif n.tag == "code":
            t = inline(n.children).strip()
            out.append("`%s`" % t if t else "")
        elif n.tag == "del":
            t = inline(n.children).strip()
            out.append("~~%s~~" % t if t else "")
        elif n.tag == "a":
            t = inline(n.children).strip()
            href = abs_url(n.attrs.get("href", ""), n.attrs.get("_page", "") or "")
            if t and href and not href.startswith("#"):
                out.append("[%s](%s)" % (t, href))
            else:
                out.append(t)
        elif n.tag == "img":
            src = n.attrs.get("src", "")
            if src:
                alt = n.attrs.get("alt", "") or ""
                out.append("![%s](%s)" % (alt, abs_url(src, "")))
        elif n.tag in ("sup", "sub", "mark", "small", "time", "abbr"):
            out.append(inline(n.children))
        else:
            out.append(inline(n.children))
    return "".join(out)


def tidy(s):
    s = WS.sub(" ", s)
    s = re.sub(r"\s+([,.;:!?，。；：！？、）】」》])", r"\1", s)
    s = re.sub(r"([（【「《])\s+", r"\1", s)
    s = re.sub(r"\s*\n\s*", "\n", s)
    return s.strip()


def list_md(node, depth, out):
    ordered = node.tag == "ol"
    idx = 1
    for li in [c for c in node.children if c.tag == "li"]:
        heads, nested = [], []
        for c in li.children:
            (nested if c.tag in ("ul", "ol") else heads).append(c)
        txt = tidy(inline(heads)) or ""
        marker = ("%d. " % idx) if ordered else "- "
        txt = txt.replace("\n", " ")
        out.append("  " * depth + marker + txt)
        for n in nested:
            list_md(n, depth + 1, out)
        idx += 1


def table_md(tbl):
    rows = []
    for tr in walk(tbl):
        if tr.tag != "tr":
            continue
        parent_tbl = tr.parent
        while parent_tbl is not None and parent_tbl.tag not in ("table", "#root"):
            parent_tbl = parent_tbl.parent
        if parent_tbl is not tbl:
            continue
        cells = []
        for cell in tr.children:
            if cell.tag not in ("td", "th"):
                continue
            t = tidy(inline(cell.children)).replace("\n", " ")
            cells.append(t.replace("|", "\\|"))
        if cells:
            rows.append(cells)
    if not rows:
        return []
    width = max(len(r) for r in rows)
    rows = [r + [""] * (width - len(r)) for r in rows]
    out = ["| " + " | ".join(rows[0]) + " |",
           "|" + "|".join([" --- "] * width) + "|"]
    for r in rows[1:]:
        out.append("| " + " | ".join(r) + " |")
    return out


def blocks(node, out):
    for n in node.children:
        t = n.tag
        if t == "#text":
            s = tidy(n.text)
            if s:
                out.append(s)
        elif t in SKIP:
            continue
        elif t in ("h1", "h2", "h3", "h4", "h5", "h6"):
            lvl = int(t[1])
            s = tidy(inline(n.children))
            if s:
                out.append("#" * lvl + " " + s)
        elif t == "p":
            s = tidy(inline(n.children))
            if s:
                out.append(s)
        elif t in ("ul", "ol"):
            list_md(n, 0, out)
            out.append("")
        elif t == "table":
            md = table_md(n)
            if md:
                out.append("\n".join(md))
                out.append("")
        elif t == "pre":
            code = "".join(c.text or "" for c in n.children
                           if c.tag == "#text" or c.tag == "code")
            out.append("```\n" + code.strip("\n") + "\n```")
        elif t == "blockquote":
            sub = []
            blocks(n, sub)
            for line in "\n".join(sub).split("\n"):
                out.append("> " + line)
            out.append("")
        elif t == "hr":
            out.append("---")
        elif t in ("dl",):
            for c in n.children:
                s = tidy(inline(c.children))
                if not s:
                    continue
                out.append(("**%s**" % s) if c.tag == "dt" else ": " + s)
        elif t == "details":
            s = tidy(inline([c for c in n.children if c.tag == "summary"]))
            if s:
                out.append("**" + s + "**")
            wrap = Node("#wrap")
            wrap.children = [c for c in n.children if c.tag != "summary"]
            blocks(wrap, out)
        elif t in TRANSPARENT or t in ("li", "td", "th", "tr", "thead", "tbody"):
            blocks(n, out)
        else:
            s = tidy(inline([n]))
            if s:
                out.append(s)


# ---------------------------------------------------------------- 抓取
def http_get(url, timeout=40, retries=3):
    last = None
    for i in range(retries):
        try:
            req = urllib.request.Request(url, headers={
                "User-Agent": UA,
                "Accept-Language": "zh-CN,zh;q=0.9",
            })
            with urllib.request.urlopen(req, timeout=timeout) as r:
                return r.read().decode("utf-8", "replace")
        except Exception as e:  # noqa: BLE001
            last = e
            time.sleep(1.5 * (i + 1))
    raise last


def list_urls():
    xml = http_get(SITEMAP)
    root = ET.fromstring(xml)
    ns = "{http://www.sitemaps.org/schemas/sitemap/0.9}"
    urls = []
    for loc in root.iter(ns + "loc"):
        u = (loc.text or "").strip()
        if not u.startswith(BASE + PREFIX):
            continue
        if any(seg in u for seg in SKIP_SEGMENTS):
            continue
        urls.append(u)
    return sorted(set(urls))


def page_to_md(url):
    raw = http_get(url)
    dom = DOM()
    dom.feed(raw)
    article = find_first(dom.root, "article")
    if article is None:
        article = find_first(dom.root, "main")
    if article is None:
        raise RuntimeError("no <article>/<main>")
    strip_noise(article)

    h1 = find_first(article, "h1")
    title = tidy(inline(h1.children)) if h1 is not None else ""

    body = []
    blocks(article, body)
    text = "\n\n".join(x for x in body if x.strip() != "" or x == "")
    text = re.sub(r"\n{3,}", "\n\n", text).strip()
    # 绝对化文内链接
    text = re.sub(r"\]\((/[^)]*)\)", lambda m: "](%s%s)" % (BASE, m.group(1)), text)
    return title, text


def slug_of(url):
    p = url[len(BASE):].strip("/")
    return p.replace("/", "__") or "index"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="竞品分析/深空当铺/wiki存档")
    ap.add_argument("--limit", type=int, default=0)
    ap.add_argument("--delay", type=float, default=1.0)
    ap.add_argument("--only", default="", help="只抓 URL 含该子串的页面")
    args = ap.parse_args()

    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:  # noqa: BLE001
        pass

    urls = list_urls()
    if args.only:
        urls = [u for u in urls if args.only in u]
    if args.limit:
        urls = urls[:args.limit]
    print("待抓取: %d 篇" % len(urls))

    outdir = args.out
    os.makedirs(outdir, exist_ok=True)
    manifest, fails = [], []

    for i, url in enumerate(urls, 1):
        try:
            title, text = page_to_md(url)
        except Exception as e:  # noqa: BLE001
            fails.append((url, str(e)))
            print("  [%d/%d] FAIL %s :: %s" % (i, len(urls), url, e))
            continue

        rel = url[len(BASE + PREFIX):].strip("/")
        sub = os.path.join(outdir, os.path.dirname(rel)) if os.path.dirname(rel) else outdir
        os.makedirs(sub, exist_ok=True)
        path = os.path.join(outdir, (rel or "index") + ".md")

        head = (
            "> **来源**：%s\n"
            "> **站点**：probablystolenguide.com（《深空当铺 / Probably Stolen》独立爱好者 Wiki）\n"
            "> **抓取日期**：%s\n"
            "> **用途**：项目内部竞品研究，请勿外传或发布\n"
            "> 正文著作权归该站原作者；游戏名称、文本与美术权利归 Questing Goose Studio / tinyBuild。\n"
            "\n"
        ) % (url, FETCHED_AT)

        body = text
        if title and not body.lstrip().startswith("#"):
            body = "# " + title + "\n\n" + body
        doc = head + body + "\n"
        with io.open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(doc)

        manifest.append({
            "url": url,
            "title": title,
            "path": os.path.relpath(path, ".").replace("\\", "/"),
            "chars": len(text),
            "sha256": hashlib.sha256(doc.encode("utf-8")).hexdigest()[:16],
            "fetched_at": FETCHED_AT,
        })
        print("  [%d/%d] ok %6d字  %s" % (i, len(urls), len(text), rel or "index"))
        time.sleep(args.delay)

    with io.open(os.path.join(outdir, "_manifest.json"), "w",
                 encoding="utf-8", newline="\n") as f:
        json.dump({"source": BASE + PREFIX, "fetched_at": FETCHED_AT,
                   "count": len(manifest), "failures": fails,
                   "pages": manifest}, f, ensure_ascii=False, indent=2)

    total = sum(m["chars"] for m in manifest)
    print("\n完成: %d 篇, 正文合计 %d 字, 失败 %d"
          % (len(manifest), total, len(fails)))
    return 0 if not fails else 1


if __name__ == "__main__":
    sys.exit(main())
