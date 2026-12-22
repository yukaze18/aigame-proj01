# 美术需求 · 商会的会首（guild_head）

> 状态：可出图
> 一句话：一年只露一两次面的商会老人——洗旧的深靛蓝长外袍、只搭一肩的短披风、手里一枚磨亮的铜柄印章，和气，但条件一条不让。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `guild_head` |
| npc_id ／ explorer_id | `21022`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 商会（The Ledger，`faction 20002`） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/guild_head.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [商会.md](../势力/商会.md) §三「商会的会首」；[势力设计准则 §二](../../势力设计准则.md)（出图固定用语） |

## 角色要点（出图时看的）

- 年龄／性别／体型：约七十岁的老人（代词未定，按老人写）；瘦高、肩背仍直，站姿慢而稳。**重角色**——分量靠"年岁、旧、慢"，不靠年轻化或华服。
- 发型发色／脸与神态：灰白短发向后梳齐、两鬓稀疏，短白须修得整齐；面有深皱纹但目光清明，视线平、不压也不抬，嘴角一条很浅的客套笑——和气里带掂量（"我笑，不等于松口"）。
- 服装（分层＋配色）：商会通用语言做旧版——深靛蓝及膝长外袍（比旁人略长、洗得发旧）、开襟不系扣、V 形翻领、宽袖、下摆松垂；内层燕麦白宽松长衫、袖口翻出；左肩搭同色短披风（只搭一侧、左右不对称、搭得齐整）；燕麦白软布腰带松系、结坠身侧；铜扣只余一两枚、磨得发亮；胸前**朱红蜡封**（不叠戴铜章）；不拿账册。
- 道具（≤2 件）：一枚磨亮的铜柄火漆印章（握在手里，拇指压着柄端）。
- 可反复用的小动作／姿态：一手握印章，另一手抬起一根食指，像在把条件一条一条慢慢数出来；说完一条，指节在柜台上轻敲一下。
- 与同势力／相近角色的并排区分：比**干事**老、衣更旧、没有账册、胸前是蜡封不是铜章；比**老账房**背更直、不佝偻、不捧账册；比**莉可／奥兰**更沉、更旧；与**席恩**比：V 形敞襟 vs 尖拱硬立领、不对称 vs 对称；与**伊莎贝拉**比：深靛蓝＋朱红蜡封 vs 深紫／墨绿＋金色家徽。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）——老人也按此脸型，皱纹只做年岁。
- 深靛蓝及膝开襟长外袍（洗旧、略长）、V 形翻领、宽袖、下摆松垂不硬挺。
- 内层燕麦白宽松长衫、袖口翻出；左肩单侧短披风（只搭一侧、左右不对称）、搭得齐整；燕麦白软布腰带松系、结坠一侧；铜扣仅一两枚。
- 胸前约一掌大的朱红蜡封：正圆、单色实心、蜡面压"菱形＋一道横杠"；全画幅唯一红色。
- 一手铜柄印章，另一手抬起一根食指。
- 正面、切到膝盖；双腿继续向下出画、底部不收口；纯白平背景、无场景。

## 不要画
- 硬立领、成排双列铜扣、皮带金属方扣；中式方孔铜钱／盘扣／云纹（已否第一版）。
- 圣徽／十字／经文；第二个红色物；蜡封与铜章叠戴；蜡封上有花体字、纹章或高光发光。
- 账册、羽毛笔、权杖、王冠、戒指、宝石、羽毛、蕾丝、墨绿、皮围裙、铁灰分片甲、亮银、大面积紫。
- 不要年轻化／画成中年人；不要画成慈祥无害或佝偻的老翁（那是老账房的方向）。
- 不要灯光、柜台、椅子、油灯、店内与街道等场景；不要画到脚与靴子；不要欧美骨相；不要硬挺肩线的军装感。

## ComfyUI 内容段（直接复制）

### --zh
```
商会会首：约七十岁的清癯老人，瘦高、肩背仍直，灰白短发向后梳齐、短白须修得整齐，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深靛蓝及膝长外袍（比旁人的略长一截、洗得发旧）、开襟不系扣、V 形翻领、宽袖、下摆松垂，内层燕麦白宽松长衫、袖口翻出，左肩搭一件同色短披风（只搭一侧、左右不对称、搭得齐整），燕麦白软布腰带松系、结坠在身侧，铜扣只剩一两枚、磨得发亮，胸前挂一枚约一掌大的朱红蜡封（正圆、单色实心，蜡面压一个菱形加一道横杠的简单商人印记，全身唯一红色），一手握一枚磨亮的铜柄火漆印章，另一手抬起一根食指像在慢慢数条件，整体限色：深靛蓝、铜金、燕麦白、近黑，辅以朱红蜡封，和气但不松口、下巴平、目光清明、嘴角一条很浅的客套笑，成人比例、清瘦老年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a merchant guild head, a lean elderly man around seventy, tall and still straight-backed, grey-white short hair combed back neatly, a neatly trimmed short white beard, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a deep indigo knee-length open overcoat worn unbuttoned with a V-shaped lapel, wide sleeves and a soft draping hem, the coat slightly longer and visibly worn and faded, an oat-white loose linen shirt underneath with the cuffs turned out, a short shoulder cape of the same indigo draped over his left shoulder only so that the silhouette is deliberately asymmetric, the cape sitting neat and even, a soft oat-white cloth sash tied loosely with the knot hanging down to one side, only one or two small brass buttons worn bright, a palm-sized round seal of solid vermillion sealing wax hanging at the centre of his chest on a thin leather cord, a simple merchant's mark pressed into the wax, one diamond with a single horizontal bar, the only red on the whole figure, one hand holding a well-worn polished brass-handled sealing stamp, the other hand raised with one index finger lifted as if slowly counting terms, a restrained palette of deep indigo, brass, oat white and near-black with the single vermilion wax seal, genial but unyielding, level chin, clear calm eyes, a very faint courteous smile, loose unstructured drapery, no stiff standing collar, no rows of buttons, adult proportions, lean elderly build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag guild_head --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），老人也不出欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件，没有多余的灯／场景
- [ ] 商会固定语言齐全：不对称披搭＋V 形敞襟（开襟不系扣）、深靛蓝＋铜金＋燕麦白；**无硬立领**、无成排双列铜扣、无皮带方扣、无中式方孔铜钱
- [ ] 胸前是朱红蜡封（正圆、单色实心、菱形＋横杠），全画幅只有这一处红、没有叠戴铜章
- [ ] 与并排角色能一眼分开：比干事、老账房更挺更旧且无账册；和席恩先看领型与对称
- [ ] 是"老"的、但不是慈祥无害的普通老翁：神态和气、目光有掂量

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
