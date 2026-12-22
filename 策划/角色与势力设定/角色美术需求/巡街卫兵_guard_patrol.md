# 美术需求 · 巡街卫兵（guard_patrol）

> 状态：**暂缓出图（视觉语言未定）**
> ⚠️ 按设定档：未定之前不要先画；须本人先定视觉语言并写入《势力设计准则》后再出图。以下 `--zh`／`--en` 只是**占位稿**（配色只用蓝灰＋铁黑占位），不是定稿。
> 一句话：每天固定时辰路过的粗声粗气巡街卫兵；蓝灰粗布短罩衫、铁黑皮带，腰间一根短棍。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `guard_patrol` |
| npc_id ／ explorer_id | `21029` ／ 未入表（预定 id） |
| 归属 | 卫兵／市政（视觉语言未定） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/guard_patrol.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [卫兵与市政.md · 巡街卫兵](../势力/卫兵与市政.md)、[势力设计准则 §三](../../势力设计准则.md)（只到占位，❌ 未定） |

## 角色要点（出图时看的）
- 年龄／性别／体型：三十多岁男性，肩宽结实、中等偏壮，常年巡街的敦实身板（占位提案）。
- 发型发色／脸与神态：深褐色短发、鬓角略乱，肤色被风日晒得略深；眉眼直率、眉头略拧，下巴微抬像正要开口问人，嘴角带一点粗声粗气的笑意。
- 服装（分层＋配色，占位）：蓝灰粗布短罩衫／棉外衣（旧、耐磨、无徽章纹章）＋铁黑皮腰带、铁扣＋铁黑长裤；旧软布便帽或无帽（二选一，待定）。**无金色、无黄铜**。
- 道具（占位，≤2）：腰间一根短棍；不佩细长刺剑、不带盾。
- 可反复用的小动作／姿态：一手扶着腰带、一手搭在腰间短棍上；正面站定像在路边问话。
- 与同势力／相近角色的并排区分：四人中唯一每天固定时辰路过、嗓门最大、最常进店讨水的；比队长粗壮、随意，比记录员壮实得多，比差役话多、穿得没那么旧。

## 必须画
- 蓝灰粗布短罩衫／棉外衣（旧、无徽记）＋铁黑皮腰带、铁扣＋铁黑长裤。
- 一根短棍（腰间）。
- 旧软布便帽或无帽（二选一）；**无金色、无黄铜、无徽章**。
- 敦实身板、直率的问话神态；正面、切膝、纯白平背景。
- 共用占位配色蓝灰＋铁黑（与另外三位像同一批市政人员），但粗布便装感，不做整齐制服。

## 不要画
- 金色、黄铜／铜金、火漆、家徽圆盘、圣徽——**不是教廷，也不是商会**；黄铜归商会。
- 尖拱、高立领、兜帽；深靛蓝＋铜金；铁灰／骨白／暗赭红（教廷色）。
- 统一制服感过强：不要全套同色盔甲、大盖帽、肩章、统一胸徽；保留粗布便装感。
- 除短棍外的武器（剑、盾、长枪）；装备堆叠。
- 全身与靴子／脚、场景、灯光／油灯、多余道具、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
三十多岁的敦实男性巡街卫兵，肩宽、中等偏壮，深褐色短发、鬓角略乱，肤色被风日晒得略深，正面对镜头站立，一手扶着腰带、一手搭在腰间短棍上，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，蓝灰粗布短罩衫（旧、耐磨、无徽章、无纹章），铁黑皮腰带与铁扣，铁黑长裤，头戴一顶旧软布便帽，整体限色：蓝灰、铁黑，不用金色、不用黄铜，眉眼直率、眉头略拧、下巴微抬，像正要开口问话，嘴角带着粗声粗气的一点笑意，成人比例、结实敦厚身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a sturdy patrol guard in his thirties, broad-shouldered and medium-built, dark brown short hair with slightly untidy sideburns, weathered slightly tanned skin, standing and facing the camera straight on, one hand resting on his belt and the other on the short baton at his waist, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a slate blue-grey coarse cloth short smock, worn and sturdy with no insignia or emblem, an iron-black leather belt with an iron-black buckle, iron-black trousers, a worn soft cloth cap, restrained palette of slate blue-grey and iron black only, no gold, no brass, a direct and blunt look, brows slightly knitted, chin a little raised as if about to ask a question, a rough good-natured hint of a smile, adult proportions, sturdy thick-set build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2102901 --tag guard_patrol --no-style
```

## 出图后自检
- [ ] **（暂缓）** 已确认本人把视觉语言写入《势力设计准则》§三，并按定稿改写本文件内容段；**在此之前不得出图**
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只一根短棍），没有多余的灯／场景
- [ ] 配色只有蓝灰＋铁黑占位：无金色、无黄铜／铜金、无火漆、无家徽圆盘、无圣徽
- [ ] 不是教廷（无尖拱、无高立领、无骨白／暗赭红）；不是商会（无深靛蓝、无铜金）
- [ ] 统一制服感不过强（粗布便装、无盔甲、无肩章、无统一胸徽），但与同批三人并排像同一批市政人员（共用蓝灰旧布＋铁黑皮革／粗布）
- [ ] 与并排角色能一眼分开：比队长粗壮随意、比记录员壮实得多、比差役话多，腰间短棍＋旧便帽

## 出图后流程（确认闸门）
0. **（暂缓）** 先由本人定视觉语言并写入 [势力设计准则 §三](../../势力设计准则.md)；在此之前**不要出图**。定稿后按准则改写本文件 `--zh`／`--en` 与禁用项，把状态改为「可出图」。
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = guard_patrol`）。
