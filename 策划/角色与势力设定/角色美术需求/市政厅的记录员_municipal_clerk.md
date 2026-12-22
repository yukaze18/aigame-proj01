# 美术需求 · 市政厅的记录员（municipal_clerk）

> 状态：**暂缓出图（视觉语言未定）**
> ⚠️ 按设定档：未定之前不要先画；须本人先定视觉语言并写入《势力设计准则》后再出图。以下 `--zh`／`--en` 只是**占位稿**（配色只用蓝灰＋铁黑占位），不是定稿。
> 一句话：市政厅派来送告示、登记门牌的小职员；四人里最瘦最年轻，蓝灰半旧长衫、铁黑细框眼镜，抱着硬纸文件夹。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `municipal_clerk` |
| npc_id ／ explorer_id | `21031` ／ 未入表（预定 id） |
| 归属 | 卫兵／市政（视觉语言未定） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/municipal_clerk.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [卫兵与市政.md · 市政厅的记录员](../势力/卫兵与市政.md)、[势力设计准则 §三](../../势力设计准则.md)（只到占位，❌ 未定） |

## 角色要点（出图时看的）
- 年龄／性别／体型：二十岁上下男性，四人中最瘦、最年轻，身形清瘦、略显单薄（占位提案）。
- 发型发色／脸与神态：浅棕色短发整齐贴服；白净、眉眼认真，一板一眼、爱较真；被逗一下脸颊微红，嘴角抿着，目光努力直视。
- 服装（分层＋配色，占位）：蓝灰半旧长衫（简单翻领、衣摆过腰）＋铁黑袖口＋铁黑长裤；铁黑细框眼镜；**无金色、无黄铜、无徽章**；无武器。
- 道具（占位，≤2）：一只硬纸文件夹，抱在胸前（可露出纸角一角，但只算一件）。
- 可反复用的小动作／姿态：双手把文件夹抱在胸前、肩膀微收；站得规矩；有一点拘谨。
- 与同势力／相近角色的并排区分：四人中最瘦、最年轻、穿得最文气；手里是文件夹、不是武器或册子；比队长书卷气重，比卫兵单薄，比差役干净。

## 必须画
- 蓝灰半旧长衫（衣摆过腰）＋铁黑袖口＋铁黑长裤。
- 铁黑细框眼镜。
- 一只硬纸文件夹抱在胸前。
- 清瘦年轻、认真又有点拘谨的神态（可带一点脸红）；正面、切膝、纯白平背景。
- 共用占位配色蓝灰＋铁黑（与另外三位像同一批市政人员），但不做整齐制服、无徽记、无金色。

## 不要画
- 金色、黄铜／铜金、火漆、家徽圆盘、圣徽——**不是教廷，也不是商会**；黄铜归商会。
- 尖拱、高立领、兜帽；深靛蓝＋铜金；铁灰／骨白／暗赭红（教廷色）。
- 统一制服感过强：不要大盖帽、肩章、全套制服、统一胸徽；保持半旧长衫的书卷气。
- 武器、册子、卷宗筒、钱袋（那是别家的道具）。
- 老成或魁梧；油滑或狐假虎威的表情。
- 全身与靴子／脚、场景、灯光／油灯、多余道具、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
二十岁上下的年轻男性市政厅记录员，身形清瘦、略显单薄，浅棕色短发整齐贴服，戴一副铁黑细框眼镜，正面对镜头站立，双手抱着一只硬纸文件夹在胸前，肩膀微收，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，蓝灰半旧长衫（简单翻领、衣摆过腰），铁黑袖口，铁黑长裤，不戴帽，整体限色：蓝灰、铁黑，不用金色、不用黄铜，一板一眼、目光认真、嘴角抿着、脸颊略带一点红，像被逗了一下还在努力办事，成人比例、清瘦单薄身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a young municipal clerk around twenty, a thin slightly frail young man, light brown short hair neatly kept and close to the head, wearing thin iron-black framed glasses, standing and facing the camera straight on, hugging a stiff cardboard folder to his chest with both arms, shoulders drawn in a little, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a half-worn slate blue-grey long tunic with a simple turn-down collar and a hem below the waist, iron-black cuffs, iron-black trousers, bareheaded, restrained palette of slate blue-grey and iron black only, no gold, no brass, prim and exacting, earnest gaze, lips pressed together, a faint blush on his cheeks as if teased while still trying to finish his duty, adult proportions, thin lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2103101 --tag municipal_clerk --no-style
```

## 出图后自检
- [ ] **（暂缓）** 已确认本人把视觉语言写入《势力设计准则》§三，并按定稿改写本文件内容段；**在此之前不得出图**
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只一只硬纸文件夹），没有多余的灯／场景
- [ ] 配色只有蓝灰＋铁黑占位：无金色、无黄铜／铜金、无火漆、无家徽圆盘、无圣徽
- [ ] 不是教廷（无尖拱、无高立领、无骨白／暗赭红）；不是商会（无深靛蓝、无铜金）
- [ ] 统一制服感不过强（半旧长衫＋眼镜，无大盖帽、无肩章、无统一胸徽），但与同批三人并排像同一批市政人员（共用蓝灰旧布＋铁黑）
- [ ] 与并排角色能一眼分开：四人中最瘦最年轻、最文气；抱文件夹、戴铁黑细框眼镜，与队长的小册子、卫兵的短棍、差役的扫帚分开

## 出图后流程（确认闸门）
0. **（暂缓）** 先由本人定视觉语言并写入 [势力设计准则 §三](../../势力设计准则.md)；在此之前**不要出图**。定稿后按准则改写本文件 `--zh`／`--en` 与禁用项，把状态改为「可出图」。
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = municipal_clerk`）。
