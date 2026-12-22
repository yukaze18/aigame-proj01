# 美术需求 · 珍宝贩·银环（silverring）

> 状态：可出图
> 一句话：走街的珍宝贩子——灰蓝旧呢短斗篷、斜挎旧木货箱、看货时眯眼的精瘦小贩；独立角色，不是商会／街头／教廷的人。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `silverring` |
| npc_id ／ explorer_id | `21008` ／ —（已有 NPC 行） |
| 归属 | 独立（走街的珍宝贩子，无势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/silverring.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [角色/银环.md](../角色/银环.md)（外形描写目前全部为提案，本需求按提案出图口径写） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约三十岁的精瘦男性（性别按设定档提案口径，待本人确认）；中等身量、背微微驼、重心压在一条腿上，随时像要走。
- 发型发色／脸与神态：灰褐短发，头戴一顶旧灰褐呢软帽（帽檐上翻、不遮眼）；颧骨略高、眼角有笑纹；眼睛很亮、看货时微微眯起；嘴角带生意人爽利、精明的一点笑。
- 服装（分层＋配色）：灰蓝旧呢短斗篷（**双肩对称披下**，不是商会的深靛蓝＋单肩披法）→ 土褐粗布短衫、袖口扎紧 → 宽皮带＋小工具袋 → 深色长裤。限色：灰蓝、土褐、旧木褐、近黑。
- 道具（≤2 件）：① 带多层搭扣的**旧木货箱**（宽布带斜挎在身前）；② 一枚捏在手里的**淡蓝水晶／小护符**（端详用，**不发光、不做光效**）。
- 可反复用的小动作／姿态：一只手的拇指按在货箱搭扣上，另一只手把水晶举到胸前偏上、正反端详。
- 与同势力／相近角色的并排区分：米拉＝墨绿披风＋米白衬衣＋皮围裙；商会＝深靛蓝＋铜金＋朱红蜡封、单肩披法；赫伯＝酒红厚呢＋短手杖的敦实富商；鸦＝暖棕皮衣＋匕首（银环**不带武器、不是贼**）；与教廷的骨白／铁灰／尖拱高立领完全不同。

## 必须画
- 精瘦中等身量、背微驼、重心偏在一条腿上；正面朝镜头站立。
- 灰褐短发＋旧灰褐呢软帽，帽檐不压住眼睛；眼睛亮、微眯；带一点生意人的精明笑意。
- 灰蓝旧呢短斗篷，**双肩对称披下**；里面是土褐粗布短衫、袖口扎紧。
- 宽皮带＋一只小工具袋；深色长裤。
- 带多层搭扣的旧木货箱，宽布带斜挎在身前；一只手的拇指按在货箱搭扣上。
- 另一只手捏着一枚小小的淡蓝水晶（或朴素护符）举到胸前偏上端详，**无发光效果**。
- 整体限色在灰蓝、土褐、旧木褐、近黑内。

## 不要画
- **不要势力符号**：商会的深靛蓝＋单肩披法＋朱红蜡封＋铜钱徽；教廷的骨白＋铁灰分片胸甲＋尖拱高立领＋暗赭红圣带；贵族／宫廷的深紫、大面积金、家徽／金冠。
- **不要武器**：匕首、剑、绳钩都不要；不要做成贼的装束与姿态（鸦是另一张脸）。
- **不要发光特效／魔法光晕／星点**：水晶只是能被捏在手里的普通小物件。
- 不要为「银环」这个名字擅自加耳环、银饰或银环道具（来历未定，不是已定识别点）。
- 不要「鼓鼓囊囊」：货箱只此一只、工具袋只一小只；不要额外道具（灯、放大镜、天平、第二只袋子、卷轴）。
- 不要灯光、场景、柜台、店铺、街道；不要全身或靴子／脚（只画到膝盖，双腿向下出画）。
- 不要欧美骨相、写实照片风；不要追加风格尾缀（命令必须带 `--no-style`）；不要把角色名画进画面。

## ComfyUI 内容段（直接复制）

### --zh
```
一位走街的珍宝贩子：约三十岁的精瘦男性、中等身量、背微微驼着，正面朝镜头站立、重心压在一条腿上像随时要走，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，一顶旧的灰褐呢软帽帽檐略微上翻、不遮住眼睛，帽下露出灰褐短发，灰蓝旧呢短斗篷双肩对称披下（不是单肩披法），里面是土褐粗布短衫、袖口扎紧，腰间横系一条宽皮带、侧边挂一只小皮工具袋，深色长裤，一只带多层搭扣的旧木货箱用宽布带斜挎在身前，一只手的拇指按在货箱搭扣上，另一只手用拇指和食指捏着一枚小小的淡蓝水晶举到胸前偏上、正反端详，水晶只是普通小物件、没有发光特效，整体限色：灰蓝、土褐、旧木褐、近黑，眼睛很亮、看货时微微眯起，颧骨略高、眼角有笑纹，嘴角带着生意人爽利的一点笑，成人比例、精瘦中等身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a travelling treasure peddler, a lean man in his thirties of medium height with a slightly stooped back, standing facing the camera straight on with his weight resting on one leg as if about to walk off, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, short grey-brown hair under a worn grey-brown soft cap whose brim is turned up and does not cover his eyes, a faded grey-blue short wool cloak draped symmetrically over both shoulders, not single-shouldered, a rough earth-brown linen tunic underneath with the cuffs tied tight, a wide leather belt with a small plain tool pouch at one hip, dark trousers, an old wooden peddler's box with several tiers of buckles slung across his chest on a wide cloth strap, one hand resting on the box buckle, the other hand holding a small pale blue crystal between thumb and forefinger raised to chest height and examined from both sides, the crystal is a plain object with no glowing effect, a limited palette of faded grey-blue, earth brown, old wood brown and near-black, bright sharp eyes narrowed slightly as if appraising goods, high cheekbones with faint smile lines at the corners of his eyes, a quick confident merchant's smile, adult proportions, lean medium build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, short grey-brown hair, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 20261222 --tag silverring --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（旧木货箱＋手里的淡蓝水晶），没有多余的灯／场景
- [ ] 独立角色自检：没有商会／教廷／贵族／街头符号；不带武器、不做贼的装束与姿态
- [ ] 水晶无发光光晕；斗篷双肩对称披下（不是单肩披法）；帽檐不遮眼
- [ ] 与并排角色能一眼分开：和米拉比（灰蓝旧斗篷＋旧木货箱，不是墨绿披风＋皮围裙）；和商会干事比（旧木小贩，不是深靛蓝不对称外袍＋方孔铜钱徽）；和赫伯比（精瘦走街，不是敦实酒红外衣＋手杖）

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。对应命令：`python ComfyUI/脚本/cutout_one.py silverring`；`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name silverring`。
3. 配表归属：已有 NPC，填 `npc.xlsx` 的 `npc.art = silverring`（裸名）；改完表跑 `python Tools/export-tables.py`。
