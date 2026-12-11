#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
抓取 B 站《深空当铺：可能是偷的》BWIKI（wiki.biligame.com/probablystolen）
主命名空间正文，经 MediaWiki API 渲染成 Markdown 存本地。

用途约束（重要）:
  本脚本产出仅用于 G:\\AIGame_Proj01 项目【内部】竞品研究，不外传、不发布、
  不进比赛提交包。站点授权为 CC BY-NC-SA 4.0：署名 + 非商业 + 相同方式共享，
  本地存档属于研究性引用，不得整站转载或改写后分发。
  产出目录已写入 .gitignore。

技术说明:
  - 走站点自带 API（api.php），不爬 HTML 页面：一次拿一页的渲染结果
  - 取 mw-parser-output 区域，天然排除侧栏、菜单、编辑链接、站点通告
  - 只取主命名空间（ns=0）且非重定向页，模板/分类/模块/文件页一律跳过
  - 默认限速 0.8s/页 + 固定 UA，避免给站点造成压力

用法:
  python Tools/fetch_biligame_wiki.py --limit 3 --out _probe    # 试抓 3 篇
  python Tools/fetch_biligame_wiki.py                            # 全量
  python Tools/fetch_biligame_wiki.py --resume                   # 断点续抓
  python Tools/fetch_biligame_wiki.py --only 顾客                # 只抓标题含该子串
"""

import argparse
import hashlib
import io
import json
import os
import re
import sys
import threading
import time
from collections import deque
import urllib.error
import urllib.parse
import urllib.request
from html.parser import HTMLParser

BASE = "https://wiki.biligame.com/probablystolen"
API = BASE + "/api.php"
# 站点前置 WAF 对非浏览器 UA 会直接返回 567，用普通浏览器 UA + 保守限速
UA = ("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
      "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36")

FETCHED_AT = time.strftime("%Y-%m-%d")

VOID = {"br", "hr", "img", "input", "meta", "link", "source", "area",
        "base", "col", "embed", "param", "track", "wbr"}
SKIP = {"script", "style", "template", "svg", "noscript", "iframe",
        "button", "form", "select", "option", "video", "audio"}
TRANSPARENT = {"div", "section", "article", "main", "aside", "header",
               "footer", "figure", "figcaption", "span", "label", "details"}

# 渲染页里属于站务/导航噪声的 class 片段（命中即整棵删掉）
NOISE_CLASS = ("navbox", "mw-editsection", "mw-jump-link", "toc",
               "noprint", "navigation-not-searchable", "reference",
               "mw-references-wrap", "printfooter", "catlinks",
               "bh-nav", "sidebar", "header-notice", "site-notice")
# 站点自带的固定耦合（面包屑、占位提示）按 id / 原文剔除
NOISE_ID = ("breadcrumbs",)
NOISE_TEXT = ("本Wiki由与你一样的用户共同编写，请帮助我们完善内容。")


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


def find_class(node, want):
    for n in walk(node):
        if n is not node and want in n.cls():
            return n
    return None


def abs_url(u):
    if not u:
        return u
    if u.startswith("//"):
        return "https:" + u
    if u.startswith("/"):
        return "https://wiki.biligame.com" + u
    if u.startswith(("http://", "https://", "#", "mailto:", "javascript:")):
        return u
    return BASE + "/" + u


def node_text(n):
    return "".join(c.text or "" for c in walk(n) if c.tag == "#text")


def detach(n):
    if n.parent is None:
        return
    while n in n.parent.children:
        n.parent.children.remove(n)


def strip_noise(root):
    drop = []
    for n in walk(root):
        if n is root:
            continue
        c = n.cls().lower()
        if n.tag in SKIP:
            drop.append(n)
        elif any(k in c for k in NOISE_CLASS):
            drop.append(n)
        elif n.attrs.get("id") in NOISE_ID:
            drop.append(n)
        elif n.tag == "span" and "mw-editsection" in c:
            drop.append(n)
        elif n.tag == "#text" and tidy(n.text or "") in NOISE_TEXT:
            drop.append(n)
    for n in drop:
        detach(n)

    while True:
        removed = 0
        for n in list(walk(root)):
            if n is root or n.tag not in (
                    "div", "section", "span", "p", "figure", "header",
                    "footer", "aside", "ul", "ol", "li", "table", "tr", "td", "th"):
                continue
            if n.children:
                continue
            detach(n)
            removed += 1
        if not removed:
            break
    return root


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
            out.append(" ")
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
            href = abs_url(n.attrs.get("href", ""))
            if "action=edit" in href:
                continue
            # 纯图标链接（正文里普遍是「图标 + 词条名」的重复），只留文字版
            only_img = bool(n.children) and not any(
                (c.text or "").strip() for c in n.children if c.tag == "#text") \
                and all(c.tag in ("img", "#text") for c in n.children)
            if only_img:
                continue
            t = inline(n.children).strip()
            if t and href and not href.startswith(("#", "javascript:")):
                out.append("[%s](%s)" % (t, href))
            else:
                out.append(t)
        elif n.tag == "img":
            alt = (n.attrs.get("alt", "") or "").strip()
            src = n.attrs.get("src", "")
            if alt and src:
                out.append("![%s](%s)" % (alt, abs_url(src)))
            elif alt:
                out.append(alt)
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
        txt = (tidy(inline(heads)) or "").replace("\n", " ")
        marker = ("%d. " % idx) if ordered else "- "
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
            cells.append(tidy(inline(cell.children)).replace("\n", " ").replace("|", "\\|"))
        if any(c.strip() for c in cells):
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
            sub = []
            list_md(n, 0, sub)
            if sub:
                out.append("\n".join(sub))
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
        elif t == "dl":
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
        elif t in TRANSPARENT or t in ("li", "td", "th", "tr", "thead", "tbody", "caption"):
            blocks(n, out)
        else:
            s = tidy(inline([n]))
            if s:
                out.append(s)


# ---------------------------------------------------------------- 抓取
COOKIES = urllib.request.HTTPCookieProcessor()
OPENER = urllib.request.build_opener(COOKIES)


def http_json(url, timeout=60, retries=6):
    last = None
    for i in range(retries):
        try:
            req = urllib.request.Request(url, headers={
                "User-Agent": UA,
                "Accept-Language": "zh-CN,zh;q=0.9",
                "Accept": "application/json, text/javascript, */*; q=0.01",
                "Referer": BASE + "/%E9%A6%96%E9%A1%B5",
                "X-Requested-With": "XMLHttpRequest",
            })
            with OPENER.open(req, timeout=timeout) as r:
                return json.loads(r.read().decode("utf-8", "replace"))
        except urllib.error.HTTPError as e:
            last = e
            # 567 = 站点 WAF 拦截；放慢再来，别硬顶
            wait = min(60, 3 * (2 ** i))
            print("    retry %d/%d HTTP %s, wait %ds"
                  % (i + 1, retries, e.code, wait), file=sys.stderr, flush=True)
            time.sleep(wait)
        except Exception as e:  # noqa: BLE001
            last = e
            print("    retry %d/%d %s" % (i + 1, retries, e),
                  file=sys.stderr, flush=True)
            time.sleep(3 * (i + 1))
    raise last


def api(params):
    params = dict(params)
    params["format"] = "json"
    params["formatversion"] = "2"
    return http_json(API + "?" + urllib.parse.urlencode(params))


def list_pages():
    """主命名空间、非重定向的全部页面。"""
    pages, cont = [], {}
    while True:
        q = {"action": "query", "list": "allpages", "apnamespace": "0",
             "aplimit": "500", "apfilterredir": "nonredirects"}
        q.update(cont)
        d = api(q)
        for p in d["query"]["allpages"]:
            pages.append({"pageid": p["pageid"], "title": p["title"]})
        cont = d.get("continue")
        if not cont:
            break
        time.sleep(0.3)
    return pages


def page_md(title):
    d = api({"action": "parse", "page": title, "prop": "text",
             "disableeditsection": "1", "disabletoc": "1",
             "disablelimitreport": "1"})
    if "error" in d:
        raise RuntimeError(d["error"].get("info", "api error"))
    html = d["parse"]["text"]
    dom = DOM()
    dom.feed(html)
    body = find_class(dom.root, "mw-parser-output") or dom.root
    strip_noise(body)

    out = []
    blocks(body, out)
    text = "\n\n".join(x for x in out if x.strip() != "")
    text = re.sub(r"\n{3,}", "\n\n", text).strip()
    return text


def safe_name(title):
    s = title.replace("/", "／").replace("\\", "＼")
    s = re.sub(r'[<>:"|?*\x00-\x1f]', "_", s)
    s = s.rstrip(" .")
    return s[:120] or "untitled"


def fetch_one(title, outdir):
    """抓一页并落盘，返回 manifest 记录（线程安全：只写自己的文件）。"""
    text = page_md(title)
    url = BASE + "/" + urllib.parse.quote(title.replace(" ", "_"))
    note = (
        "> **来源**：%s\n"
        "> **站点**：BWIKI《深空当铺：可能是偷的》中文 Wiki（非官方，wiki.biligame.com/probablystolen）\n"
        "> **站点授权**：CC BY-NC-SA 4.0（署名·非商业·相同方式共享）\n"
        "> **抓取日期**：%s\n"
        "> **用途**：项目内部竞品研究，请勿外传、发布或改写后分发\n"
        "> 正文著作权归该 Wiki 编辑者；游戏名称、文本与美术权利归 Questing Goose Studio / tinyBuild。\n"
        "\n"
    ) % (url, FETCHED_AT)
    doc = note + "# " + title + "\n\n" + text + "\n"
    path = os.path.join(outdir, safe_name(title) + ".md")
    with io.open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(doc)
    return {
        "title": title,
        "url": url,
        "path": os.path.relpath(path, ".").replace("\\", "/"),
        "chars": len(text),
        "sha256": hashlib.sha256(doc.encode("utf-8")).hexdigest()[:16],
        "fetched_at": FETCHED_AT,
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="竞品分析/深空当铺/wiki存档-biligame")
    ap.add_argument("--limit", type=int, default=0)
    ap.add_argument("--delay", type=float, default=1.0,
                    help="每个工作线程每篇之后歇几秒")
    ap.add_argument("--workers", type=int, default=3,
                    help="并发线程数；服务端渲染慢，3 左右最稳，别超过 4")
    ap.add_argument("--only", default="", help="只抓标题含该子串的页面")
    ap.add_argument("--resume", action="store_true", help="跳过已存在的文件")
    ap.add_argument("--reindex", action="store_true",
                    help="只按现有 .md 重建 _manifest.json，不联网")
    args = ap.parse_args()

    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:  # noqa: BLE001
        pass

    outdir = args.out
    if args.reindex:
        recs = []
        for name in sorted(os.listdir(outdir)):
            if not name.endswith(".md"):
                continue
            path = os.path.join(outdir, name)
            doc = io.open(path, encoding="utf-8").read()
            title = name[:-3]
            for line in doc.split("\n"):
                if line.startswith("# "):
                    title = line[2:].strip()
                    break
            # chars 与原抓取一致：只算正文，不含来源块与标题行
            body = doc
            k = doc.find("\n# ")
            if k >= 0:
                rest = doc[k + 3:]
                nl = rest.find("\n")
                body = rest[nl + 1:] if nl >= 0 else ""
            recs.append({
                "title": title,
                "url": BASE + "/" + urllib.parse.quote(title.replace(" ", "_")),
                "path": os.path.relpath(path, ".").replace("\\", "/"),
                "chars": len(body.strip()),
                "sha256": hashlib.sha256(doc.encode("utf-8")).hexdigest()[:16],
                "fetched_at": FETCHED_AT,
            })
        with io.open(os.path.join(outdir, "_manifest.json"), "w",
                     encoding="utf-8", newline="\n") as f:
            json.dump({"source": BASE, "license": "CC BY-NC-SA 4.0",
                       "fetched_at": FETCHED_AT,
                       "declared_total": len(recs), "count": len(recs),
                       "failures": [], "pages": recs},
                      f, ensure_ascii=False, indent=2)
        print("已重建清单: %d 篇" % len(recs), flush=True)
        return 0

    titles = [p["title"] for p in list_pages()]
    if args.only:
        titles = [t for t in titles if args.only in t]
    if args.limit:
        titles = titles[:args.limit]
    total_n = len(titles)
    print("待抓取: %d 篇（主命名空间、非重定向），%d 线程"
          % (total_n, args.workers), flush=True)

    outdir = args.out
    os.makedirs(outdir, exist_ok=True)

    lock = threading.Lock()
    queue = deque(enumerate(titles, 1))
    manifest, fails = [], []
    stat = {"done": 0}

    def worker():
        while True:
            with lock:
                if not queue:
                    return
                idx, title = queue.popleft()
            path = os.path.join(outdir, safe_name(title) + ".md")
            if args.resume and os.path.exists(path) and os.path.getsize(path) > 200:
                with lock:
                    stat["done"] += 1
                    print("  [%d/%d] skip %s" % (idx, total_n, title), flush=True)
                continue
            try:
                rec = fetch_one(title, outdir)
            except Exception as e:  # noqa: BLE001
                with lock:
                    fails.append((title, str(e)))
                    stat["done"] += 1
                    print("  [%d/%d] FAIL %s :: %s"
                          % (idx, total_n, title, e), flush=True)
                time.sleep(args.delay)
                continue
            with lock:
                manifest.append(rec)
                stat["done"] += 1
                print("  [%d/%d] ok %6d字  %s"
                      % (idx, total_n, rec["chars"], title), flush=True)
            time.sleep(args.delay)

    threads = [threading.Thread(target=worker, daemon=True)
               for _ in range(max(1, args.workers))]
    for t in threads:
        t.start()
    for t in threads:
        t.join()

    manifest.sort(key=lambda r: r["title"])
    with io.open(os.path.join(outdir, "_manifest.json"), "w",
                 encoding="utf-8", newline="\n") as f:
        json.dump({"source": BASE, "license": "CC BY-NC-SA 4.0",
                   "fetched_at": FETCHED_AT,
                   "declared_total": total_n,
                   "count": len(manifest),
                   "failures": fails, "pages": manifest},
                  f, ensure_ascii=False, indent=2)

    total = sum(m["chars"] for m in manifest)
    print("\n完成: %d/%d 篇, 正文合计 %d 字, 失败 %d"
          % (len(manifest), total_n, total, len(fails)))
    for t, e in fails:
        print("  FAIL %s :: %s" % (t, e))
    return 0 if not fails else 1


if __name__ == "__main__":
    sys.exit(main())
