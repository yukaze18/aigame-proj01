# 美术需求 · 重装·巴尔（merc_bal）

> 状态：**可出图**
> 一句话：像一堵墙的高大重装，旧深铁色重甲、宽得挡路的肩甲，背厚塔盾、腰挂没出过鞘的短阔剑，开口重盔下只露脸的中部与短须。
> 写法：依据 [佣兵名册](../角色/佣兵名册.md) 的「外形（提案）」与 `explorer` 表 70016 整理为**提案稿**；年龄等「待补」项是出图提案；属性与天赋只决定气质与装备方向，不写进画面（他是无天赋佣兵，画面也不加任何徽标）。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_bal` |
| npc_id ／ explorer_id | —（非 `npc`）／ `70016` |
| 归属 | 佣兵（独立；`explorer` 表角色，不隶属任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_bal.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 重装·巴尔](../角色/佣兵名册.md)（§二 6）；[15-夜晚行动](../../功能文档/15-夜晚行动.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：男性，约三十五岁（提案）；高大厚重，整个人像一堵墙，肩背极宽。
- 发型发色／脸与神态：短须；眼神慢半拍、沉静实在；不结巴、不痴呆。
- 服装（分层＋配色）：旧重甲包裹严实（胸甲、宽肩甲、臂甲、腰甲），**开口重盔**：盔沿压低、深护颊框住脸，只露出脸的中部与短须，但**眼睛必须可见**（便于核验东亚五官；不做全封闭面甲）。整体限色：暗铁灰、旧甲近黑、铁锈褐、短须深褐。
- 道具（≤2 件）：① 背上厚**塔盾**；② 腰侧入鞘的**短阔剑**（不拔鞘）。无铁锤、无钳子等铁匠工具。
- 可反复用的小动作／姿态：一手扶着塔盾肩带，站定不动；听完话先慢慢点一下头的沉稳感。
- 与相近角色的并排区分：与**铁卫·加恩（70011）**比——巴尔更巨大厚重，重甲更严实、盔压低只露半脸、塔盾＋入鞘短阔剑，**无铁锤、无工具、无天赋**；加恩露脸无盔、板甲发白、方盾＋小铁锤。与**龙裔佣兵·卡恩（70022）**比——巴尔是重甲肉盾、带塔盾；卡恩是深色厚外衣＋旧皮护具、不带盾、不穿重甲。

## 必须画

- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸；露出的脸部与眼睛要能被核验）；正面对镜头。
- 高大厚重、肩背极宽的成年男性；短须。
- 旧深铁色重甲（胸甲＋宽肩甲＋臂甲＋腰甲），不是崭新制服甲，无任何纹章。
- 开口重盔：低盔沿＋深护颊，只露脸的中部与短须，**眼睛清楚可见**。
- 背上的厚塔盾。
- 腰侧入鞘的短阔剑。
- 三分之四身、切在膝盖，双腿继续向下出画，底部不收口；四周留白。
- 纯白平背景。

## 不要画

- 任何势力制服、纹章、徽记、圣徽、商会标记、贵族纹章、卫兵徽章（他是佣兵，不隶属任何势力）。
- 全封闭面甲、看不见眼睛的盔；兜帽、高立领。
- 铁锤、钳子、铁匠工具、方盾（那是加恩的）；圆盾、长枪、战斧。
- 属性数值、战力数字、天赋徽标、任何文字或符号（无天赋也不画「佣兵」徽标，属性/天赋只决定气质与装备方向）。
- 灯光、火光、月光、油灯、城门、街道、室内等任何场景或氛围光。
- 靴子、脚、全身（切到膝盖，内容段不提靴子）。
- 道具超过 2 件、背包行李堆。
- 欧美骨相、写实照片脸、痴呆或结巴的呆傻表情；不要画成加恩的克隆。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，约三十五岁的高大厚重男性重装佣兵，体型魁梧如墙、肩背极宽，穿旧深铁色重甲包裹严密，肩甲宽厚，背上绑一面厚塔盾，腰侧挂一把入鞘的短阔剑，头戴开口重盔：盔沿压低、深护颊框住脸，只露出脸的中部与短须、眼睛清楚可见，正面站立面对镜头，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，一手扶着塔盾肩带，另一只手自然垂在身侧，神情沉静缓慢、眼神慢半拍，整体限色：暗铁灰、旧甲近黑、铁锈褐、短须深褐，成人比例、魁梧厚重、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a huge, heavily built male heavy infantryman around thirty-five, massive broad-shouldered body like a wall, wearing old dark iron heavy plate armour that covers him completely, very wide shoulder plates, a thick tower shield strapped on his back, a sheathed short broadsword at his waist, an open-faced heavy helmet with a low brow and deep cheek guards framing his face, leaving only the middle of his face and a short dark beard visible with his eyes clearly seen, standing facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, one hand holding the tower shield shoulder strap, the other arm hanging naturally at his side, a calm, slow, steady expression, a slightly delayed quiet gaze, a restrained palette of dark iron grey, near-black old armour, rust brown and dark brown beard, adult proportions, massive heavy build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 12120016 --tag merc_bal --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相；盔下眼睛可见、表情不呆傻
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（塔盾＋入鞘短阔剑），没有多余的灯／场景
- [ ] 无任何势力制服、徽章、圣徽；不是势力成员
- [ ] 不是全封闭面甲；没有铁锤、钳子、方盾（没画成加恩）
- [ ] 与并排角色能一眼分开：和 70011 加恩比——巴尔更巨大、重甲近黑、盔压低、塔盾＋短阔剑；加恩露脸、板甲发白、方盾＋小铁锤；和 70022 卡恩比——巴尔重甲带塔盾，卡恩不穿重甲、不带盾
- [ ] 画面里没有属性数值、天赋徽标或任何文字

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图：`python ComfyUI/脚本/cutout_one.py merc_bal` → `立绘透明-merc_bal.png`。
3. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name merc_bal`（正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/merc_bal.png`）。
4. 配表：`explorer.xlsx` 的 `explorer.art = merc_bal`（裸名），改完跑 `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
5. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正／反向提示词。
