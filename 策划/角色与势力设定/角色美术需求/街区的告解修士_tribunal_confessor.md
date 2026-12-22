# 美术需求 · 街区的告解修士（tribunal_confessor）

> 状态：可出图
> 一句话：在街区走动、听人告解的教廷修士——骨白长袍、旧布褡裢、手里一截未点燃的粗蜡烛，温和却是消息入口。
> 口径：教廷 4 人中**最年长、唯一在街上走动**；无甲、无武器、无圣徽；露脸露发、不戴兜帽／全盔。

## 基本信息
| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `tribunal_confessor` |
| npc_id ／ explorer_id | `21020`（预定 id，尚未入表）／ — |
| 归属 | 教廷 |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/tribunal_confessor.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [势力/教廷.md](../势力/教廷.md)（街区的告解修士）＋ [势力设计准则.md](../../势力设计准则.md) §一（固定用语） |

## 角色要点（出图时看的）
- 年龄／性别／体型：约五十岁上下的男性，四人中最年长；清瘦、中等身量，站姿端正而放松。
- 发型发色／脸与神态：短发短而略乱、鬓角泛灰（**不戴兜帽、不戴全盔、露头发露脸**）；眼角有细纹；面容温和、耐心；不笑但目光温和，直视镜头、下巴微收，像在听人说话。
- 服装（分层＋配色）：骨白长袍（笔直下摆、正面平整）＋ 尖拱高立领（不戴兜帽）；**不披甲、无护肩护手**；领口与翻出的袖口露出暗赭红内衬；暗赭红圣带只到腰带下方约一掌；棕色皮带（铁灰素面扣）。限色：骨白、暗赭红、棕色、近黑。衣角沾一点烛油。
- 道具（≤2 件）：① 一只**素色旧麻布褡裢**斜挎在身侧（无印记的话，里装蜡烛与小蜡盒）；② 右手在胸前捏着**一小截未点燃的粗蜡烛**。指尖沾一点烛油。
- 可反复用的小动作／姿态：右手在胸前捏着蜡烛，左手轻搭褡裢带子；站得端正，微微前倾听人说话。
- 与同势力／相近角色的并排区分：书记＝更年轻、更局促、抱抄本＋墨水瓶、手上是墨；见习骑士＝穿胸甲、佩剑；审判官＝全盔＋令状筒＋直剑；修士是教廷里**无甲、无武器、最年长、手上是烛油**的那个。

## 必须画
- **露脸露发**（短而略乱、鬓角泛灰的头发），不戴兜帽、不戴全盔。
- 尖拱高立领 ＋ 骨白长袍（笔直下摆、正面平整）＋ 领口与袖口暗赭红内衬。
- **不披甲**：没有分片胸甲、没有护肩、没有护手；只保留骨白、暗赭红、棕、近黑的朴素层次。
- 暗赭红圣带笔直垂下胸前，**长度只到腰带下方约一掌，不垂到腿上**；棕色皮带配铁灰素面扣。
- 一只素色旧麻布褡裢斜挎身侧；右手在胸前捏着一小截**未点燃**的粗蜡烛。
- 指尖与衣角一点烛油；眼角细纹、温和耐心的眼神；严格左右对称、干净、垂直的剪影。

## 不要画
- **不要分片胸甲、护肩、护手、铁灰甲片**；不要任何武器（剑、匕首、钉锤）；**不要全盔、不要兜帽**。
- **不要圣徽、十字、念珠、圣像、光环**；不要写成圣徒或慈善神职：不要双手合十祝福、不要伸掌施舍。
- **蜡烛不要点燃**：不画火苗、烛台、光晕、灯光；不要额外灯具。
- 不要墨渍（那是书记）；不要加长白胡须、兜帽、苦修者的破旧袍（不是苦修长老造型）；不要补丁。
- 不要金、宝石、羽毛、蕾丝、血污；不要金饰、印戒。
- 不要第三件道具（把蜡盒、药瓶、钱袋、书都留在褡裢里不取出）；不要灯光、场景、街道、店铺；不要全身或靴子／脚（只画到膝盖，双腿向下出画）。
- 不要欧美骨相；不要追加风格尾缀（命令必须带 `--no-style`）；不要把角色名画进画面。

## ComfyUI 内容段（直接复制）

### --zh
```
一位教廷的告解修士：约五十岁的中等身量男性、清瘦、在教廷四人中最年长，正面朝镜头站立、站姿端正而放松，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，短发短而略乱、鬓角泛灰，不戴兜帽、露出头发和脸，颈后竖着尖拱高立领，骨白长袍（笔直下摆、正面平整），领口露出暗赭红内衬，袖口翻出暗赭红内衬，一条笔直垂下胸前的暗赭红圣带、长度只到腰带下方约一掌，一条朴素的棕色皮带、铁灰素面扣，一只素色旧麻布褡裢斜挎在身侧，右手在胸前捏着一小截未点燃的粗蜡烛，指尖和衣角沾着一点烛油，整体限色：骨白、暗赭红、棕色、近黑，眼角有细纹、面容温和，不笑但目光耐心而温和、像在听人说话，直视镜头、下巴微收，干净、对称、垂直的剪影，成人比例、清瘦中年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a church tribunal confessor, a lean middle-aged man around fifty, the eldest of the tribunal staff, standing upright but relaxed, facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, short slightly messy hair greying at the temples, his head bare with no head covering, a tall pointed-arch high collar, bone-white long robe with a straight hem and a plain flat front, a dark rust-red inner lining at the collar and turned-back cuffs, a straight dark rust-red stole hanging down the centre of his chest and ending just below his belt, only a hand's width below the belt, a plain brown leather belt with a simple iron-grey buckle, a plain worn linen satchel slung across his side, a short unlit thick candle held in his right hand at chest level, a little candle wax on his fingertips and on the corner of his robe, a restrained palette of bone white, dark rust red, brown and near black, fine lines around the eyes, a gentle patient face, unsmiling but with kind patient eyes as if listening to someone, looking straight at the viewer, chin slightly tucked, clean symmetrical upright silhouette, adult proportions, lean middle-aged build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, short messy dark grey-brown hair greying at the temples, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 20261220 --tag tribunal_confessor --no-style
```

## 出图后自检
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（旧布褡裢＋未点燃的粗蜡烛），没有多余的灯／场景
- [ ] 教廷固定用语齐全：尖拱高立领、骨白长袍（笔直下摆）、暗赭红圣带只到腰带下方约一掌、领口与袖口暗赭红内衬、棕色皮带；**无圣徽**
- [ ] 露脸露发、不戴兜帽、不戴全盔；无甲（没有胸甲／护肩／护手）、无武器；不是圣徒／慈善神职
- [ ] 蜡烛未点燃、无火苗／灯光；手上是烛油不是墨渍；整体明度目标 100–140
- [ ] 与并排角色能一眼分开：和书记比（年长、褡裢＋未点燃蜡烛＋烛油 vs 年轻局促、抄本＋墨水瓶＋墨渍）；和见习骑士比（无甲、无剑）；和审判官比（无全盔、无令状筒）

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。对应命令：`python ComfyUI/脚本/cutout_one.py tribunal_confessor`；`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name tribunal_confessor`。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库；配表等「全员入表」任务补行后再填（`en_name` / `art` 用 `tribunal_confessor`）。
