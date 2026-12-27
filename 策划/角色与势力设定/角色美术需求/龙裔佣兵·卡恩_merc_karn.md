# 美术需求 · 龙裔佣兵·卡恩（merc_karn）

> 状态：可出图
> 一句话：沉稳有分寸的龙裔佣兵——**仍是人形**：竖瞳、额角短角、颈侧与前臂的细鳞；深炭灰厚外衣＋旧皮护具＋暗色披风，不穿重甲、不带盾。
> 说明：按《佣兵名册》该节「外形（提案）」细化的出图提案稿；龙裔≠非人者/魔族组织成员；佣兵是 `explorer` 表角色，**不是任何势力成员**。
> **2026-12-27 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_karn` |
| npc_id ／ explorer_id | 无（佣兵不在 `npc.xlsx`）／ `70022` |
| 归属 | 佣兵（独立，非任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_karn.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 龙裔佣兵·卡恩（70022）](../角色/佣兵名册.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：三十岁上下的男性龙裔；高大挺拔、肩宽腰窄、匀称有力，站在那里的分量感来自松弛和稳（全能型的气质参考，不写数值）。
- 发色与龙裔特征（**克制、仍是人形**）：黑色短发剪得齐整；一对短小的暗色龙角从额角两侧生出、微微后弯、不张扬；颈侧有一小片细密的暗色鳞片，右前臂外侧也有细鳞；琥珀金色竖瞳；轮廓分明的东亚脸，五官端正，不是龙脸。
- 表情与神态：沉稳、目光平静、嘴角微收；有分寸，不压迫人、不傲慢。
- 服装（分层＋配色）：深炭灰色厚料短外衣（领口微敞，**不穿重甲**）；旧皮革护肩＋斜挎旧皮胸带＋缠在左前臂的旧皮护腕（右前臂露出细鳞）；一件暗色披风搭在肩后；深灰羊毛裤袜与布裹腿（内容段**不提靴/脚**）。
- 道具（≤2 件）：腰间一柄朴素无饰的入鞘长剑（旧皮鞘、素铁柄头）；**不带盾**。
- 可反复用的小动作／姿态：正面站立，站姿松弛；一手轻搭在另一只袖口上（理袖口的小动作），另一手自然垂放；下巴平、视线稳。
- 与相近角色的并排区分：与 70016 巴尔比——卡恩是挺拔修长、松弛有度的全能佣兵，不穿重甲、不带塔盾；与 70011 加恩比——不带盾、不背锤、不修铁器；与 70019 古鲁比——不是矮壮矿工、没有大镐与石粉；与 70017/70020 比——不做敏捷轻装或长弓手的剪影，披风与厚外衣更沉。

## 必须画

- **人形**龙裔：竖瞳（琥珀金）、额角一对短小暗色龙角、颈侧与前臂的细鳞；黑色短而齐的头发。
- 深炭灰厚外衣＋旧皮护肩/胸带/护腕＋暗色披风；腰带上一柄朴素入鞘长剑。
- 沉稳平静的神情、松弛的站姿；正面、三分之四身切膝，双腿继续向下出画。

## 不要画

- 怪物化：龙头、龙翼、龙尾、利爪、兽吻、獠牙、全身覆盖鳞甲、半龙半兽体型——**都不是**；鳞片只限颈侧一小片与前臂细鳞，角只限额角一对短角。
- 重甲、板甲、塔盾、大锤（那是巴尔/加恩）；巨剑与夸张武器；第三件道具。
- 发光火焰、龙焰特效、魔法光环、竖瞳画成凶恶/野性表情。
- 任何势力制服、徽记、圣徽；把龙裔画成「非人者/魔族」组织的成员或戴其标志。
- 灯光与场景；全身与靴子；欧美骨相；把属性/数值画成文字或符号（「全能」「战力」之类更不许出现在画面里）。

## ComfyUI 内容段（直接复制）

### --zh

```
西欧中世纪奇幻，三十岁上下的男性龙裔佣兵，人形，高大挺拔、肩宽腰窄、身材匀称有力，黑色短发剪得齐整，额角两侧生出一对短小暗色、微微后弯的龙角，颈侧有一小片细密的暗色鳞片，右前臂外侧有细鳞，琥珀金色的竖瞳，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深炭灰色厚料短外衣、领口微敞，旧皮革护肩、斜挎旧皮胸带、左前臂一只旧皮护腕，暗色披风搭在肩后，腰间一柄朴素无饰的入鞘长剑，站姿松弛、一手轻搭在另一只袖口上、另一手自然垂放，神情沉稳、目光平静、嘴角微收，成人比例、高大挺拔的人形身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en

```
Western European medieval fantasy, a tall dragon-blooded male mercenary in his thirties, clearly human in form, standing upright with broad shoulders and a lean waist, short neatly cut black hair, a pair of small dark horns sprouting from his temples and curving slightly back, a small patch of fine dark scales on the side of his neck and more fine scales on the outer side of his right forearm, amber-gold slit pupils, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a dark charcoal heavy cloth short coat with a slightly open collar, an old leather pauldron, a diagonal old leather chest strap and an old leather bracer on his left forearm leaving his right forearm scales visible, a dark cloak draped behind his shoulders, a plain unadorned sheathed sword at his waist, a relaxed stance, one hand lightly resting on the opposite cuff and the other arm relaxed at his side, a composed face, calm level gaze, closed lips, adult proportions, tall upright human build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, short black hair, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）

```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2026122206 --tag merc_karn --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相；也没有变成龙脸/兽脸
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边；披风与剑不越出画幅
- [ ] 道具不超过 1 件（入鞘长剑），没有多余的灯／场景；不带盾
- [ ] 龙裔特征克制：竖瞳＋额角短角＋颈侧与前臂细鳞，**仍是人形**；没有龙翼、龙尾、爪、全身鳞甲
- [ ] 无任何势力徽记/圣徽/制服；无火焰与发光特效
- [ ] 与并排角色能一眼分开：和巴尔比不穿重甲、不拿盾；和加恩比不带锤盾；和古鲁比不矮壮；和希拉/瑟琳比更沉更挺拔

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：佣兵填 `explorer.xlsx` 的 `explorer.art = merc_karn`（裸名），不写 `npc.art`；图像入库后由 Unity 生成 `.meta`，不要手写。
