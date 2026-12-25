# 美术需求 · 猎手·罗恩（merc_ron）

> 状态：**可出图**
> 一句话：晒得黑红的精瘦短弓猎手，旧皮护胸配粗布短罩衫、护腕磨亮，背短弓、腰挂猎刀，眼神灵活带笑。
> 写法：依据 [佣兵名册](../角色/佣兵名册.md) 的「外形（提案）」与 `explorer` 表 70015 整理为**提案稿**；年龄等「待补」项是出图提案；属性与天赋只决定气质与装备方向，不写进画面。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_ron` |
| npc_id ／ explorer_id | —（非 `npc`）／ `70015` |
| 归属 | 佣兵（独立；`explorer` 表角色，不隶属任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_ron.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 猎手·罗恩](../角色/佣兵名册.md)（§二 5）；[15-夜晚行动](../../功能文档/15-夜晚行动.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：男性，约二十八岁（提案）；精瘦矫健、晒得黑红。
- 发型发色／脸与神态：棕黑短发略乱；眼神灵活，嘴角带一点自信的笑，爽利好胜。
- 服装（分层＋配色）：旧皮护胸＋粗布短罩衫，护腕磨得发亮；**不穿长斗篷**（瑟琳有灰褐短斗篷、希拉有暗红短斗篷）。整体限色：旧皮褐、粗布灰绿、晒红肤色、木褐。
- 道具（≤2 件）：① 背上的**短弓**（不是长弓）；② 腰侧一把猎刀。设定中可选的兽牙串／野兔为守住 ≤2 件不入画；不背箭袋。
- 可反复用的小动作／姿态：一手搭在弓带上，肩膀放松、头微偏；说到兴起拿指节敲弓背的劲头放在手上。
- 与相近角色的并排区分：与**弓手·瑟琳（70020）**比——罗恩是「进山打猎」的**短弓**猎手，旧皮护胸、晒黑红、话多带笑；瑟琳是站定的**长弓**手，深褐紧身猎装＋灰褐短斗篷、冷面话少。与**风行者·希拉（70017）**比——罗恩带弓、带旧皮护胸；希拉轻装、一对短刃、暗红短斗篷。

## 必须画

- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）；正面对镜头。
- 精瘦矫健的成年男性、晒得黑红的肤色；棕黑略乱短发；带笑的自信表情。
- 旧皮护胸＋粗布短罩衫，护腕磨得发亮。
- 背上的短弓（短弓轮廓，不是长弓，不背箭袋）。
- 腰侧的猎刀。
- 三分之四身、切在膝盖，双腿继续向下出画，底部不收口；四周留白。
- 纯白平背景。

## 不要画

- 任何势力制服、纹章、徽记、圣徽、商会标记、贵族纹章、卫兵徽章（他是佣兵，不隶属任何势力）。
- 长弓、箭袋、长矛（长弓是 70020 瑟琳的；短刃双刀是 70017 希拉的）。
- 长斗篷、兜帽、高立领。
- 兽牙串、野兔、猎物袋等额外道具（守住 ≤2 件）。
- 属性数值、战力数字、天赋徽标、任何文字或符号（属性/天赋只决定气质与装备方向，不画成画面元素）。
- 灯光、火光、月光、油灯、篝火、山林、猎场等任何场景或氛围光。
- 靴子、脚、全身（切到膝盖，内容段不提靴子）。
- 道具超过 2 件。
- 欧美骨相、写实照片脸、阴沉刺客风。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，约二十八岁的精瘦男性短弓猎手，身形矫健、晒得黑红，棕黑短发略乱，穿旧皮护胸与粗布短罩衫，护腕磨得发亮，正面站立面对镜头，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，背一张短弓，腰侧挂一把猎刀，一只手搭在弓带上，眼神灵活、嘴角带一点自信的笑，整体限色：旧皮褐、粗布灰绿、晒红肤色、木褐，成人比例、精瘦矫健、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a lean, wiry male shortbow hunter around twenty-eight, athletic build, sun-tanned reddish-brown skin, short slightly messy dark brown hair, wearing an old leather jerkin over a coarse cloth hunting tunic, worn leather bracers polished shiny, standing facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a short bow slung across his back, a hunting knife at his belt, one hand resting on the bow strap, lively bright eyes, a confident slight smile at the corner of his mouth, a restrained palette of old leather brown, coarse cloth grey-green, sun-reddened skin and wood brown, adult proportions, lean athletic build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 12120015 --tag merc_ron --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（短弓＋猎刀），没有多余的灯／场景
- [ ] 无任何势力制服、徽章、圣徽；不是势力成员
- [ ] 是短弓、不是长弓；没有箭袋、没有兽牙串／野兔；不穿长斗篷
- [ ] 与并排角色能一眼分开：和 70020 瑟琳比——罗恩短弓、旧皮护胸、带笑、无斗篷；瑟琳长弓、深褐紧身猎装＋灰褐短斗篷、冷面；和 70017 希拉比——罗恩背弓、希拉一对短刃
- [ ] 画面里没有属性数值、天赋徽标或任何文字

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图：`python ComfyUI/脚本/cutout_one.py merc_ron` → `立绘透明-merc_ron.png`。
3. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name merc_ron`（正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/merc_ron.png`）。
4. 配表：`explorer.xlsx` 的 `explorer.art = merc_ron`（裸名），改完跑 `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
5. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正／反向提示词。
