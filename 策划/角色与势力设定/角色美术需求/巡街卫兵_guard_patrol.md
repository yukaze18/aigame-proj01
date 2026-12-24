# 美术需求 · 巡街卫兵（guard_patrol）

> 状态：**可出图**
> 一句话：每天固定时辰路过的粗声粗气巡街卫兵；铁灰平顶开面铁盔、铁灰胸甲与护臂、旧赭黄方裁罩袍、铁黑方头皮带，胸前一枚三齿方垛徽记，手持一杆长矛。
> 视觉语言：[势力设计准则 §六](../../势力设计准则.md)（2026-12-22 补定，**2026-12-23 卫兵改「武装卫兵」**）——武装卫兵：方与横条母题、三齿方垛徽记（胸前只一枚）、铁灰钢甲＋旧赭黄罩袍＋铁黑皮革＋冷灰白滚边；无金／黄铜、火漆、圣徽、圆徽、尖拱、全盔、现代制服帽／肩章。
> **2026-12-23 返工口径（本人反馈：上一版像制服警察、没有盔甲、石板蓝灰太现代）**：卫兵改为武装卫兵——加铁盔、胸甲／肩甲／护臂与长矛，换铁灰＋旧赭黄配色；不戴现代制服帽、不要肩章。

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
- 发型发色／脸与神态：深褐色短发从盔沿下露出、鬓角略乱，肤色被风日晒得略深；眉眼直率、眉头略拧，下巴微抬像正要开口问人，嘴角带一点粗声粗气的笑意。
- 服装（分层＋配色）：铁灰平顶开面铁盔（带护颊与短檐、露出整张脸，不戴全盔）→ 铁灰胸甲（带铆钉，不是全身板甲）与铁灰肩甲、护臂 → 旧赭黄厚布方裁罩袍（罩在甲外，下摆一道横条织带）→ 冷灰白平顶方领内衬（不做尖拱高立领）→ 铁黑方头皮带＋方铁扣 → 铁黑长裤。限色：铁灰、铁黑、旧赭黄、冷灰白。
- 徽记：胸前 **一枚三齿方垛徽记**（铁灰或冷灰白，只此一枚；帽子上不重复；不是圣徽、十字、铜钱、蜡封或家徽）。
- 道具（≤2 件）：一杆长矛（竖直握在手里）。
- 可反复用的小动作／姿态：一手握着长矛竖在身侧、一手扶在腰带上；正面站定像在路边问话。
- 与同势力／相近角色的并排区分：比队长粗壮、随意，有开面铁盔与长矛；比记录员壮实得多（记录员不披甲、抱文件夹）；比差役话多、穿得新整（差役不披甲、扛扫帚）；四人中唯一戴开面铁盔、持长矛的是他。

## 必须画
- **铁灰平顶开面铁盔**（带护颊／短檐，露出整张脸）。
- 铁灰胸甲（带铆钉，不是全身板甲）＋铁灰肩甲、护臂＋旧赭黄厚布方裁罩袍（下摆一道横条织带）＋冷灰白平顶方领内衬＋铁黑方头皮带与方铁扣＋铁黑长裤。
- 胸前只一枚三齿方垛徽记（铁灰或冷灰白），缩到 480px 仍能认出「方＋三个齿」，帽子上不重复。
- 一杆长矛（竖直握在手中；道具合计 ≤2 件）。
- 敦实身板、直率的问话神态；正面、切膝、纯白平背景。
- 武装卫兵固定视觉用语进内容段（方与横条、一枚三齿方垛、铁灰钢甲＋旧赭黄罩袍＋铁黑＋冷灰白；见下方 `--zh`／`--en`）。

## 不要画
- 金色、黄铜／铜金、火漆／蜡封、圆形家徽、圣徽、十字、铜钱章。
- 尖拱、高立领、兜帽、骨白长袍、暗赭红圣带（教廷）；深靛蓝＋铜金＋朱红蜡封、斜线敞口外袍（商会）；金／深紫＋圆形家徽（贵族）；补丁、破边、绳腰带（街头）。
- **现代制服／警察感**：大盖帽、硬帽檐制服帽、肩章、绶带、勋章、领带、白衬衫领。
- **全盔／面罩**（全盔只归教廷）；全身板甲、军队仪仗、羽饰。
- 盾、剑等额外武器；装备堆叠；**石板蓝灰制服色**（已改给市政文职，卫兵不用）。
- 全身与靴子／脚、场景、灯光／油灯、多余道具、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
三十多岁的敦实男性巡街卫兵，肩宽、中等偏壮，深褐色短发从盔沿下露出、鬓角略乱，肤色被风日晒得略深，正面对镜头站立，一手握着一杆长矛竖直立在身侧、一手扶着腰带，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，头戴一顶铁灰平顶开面铁盔（带护颊与短檐、露出整张脸，不是全盔），铁灰胸甲（带铆钉，不是全身板甲）与铁灰肩甲、护臂，罩着一件旧赭黄厚布方裁罩袍（下摆一道横条织带），冷灰白平顶方领内衬，铁黑方头皮带与方铁扣，铁黑长裤，胸前只佩一枚三齿城垛徽记（只此一枚、不挂别章、帽子上不重复），手持一杆长矛，整体限色：铁灰、铁黑、旧赭黄、冷灰白，武装卫兵视觉语言：方与横条母题，胸前只一枚方形三齿城垛徽记（铁灰或冷灰白），铁灰钢甲（胸甲、肩甲、护臂，带铆钉，不是全身板甲）压在旧赭黄厚布罩袍外，罩袍方裁下摆并饰一道横条织带，平顶开面铁盔带护颊、露出整张脸，冷灰白平顶方领内衬，铁黑方头皮带与方铁扣，铁黑长裤，方正肩线，武装务实、世俗；不要尖拱、不要金或黄铜、不要火漆、不要圆形家徽、不要宗教徽记、不要现代制服帽与肩章、不要全盔，露出脸，眉眼直率、眉头略拧、下巴微抬，像正要开口问话，嘴角带着粗声粗气的一点笑意，成人比例、结实敦厚身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a sturdy patrol guard in his thirties, broad-shouldered and medium-built, dark brown short hair with slightly untidy sideburns visible under the helmet, weathered slightly tanned skin, standing and facing the camera straight on, one hand holding a long spear upright at his side and the other hand resting on his belt, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a flat-topped open-faced iron-grey helmet with cheek guards and a short brim showing his whole face, not a full helm, an iron-grey steel breastplate with rivets and iron-grey shoulder plates and arm guards (not full plate armour), a dull ochre padded surcoat with a square-cut hem and one horizontal woven band worn over the armour, a cold white flat square collar lining, a square-ended iron-black leather belt with a square iron buckle, iron-black trousers, one square battlement emblem worn on his chest only and no other badge and not repeated on the helmet, a long spear held upright, restrained palette of iron grey, iron black, dull ochre and cold white, armed city guard visual language: square and horizontal bar motifs, one square battlement emblem with three square teeth along its top edge in iron grey or cold white worn on the chest only, iron-grey steel armour with rivets (chest plate, shoulder plates and arm guards, not full plate armour) over a dull ochre padded surcoat with a square-cut hem and one horizontal woven band, a flat-topped open-faced iron helmet with cheek guards showing the whole face, cold white flat square collar lining, iron-black leather belt with a square iron buckle, iron-black trousers, flat square shoulder line, armed and practical, secular, no pointed arch, no gold or brass, no wax seal, no circular family crest, no religious emblem, no modern uniform cap, no epaulettes, no full helm, a direct and blunt look, brows slightly knitted, chin a little raised as if about to ask a question, a rough good-natured hint of a smile, adult proportions, sturdy thick-set build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2102902 --tag guard_patrol --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（一杆长矛），没有多余的灯／场景
- [ ] **武装卫兵专项**：铁灰开面铁盔（露整张脸）、铁灰胸甲＋肩甲＋护臂、旧赭黄方裁罩袍＋横条织带；三齿方垛徽记只一枚、胸前、铁灰或冷灰白、480px 下仍见「方＋三个齿」
- [ ] **禁色禁物**：配色只有铁灰＋铁黑＋旧赭黄＋冷灰白；无金、无黄铜／铜金、无火漆／蜡封、无圣徽／十字、无圆形家徽、无尖拱、无全盔（露脸）、无全身板甲、无大盖帽／肩章／现代制服、无石板蓝灰制服
- [ ] **与别家并排分清**：教廷（席恩／审判官）——无全盔面罩、无骨白长袍／暗赭红圣带、无尖拱；商会——无深靛蓝＋铜金、无蜡封、无斜线敞口；贵族——无金、无深紫、无圆徽；街头——布料整、轮廓方、无补丁破边
- [ ] **与同批三人并排**：卫兵（铁灰甲＋旧赭黄＋铁盔＋长矛）与市政文职（石板蓝灰布衣、不披甲、抱文件夹）一眼分开；比队长粗壮随意、比记录员壮实得多、比差役新整话多

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = guard_patrol`）。
