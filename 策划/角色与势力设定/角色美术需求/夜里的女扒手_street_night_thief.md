# 美术需求 · 夜里的女扒手（street_night_thief）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：头巾压得极低、看不出脸的女人——深色衣、只露出手，冷、利落，只谈价钱。
> ⚠️ 按 [街头设定](../势力/街头.md) 与 [《势力设计准则》](../../势力设计准则.md) §三，**街头视觉语言尚未写入准则**——**未定之前不要先画**。下文外形与 `--zh/--en` 只是**占位提案**；须**本人先定街头视觉语言并写进《势力设计准则》**后，再按准则改定稿内容段、更新本文件状态才允许出图。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_night_thief` |
| npc_id ／ explorer_id | `21048` ／ —（未入 `npc.xlsx`，预定） |
| 归属 | 街头 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_night_thief.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头 §3.13 夜里的女扒手](../势力/街头.md#313-夜里的女扒手) ｜ [准则 §三](../../势力设计准则.md)（街头未定） |

## 角色要点（出图时看的）
- 年龄／性别／体型：年轻女性（年龄**不写死**，只写年轻；占位提案）；身形纤细、挺拔但**不抬下巴**；站得静、不多动。
- 发型发色／脸与神态：**深色头巾压得很低**，裹住头发与额头，**眼睛隐在头巾的阴影里、不露脸**，只露出下半张脸、嘴唇与下巴；看不到眼睛和完整正脸；嘴唇紧抿略向下，下巴微收，**不抬眼、不直视**；冷、利落、不废话。
- 服装（分层＋配色）：朴素的**深色贴身短衣**（深灰近黑），外罩一件暗褐色旧披肩，无花纹、无装饰；袖口收窄；腰间一条深色布带；**只露出手**。配色限深灰、近黑、暗褐，不用亮色。
- 道具（≤2 件）：指尖捏着**一枚磨旧的小银扣**（1 件即可）；双手裸露，指甲剪得短；**不拿刀、不拿钱袋**。
- 可反复用的小动作／姿态：把东西往柜台上一推、钱数够了就走 → 立绘取**站定、一手半抬在身前递出小物、另一手垂在身侧**的静止姿态，不倚不靠。
- 与同势力／相近角色的并排区分：与**鸦 `crow`**（深蓝短发、抬下巴、见得多）比——她**蒙头巾、不抬眼、不动声色、看不见头发**；与**手艺潮的小偷**比——他立领、绞手、在解释，她冷、静、不解释；与**扒手学徒**比——她是成年女性、不孩子气。

## 必须画
- **头巾压得很低**：裹住头发与额头，眼睛隐在阴影里，**只露下半张脸、嘴唇与下巴**；看不出完整正脸、不露头发。
- 深色贴身短衣＋暗褐旧披肩（无花纹）＋深色布带；**只露出手**，手指纤瘦、指甲短。
- 冷、利落、不抬眼的姿态；站定，重心稳。
- 手边只有 1 枚小银扣（≤2 件）。
- 正面、三分之四身切膝、纯白平背景无场景（**不要夜色、灯影**）。
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）——但眼睛被头巾阴影遮住、不画眼神光。

## 不要画
- 露脸、露眼、露头发（如深蓝短发）；抬下巴、挑眉、笑、媚态；「女版鸦」那种高挑冷艳镜头。
- 面罩蒙住下半脸（她是**头巾罩头**，不是蒙面巾）；夜行衣、紧身皮甲、斗篷兜帽、刺客装束。
- 匕首、短刀、飞刀、钱袋、赃物、腰间挂满小包。
- 夜色、月光、巷子、灯影、屋角（**纯白背景无场景**；本档"夜里"只表示出场时间，不画环境）。
- 圣徽/十字、商会铜钱徽、整齐制服、高立领、亮色/花纹布料、首饰。
- 欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
夜里的女扒手：身形纤细的年轻女性，一条深褐近黑的旧头巾压得极低、裹住头发与额头，眼睛隐在头巾的阴影里、看不出完整正脸，只露出清瘦的下半张脸、紧抿的嘴唇与下巴，深色头发全部收在头巾内，深灰近黑的朴素贴身短衣，外罩一件暗褐色旧披肩、无花纹无装饰，袖口收窄，腰间一条深色布带，只露出双手，指甲剪得短，正面朝镜头站着，站得很定、不抬下巴、不抬眼，神情冷而利落，三分之四身取景、画幅切在膝盖：从头顶画到大腿，双腿继续向下出画、底部不收口，一只手半抬在身前、指尖捏着一枚磨旧的小银扣，另一只手垂在身侧，姿态静止不倚不靠，成人体型、纤细、写实人体，动漫式渲染，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸，但眼睛藏在头巾阴影里、不画眼神光），置于纯白平背景、无场景
```

### --en
```
a night pickpocket woman, a slender young woman, a dark brown near-black old headscarf pulled very low over her hair and forehead, her eyes hidden in the shadow of the scarf, her face half-shadowed and not recognizable, only the lower half of her lean face, pressed lips and chin showing, all her dark hair tucked under the scarf, a plain dark charcoal close-fitting short jacket under a faded dark brown old shawl, no patterns and no trim, narrow cuffs, a dark cloth sash at her waist, only her hands showing, short neat nails, standing still and facing the camera straight on, chin lowered, not lifting her head, not looking up, cold, curt and composed, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, one hand raised slightly in front of her, slim fingers pinching one small worn silver button, the other hand at her side, motionless, upright, not leaning, a single figure, adult proportions, slim build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes hidden in the scarf's shadow, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_night_thief --no-style
```

## 出图后自检
- [ ] ⚠️ **先确认：本人已把「街头」视觉语言写进《势力设计准则》，且本文件状态已改为「可出图」**——否则不出图
- [ ] 日式动漫脸（东亚五官、小鼻小嘴、柔和下颌线、瘦长脸），不是欧美骨相；**眼睛被头巾阴影遮住、不露正脸**（若模型画出完整脸/眼睛 → 加强 `headscarf pulled very low, eyes hidden in shadow, only lower face visible`，仍不行则暂缓）
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 头巾罩住头发与额头、看不出头发；没有深蓝短发
- [ ] 服装深灰/近黑/暗褐、无花纹；只露出手；没有刀、钱袋、面罩
- [ ] 道具 ≤2 件（只有 1 枚小银扣），没有灯／场景／夜色
- [ ] 无圣徽、无商会铜钱徽、无制服感；无斗篷、无手杖、无旧兽皮（与 `beggar` 分开）；无木剑（与 `scamp` 分开）
- [ ] 与并排角色能一眼分开：与 `crow`（深蓝短发、抬下巴）比是**蒙头巾、不抬眼**；与手艺潮的小偷比是**冷、静、不解释**；与学徒比是**成年**

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`npc.art = street_night_thief`，预定 `npc_id = 21048`）。
