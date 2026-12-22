# 美术需求 · 扫街的差役（street_sweeper）

> 状态：**可出图**
> 一句话：天不亮扫街的差役；石板蓝灰旧短袄（完整无补丁）、铁黑粗布围裙、冷灰白横条袖边，胸前一枚三齿方垛徽记，肩扛长扫帚，四人里穿得最旧、话最少。
> 视觉语言：[势力设计准则 §六](../../势力设计准则.md)（2026-12-22 补定）——方与横条母题、三齿方垛徽记（只一枚）、石板蓝灰＋铁黑＋冷灰白；无金／黄铜、火漆、圣徽、圆徽、尖拱、全盔。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_sweeper` |
| npc_id ／ explorer_id | `21032` ／ 未入表（预定 id） |
| 归属 | 卫兵／市政 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_sweeper.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [卫兵与市政.md · 扫街的差役](../势力/卫兵与市政.md)、[势力设计准则 §六](../../势力设计准则.md) |

## 角色要点（出图时看的）
- 年龄／性别／体型：五十岁上下的干瘦男性，肩背略有些佝偻，瘦而有筋骨。
- 发型发色／脸与神态：花白短发有些乱，脸上带着风霜；眼皮微垂、嘴唇闭着，闷声做事、神情沉静。**不戴帽**、露脸。
- 服装（分层＋配色）：石板蓝灰粗呢旧短袄（洗得发旧但**完整、无补丁、无破边**）＋冷灰白衬衣领口与袖口＋冷灰白横条袖边＋外系铁黑粗布围裙（方角、方形铁扣固定）＋铁黑粗布长裤；**不披甲**。
- 徽记：胸前 **一枚三齿方垛徽记**（冷灰白或铁灰，只此一枚；略旧但清晰）。
- 道具（≤2 件）：一把长柄扫帚，握在手里、扫帚杆斜靠在肩侧。
- 可反复用的小动作／姿态：一手握扫帚杆、另一手自然垂下或也扶着杆；正面站定，像天不亮就上了街。
- 与同势力／相近角色的并排区分：四人中穿得最旧、话最少、来得最早；手里是扫帚，不是短棍／册子／文件夹；比卫兵矮瘦、比记录员粗旧、比队长随意；是差役不是乞丐。

## 必须画
- 石板蓝灰旧短袄（洗旧但完整无补丁）＋冷灰白衬衣领口与袖口＋冷灰白横条袖边＋铁黑粗布围裙（方角、方铁扣固定）＋铁黑粗布长裤。
- 胸前只一枚三齿方垛徽记（铁灰或冷灰白），480px 下仍能认出「方＋三个齿」。
- 一把长柄扫帚（肩侧或手握）。
- 干瘦、风霜、沉默的五十岁上下面孔；不戴帽、露脸。
- 正面、切膝、纯白平背景。
- 卫兵／市政固定视觉用语进内容段（方与横条、一枚三齿方垛、石板蓝灰＋铁黑＋冷灰白；见下方 `--zh`／`--en`）。

## 不要画
- 金色、黄铜／铜金、火漆／蜡封、圆形家徽、圣徽、十字、铜钱章。
- 尖拱、高立领、兜帽、骨白长袍、暗赭红圣带（教廷）；深靛蓝＋铜金＋朱红蜡封、斜线敞口外袍（商会）；金／深紫＋圆形家徽（贵族）。
- **补丁、破边、绳腰带、脏旧拼布（街头）**；旧是洗旧，不是褴褛。
- **全盔／面罩**（全盔只归教廷）；全身板甲、大盖帽、肩章、全套制服、勋章。
- 画成乞丐：不画破碗、讨饭手势、褴褛到露肉的破衣；他是**有差事在身的差役**。
- 除扫帚外的武器、推车（车不入画）；多余道具。
- 全身与靴子／脚、场景、灯光／油灯、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
五十岁上下的干瘦男性扫街差役，肩背略有些佝偻，花白短发有些乱，脸上带着风霜，不戴帽，正面对镜头站立，一手握着一把长柄扫帚、扫帚杆斜靠在肩侧，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，石板蓝灰粗呢旧短袄（洗得发旧但完整、无补丁、无破边），冷灰白衬衣领口与袖口，冷灰白横条袖边，外系铁黑粗布围裙（方角、方形铁扣固定），铁黑粗布长裤，胸前只佩一枚三齿城垛徽记（只此一枚、冷灰白、略旧但清晰），不披甲，整体限色：石板蓝灰、铁黑、冷灰白，卫兵与市政视觉语言：方与横条母题，一枚方形三齿城垛徽记（铁灰或冷灰白），低饱和石板蓝灰粗呢＋铁黑皮革＋冷灰白滚边，方形铁扣与一道横向织带，方正肩线，世俗务实；不要尖拱、不要金或黄铜、不要火漆、不要圆形家徽、不要宗教徽记，不戴全盔、露出脸，闷声做事、眼皮微垂、嘴唇闭着、神情沉静，成人比例、干瘦身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a gaunt street sweeper around fifty, a lean weathered man with a slightly stooped back, messy grey-white short hair, a wind-worn face, bareheaded, standing and facing the camera straight on, one hand holding a long-handled broom with the handle leaning against his shoulder, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a washed-out slate blue-grey wool old padded short jacket, faded but intact with no patches and no frayed edges, a cold white shirt collar and cuffs showing, a cold white horizontal woven band at each cuff, an iron-black coarse cloth apron with square corners fastened over it with a square iron buckle, iron-black coarse cloth trousers, one square battlement emblem worn on his chest in cold white, slightly worn but still clear, and no other badge, no armour, restrained palette of slate blue-grey, iron black and cold white, city guard and municipal visual language: square and horizontal bar motifs, one square battlement emblem with three square teeth along its top edge in iron grey or cold white, matte desaturated slate blue-grey wool with iron-black leather and cold white trim, square iron buckles and one horizontal woven band, flat square shoulder line, secular and practical, no pointed arch, no gold or brass, no wax seal, no circular family crest, no religious emblem, no full helm, quiet and reserved, eyelids slightly lowered, lips closed, calm expression, adult proportions, gaunt lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2103201 --tag street_sweeper --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只一把长扫帚），没有多余的灯／场景
- [ ] **卫兵／市政专项**：三齿方垛徽记只一枚、铁灰或冷灰白、480px 下仍见「方＋三个齿」；方与横条母题在位（方角围裙、方铁扣、横条袖边、方正肩线）
- [ ] **禁色禁物**：配色只有石板蓝灰＋铁黑＋冷灰白；无金色、无黄铜／铜金、无火漆／蜡封、无圣徽／十字、无圆形家徽、无尖拱、无全盔（露脸）、无全身板甲（不披甲）
- [ ] **与别家并排分清**：教廷（席恩／审判官）——无全盔面罩、无骨白长袍／暗赭红圣带、无尖拱；商会——无深靛蓝＋铜金、无蜡封、无斜线敞口；贵族——无金、无深紫、无圆徽；街头——旧是洗旧、布料整、轮廓方、无补丁破边
- [ ] **与同批三人并排**：像同一批卫兵／市政（共用石板蓝灰粗呢＋铁黑＋冷灰白＋三齿方垛徽记），又能一眼分开——穿得最旧、扛扫帚、最沉默；是差役不是乞丐：无破碗、无讨饭姿态

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = street_sweeper`）。
