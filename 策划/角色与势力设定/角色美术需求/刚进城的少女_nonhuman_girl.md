# 美术需求 · 刚进城的少女（nonhuman_girl）

> 状态：可出图
> 一句话：刚到人类城市不久的十几岁少女——不合身的粗布旧斗篷、袖口盖过手背、怀里抱一只小旧布包，怯生生抬眼看人；**按普通人写，不露任何非人特征**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `nonhuman_girl` |
| npc_id ／ explorer_id | `21033`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 非人者／魔族（隐藏身份，无公开 `faction_id`；**不靠外形识别**） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/nonhuman_girl.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [非人者与魔族.md](../势力/非人者与魔族.md) §三「刚进城的少女」；[势力设计准则 §三](../../势力设计准则.md)（非人者语言未定，按普通人写） |

## 角色要点（出图时看的）

- 年龄／性别／体型：十几岁的少女（约十五六岁，看起来刚到人类城市不久）；纤瘦单薄、肩线还没长开。比例措辞用 **teenage proportions／少女比例**（不写 `adult proportions`，也不用 `child proportions`）：**不是儿童，也不是成熟女性**。
- 发型发色／脸与神态：深棕色长发随手在脑后松松扎成一束、碎发垂在颊边；眉眼清秀，眼睛大而带着警惕和好奇，嘴唇微抿，像刚要开口先道歉。眼神是"看不懂"，不是"在讨"。
- 服装（分层＋配色）：一件不合身的土褐色粗布旧短斗篷（肩线往下掉、衣角干净但穿法不对）；内层洗得发白的浅灰粗布长衫、袖口过长盖到手背。**素净旧布，不脏不破**。
- 道具（≤2 件）：一只小小的旧布包，双手抱在胸前（1 件）。不拿药瓶、不拿钱袋。
- 可反复用的小动作／姿态：两只手缩在长袖里攥着布包、肩膀微微内收，抬眼看人；先道歉再问话。
- 与同势力／相近角色的并排区分：与街头"捡剩饭的妹妹"比——她不脏、衣服只是不合身、干净但穿错；与**莉可**比——没有商会符号、没有软布帽与账册，一身松垮粗布；与**薇丝珀**比——不是金发银灰眼与深青天鹅绒；与**鲁迪**比——不是行商装束与近黑暗紫外套，是十几岁少女的松垮旧衣。
- **非人者口径**：与鲁迪、薇丝珀同档——**不靠外形识别**，不得加角、尖耳、尖牙、异色瞳、发光眼、鳞片、尾巴、异常影子等任何标记。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。
- 十几岁少女的纤瘦身形（teenage proportions／少女比例），不是小孩也不是成熟女性。
- 不合身的粗布旧短斗篷＋袖口过长盖到手背的旧长衫。
- 深棕长发随手扎成一束、颊边碎发；双手抱一只小旧布包、怯生生抬眼。
- 正面、切到膝盖；双腿继续向下出画、底部不收口；纯白平背景、无场景。

## 不要画
- **任何非人特征**：角、尖耳、尖牙、竖瞳、异色瞳、发光眼、鳞片、尾巴、异常影子、魔纹。
- 不要儿童化（不要幼儿比例、不要玩具、不要糖果、不要嘟嘴卖萌），也不要成熟化（不要成人比例、不要丰满、不要妩媚姿态）。
- 不要弄得脏兮兮、破洞、乱发结块（她不是乞丐）；不要药瓶、篮子、钱袋、玩偶等多余道具。
- 不要借用商会语言（深靛蓝／铜金／朱红蜡封／V 形敞襟）、教廷语言（骨白／尖拱／圣徽）、贵族语言（金＋紫＋圆形家徽），也不要薇丝珀的金发银灰眼／深青天鹅绒与鲁迪的近黑＋暗紫＋病态青。
- 不要灯光、街道、城门、店内等场景；不要画到脚与靴子（不要全身像）。
- 不要欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
刚进城的少女：十五六岁的少女，身形纤瘦单薄、肩线还没长开，深棕色长发随手在脑后松松扎成一束、碎发垂在颊边，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，一件不合身的土褐色粗布旧短斗篷、肩线往下掉，内层洗得发白的浅灰粗布长衫、袖口过长盖到手背、衣角干净但穿法不对，双手抱着一只小小的旧布包贴在胸前、双手缩在袖口里，肩膀微微内收，怯生生地抬眼看向镜头、眼神好奇又怕被看出来、嘴唇微抿像刚要开口先道歉，整体限色：土褐、浅灰、旧布暗色，少女比例、纤瘦身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a newly arrived girl in the city, a teenage girl around fifteen or sixteen, slim and slight with a still-growing adolescent frame, dark brown long hair loosely tied back in a low ponytail with a few loose strands framing her face, standing and facing the camera straight on, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, an ill-fitting faded earthy brown coarse cloth short cloak whose shoulders slip down a little, a washed-out pale grey coarse cloth tunic underneath with sleeves too long covering the backs of her hands, the hem clean but worn the wrong way, both hands hugging a small worn cloth bundle against her chest, her hands tucked inside the long sleeves, shoulders drawn in slightly, looking up at the camera timidly, curious eyes afraid of being seen through, lips pressed as if about to apologize before speaking, a muted palette of earthy brown, pale grey and faded cloth tones, teenage proportions, slender adolescent build, realistic anatomy, not a child and not a grown woman, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag nonhuman_girl --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只有一只小旧布包），没有多余的灯／场景
- [ ] **无任何非人特征**：无角、无尖耳、无尖牙、无异色瞳／竖瞳、无发光眼、无鳞片尾巴、无异常影子
- [ ] 是十几岁少女：不是儿童、也不是成熟女性；神态怯而好奇，不是卖萌
- [ ] 没有借用商会／教廷／贵族／薇丝珀／鲁迪的配色与符号；斗篷不合身但干净，不写成乞丐
- [ ] 与并排角色能一眼分开：与街头"捡剩饭的妹妹"比，不脏、穿法错而非破；与鲁迪比，没有行商行头与暗紫黑

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
