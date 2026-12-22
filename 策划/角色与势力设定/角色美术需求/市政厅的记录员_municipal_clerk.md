# 美术需求 · 市政厅的记录员（municipal_clerk）

> 状态：**可出图**
> 一句话：市政厅派来送告示、登记门牌的小职员；四人里最瘦最年轻，石板蓝灰半旧长外套、冷灰白衬衣、铁黑细框眼镜，胸前一枚三齿方垛徽记，抱着硬纸文件夹。
> 视觉语言：[势力设计准则 §六](../../势力设计准则.md)（2026-12-22 补定）——方与横条母题、三齿方垛徽记（只一枚）、石板蓝灰＋铁黑＋冷灰白；无金／黄铜、火漆、圣徽、圆徽、尖拱、全盔。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `municipal_clerk` |
| npc_id ／ explorer_id | `21031` ／ 未入表（预定 id） |
| 归属 | 卫兵／市政 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/municipal_clerk.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [卫兵与市政.md · 市政厅的记录员](../势力/卫兵与市政.md)、[势力设计准则 §六](../../势力设计准则.md) |

## 角色要点（出图时看的）
- 年龄／性别／体型：二十岁上下男性，四人中最瘦、最年轻，身形清瘦、略显单薄。
- 发型发色／脸与神态：浅棕色短发整齐贴服；白净、眉眼认真，一板一眼、爱较真；被逗一下脸颊微红，嘴角抿着，目光努力直视。
- 服装（分层＋配色）：石板蓝灰粗呢半旧直身长外套（方形翻领、衣摆过腰、横排方形铁扣、洗得发旧但完整无补丁）＋冷灰白衬衣领口与袖口＋冷灰白横条袖边＋铁黑长裤；不戴帽、露脸；**不披甲**；铁黑细框眼镜（他的标记）；**无武器**。
- 徽记：胸前 **一枚三齿方垛徽记**（铁灰或冷灰白，只此一枚）。
- 道具（≤2 件）：一只硬纸文件夹，抱在胸前（可露出纸角一角，但只算一件）。
- 可反复用的小动作／姿态：双手把文件夹抱在胸前、肩膀微收；站得规矩；有一点拘谨。
- 与同势力／相近角色的并排区分：四人中最瘦、最年轻、穿得最文气；手里是文件夹、戴铁黑细框眼镜；比队长书卷气重，比卫兵单薄，比差役干净。

## 必须画
- 石板蓝灰半旧直身长外套（方形翻领、横排方铁扣）＋冷灰白衬衣领口与袖口＋冷灰白横条袖边＋铁黑长裤；不戴帽、露脸。
- 铁黑细框眼镜。
- 胸前只一枚三齿方垛徽记（铁灰或冷灰白），480px 下仍能认出「方＋三个齿」。
- 一只硬纸文件夹抱在胸前。
- 清瘦年轻、认真又有点拘谨的神态（可带一点脸红）；正面、切膝、纯白平背景。
- 卫兵／市政固定视觉用语进内容段（方与横条、一枚三齿方垛、石板蓝灰＋铁黑＋冷灰白；见下方 `--zh`／`--en`）。

## 不要画
- 金色、黄铜／铜金、火漆／蜡封、圆形家徽、圣徽、十字、铜钱章。
- 尖拱、高立领、兜帽、骨白长袍、暗赭红圣带（教廷）；深靛蓝＋铜金＋朱红蜡封、斜线敞口外袍（商会）；金／深紫＋圆形家徽（贵族）；补丁、破边、绳腰带（街头）。
- **全盔／面罩**、全身板甲、大盖帽、肩章、绶带、勋章（全盔只归教廷；他不披甲）。
- 武器、册子、卷宗筒、钱袋（那是别家的道具）。
- 老成或魁梧；油滑或狐假虎威的表情。
- 全身与靴子／脚、场景、灯光／油灯、多余道具、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
二十岁上下的年轻男性市政厅记录员，身形清瘦、略显单薄，浅棕色短发整齐贴服，戴一副铁黑细框眼镜，不戴帽，正面对镜头站立，双手抱着一只硬纸文件夹在胸前，肩膀微收，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，石板蓝灰粗呢半旧直身长外套（方形翻领、衣摆过腰、横排方形铁扣、洗得发旧但完整无补丁），冷灰白衬衣领口与袖口，冷灰白横条袖边，铁黑长裤，胸前只佩一枚三齿城垛徽记（只此一枚、不挂别章），不披甲，整体限色：石板蓝灰、铁黑、冷灰白，卫兵与市政视觉语言：方与横条母题，一枚方形三齿城垛徽记（铁灰或冷灰白），低饱和石板蓝灰粗呢＋铁黑皮革＋冷灰白滚边，方形铁扣与一道横向织带，方正肩线，世俗务实；不要尖拱、不要金或黄铜、不要火漆、不要圆形家徽、不要宗教徽记，不戴全盔、露出脸，一板一眼、目光认真、嘴角抿着、脸颊略带一点红，像被逗了一下还在努力办事，成人比例、清瘦单薄身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a young municipal clerk around twenty, a thin slightly frail young man, the thinnest and youngest of the group, light brown short hair neatly kept and close to the head, wearing thin iron-black framed glasses, bareheaded, standing and facing the camera straight on, hugging a stiff cardboard folder to his chest with both arms, shoulders drawn in a little, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a half-worn slate blue-grey wool straight long coat with a square turn-down collar, a hem below the waist and a neat row of square iron buttons, washed but intact with no patches, a cold white shirt collar and cuffs showing, a cold white horizontal woven band at each cuff, iron-black trousers, one square battlement emblem worn on his chest and no other badge, no armour, restrained palette of slate blue-grey, iron black and cold white, city guard and municipal visual language: square and horizontal bar motifs, one square battlement emblem with three square teeth along its top edge in iron grey or cold white, matte desaturated slate blue-grey wool with iron-black leather and cold white trim, square iron buckles and one horizontal woven band, flat square shoulder line, secular and practical, no pointed arch, no gold or brass, no wax seal, no circular family crest, no religious emblem, no full helm, prim and exacting, earnest gaze, lips pressed together, a faint blush on his cheeks as if teased while still trying to finish his duty, adult proportions, thin lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2103101 --tag municipal_clerk --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只一只硬纸文件夹），没有多余的灯／场景
- [ ] **卫兵／市政专项**：三齿方垛徽记只一枚、铁灰或冷灰白、480px 下仍见「方＋三个齿」；方与横条母题在位（方形翻领、方铁扣、横条袖边、方正肩线）
- [ ] **禁色禁物**：配色只有石板蓝灰＋铁黑＋冷灰白；无金色、无黄铜／铜金、无火漆／蜡封、无圣徽／十字、无圆形家徽、无尖拱、无全盔（露脸）、无全身板甲（不披甲）
- [ ] **与别家并排分清**：教廷（席恩／审判官）——无全盔面罩、无骨白长袍／暗赭红圣带、无尖拱；商会——无深靛蓝＋铜金、无蜡封、无斜线敞口；贵族——无金、无深紫、无圆徽；街头——布料整、轮廓方、无补丁破边
- [ ] **与同批三人并排**：像同一批卫兵／市政（共用石板蓝灰粗呢＋铁黑＋冷灰白＋三齿方垛徽记），又能一眼分开——四人中最瘦最年轻、最文气；抱文件夹、戴铁黑细框眼镜，与队长的小册子、卫兵的短棍、差役的扫帚分开

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = municipal_clerk`）。
