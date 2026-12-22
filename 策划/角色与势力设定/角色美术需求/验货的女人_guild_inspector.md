# 美术需求 · 验货的女人（guild_inspector）

> 状态：可出图
> 一句话：商会里最利落的一个——外袍开襟、袖口挽起露出手腕，一手货单一手印章，眼神先落在货上、不落在人脸上。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `guild_inspector` |
| npc_id ／ explorer_id | `21024`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 商会（The Ledger，`faction 20002`） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/guild_inspector.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [商会.md](../势力/商会.md) §三「验货的女人」；[势力设计准则 §二](../../势力设计准则.md)（出图固定用语） |

## 角色要点（出图时看的）

- 年龄／性别／体型：约四十岁的女性（已定"她"）；清瘦、背直、肩线利落，站姿干脆。
- 发型发色／脸与神态：黑发在脑后挽成紧实的低髻、鬓边几缕碎发掖在耳后；眼神锐利、先看货后看人，不笑、嘴角抿着一点掂量，下巴平——像刚验完货正要开价。
- 服装（分层＋配色）：商会通用语言利落版——深靛蓝及膝长外袍、开襟不系扣、V 形翻领、宽袖、下摆松垂；内层燕麦白宽松长衫、**袖口翻起到手腕以上、露出一截手腕**；左肩搭同色短披风（只搭一侧、左右不对称）；燕麦白软布腰带缠得紧、结塞在身侧；铜扣零星三枚；胸前**铜金圆章吊坠**（细皮绳、正圆、掌大、菱形＋横杠）。
- 道具（≤2 件）：一册皮面货单／账册夹在臂侧；一枚铜柄火漆印章握在另一手。
- 可反复用的小动作／姿态：验货前先把袖口再往上挽一寸；看货时用指背在货边蹭一下——立绘取"袖口已挽起、握印章的手停在身前"。
- 与同势力／相近角色的并排区分：比**干事**是女性、清瘦、无客套笑、袖口挽起；比**奥兰**不戴铜边镜、不带羽毛笔、看货不看字；比**莉可**年长、无软布帽、不抱一摞账册；比**会首／老账房**年轻；比**跑街的信童**拿货单与印章、不拿信。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。
- 深靛蓝及膝开襟外袍、V 形翻领、宽袖、下摆松垂；内层燕麦白长衫、袖口翻起到手腕以上、露出腕部。
- 左肩单侧短披风（只搭一侧、左右不对称）；燕麦白软布腰带缠紧、结塞身侧；铜扣仅三枚。
- 胸前铜金圆章吊坠：正圆、掌大、细皮绳、"菱形＋一道横杠"；单枚、无内外双环。
- 一册货单／账册＋一枚铜柄印章（≤2 件）；不笑、眼神锐利。
- 正面、切到膝盖；双腿继续向下出画、底部不收口；纯白平背景、无场景。

## 不要画
- 硬立领、成排双列铜扣、皮带金属方扣；中式方孔铜钱／盘扣／云纹。
- 圣徽／十字；羽毛笔、铜边镜、软布帽（奥兰／莉可的识别物）——别出现。
- 宝石、羽毛、亮银、蕾丝、墨绿、皮围裙、铁灰分片甲、大面积紫、血污。
- 不要货箱、天平、放大镜、货物堆（道具最多货单＋印章）；不要第二个红色物。
- 不要灯光、店内、库房、街道等场景；不要画到脚与靴子；不要欧美骨相；不要画成妩媚或娇小少女感。

## ComfyUI 内容段（直接复制）

### --zh
```
验货的女人：约四十岁的女性，清瘦、背直、肩线利落，黑发在脑后挽成紧实的低髻、鬓边几缕碎发掖在耳后，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深靛蓝及膝长外袍、开襟不系扣、V 形翻领、宽袖、下摆松垂，内层燕麦白宽松长衫、袖口翻起到手腕以上、露出一截手腕，左肩搭一件同色短披风（只搭一侧、左右不对称），燕麦白软布腰带缠得紧、结塞在身侧，铜扣零星三枚，胸前挂一枚铜金圆章吊坠（细皮绳、正圆、约一掌大，章面压一个菱形加一道横杠的简单商人印记，单枚、无内外双环），一手夹着一册皮面货单、另一手握一枚铜柄火漆印章，整体限色：深靛蓝、铜金、燕麦白、近黑，眼神锐利、先看货后看人、不笑、嘴角抿着一点掂量、下巴平，像刚验完货正要开价，成人比例、清瘦身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a merchant guild goods inspector, a lean woman around forty, straight-backed with a crisp posture, black hair pulled back into a tight low bun with a few loose strands tucked behind her ears, standing and facing the camera straight on, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, a deep indigo knee-length open overcoat worn unbuttoned with a V-shaped lapel, wide sleeves and a soft draping hem, an oat-white loose linen shirt underneath with the cuffs rolled up above her wrists, showing her wrists, a short shoulder cape of the same indigo draped over her left shoulder only so that the silhouette is deliberately asymmetric, a soft oat-white cloth sash wrapped tightly with the knot tucked at her side, only three small brass buttons, a palm-sized round brass-gold medallion pendant hanging at the centre of her chest on a thin leather cord, a simple merchant's mark pressed into it, one diamond with a single horizontal bar, one medallion only, no double rings, a leather-bound goods ledger tucked under one arm and a brass-handled sealing stamp in her other hand, a restrained palette of deep indigo, brass, oat white and near-black, loose unstructured drapery, no stiff standing collar, no rows of buttons, a sharp appraising gaze, eyes that weigh the goods before the person, no smile, lips pressed in a measuring expression, level chin, as if she has just finished inspecting a shipment and is about to name a price, adult proportions, lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag guild_inspector --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（货单／账册＋铜柄印章），没有多余的灯／场景
- [ ] 商会固定语言齐全：不对称披搭＋V 形敞襟（开襟不系扣）、深靛蓝＋铜金＋燕麦白；**无硬立领**、无成排双列铜扣、无皮带方扣、无中式方孔铜钱
- [ ] 胸前是铜金圆章吊坠（正圆、菱形＋横杠、单枚）；全画幅无朱红、无第二个红色物
- [ ] 袖口翻起露出手腕；神态是"不笑、看货"而不是娇笑
- [ ] 与并排角色能一眼分开：没有铜边镜、羽毛笔、软布帽、账册堆；比干事更利落、比奥兰更硬

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
