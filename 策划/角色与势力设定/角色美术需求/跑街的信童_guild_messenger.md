# 美术需求 · 跑街的信童（guild_messenger）

> 状态：可出图
> 一句话：商会通用语言里最轻便的一个——短一截的靛蓝开襟外袍、斜飞的单肩披风、一袋卷好的信，脚快嘴也快。
> **2026-12-23 返工口径（本人反馈：上一版「年纪太大」）**：年龄降到约十六岁的少年（不是小孩、也不要少年老成）；机灵爱笑、眉毛微挑要明显；短披风不对称、铜扣只两枚；其余不变。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `guild_messenger` |
| npc_id ／ explorer_id | `21023`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 商会（The Ledger，`faction 20002`） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/guild_messenger.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [商会.md](../势力/商会.md) §三「跑街的信童」；[势力设计准则 §二](../../势力设计准则.md)（出图固定用语） |

## 角色要点（出图时看的）

- 年龄／性别／体型：约十六岁的少年（已定"他"）；比成年人矮半头、纤细却结实、手脚利落，站姿带一点要迈步的劲。
- 发型发色／脸与神态：深棕短发微乱、额前翘起一绺；少年脸，眉毛微挑、眼睛亮、嘴角上扬机灵地笑——爱套近乎、话里有价码的神色，但不是坏笑。
- 服装（分层＋配色）：商会通用语言轻便版——深靛蓝开襟外袍（比常例短一截、衣摆到大腿中段）、开襟不系扣、V 形翻领、宽袖、下摆松垂；内层燕麦白宽松长衫、袖口翻出；左肩搭同色短披风（只搭一侧、左右不对称、披得略松像随时会斜飞、右肩不披）；燕麦白软布腰带缠紧、短结坠在身侧（不拖长）；铜扣零星两枚；胸前**铜金圆章吊坠**（细皮绳、正圆、掌大、菱形＋横杠、印记清晰）；**不拿账册与印章**。
- 道具（≤2 件）：一只粗布信袋斜挎在身侧、袋口露出几卷卷好的信；另一手捏着一卷信。
- 可反复用的小动作／姿态：递信前把信在指间转一圈；脚在门槛外先跺两下——立绘取"一脚略向前、一手捏卷信"。
- 与同势力／相近角色的并排区分：比**莉可**高、不戴软布帽、怀里不是账册而是信袋；比**干事／奥兰**年轻、没账册没印章、外袍更短；比**会首**年轻轻巧；比**验货的女人**是男性、拿信不拿货单。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。
- 深靛蓝开襟外袍（短一截）、V 形翻领、宽袖、下摆松垂不硬挺；内层燕麦白长衫、袖口翻出。
- 左肩单侧短披风（只搭一侧、左右不对称、右肩不披）；燕麦白软布腰带缠紧、短结坠一侧；铜扣仅两枚。
- 胸前铜金圆章吊坠：正圆、掌大、细皮绳、"菱形＋一道横杠"、印记清晰；单枚、无内外双环。
- 粗布信袋＋卷好的信（粗布信袋不鼓胀、只露几卷信）；不拿账册、不拿印章。
- 正面、切到膝盖；双腿继续向下出画、底部不收口；一脚略向前、机灵爱笑、眉毛微挑；约十六岁少年（不是小孩、不是成年人）；纯白平背景、无场景。

## 不要画
- 硬立领、成排双列铜扣、皮带金属方扣；中式方孔铜钱／盘扣／云纹。
- 账册、铜柄火漆印章、羽毛笔、铜边镜、软布帽（莉可的识别物）——都别出现。
- 圣徽／十字；宝石、羽毛、亮银、蕾丝、墨绿、皮围裙、铁灰分片甲、大面积紫。
- 信袋不要"挂满"或鼓鼓囊囊堆满杂物；不要第二个包、不要钱袋、不要灯。
- 不要灯光、门槛、街道、店内等场景；不要画到脚与靴子；不要欧美骨相；不要画成小孩；**不要少年老成、不要画成成年人或中年**。

## ComfyUI 内容段（直接复制）

### --zh
```
跑街的信童：约十六岁的少年，比成年人矮半头、身形纤细却结实、手脚利落，深棕短发微乱、额前翘起一绺，正面朝镜头站立、一脚略向前，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深靛蓝开襟外袍（比常例短一截、衣摆到大腿中段）、开襟不系扣、V 形翻领、宽袖、下摆松垂，内层燕麦白宽松长衫、袖口翻出，左肩搭一件同色短披风（只搭一侧、左右不对称、披得略松、右肩不披），燕麦白软布腰带缠紧、短结坠在身侧，铜扣只有两枚，胸前挂一枚铜金圆章吊坠（细皮绳、正圆、约一掌大，章面压一个清晰的菱形加一道横杠的简单商人印记，单枚、无内外双环），一只粗布信袋斜挎在身侧、袋口露出几卷卷好的信，另一手捏着一卷信，整体限色：深靛蓝、铜金、燕麦白、近黑，少年脸、眉眼灵动、眉毛微挑、嘴角上扬、露出机灵爱笑的表情、眼神活络像刚打听到什么，少年比例、纤细结实的少年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a young merchant guild courier, a lean wiry teenage boy around sixteen, half a head shorter than an adult, with slightly messy dark brown short hair and a strand sticking up at the front, standing and facing the camera straight on with one foot slightly forward, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a deep indigo open overcoat cut a little shorter than the usual, worn unbuttoned with a V-shaped lapel, wide sleeves and a soft draping hem, an oat-white loose linen shirt underneath with the cuffs turned out, a short shoulder cape of the same indigo draped over his left shoulder only and not over his right, so that the silhouette is deliberately asymmetric, hanging a little loose, a soft oat-white cloth sash wrapped snugly with a short knot hanging down to one side, only two small brass buttons, a palm-sized round brass-gold medallion pendant hanging at the centre of his chest on a thin leather cord, a simple merchant's mark clearly pressed into it, one diamond with a single horizontal bar, one medallion only, no double rings, a coarse cloth mail bag slung across his body with several rolled letters poking out of the top, one hand holding a rolled letter, a restrained palette of deep indigo, brass, oat white and near-black, loose unstructured drapery, no stiff standing collar, no rows of buttons, a teenage face, bright lively eyes, one eyebrow slightly raised, a cheeky grin, a quick-witted happy expression as if he just heard some news, teenage proportions, slim wiry teenage build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 20261226 --tag guild_messenger --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（信袋＋手中一卷信），没有多余的灯／场景
- [ ] 商会固定语言齐全：不对称披搭＋V 形敞襟（开襟不系扣）、深靛蓝＋铜金＋燕麦白；**无硬立领**、无成排双列铜扣、无皮带方扣、无中式方孔铜钱
- [ ] 胸前是铜金圆章吊坠（正圆、菱形＋横杠、单枚）；全画幅无朱红、无第二个红色物
- [ ] 与并排角色能一眼分开：没有账册、印章、软布帽、羽毛笔；信袋与卷信只此一家
- [ ] 是约十六岁的少年，但不是小孩、也不是成年人；外袍短一截但仍是 V 形敞襟；机灵爱笑、眉毛微挑

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
