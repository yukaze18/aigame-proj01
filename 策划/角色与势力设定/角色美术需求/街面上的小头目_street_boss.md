# 美术需求 · 街面上的小头目（`street_boss`）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：三十来岁、衣料比手下干净、进门先理袖口、笑里带刺的街面小头目；半新旧外衣＋空手只是占位提案。
> ⚠️ **按设定档：街头视觉语言未定之前不要先画。** 街头还没写进 [《势力设计准则》](../../势力设计准则.md)（§三仍标 ❌ 未定）；**须本人先定视觉语言并写进准则后再出图**。本文件的 `--zh`／`--en` 只是**占位稿**，服装配色全部来自设定档的占位提案；**街头不给统一制服**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_boss` |
| npc_id ／ explorer_id | `21040`（预定，未入表）／ — |
| 归属 | 街头（小混混组上头） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_boss.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头.md §3.5 街面上的小头目](../势力/街头.md) · [势力设计准则 §三（街头未定）](../../势力设计准则.md) |

## 角色要点（出图时看的）

- **年龄／性别／体型**：三十来岁的成年男性（设定既有）；中等身量、肩背挺直，不壮不瘦，站得稳。
- **发型发色／脸与神态**：黑发比手下梳得整齐（向后拢、鬓角干净）；慢条斯理的笑、眼睛半眯、笑里带刺，下巴微抬、要面子。
- **服装（分层＋配色，占位提案）**：**半新的深灰褐外衣**——衣料比手下干净、平整、没有补丁，袖口整齐；内搭旧麻色／浅灰褐衬衣；腰间一条旧的深褐布带；深褐长裤。限色：深灰褐、旧麻色、暗褐，**没有亮色、没有金饰**。新旧混搭：外衣半新、内衬与腰带旧。
- **道具（≤2 件）**：无。**空手来，不拿东西**；**无外露武器**；**不给金饰、宝石、戒指**（设定硬约束，免与贵族／商会撞）。
- **可反复用的小动作／姿态**：站定，一只手正理着另一只袖口，头微偏、目光斜着看人。
- **与同势力／相近角色的并排区分**：
  - 巷口的小混混（`street_thug_corner`）：衣襟不整、松垮斜站、叼草；他**衣着平整、站得直、理袖口、空手**。
  - 看场子的大个子（`street_bouncer`）：更高更壮、抱臂、粗布更素；他中等身量、衣料干净。
  - 跑腿的小个子（`street_runner`）：矮小少年、捏纸片；他是成年、空手。
  - 小刃（`scamp`）：少年、土棕补丁布衣、木剑；他与小刃无共同件。
  - 老年乞丐（`beggar`）：灰褐兜帽斗篷＋木手杖＋旧兽皮；他无斗篷、无手杖、无兽皮。
  - 收旧货的中间人（`street_secondhand_dealer`）：有车、带旧货；他空手、不带货。

## 必须画

- 三十来岁的成年男性，中等身量、肩背挺直、站得稳。
- 梳得比手下整齐的黑发、干净的鬓角；慢条斯理、笑里带刺、半眯眼的微笑。
- 一只手正理着另一只袖口的动作。
- 半新的深灰褐外衣（干净平整、没有补丁）、旧麻色／浅灰褐衬衣、旧的深褐布腰带、深褐长裤。
- 全身上下限色在深灰褐／旧麻色／暗褐，没有亮色、没有金色配件。
- 正面朝镜头；三分之四身，切到膝盖，双腿继续向下出画、底部不收口；日式动漫脸；纯白平背景无场景。

## 不要画

- **不要统一制服**、不要西装化／会所化的整齐套装；不要徽章／队标／圣徽。
- 不要商会元素：靛蓝、火漆／蜡封、成排铜扣、账簿、黄铜配件；不要画成商会账房或掌柜。
- 不要教廷元素：骨白长袍、圣带、领口圣徽。
- **不要金饰、宝石、戒指、项链、金扣**；**不要武器**（尤其外露的刀／剑／匕首）。
- 不要兜帽斗篷、木手杖、旧兽皮（老年乞丐 `beggar` 的识别件）；不要短削木剑（小刃 `scamp` 的识别件）。
- 不要任何道具（空手，手里不拿东西）；不要钱袋、账簿、烟斗、灯、街道、店铺、柜台等。
- 不要血、伤、凶狠表情、纹身；不要亮色。
- 不要全身与靴子（画幅切膝）；不要欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
街面上的小头目：三十来岁的成年男性，中等身量、肩背挺直，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，黑发比旁人梳得整齐、向后拢、鬓角干净，慢条斯理的笑、眼睛半眯、笑里带刺，下巴微抬，一只手的指尖正理着另一只袖口，人空手站着、不拿任何东西，一件半新的深灰褐色外衣，衣料干净平整、没有补丁、袖口整齐，里面是旧麻色的粗布衬衣，腰间一条旧的深褐色布腰带，深褐色长裤，没有金饰、没有宝石、没有武器、没有纹身，整体限色：深灰褐、旧麻色、暗褐，没有亮色，不着急、话慢而带刺的神态，成人比例、中等身量的成年男性身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a street boss, a man around thirty, of medium build with a straight back, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, neat black hair combed back more tidily than his men, clean sideburns, a slow easy smile with half-lidded eyes and a hint of a sting in it, chin slightly raised, one hand casually straightening the cuff of his other sleeve, standing empty-handed with nothing in his hands, a half-new dark grey-brown outer coat, clean smooth cloth with no patches and neat cuffs, an old hemp-coloured rough cloth shirt underneath, an old dark brown cloth sash at his waist, dark brown trousers, no gold jewellery, no gems, no weapon, no tattoos, a limited palette of dark grey-brown, old hemp and dark brown, no bright colour, unhurried and needling expression, adult proportions, medium adult male build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_boss --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边；头顶完整在画内
- [ ] 空手无道具，没有武器、没有金饰宝石、没有灯／场景
- [ ] **无统一制服、无徽章**；无商会（靛蓝／蜡封／成排铜扣／账簿）与教廷（骨白／圣带／圣徽）元素
- [ ] 衣着「比手下干净但旧」：半新外衣平整、内衬与腰带旧；不精致到像贵族或会首
- [ ] 无兜帽斗篷／手杖／旧兽皮（不像 `beggar`）；无木剑（不像 `scamp`）
- [ ] 与并排角色能一眼分开：比 `street_thug_corner` 衣着整齐、不叼草；比 `street_bouncer` 矮且衣料更干净；比 `street_secondhand_dealer` 空手无车
- [ ] ⚠️ 本轮为**暂缓**：以上自检只在本人已把街头视觉语言写进准则、并把占位配色替换为定稿口径后才执行

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = street_boss`）。
4. ⚠️ 不满足本条闸门请勿执行：**须本人先定街头视觉语言并写进《势力设计准则》**，本文件从「暂缓」改为「可出图」、替换占位配色后，才从第 1 步开始。
