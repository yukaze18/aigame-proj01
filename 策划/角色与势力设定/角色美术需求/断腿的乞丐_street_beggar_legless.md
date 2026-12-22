# 美术需求 · 断腿的乞丐（street_beggar_legless）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：墙根坐得最久的人——灰褐粗布旧衣、打补丁、绳腰带，身边一只豁口碗，永远坐着。
> ⚠️ 按 [街头设定](../势力/街头.md) 与 [《势力设计准则》](../../势力设计准则.md) §三，**街头视觉语言尚未写入准则**——**未定之前不要先画**。下文外形与 `--zh/--en` 只是**占位提案**；须**本人先定街头视觉语言并写进《势力设计准则》**后，再按准则改定稿内容段、更新本文件状态才允许出图。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_beggar_legless` |
| npc_id ／ explorer_id | `21044` ／ —（未入 `npc.xlsx`，预定） |
| 归属 | 街头 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_beggar_legless.png` |
| 画幅与裁切 | 1024×1536；正面、坐姿、切到膝盖（三分之四身） |
| 依据 | [街头 §3.9 断腿的乞丐](../势力/街头.md#39-断腿的乞丐) ｜ [准则 §三](../../势力设计准则.md)（街头未定） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约四十岁上下的男性（占位提案）；清瘦；**坐姿**（本档既有：墙根坐得最久）。
- 发型发色／脸与神态：凌乱黑发用旧布条松松束在脑后；脸削瘦、有胡茬；平静、不卑不亢、**眼睛毒**（目光稳而锐利），不诉苦、不卖惨。
- 服装（分层＋配色）：灰褐色粗布旧短袍，肩、肘、下摆打补丁，袖口与衣摆磨出破边；一条麻绳系腰；**一条裤腿空着、折起压在膝下**（用旧布条束住，不画伤残细节），另一条腿屈着。配色限灰褐、土灰、麻绳本白。
- 道具（≤2 件）：一只豁口粗陶碗（摆在膝边）；一根磨旧的短木拐（靠在身侧）。**没有斗篷、没有长手杖。**
- 可反复用的小动作／姿态：把碗挪到脚边；递东西前先摆在膝头 → 立绘取**双手安稳放在膝上/膝边**的姿态，重心低。
- 与同势力／相近角色的并排区分：与**老年乞丐 `beggar`**（站姿、灰褐兜帽斗篷、长木手杖、旧兽皮）比——他**坐着、无斗篷、无长手杖、有豁口碗**；与**小刃 `scamp`**（土棕补丁布衣、站姿、短木剑）比——他坐姿、灰褐色更旧、无木剑；与醉乞丐比——他不晃、无酒壶。

## 必须画
- **坐姿**、正面对着镜头；画幅仍是 1024×1536、从头顶取到膝部/大腿，下半身继续出画、底部不收口（**不画脚与靴子**）。
- 灰褐粗布旧短袍＋补丁＋破边＋麻绳腰带。
- 一条裤腿空着、折起束住（只做剪影识别，不画伤口、血、假肢）。
- 豁口碗 ＋ 短木拐（≤2 件）。
- 平静、稳、眼神锐利而不凶；不卑不亢。
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。

## 不要画
- 站姿、奔跑、全身、靴子、脚（**画幅不要往下画到脚**）。
- 伤残细节：伤口、血、断骨、金属假肢、拐杖绑腿；不要卖惨表情（大哭、哀求、作揖）。
- 老年乞丐的三件套：**兜帽斗篷、长木手杖、肩背旧兽皮**；不要木剑（小刃）。
- 墙根、街道、店门口、碗里堆满钱、灯笼/光影（**纯白背景无场景**）。
- 圣徽/十字、商会铜钱徽、整齐制服、高立领、亮色布料、新衣。
- 多余道具：酒壶、麻袋、破伞、书、乐器；道具超过 2 件。
- 欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
街头断腿的乞丐：约四十岁上下、清瘦的男性，凌乱黑发用旧布条松松束在脑后，脸削瘦、带短胡茬，正面朝镜头坐着，坐姿三分之四身取景、画幅切在膝部：从头顶画到大腿与膝头，下半身继续向画外延伸、底部不收口，一条裤腿空着、折起压在膝下并用旧布条束住（不画伤残细节），另一条腿屈着，灰褐色粗布旧短袍，肩头、肘部与下摆打着补丁，袖口和衣摆磨出破边，一条麻绳系在腰间，一只豁口的粗陶碗摆在膝边，一根磨旧的短木拐靠在身侧，双手安稳放在膝上，神情平静、不卑不亢，目光稳而锐利，嘴唇微抿，不诉苦不卖惨，成人体型、清瘦、写实人体，动漫式渲染，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），置于纯白平背景、无场景
```

### --en
```
a street beggar who has lost the use of one leg, a lean man around forty, messy black hair loosely tied back with a strip of old cloth, gaunt face with light stubble, seated and facing the camera straight on, seated three-quarter length view cropped at his knees, showing from the top of his head down to his thighs and knees, the lower part of his body continuing past the bottom edge of the frame, no outline closing at the bottom, one trouser leg empty and folded up beneath his knee, tied with a strip of cloth, no wound details, the other leg bent, a worn grey-brown rough cloth tunic patched at the shoulder, elbow and hem, frayed cuffs and hem, a hemp rope tied around his waist, a chipped coarse clay bowl set beside his knee and a short worn wooden crutch resting against his side, both hands resting calmly on his knees, calm and self-possessed, steady sharp eyes, lips pressed together, no self-pity, no drama, adult proportions, lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_beggar_legless --no-style
```

## 出图后自检
- [ ] ⚠️ **先确认：本人已把「街头」视觉语言写进《势力设计准则》，且本文件状态已改为「可出图」**——否则不出图
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；**坐姿**；画幅切到膝部/大腿、下方继续出画、底部不收口；**没有画到脚与靴子**
- [ ] 剪影四周有留白、不贴边
- [ ] 一条裤腿空着并折起束住，**没有伤口/血/假肢**
- [ ] 道具 ≤2 件（豁口碗＋短木拐），没有多余的灯／场景
- [ ] 无斗篷、无长手杖、无旧兽皮、无木剑（与 `beggar`、`scamp` 分开）
- [ ] 灰褐粗布＋补丁＋破边＋绳腰带；无圣徽、无商会铜钱徽、无制服感
- [ ] 与并排角色能一眼分开：与 `beggar`（站、斗篷、手杖）比是**坐着的、无斗篷**；与 `scamp` 比是**成年、坐姿、无木剑**；与醉乞丐比**不晃、无酒壶**

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`npc.art = street_beggar_legless`，预定 `npc_id = 21044`）。
