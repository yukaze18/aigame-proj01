# 角色美术需求（立绘出图入口）

> **这是什么**：给「现在还没有立绘的角色」每人一份**自包含的美术需求**。后续出图会话**只读对应需求 + [出图手册](../../../ComfyUI/经验/角色立绘·出图与入库.md)** 就能出图，**不用回读整份角色/势力设定**。
> 建立 2026-12-22 ｜ 写作规范见 [_需求写作规范.md](_需求写作规范.md)。
> **范围**：当前没有立绘的 **47 位** ＝ 35 位 NPC（银环、赫伯 ＋ 33 位势力无名成员）＋ 12 名佣兵。玩家（店主 70001）不在内。
> 已有立绘的 15 位（17 张图）不在此表：米拉、乞丐老人、小刃、露恩（默认＋深色包）、鸦、商会干事、席恩、莉可、奥兰、布兰特、伊莎贝拉（两态）、薇丝珀、鲁迪、杜林、鲁加。

## 使用顺序（给后续会话）

1. 读本表选角色 → 打开 `角色美术需求/<文件>`；**状态＝可出图**才动手；**状态＝暂缓**的等本人确认视觉语言。
2. 出图参数一律照手册：`--size 1024x1536 --tag <resource_name> --no-style`，LoRA／采样／像素段／剪影留白**不动**。
3. 需求里的 `--zh` / `--en` **直接粘贴**；出 **1 张先给本人看图**，本人点头后才抠图、入库、配表。
4. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name <resource_name>`；正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/<resource_name>.png`。
5. 配表（**只在本人口头点头后**）：
   - 银环/赫伯：`npc.xlsx` 的 `npc.art = <resource_name>`；
   - 佣兵 12 人：`explorer.xlsx` 的 `explorer.art = <resource_name>`；
   - 33 位势力无名成员：**`npc.xlsx` 还没有他们的行**，先只入库，配表等「全员入表」任务补行后再填（`en_name` / `art` 就用本表资源名）。
   - 改完任何 xlsx 都跑 `python Tools/export-tables.py`。
6. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正/反向提示词。

## 状态口径

- **可出图（29 位）**：银环、赫伯；教廷 4；商会 4；贵族与宫廷 3；非人者与魔族 4；佣兵 12。
- **暂缓出图（18 位）**：卫兵/市政 4；街头 14。原因：这两个势力的视觉语言**还没写进《势力设计准则》**，设定档写明「未定之前不要先画」；需求文件已备好占位稿，**须本人先定视觉语言并写入准则后再出图**。

## 索引

### 独立（2）
| 角色 | id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 珍宝贩·银环 | 21008 | `silverring` | 可出图 | [银环_silverring.md](银环_silverring.md) |
| 富商·赫伯 | 21009 | `heber` | 可出图 | [赫伯_heber.md](赫伯_heber.md) |

### 教廷（4，全可出图）
| 角色 | 预定 id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 戴全盔的审判官 | 21018 | `tribunal_inquisitor` | 可出图 | [戴全盔的审判官_tribunal_inquisitor.md](戴全盔的审判官_tribunal_inquisitor.md) |
| 年轻的教廷书记 | 21019 | `tribunal_scribe` | 可出图 | [年轻的教廷书记_tribunal_scribe.md](年轻的教廷书记_tribunal_scribe.md) |
| 街区的告解修士 | 21020 | `tribunal_confessor` | 可出图 | [街区的告解修士_tribunal_confessor.md](街区的告解修士_tribunal_confessor.md) |
| 教廷见习骑士 | 21021 | `tribunal_squire` | 可出图 | [教廷见习骑士_tribunal_squire.md](教廷见习骑士_tribunal_squire.md) |

### 商会（4，全可出图）
| 角色 | 预定 id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 商会的会首 | 21022 | `guild_head` | 可出图 | [商会的会首_guild_head.md](商会的会首_guild_head.md) |
| 跑街的信童 | 21023 | `guild_messenger` | 可出图 | [跑街的信童_guild_messenger.md](跑街的信童_guild_messenger.md) |
| 验货的女人 | 21024 | `guild_inspector` | 可出图 | [验货的女人_guild_inspector.md](验货的女人_guild_inspector.md) |
| 老账房 | 21025 | `guild_bookkeeper` | 可出图 | [老账房_guild_bookkeeper.md](老账房_guild_bookkeeper.md) |

### 贵族与宫廷（3，全可出图）
| 角色 | 预定 id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 伊莎贝拉家的老管家 | 21026 | `noble_butler` | 可出图 | [伊莎贝拉家的老管家_noble_butler.md](伊莎贝拉家的老管家_noble_butler.md) |
| 伊莎贝拉的弟弟 | 21027 | `noble_brother` | 可出图 | [伊莎贝拉的弟弟_noble_brother.md](伊莎贝拉的弟弟_noble_brother.md) |
| 宫廷来的侍从 | 21028 | `court_attendant` | 可出图 | [宫廷来的侍从_court_attendant.md](宫廷来的侍从_court_attendant.md) |

### 卫兵／市政（4，**暂缓出图：视觉语言未定**）
| 角色 | 预定 id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 巡街卫兵 | 21029 | `guard_patrol` | 暂缓 | [巡街卫兵_guard_patrol.md](巡街卫兵_guard_patrol.md) |
| 查赃物的治安队长 | 21030 | `guard_captain` | 暂缓 | [查赃物的治安队长_guard_captain.md](查赃物的治安队长_guard_captain.md) |
| 市政厅的记录员 | 21031 | `municipal_clerk` | 暂缓 | [市政厅的记录员_municipal_clerk.md](市政厅的记录员_municipal_clerk.md) |
| 扫街的差役 | 21032 | `street_sweeper` | 暂缓 | [扫街的差役_street_sweeper.md](扫街的差役_street_sweeper.md) |

### 非人者／魔族（4，全可出图）
| 角色 | 预定 id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 刚进城的少女 | 21033 | `nonhuman_girl` | 可出图 | [刚进城的少女_nonhuman_girl.md](刚进城的少女_nonhuman_girl.md) |
| 收尸人 | 21034 | `corpse_collector` | 可出图 | [收尸人_corpse_collector.md](收尸人_corpse_collector.md) |
| 旧都来的信使 | 21035 | `old_capital_messenger` | 可出图 | [旧都来的信使_old_capital_messenger.md](旧都来的信使_old_capital_messenger.md) |
| 不摘帽的客人 | 21036 | `hatted_guest` | 可出图 | [不摘帽的客人_hatted_guest.md](不摘帽的客人_hatted_guest.md) |

### 街头（14，**暂缓出图：视觉语言未定**）
| 角色 | 预定 id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 巷口的小混混 | 21037 | `street_thug_corner` | 暂缓 | [巷口的小混混_street_thug_corner.md](巷口的小混混_street_thug_corner.md) |
| 看场子的大个子 | 21038 | `street_bouncer` | 暂缓 | [看场子的大个子_street_bouncer.md](看场子的大个子_street_bouncer.md) |
| 跑腿的小个子 | 21039 | `street_runner` | 暂缓 | [跑腿的小个子_street_runner.md](跑腿的小个子_street_runner.md) |
| 街面上的小头目 | 21040 | `street_boss` | 暂缓 | [街面上的小头目_street_boss.md](街面上的小头目_street_boss.md) |
| 捡剩饭的兄妹 | 21041 | `street_orphan_siblings` | 暂缓 | [捡剩饭的兄妹_street_orphan_siblings.md](捡剩饭的兄妹_street_orphan_siblings.md) |
| 扒手学徒 | 21042 | `street_pickpocket` | 暂缓 | [扒手学徒_street_pickpocket.md](扒手学徒_street_pickpocket.md) |
| 跑腿的孩子 | 21043 | `street_kid_runner` | 暂缓 | [跑腿的孩子_street_kid_runner.md](跑腿的孩子_street_kid_runner.md) |
| 断腿的乞丐 | 21044 | `street_beggar_legless` | 暂缓 | [断腿的乞丐_street_beggar_legless.md](断腿的乞丐_street_beggar_legless.md) |
| 醉醺醺的乞丐 | 21045 | `street_beggar_drunk` | 暂缓 | [醉醺醺的乞丐_street_beggar_drunk.md](醉醺醺的乞丐_street_beggar_drunk.md) |
| 抱着孩子的乞妇 | 21046 | `street_beggar_mother` | 暂缓 | [抱着孩子的乞妇_street_beggar_mother.md](抱着孩子的乞妇_street_beggar_mother.md) |
| 手艺潮的小偷 | 21047 | `street_clumsy_thief` | 暂缓 | [手艺潮的小偷_street_clumsy_thief.md](手艺潮的小偷_street_clumsy_thief.md) |
| 夜里的女扒手 | 21048 | `street_night_thief` | 暂缓 | [夜里的女扒手_street_night_thief.md](夜里的女扒手_street_night_thief.md) |
| 收旧货的中间人 | 21049 | `street_secondhand_dealer` | 暂缓 | [收旧货的中间人_street_secondhand_dealer.md](收旧货的中间人_street_secondhand_dealer.md) |
| 街口的修鞋匠 | 21050 | `street_cobbler` | 暂缓 | [街口的修鞋匠_street_cobbler.md](街口的修鞋匠_street_cobbler.md) |

### 佣兵（15 篇，12 人，全可出图）
| 角色 | explorer id | 资源名 | 状态 | 需求 |
|---|---|---|---|---|
| 铁卫·加恩 | 70011 | `merc_garn` | 可出图 | [铁卫·加恩_merc_garn.md](铁卫·加恩_merc_garn.md) |
| 林语·艾莉 | 70012 | `merc_ellie` | 可出图 | [林语·艾莉_merc_ellie.md](林语·艾莉_merc_ellie.md) |
| 矿工·多姆 | 70013 | `merc_dom` | 可出图 | [矿工·多姆_merc_dom.md](矿工·多姆_merc_dom.md) |
| 草药师·米娅 | 70014 | `merc_mia` | 可出图 | [草药师·米娅_merc_mia.md](草药师·米娅_merc_mia.md) |
| 猎手·罗恩 | 70015 | `merc_ron` | 可出图 | [猎手·罗恩_merc_ron.md](猎手·罗恩_merc_ron.md) |
| 重装·巴尔 | 70016 | `merc_bal` | 可出图 | [重装·巴尔_merc_bal.md](重装·巴尔_merc_bal.md) |
| 风行者·希拉 | 70017 | `merc_sheila` | 可出图 | [风行者·希拉_merc_sheila.md](风行者·希拉_merc_sheila.md) |
| 秘药使·诺雅 | 70018 | `merc_noya` | 可出图 | [秘药使·诺雅_merc_noya.md](秘药使·诺雅_merc_noya.md) |
| 掘进者·古鲁 | 70019 | `merc_guru` | 可出图 | [掘进者·古鲁_merc_guru.md](掘进者·古鲁_merc_guru.md) |
| 弓手·瑟琳 | 70020 | `merc_serin` | 可出图 | [弓手·瑟琳_merc_serin.md](弓手·瑟琳_merc_serin.md) |
| 沼泽向导·塔克 | 70021 | `merc_tucker` | 可出图 | [沼泽向导·塔克_merc_tucker.md](沼泽向导·塔克_merc_tucker.md) |
| 龙裔佣兵·卡恩 | 70022 | `merc_karn` | 可出图 | [龙裔佣兵·卡恩_merc_karn.md](龙裔佣兵·卡恩_merc_karn.md) |
