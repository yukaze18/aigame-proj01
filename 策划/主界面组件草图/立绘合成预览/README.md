# 立绘合成预览

> 2026-12-27 建立。**只读原草图，输出到本目录，不覆盖 `08-功能按钮与物品方案.png` 等任何正式草图。**

- `08-服务窗立绘预览-罗恩.png` — 全图 2560×1080：把 `Npc_Draw/merc_ron.png` 按深空当铺参考帧构图合进 08 的服务窗（玻璃后、外侧桌沿遮挡、玻璃反光压回人物上方）。
- `08-服务窗立绘预览-罗恩-局部.png` — 服务窗局部裁切，方便快速看效果。
- `08-服务窗-多NPC效果.png` — 8 位 NPC（mira/heber/merc_ron/lune/durin/rudy/ruga/isabella_hunt）同一套做法合进 08 服务窗的 4×2 拼图；`npc_art_layout` 的 zoom/offset 已叠加。
- `08-服务窗-全63NPC效果.png` — 全部 63 张立绘的 8×8 总览（半尺寸格），`npc_art_layout` 全量参数的效果。
- `paste_portrait_into_08.py` — 合成脚本；换角色改 `PORTRAIT` / `OUT_NAME`，调大小位置改 `SCALE` / `HEAD_TOP_Y` / `HEAD_CENTER_X`。
- `preview_sketch_multinpc.py` — 多 NPC 拼图脚本（底图固定为 08 原图；不读 `shop_interior.png` 等场景背景）。

命名：`<原图编号>-<预览内容>-<角色>.png`；正式草图（01–09）保持原样不动。
