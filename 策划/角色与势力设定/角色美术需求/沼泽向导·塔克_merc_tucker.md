# 美术需求 · 沼泽向导·塔克（merc_tucker）

> 状态：可出图
> 一句话：晒得黝黑、慢悠悠的人类沼泽向导——灰绿泥色油布长斗篷、宽檐旧帽、探路长篙，粗粝却从容。
> 说明：按《佣兵名册》该节「外形（提案）」细化的出图提案稿；佣兵是 `explorer` 表角色，**不是任何势力成员**。
> **2026-12-27 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_tucker` |
| npc_id ／ explorer_id | 无（佣兵不在 `npc.xlsx`）／ `70021` |
| 归属 | 佣兵（独立，非任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_tucker.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 沼泽向导·塔克（70021）](../角色/佣兵名册.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：四五十岁的人类男性；高大结实、肩背宽厚，晒得黝黑，粗手大脚（体魄型、耐造的气质参考，不写数值）。
- 发型发色／脸与神态：宽檐旧毡帽下露出灰褐色短发，鬓角灰白；下颌短胡茬；眼角有风霜纹；眼神沉静、慢悠悠的从容。
- 服装（分层＋配色）：灰绿泥色旧油布长斗篷（披在肩上，下摆沾着干泥）；里层是褪色土褐色粗麻短衫；宽旧皮带束腰；深灰羊毛裤袜与布裹腿（内容段**不提靴/脚**，泥只画在斗篷下摆）。
- 道具（≤2 件）：一根高过头顶的探路长篙（竹木长杆，拄在身侧）；腰间一只旧皮药囊（**不画成鼓鼓囊囊**）。（名册里的泥铲**不另画**，道具只留 2 件。）
- 可反复用的小动作／姿态：正面站立，一手握长篙拄地、篙尖点着地面；另一手自然垂放；站姿松，慢条斯理。
- 与相近角色的并排区分：与鲁加（21017 虎兽人）比——塔克是**纯人类**，没有兽毛、兽耳、虎尾与虎纹；与 70018 诺雅、70014 米娅比——塔克是从沼泽里采药带路的粗粝汉子，不是细腻的炼金术士；与 70011、70016 比——无甲无盾。

## 必须画

- 人类壮实中年汉子、晒黑的肤色；宽檐旧毡帽、灰白鬓角、短胡茬。
- 灰绿泥色旧油布长斗篷（下摆沾干泥）＋褪色土褐粗布短衫。
- 一手拄探路长篙＋腰间旧皮药囊；从容沉静、不慌不忙；正面、三分之四身切膝，双腿继续向下出画。

## 不要画

- 兽毛、兽耳、虎尾、虎纹（他不是鲁加，也不是任何兽人）；尖耳/鳞片等非人特征。
- 学院派炼金术士的长袍、书卷、坩埚、成排玻璃药瓶；兜帽遮脸。
- 全身重甲、盾、锤；弓与短刃；第三件工具（泥铲、鱼竿、灯都不要再加）。
- 任何势力制服、徽记、圣徽；学院或公会胸针。
- 灯光与场景（不画沼泽、雨、水洼）；全身与靴子（长斗篷下摆也不要画到脚边）；欧美骨相；把属性/数值画成文字或符号。

## ComfyUI 内容段（直接复制）

### --zh

```
西欧中世纪奇幻，四五十岁的中年男性佣兵，人类，高大结实、晒得黝黑，宽檐旧毡帽下露出灰褐色短发与灰白鬓角，下颌短胡茬，眼角有风霜纹，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，灰绿泥色的旧油布长斗篷披在肩上、下摆沾着干泥，里面是褪色土褐色粗麻短衫，宽旧皮带束腰，腰间挂着一只旧皮药囊，一手握着一根高过头顶的探路长篙拄在身侧、粗大的手指搭在篙上，另一手自然垂放，站姿放松，神情慢悠悠的从容、眼睛微微眯起、嘴角平静，成人比例、高大结实的壮年人类身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en

```
Western European medieval fantasy, a weathered human swamp guide mercenary in his forties or fifties, tall and strongly built with a broad back, deeply tanned, short grey-brown hair and greying temples showing under a wide-brimmed old felt hat, short stubble on his jaw, creases at the corners of his eyes, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, a grey-green mud-colored old oilcloth long cloak draped over his shoulders with dried mud on its lower hem, a faded earth-brown coarse linen tunic beneath, a wide old leather belt, an old leather medicine pouch at his waist, one large rough hand gripping a tall probing pole that rises above his head, standing upright with the pole planted at his side, the other arm relaxed at his side, a relaxed stance, an unhurried calm face, slightly narrowed eyes, a level mouth, adult proportions, tall sturdy human build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, grey-brown short hair under an old wide-brimmed hat, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）

```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 2026122205 --tag merc_tucker --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口（长斗篷也不能盖到脚）
- [ ] 剪影四周有留白、不贴边（长篙顶端收在画幅内）
- [ ] 道具不超过 2 件（长篙＋药囊），药囊不鼓，没有泥铲、灯／场景
- [ ] 纯人类：无兽耳、无兽尾、无兽毛；无任何势力徽记/圣徽
- [ ] 与并排角色能一眼分开：和鲁加比没有虎兽人特征；和诺雅/米娅比是宽檐帽＋长篙＋泥色油布的粗粝汉子；和古鲁比没有大镐与石粉

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：佣兵填 `explorer.xlsx` 的 `explorer.art = merc_tucker`（裸名），不写 `npc.art`；图像入库后由 Unity 生成 `.meta`，不要手写。
