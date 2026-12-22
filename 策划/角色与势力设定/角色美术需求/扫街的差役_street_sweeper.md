# 美术需求 · 扫街的差役（street_sweeper）

> 状态：**暂缓出图（视觉语言未定）**
> ⚠️ 按设定档：未定之前不要先画；须本人先定视觉语言并写入《势力设计准则》后再出图。以下 `--zh`／`--en` 只是**占位稿**（配色只用蓝灰＋铁黑占位），不是定稿。
> 一句话：天不亮扫街的差役；蓝灰旧短袄、铁黑粗布围裙，肩扛长扫帚，四人里穿得最旧、话最少。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_sweeper` |
| npc_id ／ explorer_id | `21032` ／ 未入表（预定 id） |
| 归属 | 卫兵／市政（视觉语言未定） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_sweeper.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [卫兵与市政.md · 扫街的差役](../势力/卫兵与市政.md)、[势力设计准则 §三](../../势力设计准则.md)（只到占位，❌ 未定） |

## 角色要点（出图时看的）
- 年龄／性别／体型：五十岁上下的干瘦男性，肩背略有些佝偻，瘦而有筋骨（占位提案）。
- 发型发色／脸与神态：花白短发有些乱，脸上带着风霜；眼皮微垂、嘴唇闭着，闷声做事、神情沉静。**不戴帽**。
- 服装（分层＋配色，占位）：蓝灰旧短袄（洗得发旧、无徽章纹章）＋外系铁黑粗布围裙＋铁黑粗布长裤；**无金色、无黄铜、无徽章**（是差役，不是乞丐）。
- 道具（占位，≤2）：一把长柄扫帚，握在手里、扫帚杆斜靠在肩侧。
- 可反复用的小动作／姿态：一手握扫帚杆、另一手自然垂下或也扶着杆；正面站定，像天不亮就上了街。
- 与同势力／相近角色的并排区分：四人中穿得最旧、话最少、来得最早；手里是扫帚，不是短棍／册子／文件夹；比卫兵矮瘦、比记录员粗旧、比队长随意。

## 必须画
- 蓝灰旧短袄（旧、无徽记）＋铁黑粗布围裙＋铁黑粗布长裤。
- 一把长柄扫帚（肩侧或手握）。
- 干瘦、风霜、沉默的五十岁上下面孔；不戴帽。
- 正面、切膝、纯白平背景。
- 共用占位配色蓝灰＋铁黑（与另外三位像同一批市政人员）；粗布旧衣感、无徽记、无金色。

## 不要画
- 金色、黄铜／铜金、火漆、家徽圆盘、圣徽——**不是教廷，也不是商会**；黄铜归商会。
- 尖拱、高立领、兜帽；深靛蓝＋铜金；铁灰／骨白／暗赭红（教廷色）。
- 统一制服感过强：不要大盖帽、肩章、全套制服、统一胸徽；保持旧短袄＋围裙的劳役便装感。
- 不要画成乞丐：不画破碗、讨饭手势、褴褛到露肉的破衣；他是**有差事在身的差役**。
- 除扫帚外的武器、推车（车不入画）；多余道具。
- 全身与靴子／脚、场景、灯光／油灯、欧美骨相、崩坏的手。

## ComfyUI 内容段（直接复制）

### --zh
```
五十岁上下的干瘦男性扫街差役，肩背略有些佝偻，花白短发有些乱，脸上带着风霜，不戴帽，正面对镜头站立，一手握着一把长柄扫帚、扫帚杆斜靠在肩侧，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，蓝灰旧短袄（洗得发旧、无徽章、无纹章），外系铁黑粗布围裙，铁黑粗布长裤，整体限色：蓝灰、铁黑，不用金色、不用黄铜，闷声做事、眼皮微垂、嘴唇闭着、神情沉静，成人比例、干瘦身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a gaunt street sweeper around fifty, a lean weathered man with a slightly stooped back, messy grey-white short hair, a wind-worn face, bareheaded, standing and facing the camera straight on, one hand holding a long-handled broom with the handle leaning against his shoulder, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a washed-out slate blue-grey old padded short jacket, worn and faded with no insignia, an iron-black coarse cloth apron tied over it, iron-black coarse cloth trousers, restrained palette of slate blue-grey and iron black only, no gold, no brass, quiet and reserved, eyelids slightly lowered, lips closed, calm expression, adult proportions, gaunt lean build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2103201 --tag street_sweeper --no-style
```

## 出图后自检
- [ ] **（暂缓）** 已确认本人把视觉语言写入《势力设计准则》§三，并按定稿改写本文件内容段；**在此之前不得出图**
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只一把长扫帚），没有多余的灯／场景
- [ ] 配色只有蓝灰＋铁黑占位：无金色、无黄铜／铜金、无火漆、无家徽圆盘、无圣徽
- [ ] 不是教廷（无尖拱、无高立领、无骨白／暗赭红）；不是商会（无深靛蓝、无铜金）
- [ ] 统一制服感不过强（旧短袄＋粗布围裙，无大盖帽、无肩章、无统一胸徽），但与同批三人并排像同一批市政人员（共用蓝灰旧布＋铁黑）
- [ ] 是差役不是乞丐：无破碗、无讨饭姿态；与并排角色能一眼分开——穿得最旧、扛扫帚、最沉默

## 出图后流程（确认闸门）
0. **（暂缓）** 先由本人定视觉语言并写入 [势力设计准则 §三](../../势力设计准则.md)；在此之前**不要出图**。定稿后按准则改写本文件 `--zh`／`--en` 与禁用项，把状态改为「可出图」。
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：本角色属 33 位势力无名成员，`npc.xlsx` **目前还没有这一行**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = street_sweeper`）。
