# -*- coding: utf-8 -*-
"""把这一轮的截图收进 开发日志/图/（devlog 的图必须在 git 里，不能引用 _linkcheck/）。"""
import os
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

pairs = [
    ("策划/功能文档/图/04-日程-日历.png", "开发日志/图/09-日程弹窗-日历页.png"),
    ("_linkcheck/05-fee.png",            "开发日志/图/10-缴费日-商会干事上门.png"),
    ("_linkcheck/04-trash-drag.png",     "开发日志/图/11-垃圾桶改容器-拖动描红框.png"),
    ("_linkcheck/05-gm.png",             "开发日志/图/12-GM面板-列表.png"),
]

for src, dst in pairs:
    s = os.path.join(ROOT, src)
    d = os.path.join(ROOT, dst)
    im = Image.open(s)
    w, h = im.size
    if w > 1200:
        im = im.resize((1200, round(h * 1200 / w)), Image.LANCZOS)
    im.save(d, optimize=True)
    print("%-46s %sx%s  %d KB" % (dst, im.size[0], im.size[1], os.path.getsize(d) // 1024))
