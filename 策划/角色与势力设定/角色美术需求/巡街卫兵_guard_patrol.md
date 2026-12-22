# 美术需求 · 巡街卫兵（guard_patrol）

> 状态：**可出图**
> 一句话：每天固定时辰路过的粗声粗气巡街卫兵；石板蓝灰短罩衣、铁黑方头皮带、冷灰白方领衬衣，胸前一枚三齿方垛徽记，腰间一根短棍。
> 视觉语言：[势力设计准则 §六](../../势力设计准则.md)（2026-12-22 补定）——方与横条母题、三齿方垛徽记（只一枚）、石板蓝灰＋铁黑＋冷灰白；无金／黄铜、火漆、圣徽、圆徽、尖拱、全盔。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `guard_patrol` |
| npc_id ／ explorer_id | `21029` ／ 未入表（预定 id） |
| 归属 | 卫兵／市政 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/guard_patrol.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [卫兵与市政.md · 巡街卫兵](../势力/卫兵与市政.md)、[势力设计准则 §六](../../势力设计准则.md) |

## 角色要点（出图时看的）
- 年龄／性别／体型：三十多岁男性，肩宽结实、中等偏壮，常年巡街的敦实身板。
- 发型发色／脸与神态：深褐色短发、鬓角略乱，肤色被风日晒得略深；眉眼直率、眉头略拧，下巴微抬像正要开口问人，嘴角带一点粗声粗气的笑意。
- 服装（分层＋配色）：石板蓝灰粗呢直身短罩衣（不过膝、哑光、无纹样）＋铁黑肩片／胸甲片（只护肩胸，**不是全身板甲**）＋冷灰白平顶方领内衬（不做尖拱高立领）＋铁黑方头皮带＋方铁扣＋冷灰白横条臂环／下摆织带＋铁黑长裤；头戴低顶方帽（石板蓝灰粗呢，露脸，**不戴全盔**）。
- 徽记：胸前 **一枚三齿方垛徽记**（铁灰或冷灰白，只此一枚；不是圣徽、十字、铜钱、蜡封或家徽）。
- 道具（≤2 件）：腰间一根短棍（不配盾、长矛、剑）。
- 可反复用的小动作／姿态：一手扶着腰带、一手搭在腰间短棍上；正面站定像在路边问话。
- 与同势力／相近角色的并排区分：四人中唯一每天固定时辰路过、嗓门最大、最常进店讨水的；比队长粗壮、随意，比记录员壮实得多，比差役话多、穿得新整一些；低顶方帽＋短棍是他的记号。

## 必须画
- 石板蓝灰粗呢直身短罩衣（不过膝）＋铁黑肩片／胸甲片（不是全身板甲）＋冷灰白平顶方领内衬＋铁黑方头皮带与方铁扣＋冷灰白横条臂环／下摆织带＋铁黑长裤；低顶方帽，露脸。
- 胸前只一枚三齿方垛徽记（铁灰或冷灰白），缩到 480px 仍能认出「方＋三个齿」。
- 腰间一根短棍（道具合计 ≤2 件）。
- 敦实身板、直率的问话神态；正面、切膝、纯白平背景。
- 卫兵／市政固定视觉用语进内容段（方与横条、一枚三齿方垛、石板蓝灰＋铁黑＋冷灰白；见下方 `--zh`／`--en`）。

## 不要画
- 金色、黄铜／铜金、火漆／蜡封、圆形家徽、圣徽、十字、铜钱章。
- 尖拱、高立领、兜帽、骨白长袍、暗赭红圣带（教廷）；深靛蓝＋铜金＋朱红蜡封、斜线敞口外袍（商会）；金／深紫＋圆形家徽（贵族）；补丁、破边、绳腰带（街头）。
- **全盔／面罩**（全盔只归教廷）；要露脸。
- 全身板甲、军队仪仗、大盖帽、肩章、绶带、勋章。
- 短棍以外的武器（剑、盾、长枪）；装备堆叠。
- 全身与靴子／脚、场景、灯光／油灯、多余道具、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
三十多岁的敦实男性巡街卫兵，肩宽、中等偏壮，深褐色短发、鬓角略乱，肤色被风日晒得略深，正面对镜头站立，一手扶着腰带、一手搭在腰间短棍上，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，头戴一顶石板蓝灰粗呢低顶方帽、露脸，石板蓝灰粗呢直身短罩衣（不过膝、哑光、无纹样），铁黑肩片与胸甲片（不是全身板甲），冷灰白平顶方领内衬，铁黑方头皮带与方铁扣，冷灰白横条臂环与下摆织带，铁黑长裤，胸前只佩一枚三齿城垛徽记（只此一枚、不挂别章），腰间一根短棍，整体限色：石板蓝灰、铁黑、冷灰白，卫兵与市政视觉语言：方与横条母题，一枚方形三齿城垛徽记（铁灰或冷灰白），低饱和石板蓝灰粗呢＋铁黑皮革＋冷灰白滚边，方形铁扣与一道横向织带，方正肩线，世俗务实；不要尖拱、不要金或黄铜、不要火漆、不要圆形家徽、不要宗教徽记，不戴全盔、露出脸，眉眼直率、眉头略拧、下巴微抬，像正要开口问话，嘴角带着粗声粗气的一点笑意，成人比例、结实敦厚身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a sturdy patrol guard in his thirties, broad-shouldered and medium-built, dark brown short hair with slightly untidy sideburns under a low flat-topped square cap of slate blue-grey wool, his face bare and fully visible, weathered slightly tanned skin, standing and facing the camera straight on, one hand resting on his belt and the other on the short baton at his waist, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a matte slate blue-grey wool short smock coat ending above the knee with no pattern, iron-black shoulder plates and a chest plate (not full plate armour), a cold white flat square collar lining, a square-ended iron-black leather belt with a square iron buckle, a cold white horizontal woven band on the upper arm and a horizontal woven band along the hem, iron-black trousers, one square battlement emblem worn on his chest and no other badge, a short baton at his waist, restrained palette of slate blue-grey, iron black and cold white, city guard and municipal visual language: square and horizontal bar motifs, one square battlement emblem with three square teeth along its top edge in iron grey or cold white, matte desaturated slate blue-grey wool with iron-black leather and cold white trim, square iron buckles and one horizontal woven band, flat square shoulder line, secular and practical, no pointed arch, no gold or brass, no wax seal, no circular family crest, no religious emblem, no full helm, a direct and blunt look, brows slightly knitted, chin a little raised as if about to ask a question, a rough good-natured hint of a smile, adult proportions, sturdy thick-set build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2102901 --tag guard_patrol --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只一根短棍），没有多余的灯／场景
- [ ] **卫兵／市政专项**：三齿方垛徽记只一枚、铁灰或冷灰白、480px 下仍见「方＋三个齿」；方与横条母题在位（方领、方头皮带、方铁扣、横条织带、方帽、方正肩线）
- [ ] **禁色禁物**：配色只有石板蓝灰＋铁黑＋冷灰白；无金色、无黄铜／铜金、无火漆／蜡封、无圣徽／十字、无圆形家徽、无尖拱、无全盔（露脸）、无全身板甲
- [ ] **与别家并排分清**：教廷（席恩／审判官）——无全盔面罩、无骨白长袍／暗赭红圣带、无尖拱；商会——无深靛蓝＋铜金、无蜡封、无斜线敞口；贵族——无金、无深紫、无圆徽；街头——布料整、轮廓方、无补丁破边
- [ ] **与同批三人并排**：像同一批卫兵／市政（共用石板蓝灰粗呢＋铁黑＋冷灰白＋三齿方垛徽记），又能一眼分开——比队长粗壮随意、比记录员壮实得多、比差役话多，腰间短棍＋低顶方帽

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = guard_patrol`）。
