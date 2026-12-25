# 美术需求 · 铁卫·加恩（merc_garn）

> 状态：**可出图**
> 一句话：洗得发白的深灰旧板甲守门人，背上斜绑旧方盾、腰挂小铁锤，站在门口像钉在地上的沉稳铁卫。
> 写法：依据 [佣兵名册](../角色/佣兵名册.md) 的「外形（提案）」与 `explorer` 表 70011 整理为**提案稿**；年龄、发色等「待补」项是出图提案，不是已定设定；属性与天赋只决定气质与装备方向，不写进画面。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_garn` |
| npc_id ／ explorer_id | —（非 `npc`）／ `70011` |
| 归属 | 佣兵（独立；`explorer` 表角色，不隶属任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_garn.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 铁卫·加恩](../角色/佣兵名册.md)（§二 1）；[15-夜晚行动](../../功能文档/15-夜晚行动.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：男性，约四十岁（提案）；高大、肩背宽厚，站姿稳。
- 发型发色／脸与神态：灰黑短发、短须；眼神平静、不苟言笑，下颌方正。
- 服装（分层＋配色）：洗得发白的深灰旧板甲（胸甲＋肩甲＋腰甲，磨损与旧划痕），内衬暗色粗麻内衫；左肩甲有一道明显的补焊痕；旧皮带束腰。整体限色：发白深灰、暗铁、旧皮革褐、内衬暗褐。
- 道具（≤2 件）：① 背上斜绑的旧**方盾**（不是圆盾、不是塔盾）；② 腰侧一把小铁锤（锻造与修甲用）。设定里的修甲钳不单独入画，守住 ≤2 件。
- 可反复用的小动作／姿态：站姿稳如钉在地上，一手扶住背后盾带、一手自然垂在腰侧铁锤旁；说话前可把盾轻轻一顿的劲头放在体态里。
- 与相近角色的并排区分：与**重装·巴尔（70016）**比——加恩**露脸无盔**、方盾＋小铁锤、板甲发白；巴尔盔压得低、塔盾＋短阔剑、体型更巨大。与**龙裔佣兵·卡恩（70022）**比——加恩带盾、带铁匠工具，卡恩不带盾、不修铁器。与**掘进者·古鲁（70019）**比——加恩是板甲守门人，古鲁是粗布短衣矿工。

## 必须画

- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）；正面对着镜头。
- 高大宽肩的成年男性体型；灰黑短发、短须、平静的眼神。
- 发白深灰的旧板甲，**左肩甲补焊痕**清晰可见（不是崭新制服甲）。
- 背上斜绑的旧方盾（方形轮廓可辨）。
- 腰侧小铁锤。
- 三分之四身、切在膝盖，双腿继续向下出画，底部不收口；四周留白。
- 纯白平背景。

## 不要画

- 任何势力制服、肩章、纹章、徽记、圣徽、商会标记、贵族纹章、卫兵徽章（他是佣兵，不隶属任何势力）。
- 头盔、全盔、兜帽、高立领（加恩露脸；头盔留给巴尔）。
- 圆盾、塔盾、长枪、战斧、行李背包堆；道具超过 2 件。
- 钳子大特写、腰带上挂满工具。
- 属性数值、战力数字、天赋徽标、任何文字或符号（属性/天赋只决定气质与装备方向，不画成画面元素）。
- 灯光、火光、月光、油灯、铁匠铺、城门、街道、室内等任何场景或氛围光。
- 靴子、脚、全身（切到膝盖，内容段不提靴子）。
- 欧美骨相、写实照片脸、夸张肌肉漫画风。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，约四十岁的高大男性铁卫，肩背宽厚、体型结实，灰黑短发、短须，正面站立面对镜头，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，穿洗得发白的深灰旧板甲，胸甲与肩甲有磨损旧划痕、左肩甲有一道明显的补焊痕，内衬暗褐粗麻内衫，旧皮腰带，背上斜绑一面旧方盾，腰侧挂一把小铁锤，站姿稳如钉在地上、一手扶住盾带，神情平静沉稳、眼神平、嘴角没有笑，整体限色：发白深灰、暗铁、旧皮革褐、暗褐，成人比例、高大宽肩、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a tall, broad-shouldered male gate guard in his forties, sturdy build with a strong back, short greying black hair and a short beard, standing facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, wearing washed-out dark grey old plate armour with worn scratches and a clearly visible re-welded seam on the left shoulder plate, over a dark brown coarse linen under-tunic, an old leather belt, an old square shield strapped diagonally across his back, a small iron hammer hanging at his hip, planted firmly in place like a post, one hand holding the shield strap, a calm steady expression, even gaze, no smile, a restrained palette of faded dark grey, dark iron, old leather brown and dark brown, adult proportions, tall broad-shouldered build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 12120011 --tag merc_garn --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（方盾＋小铁锤），没有多余的灯／场景
- [ ] 无任何势力制服、徽章、圣徽；不是势力成员
- [ ] 露脸无盔、左肩甲补焊痕可见；没有画成圆盾或塔盾
- [ ] 与并排角色能一眼分开：和 70016 巴尔比——加恩露脸、方盾、小铁锤；巴尔压盔、塔盾、短阔剑；和 70022 卡恩比——加恩带盾
- [ ] 画面里没有属性数值、天赋徽标或任何文字

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图：`python ComfyUI/脚本/cutout_one.py merc_garn` → `立绘透明-merc_garn.png`。
3. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name merc_garn`（正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/merc_garn.png`）。
4. 配表：`explorer.xlsx` 的 `explorer.art = merc_garn`（裸名），改完跑 `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
5. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正／反向提示词。
