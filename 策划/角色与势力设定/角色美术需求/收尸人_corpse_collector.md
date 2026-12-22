# 美术需求 · 收尸人（corpse_collector）

> 状态：可出图
> 一句话：街区边缘收无主之物的古怪老人——旧毡帽、暗灰褐旧外套、一只斜背的麻袋和一截短木棍，背微佝偻却走得很稳；**按普通老人写，是不是非人者故意不写明**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `corpse_collector` |
| npc_id ／ explorer_id | `21034`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 非人者／魔族（隐藏身份，无公开 `faction_id`；**不靠外形识别**；**是否非人者故意不写明**） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/corpse_collector.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [非人者与魔族.md](../势力/非人者与魔族.md) §三「收尸人」；[势力设计准则 §三](../../势力设计准则.md)（非人者语言未定，按普通人写） |

## 角色要点（出图时看的）

- 年龄／性别／体型：约七十岁的老人（设定以"他"指称）；清瘦、背微佝偻，但站得稳、重心实——不是蹲墙根的人。
- 发型发色／脸与神态：灰白乱发从旧毡帽下露出，下巴一点花白短须；脸颊瘦削有深纹，目光低垂而平稳，嘴唇抿着，不讨不求，像只是路过看一眼。
- 服装（分层＋配色）：暗灰褐色旧粗呢外套（洗旧但完整、前襟松松敞着），袖口有洗不掉的深灰旧渍；内层旧灰粗布衬衫；一顶暗灰褐色旧毡帽。**没有补丁成破布条、没有脏污结块**。
- 道具（≤2 件）：一只半旧的粗麻袋斜背在身侧；一手垂在身侧握一截短木棍。手背粗糙、指甲缝里带一点土（手很稳）。
- 可反复用的小动作／姿态：先"嗯"一声再答；把东西放在柜台上时不松手；转身就走——立绘取"握短木棍垂在身侧、麻袋斜背、站得稳"。
- 与同势力／相近角色的并排区分：与**不摘帽的客人**比——他老、佝偻、戴旧毡帽但整张脸露着、背麻袋拿木棍；客人正当壮年、宽肩、宽檐帽压到眉骨、拿酒瓶；与**旧都来的信使**比——他旧旧脏脏带袋与棍，信使衣冠齐整只拿信筒；与**乞丐**比——他不讨不蹲，外套完整、走得很稳有目的。
- **非人者口径**：与鲁迪、薇丝珀同档——**不靠外形识别**，**不加角、尖耳、尖牙、异色瞳、发光眼、鳞片、尾巴、异常影子或任何异样**；他"是不是非人者"故意不写明，立绘也不作任何暗示。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）——老人也按此脸型，皱纹只做年岁。
- 约七十岁、清瘦、背微佝偻却站得稳的普通老人。
- 暗灰褐旧粗呢外套（完整、前襟松敞）＋旧灰粗布衬衫＋暗灰褐旧毡帽；袖口有洗不掉的旧渍。
- 一只半旧粗麻袋斜背在身侧＋一截短木棍握在手里（≤2 件）。
- 神态沉默、目光低垂平稳、不讨不求；正面、切到膝盖；纯白平背景、无场景。

## 不要画
- **任何非人特征与暗示**：角、尖耳、尖牙、竖瞳、异色瞳、发光眼、鳞片、尾巴、异常影子、魔纹、神秘的青紫光。
- 不要画成乞丐：不要破洞百出的衣服、不要讨饭碗、不要蹲姿、不要可怜相；不要脏得满脸是泥。
- 不要血污、尸体、棺材、大铁锹、铁钩、提灯、乌鸦、骨头、冥币等"阴间"道具（道具只留麻袋＋短木棍）。
- 不要借用商会语言（深靛蓝／铜金／朱红蜡封）、教廷语言（骨白／尖拱／圣徽）、贵族语言（金＋紫＋家徽），也不要鲁迪的近黑＋暗紫＋病态青、鸦的暖棕皮＋绳钩匕首。
- 不要灯光、街道、城门、墓地、店内等场景；不要画到脚与靴子；不要欧美骨相；不要画成凶恶或阴森的反派。

## ComfyUI 内容段（直接复制）

### --zh
```
收尸人：约七十岁的老人，清瘦、背微佝偻却站得稳，灰白乱发从一顶暗灰褐色旧毡帽下露出、下巴一点花白短须，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，暗灰褐色旧粗呢外套、洗旧但完整、前襟松松敞着、袖口有洗不掉的深灰旧渍，内层旧灰粗布衬衫，一只半旧的粗麻袋斜背在身侧，一手垂在身侧握着一截短木棍，手背粗糙、指甲缝里带一点土，整体限色：暗灰褐、旧灰、粗麻本色、旧木色，沉默寡言、不惹事、目光低垂而平稳、嘴唇抿着、不讨不求，像只是路过看一眼，成人比例、清瘦老年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a corpse collector, a thin elderly man around seventy, slightly stooped but standing steady, messy grey-white hair showing under a worn dark grey-brown felt hat, a little grey stubble on his chin, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a dark grey-brown old wool coat, worn but whole, with old dark stains on the cuffs that will not wash out, the front hanging loosely open, a plain old grey coarse shirt underneath, a half-worn burlap sack slung across his side, one hand holding a short wooden stick hanging at his side, rough hands with a little dirt under the nails, a muted palette of dark grey-brown, old grey, raw burlap and old wood, silent and guarded, not looking for trouble, eyes lowered but steady, lips closed, asking nothing of anyone, standing with a steady purposeful posture, adult proportions, lean elderly build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag corpse_collector --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），老人也不出欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（麻袋＋短木棍），没有多余的灯／场景
- [ ] **无任何非人特征与暗示**；"是不是非人者"没有被画出来，正反都不证实
- [ ] 不是乞丐：外套完整、站得稳、不讨不求、不蹲墙根、没有讨饭碗；也没有血污、尸体、大铲子、提灯
- [ ] 没有借用商会／教廷／贵族／鲁迪／鸦的配色与符号
- [ ] 与并排角色能一眼分开：和客人比是老年佝偻＋麻袋木棍 vs 壮年宽肩＋低帽酒瓶；和信使比是旧布袋 vs 整洁信筒

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
