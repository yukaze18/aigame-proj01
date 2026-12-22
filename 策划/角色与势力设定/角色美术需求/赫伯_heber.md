# 美术需求 · 富商·赫伯（heber）

> 状态：可出图
> 一句话：出手阔绰、只认成品的富商——深酒红厚呢长外衣、短手杖、素面小钱袋的敦实中年男人；独立角色，不是商会／贵族的人。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `heber` |
| npc_id ／ explorer_id | `21009` ／ —（已有 NPC 行） |
| 归属 | 独立（富商，无势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/heber.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [角色/赫伯.md](../角色/赫伯.md)（外形描写目前全部为提案，本需求按提案出图口径写） |

## 角色要点（出图时看的）
- 年龄／性别／体型：五十岁上下男性（性别按设定档提案口径，待本人确认）；敦实阔肩、肚子略挺、站得很稳。
- 发型发色／脸与神态：深褐短发、两鬓灰白，修得整齐的短须；脸圆而有光泽；眼睛不大但目光格外认真；从容笃定，嘴角收着一点不讨好、不发怯的浅笑。
- 服装（分层＋配色）：深酒红厚呢长外衣（**前襟敞开、无单肩披法**，衣摆到大腿中部、低调深色滚边）→ 燕麦白高领衬衣 → 深色长裤。限色：酒红、燕麦白、深棕、近黑；**不用金色、不用深紫**。
- 道具（≤2 件）：① 一根短手杖（深色木、素面圆头，手搭在杖头、**不是拄着走**）；② 一只素面深棕皮小钱袋（袋口系紧、无徽记、不撒出金币）。
- 可反复用的小动作／姿态：一只手搭在手杖圆头上，另一只手在腰前端着钱袋，直视镜头像在估量一件东西。
- 与同势力／相近角色的并排区分：银环＝灰蓝旧斗篷＋旧木货箱的走街贩子；商会＝深靛蓝＋单肩披法＋铜金＋朱红蜡封（赫伯**不佩行会蜡封、不用金**）；贵族／宫廷＝深紫或墨绿＋金＋家徽（赫伯**不用金、不用家徽**）；教廷＝骨白＋铁灰＋尖拱高立领。

## 必须画
- 五十岁上下、敦实阔肩、肚子略挺、站得稳；正面朝镜头。
- 深褐短发、两鬓灰白、修剪整齐的短须；脸圆、目光认真；从容笃定、不讨好的浅笑。
- 深酒红厚呢长外衣，前襟敞开、衣摆到大腿中部、低调深色滚边；燕麦白高领衬衣。
- 一根深色木短手杖（素面圆头、无金饰），手搭在杖头、手杖直立而非拄拐。
- 一只素面深棕小钱袋（无徽记、不撒金币）。
- 整体限色在酒红、燕麦白、深棕、近黑内，**无金色**。

## 不要画
- **不要金色、不要深紫**：不画金链、金表链、金扣、金冠、金火漆；不画大面积金饰。
- **不要势力符号**：商会的深靛蓝＋单肩披法＋朱红蜡封＋铜钱徽／行会印记；贵族／宫廷的家徽、金冠、纹章；教廷的骨白长袍＋铁灰分片胸甲＋尖拱高立领＋暗赭红圣带。
- 不要武器、不要随从／仆从、不要账本与算盘（不是商会账房）；不要手杖拄地弯腰。
- 不要灯光、场景、柜台、店铺；不要全身或靴子／脚（只画到膝盖，双腿向下出画）。
- 不要「鼓鼓囊囊」：除短手杖与钱袋外不要第三件道具（怀表、扇子、酒杯、烟斗等都不加）。
- 不要欧美骨相、写实照片风；不要追加风格尾缀（命令必须带 `--no-style`）；不要把角色名画进画面。

## ComfyUI 内容段（直接复制）

### --zh
```
一位富商：五十岁上下的敦实男性、阔肩、肚子略挺、站得很稳，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深褐短发、两鬓灰白，修得整齐的短须，一只手搭在一根深色木短手杖的素面圆头上、手杖直立而不是拄着走，另一只手在腰前端着一只素面的深棕皮小钱袋，袋口系紧、无徽记、不撒出金币，深酒红厚呢长外衣前襟敞开、衣摆到大腿中部，低调的深色滚边，里面是燕麦白高领衬衣，深色长裤，整体限色：酒红、燕麦白、深棕、近黑，不用金色，脸圆而有光泽，眼睛不大但目光格外认真，神态从容笃定、嘴角收着一点不讨好的浅笑，成人比例、敦实中年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a wealthy merchant, a solid burly man around fifty with broad shoulders and a slight belly, standing firmly and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, short dark brown hair greying at the temples and a neatly trimmed short beard, one hand resting on the plain round knob of a short dark wooden cane held upright rather than leaned upon, the other hand holding a small plain dark-brown leather coin pouch at his waist, the pouch tied shut with no emblem and no coins spilling out, a heavy wine-red wool long coat worn open with its hem falling to mid-thigh and quiet dark piping along the edges, an oatmeal-white high-collared shirt underneath, dark trousers, a limited palette of wine red, oatmeal white, dark brown and near-black with no gold, a round full face with a healthy sheen, small but very attentive eyes, a calm and assured manner with a faint restrained smile that is not ingratiating, adult proportions, sturdy middle-aged build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, short dark brown hair greying at the temples, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 20261223 --tag heber --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（短手杖＋素面小钱袋），没有多余的灯／场景
- [ ] 独立角色自检：无金色、无深紫；无商会蜡封／铜钱徽、无贵族家徽／金冠、无教廷符号
- [ ] 长外衣前襟敞开、无单肩披法；手杖直立、手搭杖头不是拄拐；钱袋不撒钱
- [ ] 与并排角色能一眼分开：和银环比（酒红厚呢＋短手杖的敦实富商 vs 灰蓝旧斗篷＋旧木货箱的精瘦走街贩子）；和商会会首比（无蜡封、无单肩披法、无大面积金）；和贵族比（无家徽、无金、无深紫）

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。对应命令：`python ComfyUI/脚本/cutout_one.py heber`；`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name heber`。
3. 配表归属：已有 NPC，填 `npc.xlsx` 的 `npc.art = heber`（裸名）；改完表跑 `python Tools/export-tables.py`。
