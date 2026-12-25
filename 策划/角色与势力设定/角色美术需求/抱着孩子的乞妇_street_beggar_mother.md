# 美术需求 · 抱着孩子的乞妇（street_beggar_mother）

> 状态：**可出图**
> 一句话：披巾罩头、只在门口站着的乞妇——怀里用旧布裹着一个熟睡的婴儿，低声、垂眼、怕给人添麻烦。
> 视觉照 [《势力设计准则》§七 街头](../../势力设计准则.md) 的固定用语：错位补丁与破边、无徽记、灰褐／土棕／烟灰／旧米黄；街头不给统一制服。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_beggar_mother` |
| npc_id ／ explorer_id | `21046` ／ —（未入 `npc.xlsx`，预定） |
| 归属 | 街头 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_beggar_mother.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头 §3.11 抱着孩子的乞妇](../势力/街头.md#311-抱着孩子的乞妇) ｜ [准则 §七 街头](../../势力设计准则.md)（出图固定用语） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约二十五到三十岁的年轻妇人（设定**不写死年纪**）；身形清瘦、肩背微弓。
- 发型发色／脸与神态：深色头发收在披巾里；旧灰褐色粗呢披巾罩住头发与肩背、**压得低，半遮着脸**；脸削瘦、**视线低垂不直视人**、眉头轻蹙、嘴唇轻抿，低声、有礼、怯怯的，怕给人添麻烦。
- 服装（分层＋配色）：灰褐色粗呢短罩衫与粗麻内衫，袖口与下摆磨出**毛边与破口**、带**形状颜色各异的错位补丁**；旧粗呢披巾（补丁、边缘**毛边与破口**）；一条旧绳腰带系腰。配色限灰褐、土棕、烟灰、旧米黄，暗部暗褐；低饱和脏旧色。
- 道具（≤2 件）：**怀里的婴儿**——旧布襁褓裹着，只露出一点脸颊与细细的胎发，安静睡着。**婴儿算随身物，不是第二角色**；除此之外不再加道具。
- 可反复用的小动作／姿态：把孩子往上托、把披巾往下拉 → 立绘取**一臂稳稳抱着襁褓贴在心口、另一手攥着披巾边缘/轻托襁褓底**的姿态。
- 与同势力／相近角色的并排区分：她是街头**唯一抱着孩子**的人；与**小刃 `scamp`、捡剩饭的妹妹、跑腿孩子**（儿童）比——她是成人、怀里是**婴儿襁褓**；与**老年乞丐 `beggar`**比——无斗篷手杖、是披巾。

## 必须画
- **一手抱着襁褓中的婴儿**（贴胸、被旧布裹住，婴儿只露一点脸颊/绒发，很小）；**婴儿是随身物，不是第二个站立角色**。
- 披巾罩头、半遮脸；视线低垂、不直视镜头；神态低声、有礼、怯怯的。
- 灰褐粗呢短罩衫与粗麻内衫＋**错位补丁**（形状/颜色各异）＋**毛边与破口**＋旧绳腰带＋旧粗呢披巾。
- 灰褐／土棕／烟灰／旧米黄低饱和脏旧配色，暗部暗褐；**无徽记、无统一制服**。
- 正面、三分之四身切膝、纯白平背景无场景；婴儿用 **infant／child proportions**（小、头身比大），妇人用 adult proportions。
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。

## 不要画
- 孩子站到地上、牵在手里、被抱着走/背在背上；**第二个孩子**；孩子正脸大特写；孩子抢镜成为主角。
- 把婴儿画成大孩子（幼儿/儿童身形）或比例不对；奶瓶、玩具、拨浪鼓。
- 她进店、拎篮子、提包裹、拿碗；第二件道具。
- 圣母像/圣像画/光环/宗教画构图；首饰、亮色、新衣、绣花。
- 老年乞丐的三件套：兜帽斗篷、长木手杖、旧兽皮；小刃的木剑。
- 店门、门口、街道、灯笼/光影（**纯白背景无场景**）。
- 金／黄铜、圆形家徽、蕾丝、深紫（贵族）；铜金圆章、朱红蜡封、深靛蓝（商会）；尖拱高立领、骨白长袍、暗赭红圣带、圣徽（教廷）；石板蓝灰制服、三齿方垛（卫兵／市政）。
- 统一徽记／胸章／队徽、整齐制服、高立领、全员同款斗篷。
- 欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，抱着孩子的乞妇：约二十五到三十岁、清瘦的年轻妇人，深色头发收在一条旧灰褐色粗呢披巾里，披巾罩住头与肩背、边缘有毛边与破口并带错位补丁，头微微低着、披巾压得低只露出半张清瘦的脸，视线低垂、不直视镜头，眉头轻蹙、嘴唇轻抿，低声有礼、怯怯的，怕给人添麻烦，正面朝镜头站着，三分之四身取景、画幅切在膝盖：从头顶画到大腿，双腿继续向下出画、底部不收口，灰褐色粗呢短罩衫与粗麻内衫、袖口与下摆磨破起毛并带形状颜色各异的错位补丁，一条旧绳腰带系在腰间，一条手臂稳稳抱着一个用旧布裹着的襁褓婴儿，婴儿贴在她胸前，安静睡着，只露出一点点脸颊和细细的胎发，另一只手攥着披巾边缘，画面只有她一个人物，婴儿是怀里的襁褓、不是第二个站立角色，配色限灰褐、土棕、烟灰与旧米黄的低饱和脏旧色、暗部暗褐，街头视觉语言：刻意没有制服，衣料上形状与颜色各异的错位补丁，毛边与破口，灰褐与土色粗布旧衣层叠，粗呢短罩衫、粗麻内衫、羊毛裤袜与布裹腿、旧皮护腕、绳腰带与旧皮革，低饱和脏旧色，无徽记、无同款制服；不要金、不要教廷骨白与暗红、不要商会深靛蓝与火漆、不要卫兵制服色、不要家徽，不要现代夹克长裤、不要交领宽袖，成人体型、清瘦、写实人体，婴儿很小、用婴儿比例，动漫式渲染，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a beggar woman holding her baby, a thin young woman in her late twenties, dark hair tucked under an old grey-brown coarse wool shawl that covers her hair and shoulders, the shawl pulled low so only half of her lean face shows, mismatched patches and frayed torn edges on the shawl, head slightly bowed, gaze lowered, not looking straight at the viewer, brows slightly knitted, lips pressed, quiet, polite and timid, standing and facing the camera straight on, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, a worn grey-brown coarse wool short tunic over a coarse linen under-tunic with frayed cuffs and hem and mismatched patches of different cloth and colours, an old hempen rope belt tied around her waist, one arm cradling a swaddled infant wrapped in an old cloth against her chest, the baby sleeping quietly, only a little of its cheek and fine hair showing, the other hand gripping the edge of her shawl, a single figure only, the swaddled baby is a carried bundle, not a second standing character, muted dirty palette of grey-brown, earth brown, smoke grey and old beige with dark brown shadows, Western European medieval fantasy street-folk visual language: deliberately un-uniform, mismatched patches of different cloth and colours, frayed hems and torn edges, coarse grey-brown and earth-toned cloth in worn mixed layers, coarse wool short tunics, coarse linen under-tunics, wool hose and cloth leg wraps, old leather bracers, rope belts and old leather, muted dirty tones, no emblem and no matching uniform, no gold, no church white or red, no guild indigo or wax seals, no city-guard uniform, no family crest, no modern jacket or trousers, no wrap collar or wide kimono-like sleeves, adult proportions, slim build, realistic anatomy, the infant tiny with infant proportions, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_beggar_mother --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 只有**一个站立人物**，怀里婴儿是襁褓/随身物；婴儿比例小、只露一点脸；没有第二个孩子
- [ ] 披巾罩头半遮脸、视线低垂、怯怯有礼；没有圣母像/光环感
- [ ] 道具 ≤2 件（只有婴儿襁褓），没有多余的篮子、碗、灯／场景
- [ ] 灰褐粗呢短罩衫＋粗麻内衫＋错位补丁＋毛边破边＋旧绳腰带＋旧粗呢披巾；无斗篷、无手杖、无旧兽皮（与 `beggar` 分开）；无金／黄铜、无蜡封、无圣徽、无制服感
- [ ] **街头专项**：与老年乞丐 `beggar`（站姿、兜帽斗篷、长木手杖、旧兽皮）和小刃 `scamp`（站姿、短木剑）并排能一眼分开；与卫兵／市政（石板蓝灰制服＋三齿方垛）、商会（深靛蓝＋朱红蜡封＋铜金）、教廷（骨白＋暗赭红＋尖拱高立领）、贵族（金＋深紫＋圆形家徽）分开；全身**没有统一徽记／胸章／队徽**，不是同款制服
- [ ] 与并排角色能一眼分开：与 `scamp`/捡剩饭的妹妹比是**成年妇人抱婴儿**；与 `beggar` 比是**披巾、无斗篷手杖**

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`npc.art = street_beggar_mother`，预定 `npc_id = 21046`）。
