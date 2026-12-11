# 游戏开发技能·精选参考

> **这是什么**：从 GitHub 公开技能库 `awesome-gamedev-agent-skills` 里**按本项目需要挑出来的 8 个技能**的本地副本。
> **这不是 DSH 自动加载的 skill**——它不会出现在技能列表里、不会被 agent 自动触发，它是**遇到 Unity 侧具体问题时翻的手册**。
> 建立 2026-12-11。

---

## 一、来源与版本（引用必须带这个）

| 项 | 值 |
|---|---|
| 上游仓库 | [gamedev-skills/awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills) |
| 本地副本对应的提交 | `38c4a0267b7fc7e454a53186992ba30d209f04ac`（2026-12-07） |
| 许可 | Apache-2.0（`LICENSE` / `NOTICE` 已随附，勿删） |
| 上游自述版本基线 | **Unity 6.3 LTS（6000.3）**，2026-11-30 核验 |

上游全库 79 个技能、12 个引擎。本项目只取与「Unity 2D/UI 重度、数据表驱动、Windows exe」相关的部分，共 **8 个**（约 370 KB）。

---

## 二、★ 版本落差：先看这一节，再照抄

本项目引擎是**团结引擎 1.6.11（Unity 2022.3.61t12 内核）**，这些技能是按 **Unity 6.3** 写的。
**凡涉及 API、CLI、包版本、编辑器窗口的建议，一律先按 2022.3 复核再落地。** 已确认的落差：

| 技能里这样写 | 在本项目（2022.3 内核）的实际 |
|---|---|
| `Awaitable`、`async` 等待、`destroyCancellationToken` 相关写法 | `Awaitable` 是 **2023.1** 才引入的，2022.3 **没有**。用协程或自建 Task 包装；`destroyCancellationToken` 2022.2 起有，可用 |
| `unity recompile` / `unity build` / Unity CLI（1.x） | 这是 Unity 6 时代的工具链，**团结引擎没有**。编译校验走 `-batchmode -quit -logFile` + 抓 `error CS` |
| **Build Profiles** 窗口 / Build Profile asset | Unity 6 才有的概念；2022.3 是 **Build Settings**。`unity-build-pipeline` 的这一节要整段换算 |
| `FindAnyObjectByType` / `FindObjectsByType` | 2022.2 起有，**可用**，正好替掉 `FindObjectOfType` 的废弃警告 |
| C# 9 / .NET Standard 2.1 / `[FormerlySerializedAs]` | **可用**，无落差 |
| Addressables、IL2CPP、`link.xml` 剥离 | 概念通用，但**包版本号**不同，按 2022.3 的包版本 |

> 规矩：抄结构、抄检查清单、抄 gotchas 可以；**抄 API 签名与 CLI 命令必须先对 2022.3 文档**。

---

## 三、收进来的 8 个，以及各自在本项目的用途

| 技能 | 上游原意 | 本项目怎么用 | 注意 |
|---|---|---|---|
| `unity/unity-csharp-scripting` | MonoBehaviour 生命周期、序列化、`.meta`/GUID、命令行测试 | **最常用**。`.meta` 纪律与 `Tools/check-meta.py`、`ComfyUI/脚本/install_asset.py` 互补；`scripts/check_unity_project.py` 是只读体检脚本，可与 check-meta 对照 | 去掉 `Awaitable` 与 Unity CLI 两段 |
| `unity/unity-build-size` | 找出并压掉构建体积 | **对应提交包 ≤200MB 红线**。`scripts/check_unity_build_size.py`、`scripts/build_report.py` 可直接跑（Python 3.10+，只读） | 平台参考按 Windows 桌面读；WebGL/Android/iOS 篇用不上 |
| `unity/unity-build-pipeline` | Build Profiles、IL2CPP、剥离、脚本化 BuildPlayer、CI | 出包链路参考；与 [架构方案 §3.4](../../架构方案·测试版.md) 对照读 | Build Profiles 整段要换算成 Build Settings |
| `unity/unity-scriptableobjects` | 用 SO 做配置资产、共享变量、事件通道 | **只当「知道 SO 是什么」看**，用来判断某个场景该不该用 SO | ⚠️ 我们的配置源是 `GameProj/DataTables/*.xlsx` → 生成，**不要把配置迁到 SO** |
| `disciplines/dialogue-systems` | 分支对话：Ink / Yarn / 自建 JSON 图 + 行 ID 本地化 | 柜台判断＝对话驱动。**只抄结构**：节点/选项/条件/变量、行 ID 分开存 | 代码示例是 Godot GDScript，Unity 要自己转 |
| `disciplines/save-systems` | 存什么、槽位、原子写、`.bak`、版本迁移 | 一局 ≈2 小时的经营游戏必然要存档；迁移与版本号那套是硬经验 | 代码是 Godot + Python，取思路 |
| `disciplines/game-ui-ux` | HUD/菜单的锚点、缩放、安全区、手柄焦点、事件驱动 HUD、可达性 | 柜台 UI 重，这套版式规则能当检查清单 | 引擎中立，无 API 落差 |
| `workflows/game-docs` | 一页 GDD + 功能索引 + 短功能说明 + 链接/状态检查器 | 与我们的 `AGENTS.md` 路由 + `策划/功能文档` 体系**同构**，可借它的 `check_docs.py` 思路做文档体检 | ⚠️ 我们的写作口径以 `策划/功能文档/README.md` 为准，**不要让它的模板覆盖我们的** |

---

## 四、没收录、但需要时按需取的

| 技能 | 什么时候取 |
|---|---|
| `disciplines/game-feel` | 要做打击感/按钮反馈时（柜台经营用得少） |
| `disciplines/performance-optimization` | 真出现帧率/内存问题时 |
| `workflows/prototype-fast`、`game-jam` | 需要压时间做灰盒时 |
| `workflows/itch-publish`、`steam-publish` | 只有真要上架才用（本次是比赛提交，用不上） |
| `unity/unity-physics`、`unity-navmesh`、`unity-tilemap-2d`、`unity-animation`、`unity-input-system` | 本项目这五块基本不涉及，**别装**，装了只会占技能列表预算 |

取法（不用 clone 全库）：

```bash
curl -sSL "https://raw.githubusercontent.com/gamedev-skills/awesome-gamedev-agent-skills/38c4a0267b7fc7e454a53186992ba30d209f04ac/skills/<分类>/<技能名>/SKILL.md"
```

> 本机 curl 直连 raw.githubusercontent 不通、GitHub 443 也不通，但 **`git clone git@github.com:...` 走 SSH 是通的**（2026-12-11 验证）。要批量取就 SSH clone 到临时目录再拷。

---

## 五、冲突预警（比内容更重要的部分）

1. **不要用它替代项目文档。** `AGENTS.md`、[架构方案](../../架构方案·测试版.md)、[策划框架](../../策划/策划框架.md)、[表结构](../../GameProj/DataTables/表结构.md) 是唯一口径。技能是「引擎侧通用知识」，不是「这个项目怎么做」。
2. **配置源不要迁到 ScriptableObject。** 我们走 Excel → 一条命令 → Play，见 [怎么改配置](../../GameProj/DataTables/怎么改配置.md)。
3. **美术工作流不要换。** 上游的 `create-game-assets` 与 [AI出图·配方与经验](../../ComfyUI/经验/AI出图·配方与经验.md)「配方已定稿，照做、别调参」冲突，**没收录**。
4. **`.meta` 不要手写。** 上游说「移动文件要带 `.meta`」是对的，但**新资源丢进工程即可**，`.meta` 由 Unity 生成——与 [架构方案 §1.1](../../架构方案·测试版.md) 一致。

---

## 六、边界

- 这些是第三方公开文档（Apache-2.0），**可以进本仓库 git**。
- **不进比赛提交包**：提交包只放游戏本体（≤200MB），第三方文档不打包。
- 引用时带出处 + 本文件记录的 commit。

---

## 七、更新方法

```bash
# 1. 取新版
git clone --depth 1 git@github.com:gamedev-skills/awesome-gamedev-agent-skills.git _tmp-skills
# 2. 覆盖本目录下对应分类
cp -r _tmp-skills/skills/unity/unity-csharp-scripting 参考/游戏开发技能/unity/
# 3. 更新本文件 §一的 commit 与日期
rm -rf _tmp-skills
```

上游季度级更新（其 `docs/VERSION-SUPPORT.md` 自述维护节奏），**引擎升到 Unity 6 之前不必跟**。
