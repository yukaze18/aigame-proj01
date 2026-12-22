# 美术需求 · 收旧货的中间人（street_secondhand_dealer）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：车挂旧物、走街串巷的半公开小贩——精瘦、手糙、新旧混搭，一杆旧秤、一只旧铜壶，不问来历只看成色。
> ⚠️ 按 [街头设定](../势力/街头.md) 与 [《势力设计准则》](../../势力设计准则.md) §三，**街头视觉语言尚未写入准则**——**未定之前不要先画**。下文外形与 `--zh/--en` 只是**占位提案**；须**本人先定街头视觉语言并写进《势力设计准则》**后，再按准则改定稿内容段、更新本文件状态才允许出图。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_secondhand_dealer` |
| npc_id ／ explorer_id | `21049` ／ —（未入 `npc.xlsx`，预定） |
| 归属 | 街头 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_secondhand_dealer.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头 §3.14 收旧货的中间人](../势力/街头.md#314-收旧货的中间人) ｜ [准则 §三](../../势力设计准则.md)（街头未定） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约四十五岁上下的男性（占位提案）；精瘦结实、手糙；站姿松、重心稳、带着走街串巷的随意。
- 发型发色／脸与神态：略乱的短发、鬓角花白；脸瘦、有风霜色；**精明、嘴紧**——眯着眼上下打量、嘴角一点慢悠悠的生意笑；不谄媚、不凶狠、不是「地下老大」。
- 服装（分层＋配色）：**新旧混搭**——灰褐色粗布旧短袍外罩一件深褐旧皮坎肩（一边磨得发亮、一边还新），领口敞着，袖子卷到小臂；一侧肩头缝着补丁、另一侧料子还算完整；一条磨亮的旧皮腰带。配色限灰褐、深褐、土灰、旧铜色。
- 道具（≤2 件）：一杆磨旧的**小铜秤**（拎在手里）；一只**旧黄铜小壶**（另一手托着/拇指擦着）。**不带车、不带账本。**
- 可反复用的小动作／姿态：用拇指擦旧物、报价时看都不看 → 立绘取**一手提秤、一手托壶、拇指按在壶面上**的姿态。
- 与同势力／相近角色的并排区分：与**商会的账房**比——他新旧混搭、不整齐、没有账簿和铜钱徽；与**修鞋匠**比——他没有皮围裙、不拿鞋、手是糙而非胶黑，是**流动的**（看装扮，不画车）；与**老年乞丐 `beggar`**比——他没有斗篷手杖、衣服齐整些、提着秤。

## 必须画
- **新旧混搭**：旧短袍＋旧皮坎肩（一边旧一边新）、卷起的袖子、补丁与还算完整的料子并存；领口敞着。
- 精明、眯眼、慢悠悠的神情；**手糙**（指节粗、指甲有旧污）；**不抱账本**。
- 一杆旧小铜秤＋一只旧黄铜小壶（2 件道具，旧货感、不新不亮）。
- 正面、三分之四身切膝、纯白平背景无场景。
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。

## 不要画
- 推车、货担、货车、摊子、挂满锅碗瓢盆/旧皮件的车（场景与多余道具）；鼓鼓囊囊的麻袋、大包裹、篮子。
- 账本、算盘、账册、钱袋、铜钱徽章、火漆印（**那是商会**）、整齐长外袍、方形矮立领、两排铜扣。
- 皮围裙、鞋锥、旧鞋（**那是修鞋匠**）；兜帽斗篷、长木手杖、旧兽皮（**老年乞丐**）。
- 地下老大/帮派头目气场：金链、皮甲、凶狠、手下、斜倚嚣张；也不要畏缩乞讨相。
- 街道、巷口、店门、灯笼/光影（**纯白背景无场景**）。
- 圣徽/十字、教廷式垂直高立领、亮色布料、崭新衣料。
- 欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
收旧货的中间人：约四十五岁上下、精瘦结实的男性，略乱的短发、鬓角花白，脸瘦有风霜色，眯着眼上下打量、嘴角一点慢悠悠的生意笑，精明、嘴紧、不谄媚不凶狠，正面朝镜头站着，站姿松、重心稳，三分之四身取景、画幅切在膝盖：从头顶画到大腿，双腿继续向下出画、底部不收口，灰褐色粗布旧短袍外罩一件深褐旧皮坎肩、一边磨得发亮一边还新，领口敞着，袖子卷到小臂，一侧肩头缝着补丁、另一侧料子还算完整，一条磨亮的旧皮腰带，手糙、指节粗、指甲有旧污，一只手提着一杆磨旧的小铜秤，另一只手托着一只旧黄铜小壶、拇指按在壶面上，成人体型、精瘦结实、写实人体，动漫式渲染，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），置于纯白平背景、无场景
```

### --en
```
a second-hand goods dealer, a lean wiry man around forty-five, slightly messy short black hair with grey at the temples, a thin weathered face, eyes narrowed as he sizes things up, a slow easy tradesman's smile, shrewd and tight-lipped, neither ingratiating nor fierce, standing and facing the camera straight on, relaxed upright stance, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a worn grey-brown rough cloth short tunic under a dark brown old leather vest, one side polished by use and the other side still fairly new, the collar open, sleeves rolled up to the forearms, a patch on one shoulder while the other side is intact, a worn shiny old leather belt, rough hands with thick knuckles and old dirt under the nails, one hand carrying a small worn brass hand scale, the other hand holding a small old brass pot with his thumb rubbing its surface, adult proportions, lean sturdy build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_secondhand_dealer --no-style
```

## 出图后自检
- [ ] ⚠️ **先确认：本人已把「街头」视觉语言写进《势力设计准则》，且本文件状态已改为「可出图」**——否则不出图
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 新旧混搭可读（坎肩一边旧一边新、袍子有补丁），手糙指节粗；**不是**商会的整齐账房样
- [ ] 道具 ≤2 件（旧秤＋旧铜壶），没有车、没有账本/算盘、没有灯／场景
- [ ] 无皮围裙/鞋（与修鞋匠分开）、无斗篷/手杖（与 `beggar` 分开）、无木剑（与 `scamp` 分开）
- [ ] 无圣徽、无商会铜钱徽/火漆印、无制服感
- [ ] 与并排角色能一眼分开：与商会账房比是**不整齐、不抱账本**；与修鞋匠比是**无围裙、提秤**；与 `beggar` 比是**无斗篷手杖**

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`npc.art = street_secondhand_dealer`，预定 `npc_id = 21049`）。
