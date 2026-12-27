# 美术需求 · 弓手·瑟琳（merc_serin）

> 状态：可出图
> 一句话：站定不动的长弓手——黑褐色低马尾、深褐紧身猎装、灰褐素面短斗篷，背后一张长弓与一只箭袋，冷静少言。
> 说明：按《佣兵名册》该节「外形（提案）」细化的出图提案稿；佣兵是 `explorer` 表角色，**不是任何势力成员**。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_serin` |
| npc_id ／ explorer_id | 无（佣兵不在 `npc.xlsx`）／ `70020` |
| 归属 | 佣兵（独立，非任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_serin.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 弓手·瑟琳（70020）](../角色/佣兵名册.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：二十五六岁的女性；高挑、肩背挺直、身形利落，站姿像钉住一样稳（攻击型、长弓手的气质参考，不写数值）。
- 发型发色／脸与神态：黑褐色长发在脑后紧束成低马尾，不留碎发；瘦长脸；嘴唇轻抿，不带笑意，眼神冷静平直。
- 服装（分层＋配色）：深褐色紧身长袖猎装（合身的皮布猎装短罩衫＋同色羊毛裤袜与布裹腿，**不用深靛蓝与紫金，不与商会/贵族色系相撞**）；肩上披一件素面灰褐短斗篷（旧皮扣，无纹章）；左臂一只深棕皮护臂，从手腕包到手肘；深褐宽皮带束腰；不戴兜帽、不披长发。
- 道具（≤2 件）：背后斜背一张木制长弓；同侧一只旧皮箭袋（箭羽从肩后露出）。
- 可反复用的小动作／姿态：正面站立，双脚同宽站稳；双臂自然垂放、肩线平；手不抬、不张望，安静等待。
- 与相近角色的并排区分：与 70017 希拉比——瑟琳是低马尾＋灰褐素斗篷＋长弓、冷面站定，没有暗红斗篷、没有双短刃、不笑；与 70015 罗恩比——长弓不是短弓、没有兽牙与皮坎肩、不咧嘴笑；与重装/铁卫比——无盾无甲。

## 必须画

- 黑褐色紧束低马尾；深褐紧身猎装＋素面灰褐短斗篷＋左臂皮护臂。
- 背后木制长弓与旧皮箭袋（两件道具）。
- 冷静、克制、不笑的神情；正面、三分之四身切膝，双腿继续向下出画。

## 不要画

- 短刃、双刀、匕首（那是希拉）；短弓、兽牙、野兔、皮坎肩（那是罗恩）；盾、重甲（那是巴尔/加恩）。
- 商会深靛蓝、贵族紫金、任何纹章/徽记/圣徽/制服。
- 兜帽遮脸、飘逸披风、长发散开；拉弓姿势、搭箭瞄准（这是静态立绘，不射箭）。
- 笑脸、俏皮表情、浓妆；多余道具（灯、酒壶、宠物）；灯光与场景。
- 全身与靴子；欧美骨相；把属性/数值画成文字或符号。

## ComfyUI 内容段（直接复制）

### --zh

```
西欧中世纪奇幻，二十五六岁的女性佣兵，高挑利落、肩背挺直，黑褐色长发在脑后紧束成低马尾、不留碎发，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深褐色紧身长袖猎装短罩衫配同色羊毛裤袜与布裹腿，肩上披一件素面灰褐色短斗篷、旧皮扣，左臂一只深棕皮护臂从手腕包到手肘，深褐宽皮带束腰，背后斜背一张木制长弓与一只旧皮箭袋、箭羽从肩后露出，站姿笔直稳定、双臂自然垂放，神情冷静、嘴唇轻抿、不带笑意、目光平直看向镜头，成人比例、高挑矫健身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en

```
Western European medieval fantasy, a tall, composed female archer mercenary in her mid-twenties, upright and clean-limbed, black-brown hair pulled back tightly into a low ponytail with no loose strands, standing and facing the camera straight on, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, a fitted dark brown long-sleeved hunting tunic with matching wool hose and cloth leg wraps, a plain grey-brown short cloak with an old leather clasp over her shoulders, a dark brown leather bracer covering her left forearm from wrist to elbow, a wide dark brown leather belt, a wooden longbow and an old leather quiver slung across her back with fletched arrow ends showing behind her shoulder, standing steady and square, arms resting naturally at her sides, a calm restrained face, lips pressed lightly, unsmiling, steady level gaze toward the camera, adult proportions, tall athletic build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, black-brown hair in a tight low ponytail, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）

```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2026122204 --tag merc_serin --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边（背后的长弓要收在画幅内，不能出画/贴边）
- [ ] 道具不超过 2 件（长弓＋箭袋），没有多余的灯／场景
- [ ] 无兜帽、无任何势力纹章/徽记/圣徽；不是拉弓动作
- [ ] 与并排角色能一眼分开：和希拉比——灰褐素斗篷＋低马尾＋长弓＋冷面，没有暗红斗篷与短刃；和罗恩比——长弓、没有兽牙与皮坎肩

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：佣兵填 `explorer.xlsx` 的 `explorer.art = merc_serin`（裸名），不写 `npc.art`；图像入库后由 Unity 生成 `.meta`，不要手写。
