# 美术需求 · 老账房（guild_bookkeeper）

> 状态：可出图
> 一句话：干事的师父，退下来还掌着账本——洗得发灰的靛蓝外袍、磨毛的袖口、一册铜包角旧账册上按着一枚铜柄印章。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `guild_bookkeeper` |
| npc_id ／ explorer_id | `21025`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 商会（The Ledger，`faction 20002`） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/guild_bookkeeper.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [商会.md](../势力/商会.md) §三「老账房」；[势力设计准则 §二](../../势力设计准则.md)（出图固定用语） |

## 角色要点（出图时看的）

- 年龄／性别／体型：约七十岁的老人（原稿"他"）；清瘦、背微佝偻，站姿慢而稳，重心略向前。
- 发型发色／脸与神态：灰白稀疏的头发向后拢、两鬓只剩薄薄一层，额上深纹；眼皮微垂又抬眼看人，礼数足、嘴角一点很浅的笑——像在考校"这一页是谁记的"；慢、不急着下结论。
- 服装（分层＋配色）：商会通用语言最旧的日常版——深靛蓝及膝长外袍洗得发灰、袖口磨毛，开襟不系扣、V 形翻领、宽袖、下摆松垂；内层洗得发软的燕麦白宽松长衫、袖口翻出；左肩搭同色短披风（只搭一侧、左右不对称、搭得整整齐齐）；燕麦白软布腰带松系、结坠身侧；铜扣只剩一两枚；胸前**铜金圆章吊坠**（细皮绳、正圆、掌大、菱形＋横杠）。
- 道具（≤2 件）：一册旧账册（铜包角磨亮，摊开托在手里）；一枚铜柄火漆印章（按在账页上，不用时当镇纸）。
- 可反复用的小动作／姿态：翻页前先用指腹把页角按平；咳嗽时用账册挡一下嘴——立绘取"一手托旧账册、一手把印章压在账页上"。
- 与同势力／相近角色的并排区分：比**干事**老、瘦、背佝偻、账册更厚更旧；比**奥兰**不带羽毛笔、没铜边镜、不年轻；比**会首**背更弯、更旧、捧着账册、胸前是铜章不是蜡封；比**验货的女人**没有货单、袖口不挽起；比**莉可**老得多、也没有软布帽。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）——老人也按此脸型，皱纹只做年岁。
- 深靛蓝及膝开襟长外袍（洗得发灰、袖口磨毛）、V 形翻领、宽袖、下摆松垂；内层洗软的燕麦白长衫、袖口翻出。
- 左肩单侧短披风（只搭一侧、左右不对称、搭得齐整）；燕麦白软布腰带松系、结坠一侧；铜扣仅一两枚。
- 胸前铜金圆章吊坠：正圆、掌大、细皮绳、"菱形＋一道横杠"；单枚、无内外双环。
- 一册旧账册（铜包角磨亮）＋一枚铜柄印章（按在账页上）；背微佝偻、慢条斯理。
- 正面、切到膝盖；双腿继续向下出画、底部不收口；纯白平背景、无场景。

## 不要画
- 硬立领、成排双列铜扣、皮带金属方扣；中式方孔铜钱／盘扣／云纹。
- 圣徽／十字；羽毛笔、铜边镜、软布帽（奥兰／莉可的识别物）——别出现。
- 宝石、羽毛、亮银、蕾丝、墨绿、皮围裙、铁灰分片甲、大面积紫、血污。
- 不要画成挺胸直背的会首；不要戴官帽、不要权杖、不要眼镜、不要第二个红色物。
- 不要灯光、书架、柜台、店内、街道等场景；不要画到脚与靴子；不要欧美骨相；不要画成病恹恹快倒下的样子。

## ComfyUI 内容段（直接复制）

### --zh
```
老账房：约七十岁的老人，清瘦、背微佝偻，灰白稀疏的头发向后拢、两鬓只剩薄薄一层，额上深纹，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深靛蓝及膝长外袍洗得发灰、袖口磨毛，开襟不系扣、V 形翻领、宽袖、下摆松垂，内层洗得发软的燕麦白宽松长衫、袖口翻出，左肩搭一件同色短披风（只搭一侧、左右不对称、搭得整整齐齐），燕麦白软布腰带松系、结坠在身侧，铜扣只剩一两枚，胸前挂一枚铜金圆章吊坠（细皮绳、正圆、约一掌大，章面压一个菱形加一道横杠的简单商人印记，单枚、无内外双环），一手托着一册旧账册（铜包角磨亮），另一手把一枚铜柄火漆印章按在账页上，整体限色：深靛蓝、铜金、燕麦白、近黑，慢条斯理、眼皮微垂又抬眼看人、礼数足、嘴角一点很浅的笑、像在考校这一页是谁记的，成人比例、清瘦老年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a merchant guild old bookkeeper, a thin elderly man around seventy with a slightly stooped back, sparse grey-white hair combed back with only a thin fringe at the temples, deep lines on his forehead, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a deep indigo knee-length open overcoat washed grey and worn, with frayed cuffs, worn unbuttoned with a V-shaped lapel, wide sleeves and a soft draping hem, an oat-white loose linen shirt underneath, soft from age, with the cuffs turned out, a short shoulder cape of the same indigo draped over his left shoulder only so that the silhouette is deliberately asymmetric, the cape sitting neat and even, a soft oat-white cloth sash tied loosely with the knot hanging down to one side, only one or two small brass buttons, a palm-sized round brass-gold medallion pendant hanging at the centre of his chest on a thin leather cord, a simple merchant's mark pressed into it, one diamond with a single horizontal bar, one medallion only, no double rings, one hand supporting an old thick ledger with worn brass corner caps, the other hand pressing a brass-handled sealing stamp down on the open page, a restrained palette of deep indigo, brass, oat white and near-black, loose unstructured drapery, no stiff standing collar, no rows of buttons, slow and unhurried, half-lidded eyes lifting to look at the viewer, courteous, a very faint smile, as if asking who wrote this page, adult proportions, lean elderly build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag guild_bookkeeper --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），老人也不出欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（旧账册＋铜柄印章），没有多余的灯／场景
- [ ] 商会固定语言齐全：不对称披搭＋V 形敞襟（开襟不系扣）、深靛蓝＋铜金＋燕麦白；**无硬立领**、无成排双列铜扣、无皮带方扣、无中式方孔铜钱
- [ ] 胸前是铜金圆章吊坠（正圆、菱形＋横杠、单枚）；全画幅无朱红、无第二个红色物
- [ ] 外袍洗旧、袖口磨毛、背微佝偻；账册铜包角磨亮、印章压页
- [ ] 与并排角色能一眼分开：没有蜡封、没有羽笔、没有眼镜、没有软布帽；比会首更弯更旧

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
