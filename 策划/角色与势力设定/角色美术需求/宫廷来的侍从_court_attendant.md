# 美术需求 · 宫廷来的侍从（court_attendant）

> 状态：**可出图**
> 一句话：深紫立领短上装、抱圆形礼单卷筒的年轻侍从；公事公办，站得笔直像在等点名。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `court_attendant` |
| npc_id ／ explorer_id | `21028` ／ 未入表（预定 id） |
| 归属 | 贵族与宫廷 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/court_attendant.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [贵族与宫廷.md · 宫廷来的侍从](../势力/贵族与宫廷.md)、[势力设计准则 §五](../../势力设计准则.md) |

## 角色要点（出图时看的）
- 年龄／性别／体型：二十多岁男性，身量挺直、偏清瘦，站姿像在等点名（脊背笔直、下巴平）。
- 发型发色／脸与神态：浅褐色短发修得整整齐齐、分缝清楚；神色淡淡的，嘴角不常动，视线平直略远，自持身份。
- 服装（分层＋配色）：**深紫**立领短上装（圆弧领口、圆弧下摆）或短披肩＋金线滚边＋珍珠白领巾＋白手套；胸佩**金色圆形家徽**（带放射纹的金色圆盘）；**不戴冠**；深紫长裤。
- 道具（≤2 件）：手抱一只**圆形礼单卷筒**（圆筒呼应「圆与弧」母题）；**不画火漆／蜡封**。
- 可反复用的小动作／姿态：双手抱圆筒在胸前；或一手托筒、一手压住卷口；站得笔直、肩平。
- 与同势力／相近角色的并排区分：比老管家年轻、短上装、抱圆筒（管家是长礼服＋钱袋／账册）；比伊莎贝拉无长裙、无刺剑、无小冠；比弟弟笔挺端正、不随意；无武器。

## 必须画
- 深紫立领短上装（圆弧领口、圆弧下摆）＋金线滚边＋珍珠白领巾＋白手套。
- 胸前金色圆形家徽（带放射纹），缩到 480px 仍能辨出「圆＋放射」。
- 一只圆形礼单卷筒（抱在身前，圆筒造型，不带火漆／蜡封）。
- 年轻、身量挺直、站姿如等点名；**不戴冠、无武器**。
- 正面对镜头、切到膝盖、纯白平背景。
- 贵族固定视觉用语进内容段（见下方 `--zh`／`--en`）。

## 不要画
- 金镶宝小冠、长裙、细长刺剑、猎装、层叠蓬袖、珍珠镶边（伊莎贝拉的元素）。
- 火漆／蜡封（商会符号）；尖拱、深靛蓝＋铜金、铁灰／骨白／暗赭红。
- 金色铺满大面、不要「一身金」；无武器。
- 钱袋／账册（那是老管家的道具）；不要把短上装画成长礼服。
- 场景、灯光／油灯、多余道具、全身与靴子／脚、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
宫廷来的侍从：二十多岁的年轻男性，身量挺直、偏清瘦，浅褐色短发修得整整齐齐、分缝清楚，不戴冠、不戴帽，正面朝镜头站立，站姿笔直像在等点名，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深紫立领短上装（圆弧领口、圆弧下摆）配金线滚边，珍珠白领巾，白手套，胸前一枚带放射纹的金色圆形家徽，双手抱着一只圆形礼单卷筒，深紫长裤，整体限色：深紫、金、珍珠白、近黑，金只做滚边与家徽、不铺大面，贵族家系视觉语言：只用圆与弧的母题、带放射纹的金色圆形家徽、深紫丝绸配金线刺绣与珍珠白蕾丝饰边、金始终是家族色、不出现尖拱造型，公事公办、神色淡淡的、嘴角不常动、视线平直，成人比例、挺直清瘦身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a young court attendant in his twenties, a slim young man who stands very straight as if waiting to be called, light brown short hair neatly cut and clearly parted, bareheaded and without a crown, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a deep violet short standing-collar jacket with a rounded neckline and rounded hem, gold piping, a pearl white neckcloth, white gloves, a single gold round family crest with a radiating pattern on his chest, a round tubular scroll case for the gift list held in both hands, deep violet trousers, restrained palette of deep violet, gold, pearl white and near-black, gold used only as piping and crest, never as large fills, noble family visual language: circular and arc motifs only, a gold round family crest with radiating pattern, deep violet silk with gold embroidery and pearl white lace trim, gold kept as the family color, no pointed arch shapes, businesslike, cool and composed, lips barely moving, steady level gaze, adult proportions, upright lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2102801 --tag court_attendant --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（圆形礼单卷筒一件），没有多余的灯／场景
- [ ] 金只做滚边、家徽，没有「一身金」；无尖拱、无火漆／蜡封、无深靛蓝＋铜金
- [ ] 无小冠、无武器、无长礼服；胸前无钱袋／账册
- [ ] 480px 下仍能认出「圆＋放射」家徽；圆筒造型清楚
- [ ] 与伊莎贝拉两态立绘并排能一眼分开（无裙、无刺剑、无冠、抱圆筒）
- [ ] 与老管家并排能分开：更年轻、短上装、圆筒礼单 vs 长礼服、钱袋／账册

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = court_attendant`）。
