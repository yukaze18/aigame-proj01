# 美术需求 · 不摘帽的客人（hatted_guest）

> 状态：可出图
> 一句话：夜里来买最烈酒的客人——深炭黑宽檐帽压到眉骨、只露一线目光和下半张脸，厚旧斗篷半敞，一手一瓶无标签的深色烈酒；**按普通人写，帽子不摘，不露任何非人特征**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `hatted_guest` |
| npc_id ／ explorer_id | `21036`（预定；`npc.xlsx` 未建行）／ — |
| 归属 | 非人者／魔族（隐藏身份，无公开 `faction_id`；**不靠外形识别**；是否非人者待补） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/hatted_guest.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [非人者与魔族.md](../势力/非人者与魔族.md) §三「不摘帽的客人」；[势力设计准则 §三](../../势力设计准则.md)（非人者语言未定，按普通人写） |

## 角色要点（出图时看的）

- 年龄／性别／体型：约四十岁的成年男性；肩宽、身形高大结实，站得稳，头略微低着。
- 发型发色／脸与神态：一顶深炭黑色宽檐旧帽压得很低、**帽檐压到眉骨、半遮住眼睛**，帽檐下露出一线仍然大而警觉的目光；露出的下半张脸线条硬朗——鼻梁挺直、下颌方正、嘴唇紧抿、下巴带一点短须；深色短发压在帽下。寡言警惕、不欠人情，像只肯答半句。
- 服装（分层＋配色）：一件深炭黑色厚旧带兜帽旅行斗篷裹在身上、兜帽垂在颈后不戴起、前襟半敞；内层暗棕色粗呢短罩衫；朴素的深色布扣。**不是皮甲、不是盗贼装束**。
- 道具（≤2 件）：一只没有标签的深色玻璃酒瓶，手掌从侧面直接握住瓶身（四指环握、拇指扣住另一侧，不托瓶底、不捏瓶颈；1 件）。不拿杯、不拿钱袋。
- 可反复用的小动作／姿态：低、慢、答非所问；不碰帽檐、**从不摘帽**——立绘取"帽檐低压、一手垂握酒瓶、站定"。
- 与同势力／相近角色的并排区分：与**鸦**比——不是深蓝短发、不是抬下巴的年轻盗贼，没有暖棕皮衣、绳钩与匕首；与**收尸人**比——他壮年、宽肩、高个、帽檐压眉，收尸人是老年、佝偻、旧毡帽露全脸、背麻袋拿木棍；与**旧都来的信使**比——他不露全脸、戴帽、拿酒瓶不拿信筒；与**鲁迪**比——没有近黑＋暗紫＋病态青，不以行商身份出现。
- **非人者口径**：与鲁迪、薇丝珀同档——**不靠外形识别**，**不加角、尖耳、尖牙、异色瞳、发光眼、鳞片、尾巴、异常影子或任何异样**；帽下不卖关子，只是普通人形。

## 必须画
- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸；眼睛在帽檐下半露仍要大而警觉）——下半张脸与下颌线按此脸型，不画欧美硬汉骨相。
- 约四十岁成年男性、宽肩、高大结实，站得稳、头略低。
- 深炭黑色宽檐旧帽压到眉骨、**帽檐半遮眼睛**；只露下半张脸：直鼻、方下颌、紧抿的嘴、短须。
- 深炭黑厚旧旅行斗篷（前襟半敞）＋暗棕粗呢短罩衫＋朴素深色布扣。
- 手掌从侧面直接握住一只无标签的深色玻璃酒瓶（瓶身无贴纸）；纯白平背景、无场景。

## 不要画
- **任何非人特征与暗示**：角、尖耳、尖牙、竖瞳、异色瞳、发光眼、鳞片、尾巴、异常影子、魔纹；帽下不是怪物脸。
- **帽子必须戴着**：不要摘帽、不要掀帽檐、不要帽檐抬高到露出全脸；不要画成兜帽。
- 不要蒙面、面罩、眼罩、墨镜（下半张脸要露出来）；不要画成刺客：不要匕首、短刀、绳钩、飞镖与黑皮紧身衣。
- 不要借用商会语言（深靛蓝／铜金／朱红蜡封）、教廷语言（骨白／尖拱／圣徽）、贵族语言（金＋紫＋家徽），也不要鲁迪的近黑＋暗紫＋病态青与鸦的暖棕皮。
- 不要镜子、不要灯／蜡烛、不要酒杯与酒桶、不要第二个瓶子；不要酒馆、柜台、街道、夜色等场景；不要画到脚与靴子；不要欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，不摘帽的客人：约四十岁的成年男性，肩宽、身形高大结实、站得稳，一顶深炭黑色宽檐旧毡帽（西欧中世纪旅人式）压得极低、帽檐压到眉骨、半遮住眼睛，只在帽檐下露出一线目光、眼睛仍然大而警觉，下半张脸线条硬朗、鼻梁挺直、下颌方正、嘴唇紧抿、下巴带一点短须，深色短发压在帽下，正面朝镜头站立、头略微低着，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，一件深炭黑色厚旧带兜帽旅行斗篷裹在身上、兜帽垂在颈后不戴起、前襟半敞，内层暗棕色粗呢短罩衫，朴素的深色布扣，下身穿深色羊毛裤袜与布裹腿，一手自然垂在身侧，手掌从侧面直接稳稳握住一只纯深色玻璃酒瓶的瓶身（四指环握瓶身、拇指向内扣住，手腕自然，不托瓶底、不捏瓶颈），瓶身无任何标签或贴纸、纯深色玻璃，整体限色：深炭黑、暗棕、旧布暗色、酒瓶玻璃暗色，寡言警惕、不欠人情、不解释自己、嘴唇闭得很紧、像只肯答半句，成人比例、宽肩结实身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a hat-wearing night guest, an adult man around forty, broad-shouldered, tall and solidly built, standing steady with his head slightly lowered, a worn dark charcoal-black wide-brimmed medieval European felt hat pulled very low to his brow, the brim half covering his eyes so that only a sliver of his large alert gaze shows beneath it, the lower half of his face visible with a straight nose, a firm square jaw, a little dark stubble and a tightly closed mouth, dark short hair tucked under the hat, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a heavy dark charcoal-black old hooded travel cloak wrapped around him, hood down behind his neck, hanging half open at the front, a dark brown coarse wool short tunic underneath, plain dark cloth buttons, dark wool hose and cloth leg wraps, one hand hanging naturally at his side, the palm gripping an unlabeled dark glass bottle firmly from the side by its body, four fingers wrapped around the bottle body and the thumb on the opposite side, a natural wrist, not holding it by the neck and not supporting it from below, the bottle completely plain dark glass with no label and no sticker, a muted palette of dark charcoal black, dark brown, faded cloth tones and dark bottle glass, quiet and guarded, owing nothing to anyone, explaining nothing, lips pressed tight as if he would answer only half a sentence, adult proportions, broad-shouldered sturdy build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 50502 --tag hatted_guest --no-style
```

## 出图后自检
- [ ] **握瓶手势**：手掌从侧面直接握住瓶身（不托瓶底、不捏瓶颈），手部自然、无崩坏；瓶身无标签无贴纸
- [ ] **西欧中世纪奇幻轮廓**：短罩衫／粗麻内衫／羊毛裤袜与布裹腿（或兜帽旅行斗篷），无短打夹克、无衬衫长裤、无交领宽袖高立领；内容段含 `Japanese fantasy character design`
- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴、下颌线柔和），下半张脸不是欧美硬汉骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（只有一只无标签酒瓶），没有多余的灯／场景
- [ ] **帽子戴着**：宽檐帽压到眉骨、半遮眼睛，没有摘帽／掀帽／抬高；下半张脸露着，不是蒙面
- [ ] **无任何非人特征与暗示**；是否非人者没有被立绘画出来
- [ ] 不是盗贼、不是教廷、不是商会、不是贵族：没有暖棕皮／匕首／绳钩，也没有骨白尖拱、靛蓝铜金、金紫家徽
- [ ] 与收尸人、旧都信使、鸦、鲁迪并排能一眼分开：宽肩壮年＋低帽檐＋酒瓶 vs 老年佝偻麻袋 vs 整洁信筒 vs 年轻盗贼

## 出图后流程（确认闸门）
1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：33 位势力无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填。
