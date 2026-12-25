# 美术需求 · 街口的修鞋匠（street_cobbler）

> 状态：**可出图**
> 一句话：街口定点摆摊的修鞋匠——旧皮工作围裙、卷起的袖子、满是旧茧和胶黑的手，慢、稳、实在。
> 视觉照 [《势力设计准则》§七 街头](../../势力设计准则.md) 的固定用语：错位补丁与破边、无徽记、灰褐／土棕／烟灰／旧米黄；街头不给统一制服。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_cobbler` |
| npc_id ／ explorer_id | `21050` ／ —（未入 `npc.xlsx`，预定） |
| 归属 | 街头 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_cobbler.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头 §3.15 街口的修鞋匠](../势力/街头.md#315-街口的修鞋匠) ｜ [准则 §七 街头](../../势力设计准则.md)（出图固定用语） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约五十岁上下的男性；肩背厚实、手臂结实、略显粗壮；站姿稳、略沉。
- 发型发色／脸与神态：短发、两鬓灰白；脸朴实、眼角有细纹；**慢、实在**——目光平和、先想再说，嘴角一点很淡的实在笑；不精明、不怯懦。
- 服装（分层＋配色）：灰褐色粗麻内衫，**袖子卷到小臂**、袖口与肩肘磨出**毛边**并带一两块**错位补丁**（与衣料不同颜色/织法）；外罩一件**旧皮工作围裙**（磨痕、胶渍、边角发白）；腰侧塞一块擦手旧布；一条旧皮带。配色限灰褐、土棕、烟灰、旧米黄＋旧皮革棕，暗部暗褐；低饱和脏旧色。
- 道具（≤2 件）：一只**待修的旧鞋**（托在手里）；一把**短柄鞋锥**（另一手拿着）。**不画鞋摊、不画工具箱。**
- 可反复用的小动作／姿态：用拇指指腹蹭皮革、说话前先停一下 → 立绘取**一手托旧鞋、一手拿着鞋锥停在半空、拇指抵着鞋面**的姿态。
- 与同势力／相近角色的并排区分：与**收旧货的中间人**比——他有旧皮工作围裙、托着鞋和锥，不是提秤；与**老年乞丐 `beggar`**比——他有旧皮工作围裙、卷袖、手有旧茧胶黑，无斗篷手杖；与**商会/教廷**比——完全不整齐、无徽记。

## 必须画
- **旧皮工作围裙**（磨痕、胶渍），袖子卷到小臂；粗壮/厚实的中年身形；粗麻内衫有**错位补丁**与**毛边**。
- **手上有旧茧和胶黑**（手指粗、指腹与指节有茧、胶渍）；在画面里能看见手。
- 一只旧鞋＋一把短柄鞋锥（2 件道具）；**不拿鞋摊**。
- 慢、实在、平和的神情；灰褐／土棕／烟灰／旧米黄低饱和脏旧配色；**无徽记、无统一制服**。
- 正面、三分之四身切膝、纯白平背景无场景。
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。

## 不要画
- 鞋摊、长凳、小凳、鞋架、遮阳布、工具箱、招牌、摊位上的成排鞋子（**纯白背景无场景**）。
- 满腰挂工具、腰间挂鞋、鼓鼓囊囊的袋子；道具超过 2 件。
- 给他画上自己的靴子/脚、全身（**画幅切膝，不画脚**）；拄拐杖、披斗篷、罩兜帽。
- 长外袍、方形矮立领、两排铜扣、铜钱徽、火漆印（**商会**）；圣徽/十字、垂直高立领（**教廷**）。
- 金／黄铜、圆形家徽、蕾丝、深紫（贵族）；石板蓝灰制服、三齿方垛（卫兵／市政）；统一徽记／胸章／队徽、整齐制服、全员同款围裙。
- 推车、货担、旧木秤、锡壶（**中间人**）；短木剑（**小刃**）。
- 街道、街口、店门、灯笼/光影（**纯白背景无场景**）。
- 瘦弱书生样、精致美型手、亮色/崭新衣料。
- 欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，街口的修鞋匠：约五十岁上下、肩背厚实的中年男性，短发、两鬓灰白，脸朴实、眼角有细纹，目光平和、嘴角一点很淡的实在笑，慢而稳，正面朝镜头站着，站姿沉稳，三分之四身取景、画幅切在膝盖：从头顶画到大腿，双腿继续向下出画、底部不收口，灰褐色粗麻内衫、带有错位补丁与毛边、袖子卷到小臂，外罩一件磨旧起皱的旧皮工作围裙、上面有磨痕和胶渍，腰侧塞着一块擦手旧布，一条旧皮带，双手粗糙、有旧茧和胶黑，一只手托着一只待修的旧鞋，另一只手拿着一把短柄鞋锥停在半空、拇指抵着鞋面，配色限灰褐、土棕、烟灰、旧米黄与旧皮革棕的低饱和脏旧色、暗部暗褐，街头视觉语言：刻意没有制服，衣料上形状与颜色各异的错位补丁，毛边与破口，灰褐与土色粗布旧衣层叠，粗呢短罩衫、粗麻内衫、羊毛裤袜与布裹腿、旧皮护腕、绳腰带与旧皮革，低饱和脏旧色，无徽记、无同款制服；不要金、不要教廷骨白与暗红、不要商会深靛蓝与火漆、不要卫兵制服色、不要家徽，不要现代夹克长裤、不要交领宽袖，成人体型、厚实、写实人体，动漫式渲染，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a street-corner cobbler, a solid broad-shouldered man around fifty, short black hair with grey at the temples, a plain weathered face with fine wrinkles at the corners of his eyes, a calm honest gaze, a faint down-to-earth smile, slow and steady, standing and facing the camera straight on, grounded stance, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a grey-brown coarse linen under-tunic with mismatched patches and frayed edges, sleeves rolled up to the forearms, a worn leather work apron with scuff marks and glue stains, old and creased, an old cloth tucked at his waist, a worn leather belt, thick rough hands with old calluses and dark glue stains, one hand holding a worn old shoe waiting to be mended, the other hand holding a short-handled shoe awl poised in mid-air with the thumb braced against the shoe, muted dirty palette of grey-brown, earth brown, smoke grey, old beige and old leather brown with dark brown shadows, Western European medieval fantasy street-folk visual language: deliberately un-uniform, mismatched patches of different cloth and colours, frayed hems and torn edges, coarse grey-brown and earth-toned cloth in worn mixed layers, coarse wool short tunics, coarse linen under-tunics, wool hose and cloth leg wraps, old leather bracers, rope belts and old leather, muted dirty tones, no emblem and no matching uniform, no gold, no church white or red, no guild indigo or wax seals, no city-guard uniform, no family crest, no modern jacket or trousers, no wrap collar or wide kimono-like sleeves, adult proportions, sturdy middle-aged build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_cobbler --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口；**没有画到靴子/脚**
- [ ] 剪影四周有留白、不贴边
- [ ] 旧皮工作围裙＋卷袖＋厚实身形；**手上有旧茧和胶黑**；粗麻内衫有错位补丁与毛边
- [ ] 道具 ≤2 件（旧鞋＋鞋锥），没有鞋摊/凳子/工具箱/灯／场景
- [ ] 无斗篷/手杖/旧兽皮（与 `beggar` 分开）、无秤/壶（与中间人分开）、无木剑（与 `scamp` 分开）
- [ ] 无金／黄铜、无蜡封、无圣徽、无商会铜钱徽/矮立领/长外袍、无教廷高立领、无制服感
- [ ] **街头专项**：与老年乞丐 `beggar`（站姿、兜帽斗篷、长木手杖、旧兽皮）和小刃 `scamp`（站姿、短木剑）并排能一眼分开；与卫兵／市政（石板蓝灰制服＋三齿方垛）、商会（深靛蓝＋朱红蜡封＋铜金）、教廷（骨白＋暗赭红＋尖拱高立领）、贵族（金＋深紫＋圆形家徽）分开；全身**没有统一徽记／胸章／队徽**，不是同款制服
- [ ] 与并排角色能一眼分开：与中间人比是**围裙＋鞋＋锥**；与 `beggar` 比是**围裙卷袖、手有胶黑**；与商会账房比是**不整齐、无账本**

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`npc.art = street_cobbler`，预定 `npc_id = 21050`）。
