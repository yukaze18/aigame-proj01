# 美术需求 · 年轻的教廷书记（tribunal_scribe）

> 状态：可出图
> 一句话：教廷里抄录非人者名录的年轻文书——不披甲、不带剑，抱着铁灰封皮抄本与墨水瓶，一紧张就背书。
> 口径：教廷 4 人中**唯一不穿甲、不带武器**；露脸露发、不戴兜帽／全盔；无圣徽。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `tribunal_scribe` |
| npc_id ／ explorer_id | `21019`（预定 id，尚未入表）／ — |
| 归属 | 教廷 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/tribunal_scribe.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [势力/教廷.md](../势力/教廷.md)（年轻的教廷书记）＋ [势力设计准则.md](../../势力设计准则.md) §一（固定用语） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约二十岁的年轻男性，清瘦、肩膀略收，站姿有点局促。
- 发型发色／脸与神态：深棕短发、额前几缕碎发（**不戴兜帽、不戴全盔、露头发露脸**）；眼神清亮、谨慎、带点紧张；不笑、嘴唇微抿、直视镜头、下巴微收；像怕抄错一行。
- 服装（分层＋配色）：骨白长袍（笔直下摆、正面平整、**不披甲**）＋ 尖拱高立领（不戴兜帽）；前襟只用几枚铁灰小扣件（不成片）；领口与翻出的袖口露出暗赭红内衬；暗赭红圣带只到腰带下方约一掌；细棕色皮带。限色：骨白、铁灰、暗赭红、近黑。
- 道具（≤2 件）：① 一册合上的**铁灰封皮抄本**（左臂抱在胸前）；② 一只带木塞的**小墨水瓶**（右手谨慎捏在胸前，不洒）。指节与袖口沾着一点墨渍。
- 可反复用的小动作／姿态：左臂把抄本抱紧在胸前，右手捏着小墨水瓶；肩膀略收，站得小心。
- 与同势力／相近角色的并排区分：修士＝褡裢＋未点燃蜡烛、指尖是烛油；见习骑士＝穿胸甲、佩剑；审判官＝全盔宽披风＋令状筒；书记是教廷里**最年轻、最局促、唯一不披甲不带剑**的人。

## 必须画
- **露脸露发**（深棕短发、额前碎发），不戴兜帽、不戴全盔。
- 尖拱高立领 ＋ 骨白长袍（笔直下摆、正面平整）＋ 领口与袖口暗赭红内衬。
- 前襟几枚铁灰小扣件（不成片、不画胸甲与护肩护手）＋ 细棕色皮带。
- 暗赭红圣带笔直垂下胸前，**长度只到腰带下方约一掌，不垂到腿上**。
- 左臂抱一册铁灰封皮抄本；右手捏一只带木塞的小墨水瓶。
- 指节与袖口一点墨渍；年轻、清瘦、局促、谨慎、不笑（但不是冷脸）。
- 严格左右对称、干净、垂直的剪影。

## 不要画
- **不要全盔、不要兜帽**；不要遮脸或遮住头发。
- **不要胸甲／分片胸甲、护肩、护手**（文书不披甲）；不要任何武器（尤其不要剑）。
- **不要圣徽、十字、经文、圣像、光环**；不要写成圣徒／慈善神职；不要冷面审判者或老练的权臣姿态（不背手训话、不盘查、不搜店）。
- 不要墨渍涂满整件袍子（只在指节与一点袖口）；**不要烛油、蜡烛**（那是修士）；不要戴眼镜。
- 不要金、宝石、羽毛、蕾丝、血污；不要补丁。
- 不要第三件道具（羽毛笔、印章、散开的卷轴、书堆都不加）；不要灯光、场景、书架、书桌；不要全身或靴子／脚（只画到膝盖，双腿向下出画）。
- 不要欧美骨相；不要追加风格尾缀（命令必须带 `--no-style`）；不要把角色名画进画面。

## ComfyUI 内容段（直接复制）

### --zh
```
一位年轻的教廷书记：约二十岁的清瘦男性、身形偏瘦、肩膀略收，正面朝镜头站立、站姿有点局促，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深棕短发、额前几缕碎发，不戴兜帽、露出头发和脸，颈后竖着尖拱高立领，骨白长袍（笔直下摆、正面平整），前襟只用几枚铁灰小扣件、不成片，领口露出暗赭红内衬，袖口翻出暗赭红内衬，一条笔直垂下胸前的暗赭红圣带、长度只到腰带下方约一掌，一条细棕色皮带，左臂在胸前抱着一册合上的铁灰封皮抄本，右手捏着一只带木塞的小墨水瓶停在胸前，指节和袖口沾着一点墨渍，整体限色：骨白、铁灰、暗赭红、近黑，眼神清亮而谨慎、像怕抄错一行，不笑、直视镜头、下巴微收，干净、对称、垂直的剪影，成人比例、清瘦年轻身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a young church tribunal scribe, a slim young man around twenty with slightly drawn-in shoulders, standing facing the camera straight on with a slightly awkward posture, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, short dark brown hair with a few loose strands over his forehead, his head bare with no head covering, a tall pointed-arch high collar, bone-white long robe with a straight hem and a plain flat front, a few small iron-grey clasps down the front, not plate, a dark rust-red inner lining at the collar and turned-back cuffs, a straight dark rust-red stole hanging down the centre of his chest and ending just below his belt, only a hand's width below the belt, a thin plain brown leather belt, a closed iron-grey bound copybook hugged against his chest with his left arm, a small corked ink bottle held carefully in his right hand at chest height, a little ink staining his knuckles and cuffs, a restrained palette of bone white, iron grey, dark rust red and near black, bright cautious eyes as if afraid of copying a line wrong, unsmiling, looking straight at the viewer, chin slightly tucked, clean symmetrical upright silhouette, adult proportions, slim young build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, short dark brown hair with loose forehead strands, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 20261219 --tag tribunal_scribe --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（铁灰封皮抄本＋小墨水瓶），没有多余的灯／场景
- [ ] 教廷固定用语齐全：尖拱高立领、骨白长袍（笔直下摆）、暗赭红圣带只到腰带下方约一掌、领口与袖口暗赭红内衬、棕色皮带；**无圣徽**
- [ ] 露脸露发、不戴兜帽、不戴全盔；不披甲、没有护肩护手、不带剑；不是圣徒／慈善神职
- [ ] 墨渍只在指节与一点袖口；没有烛油、蜡烛；整体明度目标 100–140
- [ ] 与并排角色能一眼分开：和修士比（年轻、局促、墨渍＋抄本＋墨水瓶 vs 年长、蜡烛＋布褡裢＋烛油）；和见习骑士比（不披甲、不佩剑）；和审判官比（露脸、无全盔、无令状筒）

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。对应命令：`python ComfyUI/脚本/cutout_one.py tribunal_scribe`；`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name tribunal_scribe`。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`en_name` / `art` 用 `tribunal_scribe`）。
