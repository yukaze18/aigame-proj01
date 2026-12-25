# 美术需求 · 矿工·多姆（merc_dom）

> 状态：**可出图**
> 一句话：敦实年轻的矿工，粗布短罩衫卷到肘上、满脸石粉，矿灯帽的灯推在额头上，肩上扛一把短镐。
> 写法：依据 [佣兵名册](../角色/佣兵名册.md) 的「外形（提案）」与 `explorer` 表 70013 整理为**提案稿**；种族（提案为普通人类、**不是矮人**）、年龄等「待补」项是出图提案；属性与天赋只决定气质与装备方向，不写进画面。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_dom` |
| npc_id ／ explorer_id | —（非 `npc`）／ `70013` |
| 归属 | 佣兵（独立；`explorer` 表角色，不隶属任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_dom.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 矿工·多姆](../角色/佣兵名册.md)（§二 3）；[15-夜晚行动](../../功能文档/15-夜晚行动.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：男性，约二十五六岁（提案）；普通人类（提案）；敦实的中等身材、肩膀厚实，**不是矮人**（正常人类身高与比例），也**不是古鲁**。
- 发型发色／脸与神态：粗硬黑短发；脸上沾石粉；直爽、带点憨气的笑，眼神亮。
- 服装（分层＋配色）：粗布短罩衫，**袖口卷到肘上**；手背有旧疤；**不穿厚皮护肩、不背支坑绳卷**（那是后期古鲁的装束）。整体限色：粗布灰褐、炭黑、石粉灰、旧铁色。
- 道具（≤2 件）：① 头戴的矿灯帽（矿灯推在额头上、**不点亮不发光**）；② 肩扛的短镐。设定里的石锤与凿子为守住 ≤2 件不单独入画。
- 可反复用的小动作／姿态：肩上扛短镐，一手扶住镐柄；说话时用镐柄顿一下地的劲头放在体态里；站得稳、肩膀微松。
- 与相近角色的并排区分：与**掘进者·古鲁（70019）**比——多姆是前期的年轻矿工，粗布短罩衫＋矿灯帽＋短镐；古鲁更沉稳粗壮，厚皮护肩＋大镐＋凿锤＋腰间粗绳卷。与**杜林（21016）**比——多姆是普通人类中等身材，**不是四个半头高的矮人**、没有铜红双辫胡、不扛锻锤。

## 必须画

- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）；正面对镜头。
- 年轻男性、敦实的中等身材、正常人类比例（不是矮人）；粗硬黑短发，脸上沾石粉。
- 粗布短罩衫，袖口卷到肘上；手背旧疤。
- 矿灯帽，灯推到额头上且不亮（不要画成发光灯）。
- 肩上扛的短镐。
- 三分之四身、切在膝盖，双腿继续向下出画，底部不收口；四周留白。
- 纯白平背景。

## 不要画

- 任何势力制服、纹章、徽记、圣徽、商会标记、贵族纹章、卫兵徽章（他是佣兵，不隶属任何势力）。
- 矮人比例（短腿粗臂、四个半头高）、铜红双辫胡、矮人锻锤（那是 21016 杜林）。
- 厚皮护肩、大镐＋凿锤＋粗绳卷（那是 70019 古鲁的装束）。
- 矿灯发光、光晕、灯光、矿洞、火把、石壁等场景或氛围光。
- 兜帽、高立领、长斗篷。
- 属性数值、战力数字、天赋徽标、任何文字或符号（属性/天赋只决定气质与装备方向，不画成画面元素）。
- 道具超过 2 件、腰上挂满石锤凿子。
- 靴子、脚、全身（切到膝盖，内容段不提靴子）。
- 欧美骨相、写实照片脸。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，约二十五六岁的年轻人类矿工，敦实的中等身材、肩膀厚实、正常人类身高比例、不是矮人，粗硬黑短发，脸上沾着浅土黄色的石粉，穿粗布短罩衫、袖口卷到肘上，手背有旧疤，正面站立面对镜头，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，头戴矿灯帽、矿灯推在额头上且不点亮，肩上扛一把短镐、一只手扶着镐柄，神情直爽、带点憨气的笑，整张图是明确彩色的（不是黑白照片、不是灰色单色画），用低饱和的彩色配色：土黄与赭黄粗布短罩衫、暖棕肤色（脸颊带红润）、深棕木镐柄、陶土红腰带、铁灰矿灯帽，色相丰富有明有色（不要整体灰调），成人比例、敦实中等身材、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a young human miner around twenty-six, stocky medium build with normal human height and broad sturdy shoulders, not a dwarf, short rough black hair, light tan rock dust on his face, wearing a coarse cloth short tunic with the sleeves rolled up to the elbows, old scars on the backs of his hands, standing facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a miner's cap with a small lamp pushed up on his forehead and switched off, a short pickaxe carried over one shoulder, one hand holding the pickaxe handle, a straightforward cheerful expression, a slightly goofy honest grin, the whole image clearly in full colour, not a black-and-white image, not a grey monochrome drawing, a muted but colourful palette: ochre and earthy tan coarse cloth short tunic, warm brown skin tone with rosy cheeks, a dark brown wooden pickaxe handle, a terracotta red waist wrap, an iron-grey miner's cap, rich colour variety with clear hue and chroma, no greyscale overall, adult proportions, stocky medium build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 12120013 --tag merc_dom --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（矿灯帽＋短镐），没有多余的灯／场景；矿灯不发光
- [ ] 无任何势力制服、徽章、圣徽；不是势力成员
- [ ] 不是矮人、没有铜红双辫胡；没有厚皮护肩、粗绳卷（没有画成古鲁）
- [ ] 与并排角色能一眼分开：和 70019 古鲁比——多姆年轻、矿灯帽、短镐、无厚皮护肩；古鲁厚皮护肩、大镐＋凿锤＋粗绳；和 21016 杜林比——多姆正常人类身高、无矮人比例
- [ ] 画面里没有属性数值、天赋徽标或任何文字

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图：`python ComfyUI/脚本/cutout_one.py merc_dom` → `立绘透明-merc_dom.png`。
3. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name merc_dom`（正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/merc_dom.png`）。
4. 配表：`explorer.xlsx` 的 `explorer.art = merc_dom`（裸名），改完跑 `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
5. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正／反向提示词。
