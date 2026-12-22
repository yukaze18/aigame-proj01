# 美术需求 · 旧都来的信使（old_capital_messenger）

> 状态：可出图
> 一句话：用旧称说话、每隔很久才出现一次的信使——旧式深炭灰长外套、灰褐旅行斗篷、一手旧皮信筒，站得笔直，像在郑重念一封很旧的信；**按普通人写，不露任何非人特征**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `old_capital_messenger` |
| npc_id ／ explorer_id | `21035`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 非人者／魔族（隐藏身份，无公开 `faction_id`；**不靠外形识别**；是否非人者待补，保留"也可能只是人"的口子） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/old_capital_messenger.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [非人者与魔族.md](../势力/非人者与魔族.md) §三「旧都来的信使」；[势力设计准则 §三](../../势力设计准则.md)（非人者语言未定，按普通人写） |

## 角色要点（出图时看的）

- 年龄／性别／体型：年纪难辨的男子（约三十五到五十岁之间，设定以"他"指称）；修长、站得笔直。设定里的"坐姿很直"在立绘里落成"**站得笔直、端正**"（画幅要求正面站立，不画椅子）。
- 发型发色／脸与神态：深灰褐色短发梳得整齐、鬓角微霜；眉眼端正，神情认真守礼，嘴唇微微抿着，像在郑重念一封很旧的信，不寒暄、不闲谈。
- 服装（分层＋配色）：旧式但干净的深炭灰长外套（剪裁老派、平圆领、前襟整齐扣好，**不是高立领**）；内层褪色灰白衬衫、领口一丝不乱；肩上披一件灰褐色旧旅行斗篷、**披在两肩不搭单侧**（避免撞商会"单肩短披风"）；朴素深色角质扣，没有金属排扣。风尘仆仆却不凌乱。
- 道具（≤2 件）：一只旧皮信筒，握在垂下的那只手里（1 件）。不拿封蜡的信，避免与商会蜡封混淆。
- 可反复用的小动作／姿态：把话像念信一样念完就起身；"我等，但不催"——立绘取"站得笔直、一手垂握信筒、目视镜头"。
- 与同势力／相近角色的并排区分：与**收尸人**比——他衣冠齐整、不背麻袋、不佝偻、不拿木棍；与**不摘帽的客人**比——他不戴帽、整张脸露着、拿信筒不是酒瓶；与**鲁迪**比——不是行商与近黑暗紫；与**商会**比——没有深靛蓝／铜金／燕麦白／V 形敞襟／单肩披风／朱红蜡封；与**教廷**比——不是骨白、没有尖拱硬立领与圣徽，不是神职人员。
- **非人者口径**：与鲁迪、薇丝珀同档——**不靠外形识别**，**不加角、尖耳、尖牙、异色瞳、发光眼、鳞片、尾巴、异常影子或任何异样**。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）。
- 年纪难辨的成年男子、修长、站得笔直端正。
- 旧式深炭灰长外套（平圆领、整齐扣好）＋褪色灰白衬衫＋披在两肩的灰褐色旧旅行斗篷；朴素深色角质扣。
- 一只旧皮信筒握在手里；风尘仆仆但整洁。
- 神情认真守礼、像在念信；正面、切到膝盖；纯白平背景、无场景。

## 不要画
- **任何非人特征与暗示**：角、尖耳、尖牙、竖瞳、异色瞳、发光眼、鳞片、尾巴、异常影子、魔纹、旧都的"神异"光效。
- 不要做成教廷／神职：不要骨白、不要尖拱硬立领、不要圣徽／十字／经文、不要钟与香炉；不要做成贵族：不要金＋紫、不要圆形家徽、不要宝石。
- 不要借用商会语言：不要深靛蓝＋铜金＋燕麦白、不要 V 形敞襟、不要单肩短披风、不要朱红蜡封／菱形＋横杠印记、不要账册印章。
- 不要武器、不要提灯、不要蜡烛、不要第二个包或塞满信的袋子；不要羽毛笔、不要眼镜、不要帽子。
- 不要坐姿、椅子、桌子、柜台、街道、城门等场景；不要画到脚与靴子；不要欧美骨相；不要画得像收尸人那样佝偻脏旧，也不要画成青年。

## ComfyUI 内容段（直接复制）

### --zh
```
旧都来的信使：年纪难辨的男子、约三十五到五十岁之间，身形修长、站得笔直端正，深灰褐色短发梳得整齐、鬓角微霜，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，一件旧式深炭灰长外套、剪裁老派、平圆领、前襟整齐扣好，内层褪色灰白衬衫、领口收得一丝不乱，肩上披一件灰褐色旧旅行斗篷、披在两肩不搭单侧、风尘仆仆却不凌乱，朴素的深色角质扣，一手垂在身侧握着一只旧皮信筒，整体限色：深炭灰、灰褐、褪色灰白、旧皮革棕，神情认真守礼、眉眼端正、嘴唇微微抿着、像在郑重念一封很旧的信、不寒暄不闲谈，成人比例、修长身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a messenger from the old capital, a man of indeterminate age somewhere between thirty and fifty, tall and lean, standing very straight and formal, neat dark grey-brown short hair with a touch of grey at the temples, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, an old-fashioned long charcoal-grey coat with a plain round collar, neatly buttoned up the front, a faded pale grey shirt underneath with a tidy collar, a dusty grey-brown old travel cloak worn over both shoulders, travel-worn yet neat and well-kept, plain dark horn buttons, one hand at his side holding a worn old leather letter case, a muted palette of charcoal grey, dusty grey-brown, faded pale grey and old leather brown, earnest and courteous, composed features, lips gently pressed, as if solemnly reading out a very old letter, no small talk, adult proportions, lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag old_capital_messenger --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只有一只旧皮信筒），没有多余的灯／场景
- [ ] **无任何非人特征与暗示**；是否非人者不被立绘画死
- [ ] 不是教廷、不是贵族、不是商会：平圆领 vs 尖拱立领；炭灰 vs 骨白；无金紫、无靛蓝铜金、无家徽、无蜡封
- [ ] 站得笔直（不坐、不靠椅）；斗篷披在两肩而不是只搭单肩
- [ ] 与收尸人、不摘帽的客人、鲁迪并排能一眼分开：整洁无帽、不背袋、不拿酒瓶

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
