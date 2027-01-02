using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Data;

namespace Game.UI
{
    /// <summary>
    /// 柜台屏：**全部由代码生成**，坐标与格子数来自 `ui_layout` 表、颜色字号来自 `ui_theme` 表、
    /// 界面原文来自 `ui_text` 表。改这三张表就能改界面；填上 sprite 名就能换正式美术资源。
    /// </summary>
    public partial class CounterScreen
    {
        public enum Mode { Closed, None, Blocked, Buy, Sell }

        readonly DemoState _state;
        readonly Transform _root;
        readonly RectTransform _rootRt;                  // 叠层定位要用它（_root 只是 Transform）
        readonly Dictionary<Zone, RectTransform> _zones = new Dictionary<Zone, RectTransform>();

        Image _panel;
        Text _npcName, _modeBar, _needs, _totalLabel, _totalValue, _totalNote;
        Text _shopBtnLabel, _leftCount, _cardMoney, _bubble, _totalNum;
        /// <summary>状态卡上的三行（**实时刷新**：第 N 天 · 星期几 ／ 日期 ／ 距交租还有 X 天）</summary>
        Text _cardDay, _cardDate, _cardRent;
        Text _reputeNum;
        Button _shopBtn, _tpBtn, _tpOpen, _btnLeave;
        readonly List<GameObject> _dynamic = new List<GameObject>();
        readonly Dictionary<int, RectTransform> _itemViews = new Dictionary<int, RectTransform>();
        readonly Dictionary<Zone, UiLayout> _zoneRows = new Dictionary<Zone, UiLayout>();
        public bool PanelOpen = false;          // 台面空 → 初始收起（照 01 篇 + HTML 原型）
        public readonly List<ItemInstance> Selected = new List<ItemInstance>();
        /// <summary>交易记录：每次结算记一条（天数／客人／买入件与卖出件／合计／超出折算）——01 篇《交易记录规则》</summary>
        public readonly List<string> TradeLog = new List<string>();
        int _prevStaged;
        int _budgetBefore;
        Image _portraitShape;
        /// <summary>剪影占位是不是露着（自测用：**有正式立绘时不该露**——本人 2026-12-10 修的 bug）。</summary>
        public bool PortraitPlaceholderVisible => _portraitParts.Exists(g => g != null && g.activeSelf);

        /// <summary>这次上场的是**正式立绘**（npc.art 有值）——此时剪影占位一律不显示。</summary>
        bool _portraitRealArt;
        readonly List<GameObject> _portraitParts = new List<GameObject>();
        RectTransform _portraitRoot;              // 立绘裁剪容器（服务窗内、桌沿以上）
        float _portraitFrameW, _portraitFrameH;   // portrait 版式框（未缩放）
        /// <summary>当前生效的立绘放大倍率（自测用；0 = 当前没显示正式立绘）。</summary>
        public float PortraitZoomNow { get; private set; }
        public ItemInstance Dragging;

        // 本局结束的结算画面（04 篇：三行）＋ GM 面板（F2，列表式：一行一个工具，登记在 Gm/GmRegistry.cs）
        RectTransform _settle, _gm, _gmView, _gmContent;
        Text _settleText, _settleVerdict, _settleDay, _gmMsg;
        readonly List<GmRow> _gmRows = new List<GmRow>();

        /// <summary>GM 列表的一行：工具 ＋ 它自己的输入框（没有输入框就是 null）。</summary>
        class GmRow { public GmTool Tool; public InputField Input; }
        readonly Dictionary<int, Vector2Int> _dragOffset = new Dictionary<int, Vector2Int>();
        RectTransform _marquee;
        Image _tpOpenBtn;
        /// <summary>内景背景图到位（ui_theme.stage_bg_sprite）：色块布景让位给场景图，格子半透明叠在场景上。</summary>
        bool _hasSceneBg;
        /// <summary>垃圾桶：**8 × 8 的容器窗口 ＋ 左下角一个按钮**（02 篇《垃圾桶规则》，本人 2026-12-11）。</summary>
        RectTransform _trashBtnRt, _trashWin, _trashGridRt, _trashTitleBar;
        Text _trashTitle;
        Image _trashDot;
        bool _trashOpen;
        /// <summary>垃圾桶窗口拖动起点（左上为原点、y 向下）；拖动按"起点＋位移"重算，不逐帧叠。</summary>
        Vector2 _trashDragStart;

        /// <summary>一个开着的**容器窗口**（02 篇：**可以同时开多个**，每个窗口自己一个内网格）。</summary>
        public class BagWin
        {
            public ItemInstance Container;
            public Image Frame; public RectTransform Rt; public RectTransform TitleBar; public Text Title;
            public RectTransform Grid; public int Cols, Rows;
            public float Cell = GridCell, Gap = GridGap;              // 全游戏格径唯一：26 px、间距 2 px（02 篇《区域与格子配置》）
            public int Id => Container != null ? Container.Id : 0;
        }
        readonly List<BagWin> _wins = new List<BagWin>();
        /// <summary>被拖物品的独立画布：拖它只重算这一层，不会每帧把主画布（含 40×20 大窗口）整张重建。</summary>
        RectTransform _dragLayer;

        /// <summary>
        /// **弹出容器窗口的格径**：与场景格子同一个数（26 px／gap 2，02 篇《区域与格子配置》“格径唯一”）。
        /// 本人 2026-12-12 定的规则：弹窗也算"格子区"，不许另设格径。
        /// </summary>
        public const float GridCell = 26f;
        public const float GridGap = 2f;
        public const float BagCell = GridCell;
        public const float BagGap = GridGap;
        /// <summary>容器实例 id → 窗口位置（**位置记忆**：关掉再打开回到上次的位置）。</summary>
        readonly Dictionary<int, Vector2> _winPos = new Dictionary<int, Vector2>();
        int _winSeq;
        // ---------- Ctrl 快捷移动的「最近窗口栈」（2026-12-20 本人定）----------
        // 栈顶在前：初始 [主物品栏, 交易柜台]；打开／点到置顶的容器窗、机械窗压到栈顶；
        // 关闭窗口从栈里移除；机械窗只保留当前那台；失效成员使用前剔除。
        enum CtrlPlaceKind { Floor, Counter, Container, Machine }
        struct CtrlPlace { public CtrlPlaceKind Kind; public int ItemId; }
        readonly List<CtrlPlace> _ctrlStack = new List<CtrlPlace>();

        void ResetCtrlStack()
        {
            _ctrlStack.Clear();
            _ctrlStack.Add(new CtrlPlace { Kind = CtrlPlaceKind.Floor });
            _ctrlStack.Add(new CtrlPlace { Kind = CtrlPlaceKind.Counter });
        }

        void TouchCtrlStack(CtrlPlaceKind kind, int itemId)
        {
            if (kind == CtrlPlaceKind.Machine) _ctrlStack.RemoveAll(p => p.Kind == CtrlPlaceKind.Machine);
            else if (kind == CtrlPlaceKind.Container) _ctrlStack.RemoveAll(p => p.Kind == CtrlPlaceKind.Container && p.ItemId == itemId);
            else _ctrlStack.RemoveAll(p => p.Kind == kind);
            _ctrlStack.Insert(0, new CtrlPlace { Kind = kind, ItemId = itemId });
        }

        void RemoveCtrlPlace(CtrlPlaceKind kind, int itemId)
        {
            if (kind == CtrlPlaceKind.Machine) _ctrlStack.RemoveAll(p => p.Kind == CtrlPlaceKind.Machine);
            else if (kind == CtrlPlaceKind.Container) _ctrlStack.RemoveAll(p => p.Kind == CtrlPlaceKind.Container && p.ItemId == itemId);
            else _ctrlStack.RemoveAll(p => p.Kind == kind);
        }

        /// <summary>栈的文本顺序（自测用，例：container:12>machine:34>floor>counter）。</summary>
        public string CtrlStackText
        {
            get
            {
                var parts = new List<string>();
                foreach (var p in _ctrlStack)
                    parts.Add(p.Kind == CtrlPlaceKind.Container ? "container:" + p.ItemId
                            : p.Kind == CtrlPlaceKind.Machine ? "machine:" + p.ItemId
                            : p.Kind == CtrlPlaceKind.Floor ? "floor" : "counter");
                return string.Join(">", parts);
            }
        }
        /// <summary>上一次落点被拒的原因（飘字用；空 = 没被拒）。</summary>
        public string LastDropReason { get; private set; }
        ZoneMap _map;

        CounterScreen(Transform root, DemoState state)
        {
            _root = root;
            _rootRt = root as RectTransform;
            if (_rootRt == null) _rootRt = root.GetComponentInParent<RectTransform>();
            _state = state;
            _dlg = new DialogueRunner(_state);
            ResetCtrlStack();
        }

        public static CounterScreen Build(Transform root, DemoState state)
        {
            var s = new CounterScreen(root, state);
            s.BuildStatic();
            s.Refresh();
            return s;
        }

        // ------------------------------------------------------------------ 静态骨架
        void BuildStatic()
        {
            var stage = UiSkin.Stage;

            // 背景（正式资源到位后换图：ui_theme.stage_bg_sprite；有图时下面的色块布景全部让位）
            var bgImg = UiKit.Panel(_root, "BG", Vector2.zero, stage, "stage_bg", new Color(0.16f, 0.19f, 0.17f), "stage_bg_sprite");
            _hasSceneBg = bgImg.sprite != null;
            if (_hasSceneBg) bgImg.type = Image.Type.Simple;

            // 光感叠层（2026-12-30 方案②：窗口暖光束 + 窗边暖晕；只加 Image，不动布局/交互/格子）
            if (_hasSceneBg)
            {
                var beam = UiKit.Panel(_root, "light-beam", Vector2.zero, stage, "light_beam_bg", Color.clear, "light_beam_sprite");
                if (beam.sprite != null) { beam.type = Image.Type.Simple; beam.color = Color.white; }
                beam.raycastTarget = false;
                var halo = UiKit.Panel(_root, "light-halo", Vector2.zero, stage, "light_halo_bg", Color.clear, "light_halo_sprite");
                if (halo.sprite != null) { halo.type = Image.Type.Simple; halo.color = Color.white; }
                halo.raycastTarget = false;
            }

            BuildSceneDressing();
            BuildZoneMap();
            BuildSignboardZone();     // 05 篇：左墙招牌位（展示柜上方）——**先建**，让展示柜自己的标题画在上面
            BuildConsole();
            BuildBagLayer();
            BuildSettle();
            BuildGm();

            // 五个格子区（坐标与格数全部读表）——**只建"店铺场景"声明的区域**（02 篇：区域由场景声明）
            foreach (var zone in new[] { Zone.Display, Zone.Npc, Zone.Counter, Zone.Floor })
            {
                var key = ZoneKey(zone);
                if (Tables.SceneOf(key) != Tables.SceneShop) continue;
                if (!Tables.Layout.TryGetValue(key, out var row)) continue;
                // 外框先画（它必须在格子下面——uGUI 里后加的子节点在上层）；有场景图时不画外框色块
                if (!_hasSceneBg)
                    UiKit.Panel(_root, "frame-" + key, new Vector2(row.X - 3f, row.Y - 3f), new Vector2(row.W + 6f, row.H + 6f),
                                "zone_frame", new Color(0.29f, 0.34f, 0.28f));
                // 展示柜 / 主物品栏：底图木纹和玻璃太花，叠一层深色半透明底衬，让物品看得清（2026-12-28 用户反馈）
                if (_hasSceneBg && (zone == Zone.Display || zone == Zone.Floor))
                {
                    var back = UiKit.Panel(_root, "zone-back-" + key, new Vector2(row.X - 4f, row.Y - 4f), new Vector2(row.W + 8f, row.H + 8f),
                                           "zone_back_bg", new Color(0.05f, 0.06f, 0.05f, 0.62f));
                    back.raycastTarget = false;
                }
                var zoneRt = UiKit.Rect(_root, "zone-" + key, new Vector2(row.X, row.Y), new Vector2(row.W, row.H), new Vector2(0f, 1f));
                // 区域标题放在**区域上方**（原来放在区域里，被格子盖住了）
                var zoneLabel = UiKit.Label(zoneRt, "label", row.Cn + "  " + row.Cols + "×" + row.Rows, UiSkin.ThemePx("font_size_title", 15),
                            new Color(0.85f, 0.87f, 0.78f), new Vector2(0f, -22f), new Vector2(row.W, 22f));
                UiKit.Shadow(zoneLabel);
                BuildCells(zoneRt, zone, row);
                _zones[zone] = zoneRt;
                _zoneRows[zone] = row;
            }

            BuildTrash();       // 垃圾桶＝容器窗口＋按钮（不是静态区域）

            // 右上：开业／结束营业 ＋ 当前客人
            if (Tables.Layout.TryGetValue("shop_btn", out var sb))
            {
                _shopBtn = UiKit.Btn(_root, "shop-btn", Tables.T("open_shop", "开业"), UiSkin.ThemePx("font_size_base", 17),
                                     new Vector2(sb.X, sb.Y), new Vector2(sb.W, sb.H), OnShopButton,
                                     "btn_open_bg", new Color(0.44f, 0.60f, 0.37f));
                _shopBtnLabel = _shopBtn.GetComponentInChildren<Text>();
            }
            // **【下一位】按钮已删**（本人 2026-12-10）：它与【赶走】合并成一个按钮，见下面 `btn_leave`
            if (Tables.Layout.TryGetValue("left_count", out var lc))
            {
                // 2027-01-02：候客人数统一用木框纸板小卡片，不再用透明底板
                var lcImg = UiKit.Panel(_root, "left-count", new Vector2(lc.X, lc.Y), new Vector2(lc.W, lc.H), "mode_bar_bg", new Color(0.13f, 0.13f, 0.11f), "ui_card_wood_sprite");
                _leftCount = UiKit.Label(_root, "left-count-text", "0", UiSkin.ThemePx("font_size_small", 15),
                                         UiSkin.ThemeColor("ui_ink", new Color(0.18f, 0.13f, 0.09f)),
                                         new Vector2(lc.X, lc.Y), new Vector2(lc.W, lc.H), TextAnchor.MiddleCenter);
                _leftCount.fontStyle = FontStyle.Bold;
            }

            // 交易面板（纸）
            if (Tables.Layout.TryGetValue("panel", out var p))
            {
                _panel = UiKit.Panel(_root, "trade-panel", new Vector2(p.X, p.Y), new Vector2(p.W, p.H),
                                     "panel_bg", new Color(0.91f, 0.86f, 0.76f), "panel_bg_sprite");
                var pt = _panel.transform;
                _npcName = UiKit.Label(pt, "name", "-", UiSkin.ThemePx("font_size_name", 21), Ink(),
                                       new Vector2(0f, 14f), new Vector2(p.W, 30f), TextAnchor.MiddleCenter);
                UiKit.Panel(pt, "mode-bar", new Vector2(22f, 48f), new Vector2(p.W - 44f, 34f), "mode_bar_bg", new Color(0.25f, 0.23f, 0.2f));
                _modeBar = UiKit.Label(pt, "mode-text", "-", UiSkin.ThemePx("font_size_base", 17), UiSkin.ThemeColor("mode_bar_fg", Color.white),
                                       new Vector2(22f, 48f), new Vector2(p.W - 44f, 34f), TextAnchor.MiddleCenter);
                _wantRow = UiKit.Rect(pt, "want-row", new Vector2(22f, 84f), new Vector2(p.W - 44f, 24f), new Vector2(0f, 1f));
                _rejectRow = UiKit.Rect(pt, "reject-row", new Vector2(22f, 110f), new Vector2(p.W - 44f, 24f), new Vector2(0f, 1f));
                _rejectRow.gameObject.SetActive(false);
                UiKit.Panel(pt, "list-bg", new Vector2(22f, 140f), new Vector2(p.W - 44f, 328f), "list_bg", new Color(0.87f, 0.82f, 0.71f));
                _listView = UiKit.Rect(pt, "list-view", new Vector2(22f, 140f), new Vector2(p.W - 44f, 328f), new Vector2(0f, 1f));
                _listView.gameObject.AddComponent<RectMask2D>();          // 超出就裁掉（可滚）
                _listContent = UiKit.Rect(_listView, "list-content", Vector2.zero, new Vector2(p.W - 44f, 0f), new Vector2(0f, 1f));
                _totalLabel = UiKit.Label(pt, "total-label", "-", UiSkin.ThemePx("font_size_base", 17), Ink(),
                                          new Vector2(22f, 482f), new Vector2((p.W - 44f) * 0.6f, 26f));
                _totalValue = UiKit.Label(pt, "total-money", "-", UiSkin.ThemePx("font_size_base", 17), Ink(),
                                          new Vector2(p.W - 22f - (p.W - 44f) * 0.4f, 482f), new Vector2((p.W - 44f) * 0.4f, 26f), TextAnchor.MiddleRight);
                UiKit.Label(pt, "lbl-total", Tables.T("label_total", "总计"), UiSkin.ThemePx("font_size_base", 17), Ink(),
                            new Vector2(22f, 516f), new Vector2((p.W - 44f) * 0.6f, 26f));
                _totalNum = UiKit.Label(pt, "total-num", "0 μ", UiSkin.ThemePx("font_size_base", 17), Ink(),
                            new Vector2(p.W - 22f - (p.W - 44f) * 0.4f, 516f), new Vector2((p.W - 44f) * 0.4f, 26f), TextAnchor.MiddleRight);
                _totalNote = UiKit.Label(pt, "total-note", "", UiSkin.ThemePx("font_size_small", 15), Ink(),
                                         new Vector2(22f, 552f), new Vector2(p.W - 44f, 24f));
                _tpBtn = UiKit.Btn(pt, "tp-btn", "-", UiSkin.ThemePx("font_size_base", 17),
                                   new Vector2(22f, p.H - 64f), new Vector2(p.W - 44f, 48f), OnPrimary,
                                   "btn_bg", new Color(0.25f, 0.23f, 0.2f));
                _tpBtn.GetComponent<Image>().color = UiSkin.ThemeColor("btn_dead_bg", new Color(0.81f, 0.75f, 0.63f));
                // 面板右上角 ✕：收起（用 × 这个字形，动态字体一定有）
                UiKit.Btn(pt, "tp-close", Tables.T("panel_close", "×"), 18,
                          new Vector2(p.W - 46f, 8f), new Vector2(34f, 34f),
                          () => { PanelOpen = false; Refresh(); }, "mode_bar_bg", new Color(0.25f, 0.23f, 0.2f));
                // 收起后柜台右侧的【交易详情】入口
                var openRect = new Rect(1637f, 878f, 150f, 40f);
                if (Tables.Layout.TryGetValue("tp_open", out var tpr)) openRect = new Rect(tpr.X, tpr.Y, tpr.W, tpr.H);
                var openBtn = UiKit.Btn(_root, "tp-open", Tables.T("btn_trade_detail", "交易详情"), UiSkin.ThemePx("font_size_base", 17),
                          new Vector2(openRect.x, openRect.y), new Vector2(openRect.width, openRect.height),
                          () => { PanelOpen = true; Refresh(); }, "btn_bg", new Color(0.42f, 0.28f, 0.20f));
                _tpOpenBtn = openBtn.GetComponent<Image>();
            }

            // **对话不再用按钮**（本人 2026-12-10）：点【窗口与立绘】那片区域任意位置推进对话。
            // 区域止于 NPC 物品栏上方（418）与交易面板左缘（1248）之外，所以两边都不挡。
            if (Tables.Layout.TryGetValue("window_glass", out var wnd))
            {
                // v6：对话点击区＝玻璃净空里、外侧桌顶以上那一片（不挡 NPC 格区/交易面板）
                var npcTop = Tables.Layout.TryGetValue("npc", out var npcRow) ? npcRow.Y : wnd.Y + wnd.H;
                var talkH = Mathf.Max(1f, Mathf.Min(wnd.Y + wnd.H, npcTop) - wnd.Y);
                var talk = UiKit.Rect(_root, "talk-area", new Vector2(wnd.X, wnd.Y), new Vector2(wnd.W, talkH), new Vector2(0f, 1f));
                var aimg = talk.gameObject.AddComponent<Image>();
                aimg.color = new Color(0f, 0f, 0f, 0f);          // 透明：看不见，但吃点击
                var abtn = talk.gameObject.AddComponent<Button>();
                abtn.targetGraphic = aimg;
                abtn.onClick.AddListener(OnTalkAreaClick);
            }
            // 11 篇：对话选项按钮（3 个，摆在气泡正上方；默认藏起来，遇选项才出现）。
            // **必须在 talk-area 之后建**——否则透明点击层会盖住按钮、点不到。
            if (Tables.Layout.TryGetValue("bubble", out var bubOpt))
            {
                _optBtns = new Button[3];
                for (var i = 0; i < 3; i++)
                {
                    var idx = i;
                    var ob = UiKit.Btn(_root, "dialogue-opt-" + i, "", UiSkin.ThemePx("font_size_small", 15),
                        new Vector2(bubOpt.X, bubOpt.Y - 6f - (3 - i) * 28f), new Vector2(bubOpt.W, 24f),
                        () => OnDialogueOption(idx), "bubble_bg", new Color(0.24f, 0.27f, 0.24f));
                    ob.gameObject.SetActive(false);
                    _optBtns[i] = ob;
                }
            }
            // **【下一位】与【赶走】合并成一个按钮**（本人 2026-12-10）：台上有人＝赶走；台上没人＝请下一位
            if (Tables.Layout.TryGetValue("btn_leave", out var bl))
            {
                _btnLeave = UiKit.Btn(_root, "btn-leave", Tables.T("btn_leave", "赶走"), UiSkin.ThemePx("font_size_base", 17),
                                      new Vector2(bl.X, bl.Y), new Vector2(bl.W, bl.H), OnLeaveOrNext,
                                      "btn_close_bg", new Color(0.61f, 0.29f, 0.26f));
                if (UiKit.UseSprite(_btnLeave, "prop_bell")) UiKit.Caption(_btnLeave, 13);
            }
            if (Tables.Layout.TryGetValue("sleep", out var sl))
            {
                var sleepBtn = UiKit.Btn(_root, "sleep", Tables.T("btn_sleep", "睡袋 · 结束一天"), UiSkin.ThemePx("font_size_base", 17),
                          new Vector2(sl.X, sl.Y), new Vector2(sl.W, sl.H), OnSleepClick,
                          "list_bg", new Color(0.5f, 0.44f, 0.38f));
                if (UiKit.UseSprite(sleepBtn, "prop_bedroll")) UiKit.Caption(sleepBtn, 13);
            }

            BuildMachineOverlay();      // 06/07 机械功能弹窗（五区＋右侧按钮；默认隐藏）
            BuildDayDialog();           // 04／13 篇：日程弹窗（日历／夜间报告／状态＋成长线列表；默认隐藏）
            BuildOverlays02();          // 飘字 / 详情卡 / 右键菜单（最后加 = 在最上层）
            BuildSaveUi();              // 18 篇：标题画面 / 存档槽列表 / 系统菜单 / 确认弹窗（压在最上层）
            BuildNightUi();             // SY-19：5 个夜间全屏窗口 / 确认弹窗 / 主界面【夜间行动】入口
        }

        /// <summary>
        /// v6 主界面布景（按 09-接入游戏UI-交接）：每个场景件一个稳定 key，**纯色块 + 文字占位**
        /// （颜色读 ui_theme 的 `*_bg`、文字读 ui_text、坐标读 ui_layout）；换图只填 `*_sprite`。
        /// 立绘、台词气泡、状态卡、现金、声望、机器/卷轴箱交互沿用现有逻辑。
        /// </summary>
        void BuildSceneDressing()
        {
            // 有整屏背景图（stage_bg_sprite：v6-底图草图／AI 背景）时，底图已经画了的件不再铺色块
            if (!_hasSceneBg)
            {
                // 01 门（左侧窄门）
                ScenePiece("v6_door", "v6_door_bg", new Color(0.29f, 0.25f, 0.20f), "v6_door_sprite", "v6_door", "门");

                // 02/03 服务窗外框 + 玻璃净空（拆成两个 key：外框 657×530 / 玻璃 582×459）
                if (Tables.Layout.TryGetValue("window", out var w))
                {
                    var frame = UiKit.Panel(_root, "window-frame", new Vector2(w.X, w.Y), new Vector2(w.W, w.H),
                                            "window_frame", new Color(0.4f, 0.36f, 0.31f), "window_frame_sprite");
                    // 有底图时不再画占位字（9 宫格由 Panel 的 Sliced + sprite border 处理）
                    if (frame.sprite == null)
                        SceneLabel(frame.transform, "window_frame", "window_frame", "服务窗", new Vector2(w.W - 68f, 8f), new Vector2(60f, 24f));
                }
                if (Tables.Layout.TryGetValue("window_glass", out var wg))
                {
                    var glass = UiKit.Panel(_root, "window-glass", new Vector2(wg.X, wg.Y), new Vector2(wg.W, wg.H),
                                            "window_glass_bg", new Color(0.23f, 0.29f, 0.27f), "window_glass_sprite");
                    if (glass.sprite != null) glass.type = Image.Type.Simple;
                }
                // 04 外侧 NPC 桌（玻璃后，长方形 640×128）
                ScenePiece("v6_outer_table", "v6_outer_table_bg", new Color(0.36f, 0.31f, 0.25f), "v6_outer_table_sprite", "v6_outer_table", "外侧桌");
                // 06 内侧交易桌（390..1920 × 556..699，对齐 v6_bg_day10）
                ScenePiece("desk", "desk_bg", new Color(0.23f, 0.29f, 0.27f), "desk_bg_sprite", "v6_inner_table", "内侧桌");
                // 12 展示柜外框 / 08 矮柜外框
                ScenePiece("display_frame", "display_frame_bg", new Color(0.29f, 0.25f, 0.21f), "display_frame_sprite", "v6_display_frame", "展示柜");
                ScenePiece("v6_cabinet_frame", "v6_cabinet_frame_bg", new Color(0.35f, 0.31f, 0.24f), "v6_cabinet_frame_sprite", "v6_cabinet_frame", "矮柜");
            }
            // 右墙/桌面装饰（前景件，底图不画；画在内侧桌之后）
            ScenePiece("v6_map_cloth", "v6_map_cloth_bg", new Color(0.29f, 0.31f, 0.24f), "v6_map_cloth_sprite", "v6_map_cloth", "旧地图挂布");
            ScenePiece("v6_gramophone", "v6_gramophone_bg", new Color(0.36f, 0.29f, 0.21f), "v6_gramophone_sprite", "v6_gramophone", "留声机");

            // 立绘（裁剪容器＝服务窗内可见区；v6：portrait 667,56,576,454，下缘裁到外侧桌顶 397）
            if (Tables.Layout.TryGetValue("portrait", out var po))
            {
                // **立绘显示规则（2026-12-27）**：容器＝服务窗内可见区（下缘可被外侧桌沿裁掉，portrait_clip_y）；
                // 立绘按全局 portrait_zoom / 偏移放大，超出容器的部分由 RectMask2D 裁掉；个别立绘用 npc_art_layout 覆盖。
                _portraitFrameW = po.W; _portraitFrameH = po.H;
                var clipY = UiSkin.ThemePx("portrait_clip_y", 0);
                var visibleBottom = clipY > 0 ? Mathf.Clamp(clipY, po.Y + 1f, po.Y + po.H) : po.Y + po.H;
                var visibleH = Mathf.Max(1f, visibleBottom - po.Y);
                _portraitRoot = UiKit.Rect(_root, "portrait", new Vector2(po.X, po.Y), new Vector2(po.W, visibleH), new Vector2(0f, 1f));
                _portraitRoot.gameObject.AddComponent<RectMask2D>();

                // 正式立绘：ui_theme 里 portrait_bg 填了 sprite 名就用图；没填就画"人的剪影"占位
                var sp = UiSkin.ThemeSprite("portrait_bg");
                if (sp != null)
                {
                    _portraitShape = UiKit.Panel(_portraitRoot, "portrait-art", Vector2.zero, new Vector2(po.W, po.H), "portrait_bg", Color.white);
                    _portraitShape.sprite = sp;
                    _portraitShape.type = Image.Type.Simple;
                }
                else
                {
                    _portraitShape = UiKit.Panel(_portraitRoot, "portrait-art", Vector2.zero, new Vector2(po.W, po.H), "portrait_bg", new Color(0.30f, 0.34f, 0.30f));
                    var skin = UiSkin.ThemeColor("portrait_skin", new Color(0.62f, 0.55f, 0.46f));
                    var cloth = UiSkin.ThemeColor("portrait_cloth", new Color(0.30f, 0.38f, 0.42f));
                    var cx = po.W * 0.5f;
                    // 肩
                    _portraitParts.Add(UiKit.Panel(_portraitRoot, "portrait-shoulder", new Vector2(cx - po.W * 0.34f, po.H * 0.52f),
                                new Vector2(po.W * 0.68f, po.H * 0.42f), "portrait_cloth", cloth).gameObject);
                    // 脖子
                    _portraitParts.Add(UiKit.Panel(_portraitRoot, "portrait-neck", new Vector2(cx - po.W * 0.06f, po.H * 0.44f),
                                new Vector2(po.W * 0.12f, po.H * 0.10f), "portrait_skin", skin).gameObject);
                    // 头
                    _portraitParts.Add(UiKit.Panel(_portraitRoot, "portrait-head", new Vector2(cx - po.W * 0.14f, po.H * 0.18f),
                                new Vector2(po.W * 0.28f, po.H * 0.30f), "portrait_skin", skin).gameObject);
                    // 头发
                    _portraitParts.Add(UiKit.Panel(_portraitRoot, "portrait-hair", new Vector2(cx - po.W * 0.15f, po.H * 0.15f),
                                new Vector2(po.W * 0.30f, po.H * 0.09f), "mode_bar_bg", new Color(0.25f, 0.23f, 0.20f)).gameObject);
                    _portraitParts.Add(UiKit.Label(_portraitRoot, "portrait-hint", Tables.T("portrait_hint", "（立绘占位）"), UiSkin.ThemePx("font_size_small", 15),
                                new Color(0.85f, 0.87f, 0.78f), new Vector2(0f, Mathf.Max(0f, visibleH - 24f)), new Vector2(po.W, 22f), TextAnchor.MiddleCenter).gameObject);
                }
            }
            // 18 卷轴收纳箱（固定场景容器；2026-12-28 拍板保留，规则不动）
            if (Tables.Layout.TryGetValue("v6_scrollbox", out var sbrow))
            {
                var sbtn = UiKit.Btn(_root, "v6-scrollbox", Tables.T("v6_scrollbox", "卷轴收纳箱"), UiSkin.ThemePx("font_size_base", 17),
                    new Vector2(sbrow.X, sbrow.Y), new Vector2(sbrow.W, sbrow.H), ToggleScrollbox,
                    "v6_scrollbox_bg", new Color(0.42f, 0.35f, 0.26f));
                UiKit.UseSprite(sbtn, "v6_scrollbox_sprite");
                UiKit.Caption(sbtn, 13);
            }

            if (Tables.Layout.TryGetValue("bubble", out var bub))
            {
                UiKit.Panel(_root, "bubble", new Vector2(bub.X, bub.Y), new Vector2(bub.W, bub.H), "bubble_bg", new Color(0.16f, 0.16f, 0.14f));
                _bubble = UiKit.Label(_root, "bubble-text", Tables.T("open_hint_bubble", "点右上角【开业】，开始今天的营业。"), UiSkin.ThemePx("font_size_small", 15),
                                      new Color(0.94f, 0.91f, 0.82f), new Vector2(bub.X + 12f, bub.Y + 10f), new Vector2(bub.W - 24f, bub.H - 20f));
            }

            // 10 状态卡（挂历）：三行压缩（第 N 天·周几 / 日期 / 距缴费）；现金挪到 11 钱箱
            if (Tables.Layout.TryGetValue("stat_card", out var c))
            {
                var cardImg = UiKit.Panel(_root, "stat-card", new Vector2(c.X, c.Y), new Vector2(c.W, c.H),
                                          "card_bg", new Color(0.9f, 0.86f, 0.76f), "prop_calendar");
                if (cardImg.sprite != null) cardImg.type = Image.Type.Simple;
                var fg = UiSkin.ThemeColor("card_fg", new Color(0.18f, 0.16f, 0.14f));
                _cardDay = UiKit.Label(_root, "card-day", "第 1 天 · 周一", 14, fg,
                            new Vector2(c.X + 36f, c.Y + 26f), new Vector2(c.W - 70f, 22f));
                _cardDate = UiKit.Label(_root, "card-date", "12月1日", 13, fg,
                            new Vector2(c.X + 36f, c.Y + 52f), new Vector2(c.W - 70f, 22f));
                _cardRent = UiKit.Label(_root, "card-rent", "距缴费还有 6 天", 13, fg,
                            new Vector2(c.X + 36f, c.Y + 78f), new Vector2(c.W - 70f, 22f));
                // 04 篇：单击日期行打开日程弹窗（透明按钮只覆盖日期/缴费两行）
                var dayBtn = UiKit.Btn(_root, "day-open", "", 1, new Vector2(c.X + 30f, c.Y + 50f),
                    new Vector2(c.W - 60f, 56f), OpenDayDialog, "card_bg", new Color(0, 0, 0, 0));
                dayBtn.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            }

            // 11 钱箱 / 现金牌（独立于状态卡）
            if (Tables.Layout.TryGetValue("money", out var mo))
            {
                var money = UiKit.Panel(_root, "money", new Vector2(mo.X, mo.Y), new Vector2(mo.W, mo.H),
                                        "money_bg", new Color(0.18f, 0.23f, 0.21f), "ui_card_wood_sprite");
                var mf = UiSkin.ThemeColor("money_fg", new Color(0.23f, 0.16f, 0.11f));
                UiKit.Label(money.transform, "money-label", Tables.T("v6_money_label", "现金"), 11, UiSkin.ThemeColor("ui_ink_soft", new Color(0.36f, 0.25f, 0.16f)),
                            new Vector2(14f, 6f), new Vector2(mo.W - 28f, 16f));
                _cardMoney = UiKit.Label(money.transform, "money-value", "0 μ", UiSkin.ThemePx("font_size_small", 15), mf,
                            new Vector2(14f, 22f), new Vector2(mo.W - 28f, 22f), TextAnchor.MiddleLeft);
                _cardMoney.fontStyle = FontStyle.Bold;
            }

            // 14 声望绿钮（65×65，点开显示势力声望）＋ 15 声望数显
            if (Tables.Layout.TryGetValue("repute", out var r))
            {
                var rbtn = UiKit.Btn(_root, "repute", Tables.T("repute_tab", "声望"), 15,
                            new Vector2(r.X, r.Y), new Vector2(r.W, r.H), OnReputeClick,
                            "v6_repute_bg", new Color(0.44f, 0.60f, 0.37f));
                if (UiKit.UseSprite(rbtn, "v6_repute_sprite")) UiKit.Caption(rbtn, 12);
            }
            if (Tables.Layout.TryGetValue("repute_num", out var rn))
            {
                var num = UiKit.Panel(_root, "repute-num", new Vector2(rn.X, rn.Y), new Vector2(rn.W, rn.H),
                                      "repute_num_bg", new Color(0.24f, 0.2f, 0.18f), "repute_num_sprite");
                _reputeNum = UiKit.Label(num.transform, "value", "0", 24,
                            UiSkin.ThemeColor("repute_num_fg", new Color(0.94f, 0.91f, 0.82f)),
                            Vector2.zero, new Vector2(rn.W, rn.H), TextAnchor.MiddleCenter);
                UiKit.Shadow(_reputeNum);
            }
        }

        /// <summary>v6 场景件：纯色块（或 *_sprite 底图）＋ 左上角文字占位。</summary>
        void ScenePiece(string layoutKey, string colorKey, Color fallback, string spriteKey, string textKey, string textFallback)
        {
            if (!Tables.Layout.TryGetValue(layoutKey, out var r)) return;
            var img = UiKit.Panel(_root, "v6-" + layoutKey, new Vector2(r.X, r.Y), new Vector2(r.W, r.H), colorKey, fallback, spriteKey);
            // 场景件统一「中心锚点 + 中心轴心」（2026-12-30 用户要求：不要左上锚点）；表里 x/y 仍是左上角坐标，换算成相对舞台中心的 anchoredPosition
            var rt = (RectTransform)img.transform;
            var st = UiSkin.Stage;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(r.X + r.W * 0.5f - st.x * 0.5f, -(r.Y + r.H * 0.5f - st.y * 0.5f));
            // 有底图时不再画占位字；Panel 已按 Sliced 处理（有 sprite border 就 9 宫格，没有就整图铺满）
            if (img.sprite == null)
                SceneLabel(img.transform, layoutKey, textKey, textFallback, new Vector2(8f, 6f), new Vector2(r.W - 16f, 22f));
        }

        /// <summary>场景件占位字（带描边；不改 raycast）。</summary>
        static Text SceneLabel(Transform parent, string name, string textKey, string fallback, Vector2 pos, Vector2 size)
        {
            var t = UiKit.Label(parent, name + "-label", Tables.T(textKey, fallback), 13,
                                new Color(0.90f, 0.87f, 0.78f, 0.95f), pos, size, TextAnchor.UpperLeft);
            UiKit.Shadow(t);
            return t;
        }

        void BuildZoneMap()
        {
            var sizes = new Dictionary<Zone, (int, int)>();
            foreach (var z in Zones.All)
                if (Tables.SceneOf(Zones.Key(z)) == Tables.SceneShop && Tables.Layout.TryGetValue(Zones.Key(z), out var r))
                    sizes[z] = (r.Cols, r.Rows);
            _map = new ZoneMap(_state, sizes);
        }

        /// <summary>当前场景声明了几个格子区（自测用：验"区域由场景声明"）。</summary>
        public int ShopZoneCount => Tables.LayoutOf(Tables.SceneShop).Count;

        /// <summary>屏幕控制台（照原型：控制台默认打开）——最近几行日志直接看得见。截图用可隐藏。</summary>
        public void HideConsoleForTest() { if (_console != null) _console.gameObject.SetActive(false); }
        void BuildConsole()
        {
            var c = _console = UiKit.Panel(_root, "console", new Vector2(24f, 900f), new Vector2(1000f, 160f),
                                           "bubble_bg", new Color(0.10f, 0.10f, 0.09f, 0.86f));
            _consoleText = UiKit.Label(_console.transform, "console-text", "", 14,
                                       new Color(0.85f, 0.87f, 0.78f), new Vector2(12f, 8f), new Vector2(976f, 144f));
            Application.logMessageReceived += OnLog;
        }

        Image _console; Text _consoleText;
        RectTransform _listView, _listContent;
        readonly List<GameObject> _listRows = new List<GameObject>();
        readonly List<string> _lines = new List<string>();

        void OnLog(string msg, string stack, LogType type)
        {
            if (msg.StartsWith("[自测]") || msg.StartsWith("[Tables]") || msg.StartsWith("[AppBootstrap]")) return;
            _lines.Add(msg);
            while (_lines.Count > 6) _lines.RemoveAt(0);
            if (_consoleText != null) _consoleText.text = string.Join("\n", _lines);
        }

        /// <summary>背包（容器）弹窗：双击容器物品打开，里面是 inner_grid 的内网格，可往里拖放（照原型）。</summary>
        void BuildBagLayer()
        {
            // 选框（照原型：虚线框 + 淡填充）
            _marquee = UiKit.Rect(_root, "marquee", Vector2.zero, Vector2.zero, new Vector2(0f, 1f));
            var mimg = _marquee.gameObject.AddComponent<Image>();
            mimg.color = new Color(0.73f, 0.57f, 0.20f, 0.16f);
            mimg.raycastTarget = false;
            _marquee.gameObject.SetActive(false);
            // 拖动层：独立 Canvas（overlay 内按 sortingOrder 压在最上面），被拖的那件挂这里
            var dl = new GameObject("drag-layer", typeof(RectTransform), typeof(Canvas));
            _dragLayer = (RectTransform)dl.transform;
            _dragLayer.SetParent(_root, false);
            _dragLayer.anchorMin = Vector2.zero; _dragLayer.anchorMax = Vector2.one;
            _dragLayer.offsetMin = Vector2.zero; _dragLayer.offsetMax = Vector2.zero;
            var dc = dl.GetComponent<Canvas>();
            dc.overrideSorting = true;
            dc.sortingOrder = 500;
        }

        // ---------- 容器窗口（多开 / 拖动 / 位置记忆） ----------

        public bool BagOpen => _wins.Count > 0;
        public int WindowCount => _wins.Count;
        public ItemInstance FocusContainer => _wins.Count > 0 ? _wins[_wins.Count - 1].Container : null;
        public ItemInstance OpenBagItem => FocusContainer;
        public int BagCells { get { var w = Focus; return w != null ? w.Cols * w.Rows : 0; } }
        public int BagItemCount { get { var w = Focus; return w != null ? CountIn(w.Container) : 0; } }
        BagWin Focus => _wins.Count > 0 ? _wins[_wins.Count - 1] : null;
        public bool IsWindowOpen(ItemInstance it) => it != null && _wins.Find(w => w.Container == it) != null;
        /// <summary>窗口位置（**位置记忆**，自测用）。</summary>
        public Vector2 WinPosOf(ItemInstance it)
        {
            var w = _wins.Find(x => x.Container == it);
            return w != null ? TopLeftOf(w.Rt) : (_winPos.TryGetValue(it != null ? it.Id : 0, out var p) ? p : Vector2.zero);
        }

        public int CountIn(ItemInstance container)
            => container == null ? 0 : _state.Items.FindAll(x => x.Zone == Zone.Bag && x.Parent == container.Id).Count;

        Vector2 TopLeftOf(RectTransform rt) => new Vector2(rt.anchoredPosition.x, -rt.anchoredPosition.y);

        /// <summary>
        /// 把窗口左上角（左上为原点、y 向下）限制在舞台内：窗口比舞台宽时允许左右挪，但标题栏必须留在屏幕里
        /// （以前拖飞出去就只能重开游戏，2026-12-19 本人反馈）。
        /// </summary>
        Vector2 ClampWinPos(Vector2 pos, float w, float h)
        {
            var stg = UiSkin.Stage;
            var minX = Mathf.Min(0f, stg.x - w);
            var maxX = Mathf.Max(0f, stg.x - w);
            var maxY = Mathf.Max(0f, stg.y - h);
            return new Vector2(Mathf.Clamp(pos.x, minX, maxX), Mathf.Clamp(pos.y, 0f, maxY));
        }

        void SetWinTopLeft(RectTransform rt, Vector2 pos) => rt.anchoredPosition = new Vector2(pos.x, -pos.y);

        /// <summary>
        /// **开关容器窗口**（本人 2026-12-07）：**已经开着就关掉**，没开就打开。返回"现在是否开着"。
        /// **连点只算一次**（`ToggleDebounce`，默认 0.35 秒）——双击＝一次开关，不会开了又关。
        /// </summary>
        public bool ToggleContainer(ItemInstance it)
        {
            if (it == null || it.Def == null || string.IsNullOrEmpty(it.Def.InnerGrid)) return false;
            if (ToggleDebounce > 0f && _lastToggleAt.TryGetValue(it.Id, out var t)
                && Time.unscaledTime - t < ToggleDebounce)
                return IsWindowOpen(it);                         // 连点的第二下被吃掉
            _lastToggleAt[it.Id] = Time.unscaledTime;
            var w = _wins.Find(x => x.Container == it);
            if (w != null) { CloseWindow(w); return false; }
            OpenContainer(it);
            return true;
        }

        /// <summary>连点去抖窗口（秒）；自测里设 0 便于连续断言。</summary>
        public float ToggleDebounce = 0.35f;
        readonly Dictionary<int, float> _lastToggleAt = new Dictionary<int, float>();

        /// <summary>清掉连点历史（自测／场景切换用，否则同一个容器的第一次也会被吃掉）。</summary>
        public void ResetToggleHistory() => _lastToggleAt.Clear();

        /// <summary>现在有没有"在场的东西"：选中／施加源／装备态（右键取消它的判据）。</summary>
        public bool HasActiveSelection => _source != null || _processTool != null || Selected.Count > 0 || EquippedCount > 0;

        /// <summary>
        /// **取消选中／取消装备**（本人 2026-12-07）：右键任意位置、或再点自己时走这条。
        /// 装备态一并解除（装备位＝1，解除哪个都是解除）。
        /// </summary>
        public void CancelSelection()
        {
            foreach (var it in _state.Items) if (it.Equipped) it.Equipped = false;
            _source = null;
            _processTool = null;
            _processOnce = false;
            Selected.Clear();
            Refresh();
        }

        /// <summary>**打开容器窗口**：已经开着就提到最上层（多开）；否则新建一个（按它自己的 `inner_grid`）。</summary>
        public bool OpenContainer(ItemInstance it)
        {
            if (it == null || it.Def == null || string.IsNullOrEmpty(it.Def.InnerGrid)) return false;
            var exist = _wins.Find(w => w.Container == it);
            if (exist != null) { RaiseWindow(exist); Refresh(); return true; }
            CreateWindow(it);
            Refresh();
            return true;
        }

        /// <summary>把窗口提到最前面的层级：_wins 顺序与画布兄弟顺序保持一致（后打开／后点击的在上面）。</summary>
        void RaiseWindow(BagWin w)
        {
            if (w?.Rt == null) return;
            var idx = _wins.IndexOf(w);
            if (idx >= 0 && idx != _wins.Count - 1) { _wins.RemoveAt(idx); _wins.Add(w); }
            w.Rt.SetAsLastSibling();
            TouchCtrlStack(CtrlPlaceKind.Container, w.Id);
        }

        /// <summary>点到哪个窗口（从最上面往下找，被上面的盖住的不算）就把它置顶。返回是否点中了窗口。</summary>
        public bool RaiseWindowAt(Vector2 screen)
        {
            for (var i = _wins.Count - 1; i >= 0; i--)
            {
                var w = _wins[i];
                if (w?.Rt == null) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(w.Rt, screen, null)) continue;
                if (i != _wins.Count - 1) RaiseWindow(w);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 点到容器窗或机械窗就把它置顶：按实际兄弟层级判断谁在上面（后打开／后点击的在上面）。
        /// 机械窗与容器窗共用这一套层级（2026-12-20 本人反馈：储藏区开着时魔锅弹窗在它下面）。
        /// </summary>
        public bool RaiseOverlayAt(Vector2 screen)
        {
            if (PopupUnder(screen)) return false;              // 配方选择／配方书／液体用量弹窗在最上：不许把背后的窗口提上来
            var machineOn = MachineWindowOpen && _machineWin != null;
            var machineHit = machineOn && RectTransformUtility.RectangleContainsScreenPoint(_machineWin, screen, null);
            BagWin hitWin = null;
            for (var i = _wins.Count - 1; i >= 0; i--)
            {
                var w = _wins[i];
                if (w?.Rt == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(w.Rt, screen, null)) { hitWin = w; break; }
            }
            if (!machineHit && hitWin == null) return false;
            if (machineHit && (hitWin == null || _machineWin.GetSiblingIndex() > hitWin.Rt.GetSiblingIndex()))
            {
                BringMachineWindowToFront();
                return true;
            }
            if (hitWin != null) { RaiseWindow(hitWin); return true; }
            return false;
        }

        /// <summary>某个容器窗现在是否在机械窗上面（自测用；机械窗没开时窗口都算在上面）。</summary>
        public bool IsWindowAboveMachine(ItemInstance container)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w?.Rt == null) return false;
            if (!MachineWindowOpen || _machineWin == null) return true;
            return w.Rt.GetSiblingIndex() > _machineWin.GetSiblingIndex();
        }

        /// <summary>这点上有没有压在机械窗上面的容器窗口（被盖住的机械窗不响应点击）。</summary>
        bool ContainerWindowAboveMachineAt(Vector2 screen)
        {
            if (!MachineWindowOpen || _machineWin == null) return false;
            var idx = _machineWin.GetSiblingIndex();
            foreach (var w in _wins)
                if (w?.Rt != null && w.Rt.GetSiblingIndex() > idx
                    && RectTransformUtility.RectangleContainsScreenPoint(w.Rt, screen, null)) return true;
            return false;
        }

        /// <summary>容器窗口内一点（以窗口左上为原点、y 向下）的屏幕坐标（自测模拟点击被遮挡的露出部分）。</summary>
        public Vector2 WindowPointScreen(ItemInstance container, float x, float y)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w?.Rt == null) return Vector2.zero;
            return RectTransformUtility.WorldToScreenPoint(null, w.Rt.TransformPoint(new Vector3(x, -y, 0f)));
        }

        /// <summary>画布坐标 → 屏幕坐标（自测模拟点击机械窗用）。</summary>
        public Vector2 OverlayCanvasToScreen(Vector2 canvasPt) => ScreenFromRootTopLeft(canvasPt);

        /// <summary>光标是否压在配方选择／配方书／液体用量这些浮层弹窗上（这些弹窗的点击交给 uGUI 按钮，不穿透）。</summary>
        public bool PopupUnder(Vector2 screen)
        {
            if (RecipePickerUnder(screen)) return true;
            if (_bookWin != null && _bookWin.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(_bookWin, screen, null)) return true;
            if (LiquidDialogOpen && _liquidDialog != null && _liquidDialog.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(_liquidDialog, screen, null)) return true;
            return false;
        }

        /// <summary>配方选择弹窗是否压在某个容器窗口上面（自测用）。</summary>
        public bool RecipePickerAboveWindow(ItemInstance container)
        {
            var w = _wins.Find(x => x.Container == container);
            return RecipePickerOpen && _recipeWin != null && w?.Rt != null
                && _recipeWin.GetSiblingIndex() > w.Rt.GetSiblingIndex();
        }

        /// <summary>配方选择弹窗中心的屏幕坐标（自测用）。</summary>
        public Vector2 RecipePickerCenterScreen()
        {
            if (_recipeWin == null) return Vector2.zero;
            return RectTransformUtility.WorldToScreenPoint(null, _recipeWin.TransformPoint(_recipeWin.rect.center));
        }

        void CreateWindow(ItemInstance it)
        {
            Tables.ParseSize(it.Def.InnerGrid, out var cols, out var rows);
            var mp = LayoutOr("bag_modal", 810f, 410f, 300f, 260f);
            // 窗口尺寸按**内容**算（格径 26）：宽 = 列*26+(列-1)*2 + 两侧留白 24；高 = 标题 42 + 行*26+(行-1)*2 + 底留白 12
            var gw = cols * BagCell + (cols - 1) * BagGap;
            var gh = rows * BagCell + (rows - 1) * BagGap;
            var w = Mathf.Max(mp.w, gw + 24f);
            var h = 42f + gh + 12f;
            var pos = _winPos.TryGetValue(it.Id, out var p) ? p : new Vector2(mp.x + _winSeq * 24f, mp.y + _winSeq * 24f);
            // v6 卷轴收纳箱：默认开在箱体上方（不盖住 16 账本架 / 21 机器）
            if (it.Def != null && it.Def.Id == DemoState.ScrollboxItemId && !_winPos.ContainsKey(it.Id)
                && Tables.Layout.TryGetValue("v6_scrollbox", out var sb))
                pos = new Vector2(sb.X, Mathf.Max(8f, sb.Y - h - 8f));
            pos = ClampWinPos(pos, w, h);                        // 旧存档／旧运行时记下的屏幕外位置，重开时拉回来
            _winPos[it.Id] = pos;
            _winSeq++;
            var frame = UiKit.Panel(_root, "bag-" + it.Id, pos, new Vector2(w, h),
                                    "panel_bg", new Color(0.91f, 0.86f, 0.76f), "panel_bg_sprite");
            var win = new BagWin { Container = it, Frame = frame, Rt = frame.rectTransform, Cols = cols, Rows = rows };
            var bar = UiKit.Panel(frame.transform, "titlebar", Vector2.zero, new Vector2(w, 36f),
                                  "mode_bar_bg", new Color(0.25f, 0.23f, 0.2f));
            win.TitleBar = bar.rectTransform;
            win.Title = UiKit.Label(bar.transform, "title",
                        WindowTitle(it, cols, rows),
                        UiSkin.ThemePx("font_size_small", 15), new Color(0.93f, 0.90f, 0.82f),
                        new Vector2(10f, 6f), new Vector2(w - 50f, 24f));
            UiKit.Btn(bar.transform, "close", Tables.T("panel_close", "×"), 18, new Vector2(w - 38f, 3f), new Vector2(32f, 30f),
                      () => CloseWindow(win), "mode_bar_bg", new Color(0.35f, 0.30f, 0.26f));
            win.Grid = UiKit.Rect(frame.transform, "grid", new Vector2(12f, 42f),
                                  new Vector2(cols * win.Cell + (cols - 1) * win.Gap, rows * win.Cell + (rows - 1) * win.Gap),
                                  new Vector2(0f, 1f));
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var cellImg = UiKit.Panel(win.Grid, "cell", new Vector2(c * (win.Cell + win.Gap), r * (win.Cell + win.Gap)),
                                new Vector2(win.Cell, win.Cell), "slot_bg", new Color(0.17f, 0.20f, 0.17f));
                    cellImg.raycastTarget = false;
                }
            if (_map != null) _map.SetBoxSize(it.Id, cols, rows);
            _wins.Add(win);
            win.Rt.SetAsLastSibling();
            TouchCtrlStack(CtrlPlaceKind.Container, win.Id);
        }

        public void CloseWindow(BagWin win)
        {
            if (win == null) return;
            _winPos[win.Id] = TopLeftOf(win.Rt);                 // **走之前把位置记下来**
            RemoveCtrlPlace(CtrlPlaceKind.Container, win.Id);  // 关掉窗口＝从最近窗口栈里移除（2026-12-20 本人定）
            if (_map != null) _map.SetBoxSize(win.Id, 0, 0);
            Object.Destroy(win.Frame.gameObject);
            _wins.Remove(win);
            Refresh();
        }

        /// <summary>窗口 id → 它装的是哪件容器（右键落在窗口空白处时用）。</summary>
        public ItemInstance ContainerOfWindow(int parentId)
        {
            var w = _wins.Find(x => x.Id == parentId);
            return w != null ? w.Container : null;
        }

        public void CloseContainer(ItemInstance it)
        {
            var w = it == null ? Focus : _wins.Find(x => x.Container == it);
            if (w != null) CloseWindow(w);
        }

        /// <summary>Esc／全局关掉：关最上面那个窗口。</summary>
        public void CloseContainer() { if (_trashOpen) { CloseTrash(); return; } var w = Focus; if (w != null) CloseWindow(w); }
        public void CloseAllContainer() { if (_trashOpen) CloseTrash(); while (_wins.Count > 0) CloseWindow(_wins[_wins.Count - 1]); }

        // ---------- 窗口拖动 ----------

        /// <summary>光标压在某窗口的标题栏（**不含 ✕ 那一小块**）就返回它。判定走**画布坐标**，不依赖窗口像素尺寸。</summary>
        BagWin TitleBarAtCanvas(Vector2 pt)
        {
            for (var i = _wins.Count - 1; i >= 0; i--)
            {
                var w = _wins[i];
                if (w.Rt == null) continue;
                var tl = TopLeftOf(w.Rt);
                var size = new Vector2(w.Rt.sizeDelta.x, w.Rt.sizeDelta.y);
                if (pt.x < tl.x || pt.x > tl.x + size.x) continue;
                if (pt.y < tl.y || pt.y > tl.y + 36f) continue;        // 标题栏高 36
                if (pt.x > tl.x + size.x - 44f) continue;              // 让开 ✕
                return w;
            }
            return null;
        }

        /// <summary>屏幕坐标 → _root 里"左上为原点、y 向下"的坐标（自测与拖动都用它）。</summary>
        public Vector2 RootPointOf(Vector2 screen) => RootTopLeftOf(screen);

        /// <summary>标题栏上一个画布坐标点（自测模拟"按住标题栏"用）。</summary>
        public Vector2 WindowTitleCanvasPoint(ItemInstance container)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w?.Rt == null) return Vector2.zero;
            var tl = TopLeftOf(w.Rt);
            return new Vector2(tl.x + 24f, tl.y + 18f);
        }

        public bool StartWindowDrag(Vector2 screen) => StartWindowDragAtCanvas(RootTopLeftOf(screen));
        public bool StartWindowDragAtCanvas(Vector2 canvasPt)
        {
            if (PopupUnder(ScreenFromRootTopLeft(canvasPt))) { _dragWin = null; return false; }
            _dragWin = TitleBarAtCanvas(canvasPt);
            if (_dragWin?.Rt != null && MachineWindowOpen && _machineWin != null
                && _machineWin.GetSiblingIndex() > _dragWin.Rt.GetSiblingIndex())
            {
                var mtl = TopLeftOf(_machineWin); var msz = _machineWin.sizeDelta;
                if (canvasPt.x >= mtl.x && canvasPt.x <= mtl.x + msz.x && canvasPt.y >= mtl.y && canvasPt.y <= mtl.y + msz.y)
                    _dragWin = null;                       // 机械窗盖在上面：不抢它下面的容器窗标题栏
            }
            if (_dragWin?.Rt != null) _dragWinStart = TopLeftOf(_dragWin.Rt);
            return _dragWin != null;
        }
        BagWin _dragWin;
        Vector2 _dragWinStart;

        /// <summary>拖动窗口：canvasDelta 是**从按下点算起**的位移（不是本帧增量），按起点＋位移重算并夹在舞台内。</summary>
        public void DragWindowBy(Vector2 canvasDelta)
        {
            if (_dragWin?.Rt == null) return;
            // 以前在这里 += 累计位移：输入每帧传的都是"当前－按下点"，于是每帧再叠一次 → 拖一下就飞出屏幕
            SetWinTopLeft(_dragWin.Rt, ClampWinPos(_dragWinStart + canvasDelta, _dragWin.Rt.sizeDelta.x, _dragWin.Rt.sizeDelta.y));
        }

        /// <summary>拖动窗口：按屏幕像素位移（真实输入走这条）。</summary>
        public void DragWindowTo(Vector2 screen, Vector2 screenDelta)
        {
            var k = _rootRt.rect.size.x / Mathf.Max(1f, Screen.width);
            // 屏幕 y 向上、画布"左上为原点"的 y 向下 → 这里取反（以前把屏幕位移直接当画布位移，上下是反的）
            DragWindowBy(new Vector2(screenDelta.x * k, -screenDelta.y * k));
        }

        public void EndWindowDrag()
        {
            if (_dragWin == null) return;
            _winPos[_dragWin.Id] = TopLeftOf(_dragWin.Rt);
            _dragWin = null;
        }

        /// <summary>标题栏上的一个屏幕点（自测模拟"按住标题栏拖"用）。</summary>
        public Vector2 WindowTitleScreen(ItemInstance container)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w?.TitleBar == null) return Vector2.zero;
            return RectTransformUtility.WorldToScreenPoint(null, w.TitleBar.TransformPoint(new Vector3(24f, -18f, 0f)));
        }

        /// <summary>容器类型的中文名（标题栏与飘字用）。</summary>
        public static string ContainerKindCn(Item def)
        {
            switch (def != null ? def.ContainerKind : null)
            {
                case "backpack": return "背包";
                case "storage": return "储藏区";
                case "magic_pouch": return "魔法口袋";
                default: return "容器";
            }
        }

        /// <summary>区域右键菜单之一：**整理物品**（面积从大到小、从左上角落位）。返回动了几件。</summary>
        public int TidyZone(Zone z)
        {
            var moved = _map.TidyInto(z);
            Refresh();
            Debug.Log($"[柜台] 整理 {Zones.Key(z)}：重排 {moved} 件");
            return moved;
        }

        /// <summary>整理**某件容器**的内部（区域菜单挂在容器窗口上时走这条）。</summary>
        public int TidyBox(ItemInstance container)
        {
            if (container == null) return 0;
            var moved = _map.TidyInto(Zone.Bag, container.Id);
            Refresh();
            Debug.Log($"[柜台] 整理 {container.Name}：重排 {moved} 件");
            return moved;
        }

        /// <summary>区域右键菜单之二：**全选**（选中该区全部物品）。返回选中件数。</summary>
        public int SelectAllIn(Zone z)
        {
            Selected.Clear();
            foreach (var it in _state.Items) if (it.Zone == z) Selected.Add(it);
            Refresh();
            return Selected.Count;
        }

        /// <summary>全选**某件容器**里的东西。</summary>
        public int SelectAllInBox(ItemInstance container)
        {
            Selected.Clear();
            if (container != null)
                foreach (var it in _state.Items)
                    if (it.Zone == Zone.Bag && it.Parent == container.Id) Selected.Add(it);
            Refresh();
            return Selected.Count;
        }

        /// <summary>
        /// **Ctrl＋左键：智能快捷移动**（02 篇《快捷移动规则》，分派表属于店铺场景）。
        /// 去处看"它现在在哪"；**只走合法的边**，放不下就弹回并给原因（不自动换下一站）。
        /// </summary>
        public bool CtrlMove(ItemInstance it)
        {
            if (it?.Def == null) return false;
            // 固定规则（不参与最近窗口栈，2026-12-20 本人确认保持）
            var isNpcGoods = it.Zone == Zone.Counter && (it.Origin == Zone.Npc || it.Tag == "买走");
            if (it.Zone == Zone.Npc) return MoveCtrlToZone(it, Zone.Counter);
            if (it.Zone == Zone.Counter) return MoveCtrlToZone(it, isNpcGoods ? Zone.Npc : Zone.Floor);
            if (it.Zone == Zone.Display || it.Zone == Zone.Signboard || it.Zone == Zone.Trash) return MoveCtrlToZone(it, Zone.Floor);
            if (it.Zone != Zone.Floor && it.Zone != Zone.Bag && it.Zone != Zone.Machine)
            {
                LastDropReason = "这里不支持快捷移动";
                return false;
            }

            // 剔除失效成员（容器／机器已经不在局里了）
            for (var i = _ctrlStack.Count - 1; i >= 0; i--)
            {
                var p = _ctrlStack[i];
                if (p.Kind == CtrlPlaceKind.Container)
                {
                    var c = _state.Items.Find(x => x.Id == p.ItemId);
                    if (c?.Def == null || !ItemRules.IsContainer(c.Def)) _ctrlStack.RemoveAt(i);
                }
                else if (p.Kind == CtrlPlaceKind.Machine)
                {
                    var m = _state.Items.Find(x => x.Id == p.ItemId);
                    if (m?.Def == null || !CraftEngine.IsMachine(m.Def)) _ctrlStack.RemoveAt(i);
                }
            }

            // 从栈顶往下找：跳过它现在所在的地方；先看"性质上收不收"（不收就跳过继续往下找），
            // 选中了但满了／没连片空格 → 留在原处提示，不自动换下一个候选。
            var targetKind = CtrlPlaceKind.Floor;
            var targetZone = Zone.Floor;
            var targetId = 0;
            ItemInstance targetMachine = null;
            string targetArea = null;
            var picked = false;
            foreach (var p in _ctrlStack)
            {
                if (p.Kind == CtrlPlaceKind.Floor)
                {
                    if (it.Zone == Zone.Floor) continue;
                    if (!_map.Allowed(it, Zone.Floor, 0)) continue;
                    targetKind = CtrlPlaceKind.Floor; targetZone = Zone.Floor; targetId = 0; targetMachine = null; picked = true; break;
                }
                if (p.Kind == CtrlPlaceKind.Counter)
                {
                    if (it.Zone == Zone.Counter) continue;
                    if (!_map.Allowed(it, Zone.Counter, 0)) continue;
                    targetKind = CtrlPlaceKind.Counter; targetZone = Zone.Counter; targetId = 0; targetMachine = null; picked = true; break;
                }
                if (p.Kind == CtrlPlaceKind.Container)
                {
                    var box = _state.Items.Find(x => x.Id == p.ItemId);
                    if (box?.Def == null || !ItemRules.IsContainer(box.Def)) continue;
                    if (box == it) continue;
                    if (it.Zone == Zone.Bag && it.Parent == box.Id) continue;
                    if (ItemRules.IsContainer(it.Def) && IsContainerInside(box, it)) continue;   // 容器不能放进自己的子孙里
                    if (!ItemRules.TryEnter(box.Def, it.Def, out _)) continue;
                    targetKind = CtrlPlaceKind.Container; targetZone = Zone.Bag; targetId = box.Id; targetMachine = null; picked = true; break;
                }
                if (p.Kind == CtrlPlaceKind.Machine)
                {
                    var mach = _state.Items.Find(x => x.Id == p.ItemId);
                    if (mach?.Def == null || !CraftEngine.IsMachine(mach.Def) || mach == it) continue;
                    if (it.Zone == Zone.Machine && it.MachineId == mach.Id) continue;
                    var area = CtrlMachineArea(mach, CraftEngine.MachineOf(_state, mach), it);
                    if (area == null) continue;                 // 这台机器收不了这种东西 → 跳过看后面的窗口
                    targetKind = CtrlPlaceKind.Machine; targetMachine = mach; targetArea = area; picked = true; break;
                }
            }
            if (!picked)
            {
                LastDropReason = "没有可以快捷移动的去处";
                Debug.Log("[柜台] " + LastDropReason);
                Refresh();
                return false;
            }

            if (targetKind == CtrlPlaceKind.Machine)
            {
                if (!CraftEngine.PlaceInto(_state, targetMachine, it, targetArea, 0, 0, out var mmsg))
                { LastDropReason = string.IsNullOrEmpty(mmsg) ? "放不进去" : mmsg; Debug.Log("[柜台] " + LastDropReason); Refresh(); return false; }
                LastDropReason = null;
                Refresh();
                return true;
            }
            if (targetKind == CtrlPlaceKind.Container)
            {
                var box = _state.Items.Find(x => x.Id == targetId);
                if (box == null) { LastDropReason = "目标容器已经不在了"; return false; }
                EnsureBoxSize(box);
                if (!_map.Allowed(it, Zone.Bag, targetId))
                { LastDropReason = ScrollboxDropReason(targetId, _map.LastReason ?? "这里放不下这件东西"); Debug.Log("[柜台] " + LastDropReason); Refresh(); return false; }
                if (!_map.FindSpotInBox(targetId, it, out var c, out var r))
                { LastDropReason = "那边没有连片空格放它"; Debug.Log("[柜台] " + LastDropReason); Refresh(); return false; }
                MoveItem(it, Zone.Bag, c, r, targetId);
                LastDropReason = null;
                Refresh();
                return true;
            }
            return MoveCtrlToZone(it, targetZone);
        }

        bool IsContainerInside(ItemInstance box, ItemInstance ancestor)
        {
            var cur = box; var guard = 0;
            while (cur != null && cur.Zone == Zone.Bag && cur.Parent != 0 && guard++ < 64)
            {
                if (cur.Parent == ancestor.Id) return true;
                cur = _state.Items.Find(x => x.Id == cur.Parent);
            }
            return false;
        }

        bool MoveCtrlToZone(ItemInstance it, Zone to)
        {
            if (to == it.Zone) { LastDropReason = "已经在那边了"; return false; }
            if (!_map.Allowed(it, to, 0))
            { LastDropReason = _map.LastReason ?? "这里不能放这件东西"; Debug.Log("[柜台] " + LastDropReason); Refresh(); return false; }
            if (!_map.FindSpot(to, it.Col, it.Row, it.W, it.H, it, out var c, out var r))
            { LastDropReason = "那边没有连片空格放它"; Debug.Log("[柜台] " + LastDropReason); Refresh(); return false; }
            MoveItem(it, to, c, r, 0);
            LastDropReason = null;
            Refresh();
            return true;
        }

        /// <summary>
        /// **Shift＋单击 ＝ 送到展示柜**（02 篇《快捷移动规则》的修饰键转移；本人 2026-12-12 要求恢复）。
        /// 与 Alt（固定去处）、Ctrl（按当前位置流转）并列的第三条快捷边；放不下就弹回并说明。
        /// </summary>
        public bool ShiftToDisplay(ItemInstance it)
        {
            if (it == null) return false;
            // 背包内网格里的东西不生效（与 Alt 一致：Alt 也走不到容器内网格）
            if (it.Zone == Zone.Bag)
            {
                LastDropReason = Tables.T("toast_shift_bag", "先把它从容器里取出来");
                ShowToast(LastDropReason);
                return false;
            }
            // **已在展示柜里 → 取出**：去处照 Alt 那条固定规则（`QuickMove`：非台面物品 → 交易柜台）
            if (it.Zone == Zone.Display)
            {
                var before = it.Zone;
                QuickMove(it);
                var moved = it.Zone != before;
                LastDropReason = moved ? null
                    : (string.IsNullOrEmpty(LastDropReason) ? Tables.T("toast_counter_full", "交易柜台没有地方放这个") : LastDropReason);
                if (!moved) ShowToast(LastDropReason);
                return moved;
            }
            if (!_map.Allowed(it, Zone.Display))
            {
                LastDropReason = _map.LastReason ?? Tables.T("toast_cant_display", "这件放不进展示柜");
                ShowToast(LastDropReason);
                Refresh();
                return false;
            }
            if (!_map.FindSpot(Zone.Display, it.Col, it.Row, it.W, it.H, it, out var c, out var r))
            {
                LastDropReason = Tables.T("toast_display_full", "展示柜放不下");
                ShowToast(LastDropReason);
                Refresh();
                return false;
            }
            MoveItem(it, Zone.Display, c, r);
            LastDropReason = null;
            Refresh();
            Debug.Log($"[柜台] Shift＋单击：{it.Name} → 展示柜 {c},{r}");
            return true;
        }

        /// <summary>按下/松开的即时反馈（描边）——让"按到了"马上看得见。</summary>
        readonly Dictionary<int, Color> _pressedTint = new Dictionary<int, Color>();

        public void SetPressed(ItemInstance it, bool pressed)
        {
            if (it == null) return;
            if (ItemRules.IsContainer(it.Def)) return;          // 容器：按下不闪边（单击＝开关，别干扰）
            if (!_itemViews.TryGetValue(it.Id, out var rt)) return;
            var img = rt.GetComponent<Image>();
            if (img == null) return;
            if (pressed)
            {
                if (!_pressedTint.ContainsKey(it.Id)) _pressedTint[it.Id] = img.color;
                img.color = Color.Lerp(img.color, Color.white, 0.35f);   // 只"提亮"一下，不抢 Outline（绿边/选中/装备都用 Outline）
            }
            else if (_pressedTint.TryGetValue(it.Id, out var c0))
            {
                img.color = c0;
                _pressedTint.Remove(it.Id);
            }
        }

        public bool PointerOverList(Vector2 screen)
            => _listView != null && RectTransformUtility.RectangleContainsScreenPoint(_listView, screen, null);

        /// <summary>清单里现在有几行（自测用）。</summary>
        public int ListRowCount => _listRows.Count;
        /// <summary>清单文本拼起来（自测查"来源条/加价行"在不在）。</summary>
        public string ListText
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                foreach (var go in _listRows)
                    foreach (var t in go.GetComponentsInChildren<Text>()) sb.Append(t.text).Append('|');
                return sb.ToString();
            }
        }

        public void SetSelected(List<ItemInstance> list)
        {
            Selected.Clear();
            if (list != null) Selected.AddRange(list);
            Refresh();
        }

        /// <summary>框选：给一个屏幕矩形，选中所有与它相交的物品；点一下（没框到）就是清空。</summary>
        public int SelectInRect(Vector2 a, Vector2 b)
        {
            Selected.Clear();
            foreach (var it in MarqueeHits(a, b)) Selected.Add(it);
            Refresh();
            return Selected.Count;
        }

        /// <summary>框选命中判定（**框选预览与"松手真选中"共用同一份判据**，08 篇规矩：一个说法）。</summary>
        List<ItemInstance> MarqueeHits(Vector2 a, Vector2 b)
        {
            var rect = new Rect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
            var hits = new List<ItemInstance>();
            foreach (var it in _state.Items)
            {
                var r = ScreenRectOf(it);
                if (r.width <= 0f || r.height <= 0f) continue;
                if (rect.Overlaps(r)) hits.Add(it);          // 相交即算
            }
            return hits;
        }

        /// <summary>物品在屏幕上的外接矩形（没画出来就返回 0 尺寸）。</summary>
        Rect ScreenRectOf(ItemInstance it)
        {
            if (!_itemViews.TryGetValue(it.Id, out var rt) || rt == null) return new Rect();
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var minX = float.MaxValue; var minY = float.MaxValue;
            var maxX = float.MinValue; var maxY = float.MinValue;
            foreach (var c in corners)
            {
                var sp = RectTransformUtility.WorldToScreenPoint(null, c);
                if (sp.x < minX) minX = sp.x;
                if (sp.y < minY) minY = sp.y;
                if (sp.x > maxX) maxX = sp.x;
                if (sp.y > maxY) maxY = sp.y;
            }
            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        public void MarqueeShow(Vector2 a, Vector2 b, bool show)
        {
            if (_marquee == null) return;
            _marquee.gameObject.SetActive(show);
            if (!show) { ClearMarqueeMarks(); return; }
            var rt = (RectTransform)_root;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, a, null, out var la)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, b, null, out var lb)) return;
            var size = rt.rect.size;
            var p1 = new Vector2(la.x + size.x * 0.5f, size.y * 0.5f - la.y);
            var p2 = new Vector2(lb.x + size.x * 0.5f, size.y * 0.5f - lb.y);
            var pos = new Vector2(Mathf.Min(p1.x, p2.x), Mathf.Min(p1.y, p2.y));
            _marquee.anchoredPosition = new Vector2(pos.x, -pos.y);
            _marquee.sizeDelta = new Vector2(Mathf.Abs(p1.x - p2.x), Mathf.Abs(p1.y - p2.y));
            UpdateMarqueeMarks(MarqueeHits(a, b));      // 框中的物品描黄色虚线 = "即将被选中"
        }

        // ---------- 框选预览的黄色虚线 ----------

        readonly List<GameObject> _marqueeMarks = new List<GameObject>();
        readonly List<int> _marqueeMarkIds = new List<int>();
        public int MarqueeMarkCount => _marqueeMarks.Count;

        void UpdateMarqueeMarks(List<ItemInstance> hits)
        {
            var same = hits.Count == _marqueeMarkIds.Count;
            if (same)
                for (var i = 0; i < hits.Count; i++)
                    if (hits[i].Id != _marqueeMarkIds[i]) { same = false; break; }
            if (same) return;                       // 集合没变就不重建（鼠标每动一下都重建会卡）

            ClearMarqueeMarks();
            foreach (var it in hits)
            {
                var r = ScreenRectOf(it);
                if (r.width <= 0f) continue;
                _marqueeMarkIds.Add(it.Id);
                var tl = RootTopLeftOf(new Vector2(r.xMin, r.yMax));      // 屏幕 y 向上 → 左上角
                var br = RootTopLeftOf(new Vector2(r.xMax, r.yMin));
                DrawDashedBorder(new Rect(tl.x, tl.y, br.x - tl.x, br.y - tl.y));
            }
        }

        void ClearMarqueeMarks()
        {
            foreach (var go in _marqueeMarks) if (go != null) Object.Destroy(go);
            _marqueeMarks.Clear();
            _marqueeMarkIds.Clear();
        }

        void DrawDashedBorder(Rect r)
        {
            const float dash = 6f, gap = 4f, th = 2f;
            var col = UiSkin.ThemeColor("marquee_ok", new Color(0.95f, 0.77f, 0.24f));
            for (var x = r.x; x < r.x + r.width; x += dash + gap)
            {
                var w = Mathf.Min(dash, r.x + r.width - x);
                AddMark(new Vector2(x, r.y), new Vector2(w, th), col);
                AddMark(new Vector2(x, r.y + r.height - th), new Vector2(w, th), col);
            }
            for (var y = r.y + dash + gap; y < r.y + r.height - (dash + gap); y += dash + gap)
            {
                var h = Mathf.Min(dash, r.y + r.height - y);
                AddMark(new Vector2(r.x, y), new Vector2(th, h), col);
                AddMark(new Vector2(r.x + r.width - th, y), new Vector2(th, h), col);
            }
        }

        void AddMark(Vector2 pos, Vector2 size, Color col)
        {
            var img = UiKit.Panel(_root, "mq-mark", pos, size, "marquee_ok", col);
            img.raycastTarget = false;
            _marqueeMarks.Add(img.gameObject);
        }

        /// <summary>屏幕点落在哪个**顶层**格子区（容器内部不算；它走窗口）。</summary>
        public Zone? ZoneAt(Vector2 screen)
        {
            if (_trashOpen && _trashGridRt != null && RectTransformUtility.RectangleContainsScreenPoint(_trashGridRt, screen, null))
                return Zone.Trash;
            if (_trashBtnRt != null && RectTransformUtility.RectangleContainsScreenPoint(_trashBtnRt, screen, null))
                return Zone.Trash;                       // 丢到按钮上＝丢进桶里（找不到具体格就用 FindSpot）
            // 招牌位与其它格子区一样参与命中（`Zones.All` 里已有；它现在就是一块 4×2 的普通区域）
            foreach (var z in Zones.All)
            {
                if (z == Zone.Trash) continue;           // 关着的垃圾桶不参与命中
                if (_zones.TryGetValue(z, out var rt) && RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null))
                    return z;
            }
            return null;
        }

        /// <summary>
        /// 落点目标：**先查容器窗口**（窗口在最上层），再查顶层区域。
        /// `parentId != 0` 表示落在"那件容器"的内网格里（02 篇多窗口）。
        /// </summary>
        public bool TargetAt(Vector2 screen, out Zone zone, out int parentId)
        {
            parentId = 0;
            for (var i = _wins.Count - 1; i >= 0; i--)
            {
                var w = _wins[i];
                if (RectTransformUtility.RectangleContainsScreenPoint(w.Rt, screen, null))
                { zone = Zone.Bag; parentId = w.Id; return true; }
            }
            if (_trashOpen && _trashWin != null && RectTransformUtility.RectangleContainsScreenPoint(_trashWin, screen, null))
            { zone = Zone.Trash; return true; }
            var z = ZoneAt(screen);
            if (z.HasValue) { zone = z.Value; return true; }
            zone = Zone.Floor;
            return false;
        }

        /// <summary>屏幕点落在某件容器的第几格。</summary>
        public bool CellAtBox(int parentId, Vector2 screen, out int col, out int row)
        {
            col = row = -1;
            var w = _wins.Find(x => x.Id == parentId);
            if (w?.Grid == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(w.Grid, screen, null, out var local)) return false;
            col = Mathf.FloorToInt(local.x / (w.Cell + w.Gap));
            row = Mathf.FloorToInt(-local.y / (w.Cell + w.Gap));
            return col >= 0 && row >= 0 && col < w.Cols && row < w.Rows;
        }

        /// <summary>某件容器窗口中心的屏幕坐标（自测模拟拖动用）。</summary>
        public Vector2 BoxCenterScreen(ItemInstance container)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w == null || w.Rt == null) return Vector2.zero;
            var local = new Vector3(w.Rt.rect.width * 0.5f, -w.Rt.rect.height * 0.5f, 0f);
            return RectTransformUtility.WorldToScreenPoint(null, w.Rt.TransformPoint(local));
        }

        /// <summary>某件容器窗口内第 (col,row) 格的屏幕坐标（自测点击指定格用）。</summary>
        public Vector2 BoxCellScreen(ItemInstance container, int col, int row)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w == null || w.Grid == null) return Vector2.zero;
            var local = new Vector3((col + 0.5f) * (w.Cell + w.Gap), -(row + 0.5f) * (w.Cell + w.Gap), 0f);
            return RectTransformUtility.WorldToScreenPoint(null, w.Grid.TransformPoint(local));
        }

        /// <summary>屏幕点落在该区的第几格。</summary>
        public bool CellAt(Zone z, Vector2 screen, out int col, out int row)
        {
            col = row = -1;
            if (!_zones.TryGetValue(z, out var rt) || !_zoneRows.TryGetValue(z, out var r)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local)) return false;
            var x = local.x;
            var y = -local.y;                       // rt 的 pivot 在左上：local.y 向上为正
            col = Mathf.FloorToInt(x / (GridCell + GridGap));
            row = Mathf.FloorToInt(y / (GridCell + GridGap));
            return col >= 0 && row >= 0 && col < r.Cols && row < r.Rows;
        }

        public ItemInstance ItemAt(Vector2 screen) => TopItemAt(screen, null);

        /// <summary>光标下最上层的物品：先按窗口层级（上→下）只找最上面那个窗口里的物品，窗口空白处不穿透到下层。</summary>
        ItemInstance TopItemAt(Vector2 screen, List<ItemInstance> exclude)
        {
            if (RecipePickerUnder(screen)) return null;                // 配方列表（容器式弹窗）盖住的区域不点到底下
            var machineOn = MachineWindowOpen && _machineWin != null;
            var machineIdx = machineOn ? _machineWin.GetSiblingIndex() : -1;
            var machineCovers = machineOn && RectTransformUtility.RectangleContainsScreenPoint(_machineWin, screen, null);
            for (var i = _wins.Count - 1; i >= 0; i--)
            {
                var w = _wins[i];
                if (w?.Rt == null) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(w.Rt, screen, null)) continue;
                if (machineCovers && machineIdx > w.Rt.GetSiblingIndex()) break;   // 机械窗盖在容器窗上面 → 按机械窗处理
                foreach (var it in _state.Items)
                {
                    if (it.Zone != Zone.Bag || it.Parent != w.Id) continue;
                    if (exclude != null && exclude.Contains(it)) continue;
                    if (!_itemViews.TryGetValue(it.Id, out var wrt) || wrt == null) continue;
                    if (RectTransformUtility.RectangleContainsScreenPoint(wrt, screen, null)) return it;
                }
                return null;
            }
            if (_trashOpen && _trashWin != null && RectTransformUtility.RectangleContainsScreenPoint(_trashWin, screen, null)
                && !(machineCovers && machineIdx > _trashWin.GetSiblingIndex()))
            {
                foreach (var it in _state.Items)
                {
                    if (it.Zone != Zone.Trash) continue;
                    if (exclude != null && exclude.Contains(it)) continue;
                    if (!_itemViews.TryGetValue(it.Id, out var trt) || trt == null) continue;
                    if (RectTransformUtility.RectangleContainsScreenPoint(trt, screen, null)) return it;
                }
                return null;
            }
            bool inMachine = MachineWindowContains(screen);
            foreach (var it in _state.Items)
            {
                if (it.Zone == Zone.Bag || it.Zone == Zone.Trash) continue;   // 窗口里的已按层级处理
                if (exclude != null && exclude.Contains(it)) continue;
                if (inMachine && it.Zone != Zone.Machine) continue;
                if (!inMachine && it.Zone == Zone.Machine) continue;
                if (!_itemViews.TryGetValue(it.Id, out var rt)) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null)) return it;
            }
            return null;
        }

        void MoveItem(ItemInstance it, Zone to, int col, int row, int parentId = 0)
        {
            var from = it.Zone;
            if (to == Zone.Counter && from != Zone.Counter) it.Origin = from;
            if (from == Zone.Counter && to != Zone.Counter)
            {
                // ⚠️ 这里**不能**打"买走"（本人 2026-12-10 修的 bug）：从台面搬回他的柜台
                // 只是"放回去"，跟买走无关；"买走"只在**结算卖出**那一条路上打，见 OnPrimary
                it.Origin = null;
            }
            it.Zone = to;
            it.Col = col;
            it.Row = row;
            it.Parent = to == Zone.Bag ? parentId : 0;      // 容器内：记住在哪件容器里
            if (to != Zone.Machine) { it.MachineId = 0; it.MachineArea = ""; }
        }

        /// <summary>Alt＋左键：不在台面上就送上台面；在台面上就按 origin 拿回。</summary>
        public void QuickMove(ItemInstance it)
        {
            if (it == null) return;
            if (it.Zone == Zone.Counter)
            {
                var back = it.Origin ?? Zone.Floor;
                if (_map.FindSpot(back, it.Col, it.Row, it.W, it.H, it, out var c, out var r)) MoveItem(it, back, c, r);
            }
            else
            {
                if (!_map.Allowed(it, Zone.Counter)) { ShowToast(Tables.T("toast_sold_cant_restage", "这件是他刚买走的，买不回来了")); Debug.Log("[柜台] 这件货不上台面（他刚买走的）"); return; }
                if (_map.FindSpot(Zone.Counter, 0, 0, it.W, it.H, it, out var c, out var r)) MoveItem(it, Zone.Counter, c, r);
                else Debug.Log("[柜台] 交易柜台没有地方放这个");
            }
            Refresh();
        }

        /// <summary>没拖动时按 Q／E：旋转所有选中的货（照原型）。形状（挖空）跟着一起转。</summary>
        public void RotateSelected()
        {
            foreach (var g in Selected) Rotate(g);
            if (Selected.Count > 0) Refresh();
        }

        /// <summary>顺时针转向：外接矩形与掏空形状一起转（02 篇《入格规则》）。</summary>
        public static void Rotate(ItemInstance it)
        {
            if (it == null) return;
            it.Shape = it.Shape.Rotated();
            it.W = it.Shape.W;
            it.H = it.Shape.H;
            it.Rotated = !it.Rotated;
        }

        public void BeginDrag(ItemInstance it)
        {
            if (it == null) return;
            Dragging = it;
            // 拖起"施加源"也算它"在场"：可作用的目标要立刻描绿边（本人 2026-12-07）
            if (_source == null && it.Def != null && Tables.HasUse(it.Def.Id, "enchant")) _source = it;
            Refresh();                     // 重画一次让绿边出现（视图要在下面重新取，所以放这里安全）
            _dragOffset.Clear();
            ClearGhosts();
            _dragStartCanvasTl.Clear();
            _dragStartMouse = ScreenToTopLeft(Input.mousePosition);

            var members = new List<ItemInstance>();
            if (Selected.Count > 1 && Selected.Contains(it))
            {
                foreach (var s in Selected) { _dragOffset[s.Id] = new Vector2Int(s.Col - it.Col, s.Row - it.Row); members.Add(s); }
            }
            else { _dragOffset[it.Id] = Vector2Int.zero; members.Add(it); }

            // **整组跟手**：每一件都拎起来；**原位留一个半透明剪影**（本人 2026-12-08）
            foreach (var m in members)
            {
                if (!_itemViews.TryGetValue(m.Id, out var rt) || rt == null) continue;
                // 位置一律**按它当前实际挂在哪**算（区域 or 容器窗口）——
                // 以前用 `_zones[Zone.Bag]`（主物品栏）算，容器窗口里的东西会被算到主物品栏，一拖就飞到左上角
                var canvasTl = RootTopLeftOf(WorldTopLeftOf(rt));
                MakeGhost(m, rt);
                _dragStartCanvasTl[m.Id] = canvasTl;
                rt.SetParent(_dragLayer != null ? (Transform)_dragLayer : _root, false);
                rt.SetAsLastSibling();
                rt.anchoredPosition = new Vector2(canvasTl.x, -canvasTl.y);
                var img = rt.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
                if (img != null) img.color = new Color(img.color.r, img.color.g, img.color.b, 0.8f);
            }
        }

        /// <summary>控件左上角的世界/屏幕坐标（屏幕 y 向上）。</summary>
        static Vector2 WorldTopLeftOf(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var minX = float.MaxValue; var maxY = float.MinValue;
            foreach (var c in corners)
            {
                var sp = RectTransformUtility.WorldToScreenPoint(null, c);
                if (sp.x < minX) minX = sp.x;
                if (sp.y > maxY) maxY = sp.y;
            }
            return new Vector2(minX, maxY);
        }

        /// <summary>拖动的"原位置剪影"：留在**它现在这个父节点**（区域或容器窗口）的原位，半透明、不挡鼠标。</summary>
        void MakeGhost(ItemInstance m, RectTransform srcRt)
        {
            var parent = srcRt.parent as RectTransform;
            if (parent == null) return;
            var img = UiKit.Panel(parent, "ghost-" + m.Id,
                                  new Vector2(srcRt.anchoredPosition.x, -srcRt.anchoredPosition.y),
                                  srcRt.sizeDelta, "item_bg", ItemTint(m.Def));
            var c = img.color; c.a = 0.22f; img.color = c;
            img.raycastTarget = false;
            _ghosts.Add(img.gameObject);
        }

        void ClearGhosts()
        {
            foreach (var go in _ghosts) if (go != null) Object.Destroy(go);
            _ghosts.Clear();
        }

        /// <summary>这次拖动带了几件（自测用）。</summary>
        public int DragMemberCount => _dragOffset.Count;
        /// <summary>剪影数量（自测用）。</summary>
        public int GhostCount => _ghosts.Count;

        Vector2 _grabOffset;      // 抓取点相对物品左上角的偏移（跟手的关键）

        readonly List<GameObject> _ghosts = new List<GameObject>();
        readonly Dictionary<int, Vector2> _dragStartCanvasTl = new Dictionary<int, Vector2>();
        Vector2 _dragStartMouse;

        /// <summary>屏幕坐标 → 画布左上角坐标系（x 右、y 下）。</summary>
        Vector2 ScreenToTopLeft(Vector2 screen)
        {
            var canvasRt = (RectTransform)_root;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out var local)) return Vector2.zero;
            return new Vector2(local.x + canvasRt.rect.width * 0.5f, canvasRt.rect.height * 0.5f - local.y);
        }

        public void DragTo(Vector2 screen)
        {
            if (Dragging == null) return;
            UpdateContainerHighlight(screen);
            DragByCanvas(ScreenToTopLeft(screen) - _dragStartMouse);
        }

        // ---------- 拖到容器上方：容器边缘绿框提示（本人 2026-12-08）----------

        ItemInstance _hlBox;
        Outline _hlOutline;

        // 垃圾桶的落点高亮（**红框**：拖到按钮／窗口上时描，和容器的绿框同一套，本人 2026-12-11）
        Outline _trashHl;
        int _trashHlTarget;          // 0 没有；1 按钮；2 窗口

        /// <summary>现在有没有"会放进这个容器"的绿框提示（自测用）。</summary>
        public bool ContainerHighlightOn => _hlOutline != null;
        /// <summary>某件物品这次拖动记录的画布起点（自测用来验证"从容器窗口里拖出来不会飞到左上角"）。</summary>
        public Vector2 DragStartCanvasTlOf(int id)
            => _dragStartCanvasTl.TryGetValue(id, out var v) ? v : new Vector2(-1f, -1f);

        /// <summary>光标压在容器上、且这件东西放得进去 → 容器边缘描绿框。</summary>
        void UpdateContainerHighlight(Vector2 screen)
        {
            var members = new List<ItemInstance>();
            foreach (var kv in _dragOffset)
            {
                var m = _state.Items.Find(x => x.Id == kv.Key);
                if (m != null) members.Add(m);
            }
            var first = members.Count > 0 ? members[0] : null;

            // **垃圾桶优先**：窗口在最上层，按钮在场景层——拖到哪个上面，就给哪个描红框
            var trashTarget = 0;
            if (first != null)
            {
                if (_trashOpen && _trashWin != null && RectTransformUtility.RectangleContainsScreenPoint(_trashWin, screen, null))
                    trashTarget = 2;
                else if (_trashBtnRt != null && RectTransformUtility.RectangleContainsScreenPoint(_trashBtnRt, screen, null))
                    trashTarget = 1;
            }
            var trashOk = trashTarget > 0 && first != null && TrashAccepts(first);
            if (trashTarget != _trashHlTarget || trashOk != (_trashHl != null))
            {
                if (_trashHl != null) { Object.Destroy(_trashHl); _trashHl = null; }
                _trashHlTarget = trashTarget;
                if (trashOk)
                {
                    var go = trashTarget == 2 ? _trashWin.gameObject : _trashBtnRt.gameObject;
                    _trashHl = go.AddComponent<Outline>();
                    _trashHl.effectColor = UiSkin.ThemeColor("target_discard", new Color(0.88f, 0.30f, 0.22f));
                    _trashHl.effectDistance = new Vector2(4f, 4f);
                }
            }

            var box = trashTarget > 0 ? null : ContainerUnder(screen, first);
            var ok = box != null && members.Count > 0 && CanDropIntoContainer(box, members[0]);
            if (box == _hlBox && ok == (_hlOutline != null)) return;

            if (_hlOutline != null) { Object.Destroy(_hlOutline); _hlOutline = null; }
            _hlBox = box;
            if (!ok) return;
            if (_itemViews.TryGetValue(box.Id, out var rt) && rt != null)
            {
                _hlOutline = rt.gameObject.AddComponent<Outline>();
                _hlOutline.effectColor = UiSkin.ThemeColor("target_ok", new Color(0.49f, 0.85f, 0.34f));
                _hlOutline.effectDistance = new Vector2(4f, 4f);
            }
        }

        /// <summary>这件东西现在放得进这个容器吗（类型 ＋ 有没有空格）。</summary>
        public bool CanDropIntoContainer(ItemInstance box, ItemInstance item)
        {
            if (box?.Def == null || item?.Def == null) return false;
            if (!ItemRules.TryEnter(box.Def, item.Def, out _)) return false;
            EnsureBoxSize(box);
            return _map.FindSpotInBox(box.Id, item, out _, out _);
        }

        void ClearContainerHighlight()
        {
            if (_hlOutline != null) { Object.Destroy(_hlOutline); _hlOutline = null; }
            _hlBox = null;
            if (_trashHl != null) { Object.Destroy(_trashHl); _trashHl = null; }
            _trashHlTarget = 0;
        }

        /// <summary>现在有没有"会丢进垃圾桶"的红框提示（自测用）。</summary>
        public bool TrashHighlightOn => _trashHl != null;

        /// <summary>这件东西现在放得进垃圾桶吗（形状 ＋ 有没有连片空格）。</summary>
        public bool TrashAccepts(ItemInstance item)
        {
            if (item == null) return false;
            return _map.FindSpot(Zone.Trash, 0, 0, item.W, item.H, item, out _, out _);
        }

        /// <summary>按**画布位移**整组移动（真实输入走 DragTo；截图与自测走这条，不受真实鼠标位置影响）。</summary>
        public void DragByCanvas(Vector2 delta)
        {
            if (Dragging == null) return;
            foreach (var kv in _dragOffset)                       // **整组一起跟手**（本人 2026-12-08）
            {
                if (!_dragStartCanvasTl.TryGetValue(kv.Key, out var start)) continue;
                if (!_itemViews.TryGetValue(kv.Key, out var rt) || rt == null) continue;
                rt.anchoredPosition = new Vector2(start.x + delta.x, -(start.y + delta.y));
            }
        }

        public void RotateDragged()
        {
            if (Dragging == null) return;
            var group = (Selected.Count > 1 && Selected.Contains(Dragging)) ? Selected : new List<ItemInstance> { Dragging };
            foreach (var g in group) Rotate(g);              // 外接矩形与掏空形状一起转（原来这里把 Dragging 转了两次）
            if (_itemViews.TryGetValue(Dragging.Id, out var rt))
            {
                float cp = GridCell, gap = GridGap;
                if (Dragging.Zone == Zone.Bag)
                {
                    var w = _wins.Find(x => x.Id == Dragging.Parent);
                    if (w != null) { cp = w.Cell; gap = w.Gap; }
                }
                rt.sizeDelta = new Vector2(Dragging.Shape.W * cp + (Dragging.Shape.W - 1) * gap,
                                           Dragging.Shape.H * cp + (Dragging.Shape.H - 1) * gap);
            }
        }

        /// <summary>放手：落在允许的区、且放得下 → 落格；否则找就近空格；再不行就弹回原处。</summary>
        List<(ItemInstance it, int col, int row)> _lastPlan;
        string _planWhy = "";

        /// <summary>按"锚点 + 相对偏移"试着给整组排位；成功返回 true 并把结果放 _lastPlan。</summary>
        bool TryPlan(Zone to, int parentId, ref int anchorC, ref int anchorR, List<ItemInstance> members, List<int> groupIds,
                     ItemInstance anchor)
        {
            _lastPlan = new List<(ItemInstance it, int col, int row)>();
            _planWhy = "";
            var baseIt = anchor;
            if (baseIt == null || !_dragOffset.ContainsKey(baseIt.Id)) return false;
            var bOff = _dragOffset[baseIt.Id];
            foreach (var m in members)
            {
                var off = _dragOffset[m.Id];
                var tc = anchorC + (off.x - bOff.x);
                var tr = anchorR + (off.y - bOff.y);
                if (!_map.CanPlaceIgnoring(to, tc, tr, m, groupIds, parentId))
                { _planWhy = m.Name + " 落点被别的货占了"; return false; }
                foreach (var q in _lastPlan)
                    if (m.Shape.Hits(q.it.Shape, q.col - tc, q.row - tr))
                    { _planWhy = m.Name + " 与组内 " + q.it.Name + " 重叠"; return false; }
                _lastPlan.Add((m, tc, tr));
            }
            return true;
        }

        public void DropAt(Vector2 screen)
        {
            var it = Dragging;
            Dragging = null;
            if (it == null) return;
            LastDropReason = null;

            // 本次带着的那一组（注意别和下面整组落位用的 members 重名）
            var dragMembers = new List<ItemInstance>();
            foreach (var kv in _dragOffset)
            {
                var dm = _state.Items.Find(x => x.Id == kv.Key);
                if (dm != null) dragMembers.Add(dm);
            }
            if (dragMembers.Count == 0) dragMembers.Add(it);
            if (TryMachineDropPre(screen, it, dragMembers)) { FinishDrop(); return; }
            var target = ItemUnder(screen, dragMembers);      // 光标下压着的那一件（排除被拖的）

            // 招牌位：**只收收购招牌、同款只挂一块**（落位本身仍走下面的通用格子占位，本人 2026-12-12 定）
            var dropZone = ZoneAt(screen);
            if (dropZone == Zone.Signboard)
            {
                var dupWhy = SignboardDuplicateReason(it);
                if (dupWhy != null) { ShowToast(LastDropReason = dupWhy); FinishDrop(); return; }
                if (it.Def == null || it.Def.Kind != "signboard")
                {
                    ShowToast(LastDropReason = Tables.T("toast_sign_only", "招牌位只挂收购招牌"));
                    FinishDrop();
                    return;
                }
            }

            // ① **拖到容器上松手＝放进那件容器**（本人 2026-12-08；支持批量，放不下的留在原处）
            if (target != null && ItemRules.IsContainer(target.Def))
            {
                EnsureBoxSize(target);
                var okN = 0; string firstWhy = null;
                foreach (var m in dragMembers)
                {
                    if (!ItemRules.TryEnter(target.Def, m.Def, out var why)) { if (firstWhy == null) firstWhy = why; continue; }
                    if (!_map.FindSpotInBox(target.Id, m, out var bc, out var br))
                    { if (firstWhy == null) firstWhy = Tables.T("toast_container_full", "这件容器已经放满了"); continue; }
                    MoveItem(m, Zone.Bag, bc, br, target.Id);
                    okN++;
                }
                if (okN > 0)
                    ShowToast(Tables.T("toast_put_in", "放进了") + " " + target.Name + (okN > 1 ? " ×" + okN : ""));
                else if (firstWhy != null) ShowToast(LastDropReason = firstWhy);
                FinishDrop();
                return;
            }

            // ② **物品间交互：拖 A 到 B 与拖 B 到 A 都算**（本人 2026-12-08；整组可以一次施加）
            //    招牌位上压着另一块招牌时也走通用格子逻辑（换位置），别当成"落在物品上没作用"
            if (target != null && dropZone != Zone.Signboard)
            {
                var applied = 0;
                if (ItemRules.EnchantFor(target.Def, dragMembers[0].Def) != null)      // 目标是施加源
                    applied = ApplyBatch(target, dragMembers);
                else if (ItemRules.EnchantFor(dragMembers[0].Def, target.Def) != null) // 被拖的是施加源
                    applied = ApplyBatch(dragMembers[0], new List<ItemInstance> { target });

                if (applied > 0) { FinishDrop(); return; }

                // **落在另一件物品上但作用不了／放不进 → 回原位**（本人 2026-12-08）
                // 拖动期间不动 Zone/Col/Row，所以 FinishDrop 的重画就是"弹回原处"
                if (string.IsNullOrEmpty(LastDropReason))
                    LastDropReason = Tables.T("toast_no_effect", "落在这里没有作用");
                ShowToast(LastDropReason);
                FinishDrop();
                return;
            }

            if (!TargetAt(screen, out var to, out var pid)) { FinishDrop(); return; }
            if (_map.Allowed(it, to, pid))
            {
                // **同款只挂一块**（05 篇《招牌摆放规则》）：容量拦不住同款，这里单独判（本人 2026-12-12 定）
                if (to == Zone.Signboard)
                {
                    var dupWhy = SignboardDuplicateReason(it);
                    if (dupWhy != null) { ShowToast(LastDropReason = dupWhy); FinishDrop(); return; }
                }
                int c, r;
                var okCell = to == Zone.Bag ? CellAtBox(pid, screen, out c, out r) : CellAt(to, screen, out c, out r);
                if (!okCell)
                {
                    var found = to == Zone.Bag ? _map.FindSpotInBox(pid, it, out c, out r)
                                               : _map.FindSpot(to, 0, 0, it.W, it.H, it, out c, out r);
                    if (!found) { _dragOffset.Clear(); Refresh(); return; }
                }
                // 整组：先按"落点 + 相对偏移"试；不成就在目标区里扫一个能整体放下的位置
                var groupIds = new List<int>(_dragOffset.Keys);
                var members = new List<ItemInstance>();
                foreach (var kv in _dragOffset)
                {
                    var m = _state.Items.Find(x => x.Id == kv.Key);
                    if (m != null) members.Add(m);
                }
                // 整批每一件都要过落点规则（不能只看被拖的那一件）
                foreach (var m in members)
                {
                    if (!_map.Allowed(m, to, pid))
                    {
                        LastDropReason = ScrollboxDropReason(to == Zone.Bag ? pid : 0,
                            _map.LastReason ?? Tables.T("toast_region_not_allowed", "这里放不下这个东西"));
                        ShowToast(LastDropReason);
                        FinishDrop();
                        return;
                    }
                }
                List<(ItemInstance it, int col, int row)> plan = null;
                int anchorC = c, anchorR = r;
                if (TryPlan(to, pid, ref anchorC, ref anchorR, members, groupIds, it)) plan = _lastPlan;
                var (gcols, grows) = to == Zone.Bag ? _map.BoxSize(pid) : _map.Size(to);
                if (plan == null && gcols > 0)
                {
                    var best = int.MaxValue;
                    for (var rr = 0; rr < grows; rr++)
                    for (var cc = 0; cc < gcols; cc++)
                    {
                        var ac = cc; var ar = rr;
                        if (!TryPlan(to, pid, ref ac, ref ar, members, groupIds, it)) continue;
                        var d = (cc - c) * (cc - c) + (rr - r) * (rr - r);
                        if (d >= best) continue;
                        best = d; plan = new List<(ItemInstance it, int col, int row)>(_lastPlan);
                    }
                }
                if (plan != null)
                    foreach (var p in plan) MoveItem(p.it, to, p.col, p.row, pid);
                else
                {
                    LastDropReason = _planWhy;      // 整组没放下 → 把原因留给界面飘字
                    Debug.Log($"[柜台] 这组放不下（{_planWhy}）→ 整组弹回。落点 {c},{r} · 组内 {_dragOffset.Count} 件");
                }
            }
            else
            {
                LastDropReason = ScrollboxDropReason(to == Zone.Bag ? pid : 0, _map.LastReason);   // 容器类型不匹配／魔法物品只能进魔法口袋…… 照规则飘字
                if (!string.IsNullOrEmpty(LastDropReason)) Debug.Log("[柜台] " + LastDropReason);
            }
            FinishDrop();
        }

        /// <summary>一次拖动落定后的收尾：清剪影、清拖动、退出选中、重画（本人 2026-12-08）。</summary>
        void FinishDrop()
        {
            ClearContainerHighlight();
            ClearGhosts();
            _dragOffset.Clear();
            Selected.Clear();
            if (_source != null && !_source.Equipped) _source = null;
            Refresh();
        }

        /// <summary>光标下压着的那一件（排除正在拖的这一组）。</summary>
        public ItemInstance ItemUnder(Vector2 screen, List<ItemInstance> exclude)
            => TopItemAt(screen, exclude);

        /// <summary>把 <paramref name="src"/> 批量施加到一组对象上（一次拖动/一次框选里用）。</summary>
        int ApplyBatch(ItemInstance src, List<ItemInstance> targets)
        {
            if (src?.Def == null || targets == null) return 0;
            if (!Tables.HasUse(src.Def.Id, "enchant"))
            { ShowToast(LastDropReason = "这件物品不能作为附魔源"); return 0; }
            var n = 0; string firstWhy = null; string detail = null;
            foreach (var t in targets)
            {
                if (t == null || t == src) continue;
                var e = ItemRules.EnchantFor(src.Def, t.Def);
                if (e == null) { if (firstWhy == null) firstWhy = Tables.T("toast_enchant_bad", "这个只能附在武器或护甲上"); continue; }
                if (t.Enchanted) { if (firstWhy == null) firstWhy = Tables.T("toast_enchant_dup", "这件已经附过魔了"); continue; }
                if (!ItemRules.HasChargeFor(src, e)) { if (firstWhy == null) firstWhy = Tables.T("toast_shell", "空壳（要先充能才能再附魔）"); break; }
                ItemRules.SpendCharge(src, e);
                var what = ItemRules.ApplyEffect(e, t);
                t.Enchanted = true;
                if (detail == null) detail = $"{src.Name} → {t.Name}：{what}";
                n++;
            }
            if (n == 1) ShowToast(detail);
            else if (n > 1) ShowToast($"{src.Name} → {n} 件（各按配置扣容量）");
            else if (firstWhy != null) ShowToast(LastDropReason = firstWhy);
            return n;
        }

        static Color Ink() => UiSkin.ThemeColor("panel_fg", new Color(0.18f, 0.16f, 0.14f));

        static string ZoneKey(Zone z)
        {
            switch (z)
            {
                case Zone.Npc: return "npc";
                case Zone.Counter: return "counter";
                case Zone.Floor: return "floor";
                case Zone.Bag: return "bag";
                case Zone.Trash: return "trash";
                case Zone.Signboard: return "signboard";
                case Zone.Machine: return "machine";
                default: return "display";
            }
        }


        // ------------------------------------------------------------------ 垃圾桶（02 篇《垃圾桶规则》）
        /// <summary>
        /// **垃圾桶＝8 × 8 的容器窗口 ＋ 左下角一个按钮**（本人 2026-12-11）：
        /// 单击按钮开／关窗口；**拖进按钮或窗口＝与放进背包同一套**（形状占格、连片空格由 ZoneMap 判）；
        /// 桶里的东西仍记在 `Zone.Trash`，**过夜清空**走 `DemoState.ClearTrash()`。
        /// </summary>
        void BuildTrash()
        {
            if (Tables.Layout.TryGetValue("trash_btn", out var tb))
            {
                var btn = UiKit.Btn(_root, "trash-btn", Tables.T("trash_btn", "垃圾桶"),
                                    UiSkin.ThemePx("font_size_base", 17),
                                    new Vector2(tb.X, tb.Y), new Vector2(tb.W, tb.H), ToggleTrash,
                                    "mode_bar_bg", new Color(0.30f, 0.27f, 0.23f));
                if (UiKit.UseSprite(btn, "prop_trash")) UiKit.Caption(btn, 13);
                _trashBtnRt = btn.transform as RectTransform;
                _trashDot = UiKit.Panel(_trashBtnRt, "dot", new Vector2(tb.W - 18f, 6f), new Vector2(12f, 12f),
                                        "trash_dot", new Color(0.85f, 0.28f, 0.20f));
                _trashDot.gameObject.SetActive(false);
            }

            if (!Tables.Layout.TryGetValue("trash_win", out var tw)) return;
            if (!Tables.Layout.TryGetValue("trash", out var row)) return;

            var win = UiKit.Panel(_root, "trash-win", new Vector2(tw.X, tw.Y), new Vector2(tw.W, tw.H),
                                  "menu_bg", new Color(0.09f, 0.09f, 0.08f, 0.96f));
            _trashWin = win.rectTransform;

            var bar = UiKit.Panel(_trashWin, "titlebar", Vector2.zero, new Vector2(tw.W, 36f),
                                  "mode_bar_bg", new Color(0.25f, 0.23f, 0.20f));
            _trashTitleBar = bar.rectTransform;
            _trashTitle = UiKit.Label(bar.transform, "title", TrashTitle(), UiSkin.ThemePx("font_size_small", 15),
                                      new Color(0.93f, 0.90f, 0.82f), new Vector2(10f, 6f), new Vector2(tw.W - 50f, 24f));
            UiKit.Btn(bar.transform, "close", Tables.T("panel_close", "×"), 18,
                      new Vector2(tw.W - 38f, 3f), new Vector2(32f, 30f), CloseTrash,
                      "mode_bar_bg", new Color(0.35f, 0.30f, 0.26f));

            _trashGridRt = UiKit.Rect(_trashWin, "zone-trash", new Vector2(12f, 42f),
                                      new Vector2(row.W, row.H), new Vector2(0f, 1f));
            BuildCells(_trashGridRt, Zone.Trash, row);
            _zones[Zone.Trash] = _trashGridRt;
            _zoneRows[Zone.Trash] = row;

            _trashWin.gameObject.SetActive(false);
        }

        string TrashTitle()
        {
            var total = _zoneRows.TryGetValue(Zone.Trash, out var r) ? r.Cols * r.Rows : 64;
            return Tables.T("trash_title", "垃圾桶") + "（8 × 8） " + TrashCount + "/" + total;
        }

        public bool TrashOpen => _trashOpen;

        /// <summary>垃圾桶窗口的左上角位置（自测「可拖动」用）。</summary>
        public Vector2 TrashWindowPos => _trashWin != null ? _trashWin.anchoredPosition : Vector2.zero;

        /// <summary>自测用：窗口里画了几个格子（8 × 8 ＝ 64）。</summary>
        public int TrashGridCells
        {
            get
            {
                if (_trashGridRt == null || _trashGridRt.childCount == 0) return 0;
                return _trashGridRt.GetChild(0).childCount;
            }
        }

        public void ToggleTrash()
        {
            if (_trashWin == null) return;
            _trashOpen = !_trashOpen;
            _trashWin.gameObject.SetActive(_trashOpen);
            Refresh();
            Debug.Log("[柜台] 垃圾桶" + (_trashOpen ? "打开" : "关闭") + "：" + TrashCount + " 件");
        }

        public void CloseTrash()
        {
            if (!_trashOpen) return;
            _trashOpen = false;
            if (_trashWin != null) _trashWin.gameObject.SetActive(false);
            Refresh();
        }

        // ------------------------------------------------------------------ v6 场景件交互（卷轴收纳箱 / 机器 / 声望）
        /// <summary>卷轴收纳箱：固定场景容器（8×6=48，只收 document，不收 recipe_book）——单击开/关窗口。</summary>
        public void ToggleScrollbox()
        {
            var box = _state.EnsureScrollbox();
            if (box != null) ToggleContainer(box);
        }

        /// <summary>卷轴收纳箱窗口现在是否开着（自测用）。</summary>
        public bool ScrollboxOpen => _wins.Exists(w => w.Container != null && w.Container.Def != null
                                                      && w.Container.Def.Id == DemoState.ScrollboxItemId);

        /// <summary>声望绿钮：没有声望页时先飘字显示各势力当前声望（08 篇“先只显示 tooltip”）。</summary>
        void OnReputeClick()
        {
            var parts = new List<string>();
            foreach (var kv in Tables.Factions)
            {
                var v = _state.FactionOf(kv.Key);
                if (Mathf.Abs(v) < 0.01f) continue;
                parts.Add((kv.Value != null ? kv.Value.Name : kv.Key.ToString()) + " " + v.ToString("0.#"));
            }
            ShowToast(parts.Count == 0 ? Tables.T("v6_repute_empty", "还没有势力声望")
                                       : Tables.T("v6_repute_tip", "势力声望：") + string.Join(" · ", parts));
        }

        /// <summary>容器窗标题：卷轴收纳箱用专门口径（空箱 / N/48），其余沿用原格式。</summary>
        string WindowTitle(ItemInstance it, int cols, int rows)
        {
            if (it != null && it.Def != null && it.Def.Id == DemoState.ScrollboxItemId)
            {
                var n = CountIn(it);
                return n <= 0 ? Tables.T("v6_scrollbox_title_empty", "卷轴收纳箱（空）")
                              : F("v6_scrollbox_title", "卷轴收纳箱 · {0}/{1}", n, cols * rows);
            }
            return $"{it.Name}（{ContainerKindCn(it.Def)}） {CountIn(it)}/{cols * rows}";
        }

        /// <summary>往卷轴收纳箱里放错东西时的飘字（只收卷轴/文书）。</summary>
        string ScrollboxDropReason(int parentId, string reason)
        {
            if (parentId == 0) return reason;
            var box = _state.Items.Find(x => x.Id == parentId);
            if (box != null && box.Def != null && box.Def.Id == DemoState.ScrollboxItemId)
                return Tables.T("v6_scrollbox_reject", "这个箱子只收卷轴/文书");
            return reason;
        }

        /// <summary>按钮中心（自测模拟"单击按钮"用）。</summary>
        public Vector2 TrashButtonScreen()
        {
            if (_trashBtnRt == null) return Vector2.zero;
            var r = _trashBtnRt.rect;
            return RectTransformUtility.WorldToScreenPoint(null,
                _trashBtnRt.TransformPoint(new Vector3(r.width * 0.5f, -r.height * 0.5f, 0f)));
        }

        /// <summary>窗口标题栏上的一个屏幕点（自测模拟"拖窗口"用）。</summary>
        public Vector2 TrashTitleScreen()
        {
            if (_trashTitleBar == null) return Vector2.zero;
            return RectTransformUtility.WorldToScreenPoint(null,
                _trashTitleBar.TransformPoint(new Vector3(24f, -18f, 0f)));
        }

        /// <summary>按住垃圾桶窗口的标题栏（窗口可拖动，02 篇）。</summary>
        public bool StartTrashDrag(Vector2 screen)
        {
            if (!_trashOpen || _trashTitleBar == null || _trashWin == null) return false;
            if (PopupUnder(screen)) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_trashTitleBar, screen, null)) return false;
            if (MachineWindowOpen && _machineWin != null && _machineWin.GetSiblingIndex() > _trashWin.GetSiblingIndex()
                && RectTransformUtility.RectangleContainsScreenPoint(_machineWin, screen, null)) return false;
            _trashDragStart = TopLeftOf(_trashWin);
            return true;
        }

        public void DragTrashBy(Vector2 screenDelta)
        {
            if (_trashWin == null) return;
            var k = _rootRt.rect.size.x / Mathf.Max(1f, Screen.width);
            // screenDelta 是屏幕位移（y 向上）：窗口左上（y 向下）的位移是 (dx, -dy)
            var pos = ClampWinPos(_trashDragStart + new Vector2(screenDelta.x * k, -screenDelta.y * k),
                                  _trashWin.sizeDelta.x, _trashWin.sizeDelta.y);
            SetWinTopLeft(_trashWin, pos);
        }

        // ------------------------------------------------------------------ 日历到访结算（04 篇）
        /// <summary>把 `{0}`／`{1}` 套进 ui_text 的模板（没有占位就直接返回）。</summary>
        string F(string key, string def, params object[] args)
        {
            var t = Tables.T(key, def);
            for (var i = 0; i < args.Length; i++) t = t.Replace("{" + i + "}", args[i] == null ? "" : args[i].ToString());
            return t;
        }

        void Bubble(string text) { if (_bubble != null) _bubble.text = text; }

        /// <summary>
        /// **日历到访**（04 篇）：
        /// `fixed_days` 非空的是**首日提醒**（只说话）；为空的是**本周管理费**——
        /// 现金够就当场扣、欠过 0 次就挂账一次、欠过再付不出＝本局结束。
        /// </summary>
        void SettleCalendarVisit(Game.Data.Event ev)
        {
            if (ev == null || ev.Source != "calendar") return;
            var isFee = ev.FixedDays == null || ev.FixedDays.Count == 0;
            if (!isFee)
            {
                Bubble(F("fee_hint_bubble", "「6 天后商会来收管理费，{0} μ。」", _state.FeeAt(1)));
                Debug.Log($"[收费] 首日提醒：第 {_state.Day} 天，6 天后收 {_state.FeeAt(1)} μ");
                return;
            }

            var bill = _state.FeeBill;
            if (_state.Cash >= bill)
            {
                _state.Cash -= bill; _state.Owed = 0; _state.OwedSinceDay = 0;
                // 注意：OweCount 是“本局是否已经欠过一次”的历史标记，不随付清清零；
                // 否则付清后又能重新欠一次，破坏 04 篇《欠费规则》“一局只允许欠 1 次”。
                Bubble(F("fee_paid_bubble", "「本周管理费 {0} μ，收下了。」", bill));
                ShowToast(F("fee_paid_toast", "已缴商会管理费 {0} μ", bill));
                Debug.Log($"[收费] 付清第 {_state.FeeNo} 期 {bill} μ → 余 {_state.Cash} μ");
            }
            else if (_state.OweCount == 0)
            {
                _state.Owed = bill; _state.OweCount = 1; _state.OwedSinceDay = _state.Day;
                Bubble(F("fee_owe_bubble", "「这周先记着：{0} μ，下期一并付清。」", bill));
                ShowToast(F("fee_owe_toast", "欠下商会管理费 {0} μ，下一期必须付清", bill));
                Debug.Log($"[收费] 第 {_state.FeeNo} 期付不出（账单 {bill}、现金 {_state.Cash}）→ 挂账；此后不能再欠");
            }
            else
            {
                EndRun(F("fee_failed_text", "商会干事把门锁了：欠款 {0} μ 没能付清。", bill));
                return;
            }
            Refresh();
        }

        // ------------------------------------------------------------------ 本局结束（04 篇三行）
        void BuildSettle()
        {
            var p = UiKit.Panel(_root, "settle", new Vector2(360f, 330f), new Vector2(1200f, 420f),
                                "menu_bg", new Color(0.05f, 0.05f, 0.04f, 0.98f));
            _settle = p.rectTransform;
            _settleText = UiKit.Label(_settle, "text", "", 28, new Color(0.95f, 0.92f, 0.85f),
                                      new Vector2(40f, 40f), new Vector2(1120f, 120f), TextAnchor.UpperLeft);
            _settleVerdict = UiKit.Label(_settle, "verdict", "", 20, new Color(0.85f, 0.70f, 0.42f),
                                         new Vector2(40f, 180f), new Vector2(1120f, 40f), TextAnchor.UpperLeft);
            _settleDay = UiKit.Label(_settle, "day", "", 18, new Color(0.68f, 0.66f, 0.60f),
                                     new Vector2(40f, 250f), new Vector2(1120f, 36f), TextAnchor.UpperLeft);
            _settle.gameObject.SetActive(false);
            _settle.SetAsLastSibling();     // 覆盖层永远在最上面（它比区域建得早）
        }

        public bool GameOver => _state.GameOver;
        /// <summary>结算画面开着吗（自测用）。</summary>
        public bool SettleVisible => _settle != null && _settle.gameObject.activeSelf;

        void EndRun(string text)
        {
            _state.GameOver = true;
            _state.Opened = false;
            if (_settle != null)
            {
                _settle.SetAsLastSibling();
                _settle.gameObject.SetActive(true);
                _settleText.text = text;
                _settleVerdict.text = "你放过了 0 人，举报了 0 人。";
                _settleDay.text = "第 " + _state.Day + " 天 · " + Tables.T("settle_end_bubble", "本局结束");
            }
            HideCustomer();
            Refresh();
            Debug.Log("[本局结束] " + text);
        }

        // ------------------------------------------------------------------ GM 面板（F2，列表式）
        // **一行 ＝ 一个工具**：工具登记在 `Gm/GmRegistry.cs`（规范：仓库根 `GM面板·规范.md`）。
        // 这个函数只做"把登记表画成列表"，加工具**不要**动它。
        void BuildGm()
        {
            var p = UiKit.Panel(_root, "gm-panel", new Vector2(610f, 240f), new Vector2(700f, 560f),
                                "menu_bg", new Color(0.06f, 0.06f, 0.05f, 0.98f));
            _gm = p.rectTransform;
            UiKit.Label(_gm, "title", Tables.T("gm_title", "GM 面板（F2 关）"), 22, new Color(0.95f, 0.92f, 0.85f),
                        new Vector2(24f, 14f), new Vector2(420f, 30f));
            UiKit.Label(_gm, "cap", Tables.T("gm_list_cap", "一行一个工具；加工具只改 GmRegistry"), 15,
                        new Color(0.66f, 0.66f, 0.60f), new Vector2(24f, 46f), new Vector2(640f, 22f));

            _gmView = UiKit.Rect(_gm, "list-view", new Vector2(16f, 76f), new Vector2(668f, 400f), new Vector2(0f, 1f));
            _gmView.gameObject.AddComponent<RectMask2D>();                       // 超出裁掉，滚轮滚
            _gmContent = UiKit.Rect(_gmView, "list-content", Vector2.zero, new Vector2(668f, 0f), new Vector2(0f, 1f));

            const float rowH = 92f, gap = 10f;
            var y = 0f;
            _gmRows.Clear();
            foreach (var tool in GmRegistry.All)
            {
                var row = UiKit.Rect(_gmContent, "row-" + tool.Id, new Vector2(0f, y), new Vector2(668f, rowH), new Vector2(0f, 1f));
                UiKit.Panel(row, "bg", Vector2.zero, new Vector2(668f, rowH), "slot_bg", new Color(0.12f, 0.13f, 0.11f));
                UiKit.Label(row, "name", tool.Name, 19, new Color(0.95f, 0.92f, 0.85f),
                            new Vector2(14f, 10f), new Vector2(390f, 26f));
                UiKit.Label(row, "desc", tool.Desc, 14, new Color(0.72f, 0.72f, 0.66f),
                            new Vector2(14f, 40f), new Vector2(400f, 44f));

                InputField input = null;
                if (!string.IsNullOrEmpty(tool.InputLabel))
                {
                    UiKit.Label(row, "input-label", tool.InputLabel, 15, new Color(0.80f, 0.80f, 0.74f),
                                new Vector2(414f, 28f), new Vector2(30f, 36f), TextAnchor.MiddleRight);
                    var box = UiKit.Panel(row, "input", new Vector2(450f, 28f), new Vector2(104f, 36f),
                                          "slot_bg", new Color(0.18f, 0.19f, 0.16f));
                    input = box.gameObject.AddComponent<InputField>();
                    var txt = UiKit.Label(box.transform, "text", tool.DefaultValue ?? "", 17, Color.white,
                                          Vector2.zero, new Vector2(104f, 36f), TextAnchor.MiddleLeft);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = Vector2.one;
                    txt.rectTransform.offsetMin = new Vector2(10f, 4f);
                    txt.rectTransform.offsetMax = new Vector2(-10f, -4f);
                    txt.supportRichText = false;
                    input.textComponent = txt;
                    input.targetGraphic = box;
                    input.text = tool.DefaultValue ?? "";
                }
                UiKit.Btn(row, "run", Tables.T("gm_run_btn", "执行"), 16, new Vector2(566f, 28f), new Vector2(88f, 36f),
                          () => ApplyGm(tool), "btn_open_bg", new Color(0.44f, 0.60f, 0.37f));

                _gmRows.Add(new GmRow { Tool = tool, Input = input });
                y += rowH + gap;
            }
            // **面板高度跟着行数走**（可视区最多 420，超出就滚）：以后加工具不用改这里
            var viewH = Mathf.Min(y, 420f);
            var panelH = 76f + viewH + 96f;
            _gmView.sizeDelta = new Vector2(668f, viewH);
            _gmContent.sizeDelta = new Vector2(668f, Mathf.Max(y, viewH));
            _gm.sizeDelta = new Vector2(700f, panelH);
            _gm.anchoredPosition = new Vector2((1920f - 700f) * 0.5f, -(1080f - panelH) * 0.5f);   // 左上 pivot：y 取负

            _gmMsg = UiKit.Label(_gm, "msg", "", 15, new Color(0.78f, 0.86f, 0.70f),
                                 new Vector2(24f, 76f + viewH + 8f), new Vector2(650f, 24f));
            UiKit.Label(_gm, "hint", Tables.T("gm_hint", "工具只改状态，结果见上面那行"), 14,
                        new Color(0.70f, 0.70f, 0.65f), new Vector2(24f, 76f + viewH + 38f), new Vector2(650f, 24f));
            _gm.gameObject.SetActive(false);
        }

        /// <summary>执行一行（按钮走这条；自测也可以直接调 `GmApply(id, value)`）。</summary>
        void ApplyGm(GmTool tool)
        {
            if (tool == null) return;
            string raw = null;
            foreach (var r in _gmRows) if (r.Tool == tool && r.Input != null) raw = r.Input.text;
            GmApply(tool.Id, raw);
        }

        /// <summary>按 id 执行一个 GM 工具；`value` 为 null 时用登记表里的默认值。</summary>
        public string GmApply(string id, string value)
        {
            var tool = GmRegistry.Find(id);
            var msg = "";
            if (tool == null) msg = "没有这个 GM：" + id;
            else
            {
                var raw = value == null ? (tool.DefaultValue ?? "") : value;
                raw = raw.Trim();
                if (tool.NeedInt && !int.TryParse(raw, out _)) msg = "「" + tool.Name + "」需要一个整数";
                else
                {
                    try { msg = tool.Run(this, raw); }
                    catch (System.Exception e) { msg = "「" + tool.Name + "」失败：" + e.Message; }
                }
            }
            if (_gmMsg != null) _gmMsg.text = msg;
            Debug.Log("[GM] " + id + (string.IsNullOrEmpty(value) ? "" : "（" + value + "）") + " → " + msg);
            return msg;
        }

        /// <summary>列表行数（自测用）。</summary>
        public int GmRowCount => _gmRows.Count;
        /// <summary>面板底部那行结果（自测用）。</summary>
        public string GmMsgNow => _gmMsg != null ? _gmMsg.text : "";
        /// <summary>滚轮滚列表。</summary>
        public void GmScroll(float delta)
        {
            if (_gmContent == null || _gmView == null) return;
            var max = Mathf.Max(0f, _gmContent.sizeDelta.y - _gmView.sizeDelta.y);
            var y = Mathf.Clamp(_gmContent.anchoredPosition.y - delta * 40f, 0f, max);
            _gmContent.anchoredPosition = new Vector2(_gmContent.anchoredPosition.x, y);
        }

        public bool GmOpen => _gm != null && _gm.gameObject.activeSelf;

        public void ToggleGm()
        {
            if (_gm == null) return;
            var on = !_gm.gameObject.activeSelf;
            _gm.SetAsLastSibling();          // 覆盖层永远在最上面
            _gm.gameObject.SetActive(on);
            if (on)
            {
                _gmContent.anchoredPosition = Vector2.zero;
                if (_gmMsg != null) _gmMsg.text = "";
            }
            Debug.Log("[GM] 面板" + (on ? "打开" : "关闭"));
        }

        public void HideGm() { if (_gm != null) _gm.gameObject.SetActive(false); }

        /// <summary>给 GM 工具用：直接加现金（不触发成交与记账）。</summary>
        public void AddCash(int n) { _state.Cash += n; Refresh(); }
        /// <summary>给 GM 工具用：当前现金。</summary>
        public int CashNow => _state.Cash;
        /// <summary>GM／自测用：当前局的状态（熟识度、旗子、势力等；不要拿它做界面）。</summary>
        public DemoState StateNow => _state;

        /// <summary>跳到第 N 天：**未开业状态**（钱、货、关系都保留；欠费清零）。</summary>
        public void JumpToDay(int day)
        {
            if (day < 1) day = 1;
            _state.Day = day;
            _state.Opened = false;
            _state.GameOver = false;
            _state.Owed = 0; _state.OwedSinceDay = 0;
            _state.OweCount = 0;
            _state.ResetDay();
            EnvEngine.ResetForDay(_state);            // 17 篇：GM 跳日重新算当天环境状态（清随机与冷却）
            _state.CustomersDone = 0;
            _state.CustomersToday = 0;
            if (_settle != null) _settle.gameObject.SetActive(false);
            if (_trashOpen) CloseTrash();
            CloseAllContainer();
            HideGm();
            HideCustomer();
            ExitNightToDay();                         // SY-19：跳日回到白天，关夜间窗口并清瞬时探险状态
            Refresh();
            if (_gmMsg != null) _gmMsg.text = "已跳到第 " + day + " 天（未开业）";
            Debug.Log($"[GM] 跳到第 {day} 天（未开业）");
        }

        void BuildCells(RectTransform zoneRt, Zone zone, UiLayout row)
        {
            var line = UiSkin.ThemeColor("slot_line", new Color(0.24f, 0.28f, 0.25f));
            var bg = UiSkin.ThemeColor("slot_bg", new Color(0.17f, 0.20f, 0.17f));
            var grid = UiKit.Rect(zoneRt, "grid", Vector2.zero, new Vector2(row.W, row.H), new Vector2(0f, 1f));
            for (var r = 0; r < row.Rows; r++)
            {
                for (var c = 0; c < row.Cols; c++)
                {
                    var img = UiKit.Panel(grid, "cell", new Vector2(c * (GridCell + GridGap), r * (GridCell + GridGap)),
                                          new Vector2(GridCell, GridCell), "slot_bg", bg);
                    // 有整屏背景图时格子半透明：填充 30%、格线 45%，让底图透出来（2026-12-28 用户要求）
                    var lineCol = line;
                    if (_hasSceneBg) { var cellCol = img.color; cellCol.a = 0.30f; img.color = cellCol; lineCol.a = 0.45f; }
                    img.raycastTarget = false;
                    var outline = img.gameObject.AddComponent<Outline>();
                    outline.effectColor = lineCol;
                    outline.effectDistance = new Vector2(1f, 1f);
                }
            }
        }

        // ------------------------------------------------------------------ 05 篇《界面 - 左墙的招牌位》

        /// <summary>招牌位的位数（05 篇《招牌摆放规则》）：2 个位；**每个位＝一个 2×2 的招牌**（本人 2026-12-12 定）。</summary>
        public int SignboardSlotCount => 2;

        /// <summary>招牌位一共几格（自测用：4×2 ＝ 8 —— 它现在是普通格子区，走 `ZoneMap` 的通用占位）。</summary>
        public int SignboardZoneCells => _zoneRows.TryGetValue(Zone.Signboard, out var r) ? r.Cols * r.Rows : 0;

        /// <summary>「已锁定」角标（营业中才有；05 篇《界面状态规则》）。</summary>
        readonly List<Text> _signLockLabels = new List<Text>();
        public int SignboardLockedLabels => _signLockLabels.Count;

        /// <summary>
        /// 建左墙招牌位（坐标读 `ui_layout.signboard`）：**就是一块 4×2 的普通格子区**（本人 2026-12-12 定），
        /// 所以格子用 `BuildCells` 画、拖放走 `ZoneMap` 的通用占位——不再有"按位算"的那套特殊逻辑。
        /// </summary>
        void BuildSignboardZone()
        {
            var key = ZoneKey(Zone.Signboard);
            if (Tables.SceneOf(key) != Tables.SceneShop) return;          // 区域由场景声明（02 篇）
            if (!Tables.Layout.TryGetValue(key, out var row)) return;
            // v6：招牌位框用独立色键（zone_signboard_bg / zone_signboard_bg_sprite），位置仍在窗内左上
            if (!_hasSceneBg)
            {
                var sbFrame = UiKit.Panel(_root, "frame-" + key, new Vector2(row.X - 3f, row.Y - 3f), new Vector2(row.W + 6f, row.H + 6f),
                            "zone_signboard_bg", new Color(0.29f, 0.34f, 0.28f), "zone_signboard_bg_sprite");
                if (sbFrame.sprite != null) sbFrame.type = Image.Type.Simple;
            }
            var rt = UiKit.Rect(_root, "zone-" + key, new Vector2(row.X, row.Y), new Vector2(row.W, row.H), new Vector2(0f, 1f));
            // 标题放在**区域正上方**（132–152 那条空档；右侧 228 起是状态卡、216 起是展示柜标题）
            var sbLabel = UiKit.Label(rt, "label", row.Cn + "  " + row.Cols + "×" + row.Rows + " · " + SignboardSlotCount + " " +
                        Tables.T("lbl_slots", "位"),
                        UiSkin.ThemePx("font_size_title", 15), new Color(0.85f, 0.87f, 0.78f),
                        new Vector2(-2f, -22f), new Vector2(150f, 20f));
            UiKit.Shadow(sbLabel);
            BuildCells(rt, Zone.Signboard, row);                          // 4 列 × 2 行，格 26 px（与柜台同规格）
            _zones[Zone.Signboard] = rt;
            _zoneRows[Zone.Signboard] = row;
        }

        /// <summary>
        /// 画「已锁定」角标（营业中才有；05 篇《界面状态规则》）——招牌位现在是普通格子区，
        /// 格子由 `BuildCells` 画、招牌由 `DrawItem` 画，这里只补营业后的那一行字。
        /// </summary>
        void DrawSignboardLocked()
        {
            _signLockLabels.Clear();
            if (!_state.Opened) return;
            if (!_zones.TryGetValue(Zone.Signboard, out var rt)) return;
            if (!_zoneRows.TryGetValue(Zone.Signboard, out var row)) return;
            var lk = UiKit.Label(rt, "sign-locked", Tables.T("lbl_locked", "已锁定"), 12,
                                 new Color(0.93f, 0.80f, 0.45f), new Vector2(2f, 1f),
                                 new Vector2(row.W - 4f, 14f), TextAnchor.UpperRight);
            lk.raycastTarget = false;
            _signLockLabels.Add(lk);
            _dynamic.Add(lk.gameObject);
        }

        /// <summary>
        /// **同款招牌只挂一块**（05 篇《招牌摆放规则》）：同一个 `item.id` 已经挂在墙上时，这件不许再上墙。
        /// 容量（4×2 只放得下两块 2×2）拦不住同款，所以这条单独判——返回非空就是拒收原因。
        /// </summary>
        public string SignboardDuplicateReason(ItemInstance it)
        {
            if (it?.Def == null) return null;
            foreach (var b in _state.Signboards())
                if (b != it && b.Def != null && b.Def.Id == it.Def.Id)
                    return Tables.T("toast_sign_dup", "同款招牌只挂一块");
            return null;
        }

        /// <summary>自测用：往**店铺主物品栏**塞一件并重画（挑最近的连片空格）。</summary>
        public ItemInstance PlaceInMainInventory(int itemId)
        {
            var it = _state.Place(Zone.Floor, 0, 0, itemId);
            if (!_map.FindSpot(Zone.Floor, 0, 0, it.W, it.H, it, out var c, out var r))
            {
                _state.Items.Remove(it);
                return null;
            }
            it.Col = c; it.Row = r;
            Refresh();
            return it;
        }

        // ------------------------------------------------------------------ 动态刷新
        /// <summary>
        /// **赠送交付**（03 篇《赠送事件规则》）：把"待交付"的赠品从**他的柜台**移到**交易柜台**，
        /// 并飘字「收到了〈人名〉赠送的〈物品名〉」；**台面放不下就先挂着**（飘字说明），
        /// 玩家腾出连片空格后由**下一次 Refresh 立刻挪**——所以它挂在 Refresh 的最前面。
        /// ⚠️ 现在没有对话系统：**到来即交付**；对话篇落地后改成"台词播完那一刻"。
        /// </summary>
        void TryDeliverGifts()
        {
            if (_deliveringGift) return;                     // 防重入：MoveItem → Refresh → 这里
            var pending = _state.Items.FindAll(i => i.GiftPending && i.Zone == Zone.Npc);
            if (pending.Count == 0) return;
            _deliveringGift = true;
            try
            {
                var who = _state.CurrentNpc != null ? _state.CurrentNpc.Name : "?";
                foreach (var it in pending)
                {
                    if (_map.FindSpot(Zone.Counter, it.Col, it.Row, it.W, it.H, it, out var c, out var r))
                    {
                        MoveItem(it, Zone.Counter, c, r);
                        it.GiftPending = false;
                        ShowToast($"收到了{who}赠送的{it.Name}");      // 03 篇给的原文口径
                        Debug.Log($"[柜台] 赠送交付：{who} → {it.Name}");
                    }
                    else ShowToast(Tables.T("toast_counter_full_gift", "台面放不下"));
                }
            }
            finally { _deliveringGift = false; }
        }

        bool _deliveringGift;

        public void Refresh()
        {
            TryDeliverGifts();                        // 赠品交付（放不下就先挂着，下次 Refresh 重试）
            // 面板自动开合：**只看台面上有没有货**，客人来去不触发（01 篇《交易面板模式规则》）
            var stagedNow = 0;
            foreach (var it in _state.Items) if (it.Zone == Zone.Counter) stagedNow++;
            if (stagedNow > 0 && _prevStaged == 0) PanelOpen = true;      // 从空变有货 → 自动展开
            if (stagedNow == 0 && _prevStaged > 0) PanelOpen = false;     // 从有货变空 → 自动收起
            _prevStaged = stagedNow;

            // 货：清掉上一轮，按状态重画
            foreach (var go in _dynamic) Object.Destroy(go);
            _dynamic.Clear();
            _itemViews.Clear();
            DrawSignboardLocked();                    // 05 篇：营业中角上「已锁定」；格子与招牌本身走通用画法
            foreach (var it in _state.Items) DrawItem(it);

            if (_trashDot != null) _trashDot.gameObject.SetActive(TrashCount > 0);
            if (_trashTitle != null) _trashTitle.text = TrashTitle();
            var mode = CurrentMode();
            _npcName.text = (_state.CustomerPresent && _state.CurrentNpc != null)
                ? _state.CurrentNpc.Name : Tables.T("npc_idle", "柜台空闲");
            // 客人在场才显示立绘（含剪影）——**初始未开业时不该有客人**
            var showNpc = _state.CustomerPresent;
            if (_portraitShape != null) _portraitShape.gameObject.SetActive(showNpc);
            // **有正式立绘时，剪影占位不显示**（本人 2026-12-10 修：原来是 Refresh 无条件点亮，
            // 结果米拉的图上了之后剪影又冒出来，两张同框）
            foreach (var go in _portraitParts) if (go != null) go.SetActive(showNpc && !_portraitRealArt);
            _modeBar.text = ModeText(mode);
            RebuildNeeds(mode);         // 想要／不要两行：纯色圆角底框的标签块（本人 2026-12-10）

            _totalLabel.text = Tables.T(mode == Mode.Buy ? "label_money" : "label_budget",
                                        mode == Mode.Buy ? "你的资金" : "顾客预算");
            _totalValue.text = (mode == Mode.Buy ? _state.Cash : _state.Budget) + " μ";
            var total = Total(mode);
            var budgetNow = _state.Budget;
            var folded = mode == Mode.Sell ? Mathf.Max(0, total - budgetNow) : 0;
            var foldedFame = mode == Mode.Sell ? FactionEngine.OverBudgetFame(_state, _state.CurrentNpc, folded) : 0f;
            if (_totalNum != null) _totalNum.text = total + " μ";
            _totalNote.text = mode == Mode.Blocked
                ? Tables.T("not_wanted", "台面上的货客人都不收")
                : mode == Mode.Sell && folded > 0
                    ? (foldedFame > 0f ? $"超出 {folded} μ → 势力声望 +{foldedFame:0.##}" : $"超出 {folded} μ")
                : mode == Mode.Sell ? "未超出预算"
                : total > 0 ? "" : Tables.T("no_trade", "台面上没有可交易的货");

            var batch = Settleable(mode).Count;
            _tpBtn.GetComponentInChildren<Text>().text = mode == Mode.Buy ? Tables.T("btn_buy", "购买") + " " + batch + " 物品"
                : mode == Mode.Sell ? Tables.T("btn_sell", "出售") + " " + batch + " 物品"
                : mode == Mode.Blocked ? Tables.T("mode_blocked", "不可交易")
                : mode == Mode.Closed ? Tables.T("mode_closed", "未开业") : Tables.T("mode_none", "无可交易");
            var live = batch > 0;
            _tpBtn.GetComponent<Image>().color = live
                ? UiSkin.ThemeColor("btn_bg", new Color(0.25f, 0.23f, 0.2f))
                : UiSkin.ThemeColor("btn_dead_bg", new Color(0.81f, 0.75f, 0.63f));

            foreach (var w in _wins)
                if (w.Title != null)
                    w.Title.text = WindowTitle(w.Container, w.Cols, w.Rows);
            if (_panel != null) _panel.gameObject.SetActive(PanelOpen);
            if (_tpOpenBtn != null) _tpOpenBtn.gameObject.SetActive(!PanelOpen);
            if (_cardMoney != null) _cardMoney.text = _state.Cash.ToString("N0") + " μ";
            // **状态卡实时刷新**（v6：三行压缩）——第 N 天·星期几 ／ 日期 ／ 距缴费
            if (_cardDay != null)
                _cardDay.text = $"第 {_state.Day} 天 · {_state.WeekdayCn()}";
            if (_cardDate != null)
                _cardDate.text = $"12月{_state.Day}日";
            if (_cardRent != null)
            {
                var dRent = _state.DaysUntilRent();
                if (_state.Owed > 0)
                    _cardRent.text = F("card_owed", "欠 {0} μ 未清 · 距缴费还有 {1} 天", _state.Owed, dRent);
                else if (dRent <= 0)
                    _cardRent.text = F("card_fee_today", "今天缴费 · {0} μ", _state.FeeBill);
                else
                    _cardRent.text = F("card_rent_far", "距缴费还有 {0} 天", dRent);
            }
            RebuildPanelList(mode);

            _shopBtnLabel.text = _state.Opened ? Tables.T("close_shop", "结束营业") : Tables.T("open_shop", "开业");
            // 结业门控（本人 2026-12-09）：客人没全部接待过 → 【结束营业】**置灰且不可点击**（原来是"仍可点＋飘字"）
            var closeBlocked = _state.Opened && !CanCloseNow;
            var shopImg = _shopBtn.GetComponent<Image>();
            if (shopImg.sprite != null)
                shopImg.color = closeBlocked ? new Color(0.58f, 0.58f, 0.58f, 1f) : Color.white;
            else
                shopImg.color = closeBlocked
                    ? new Color(0.42f, 0.30f, 0.28f)
                    : UiSkin.ThemeColor(_state.Opened ? "btn_close_bg" : "btn_open_bg",
                                        _state.Opened ? new Color(0.61f, 0.29f, 0.26f) : new Color(0.44f, 0.60f, 0.37f));
            // 【下一位】已与【赶走】合并（本人 2026-12-10）：**同一个按钮，字跟着状态变**——
            // 台前没人 = 请下一位；台上有人 = 赶走（截图 bug：合并后字没变，玩家以为没有【下一位】）
            if (_btnLeave != null)
                UiKit.SetLabel(_btnLeave, _state.CustomerPresent
                    ? Tables.T("btn_leave", "赶走")
                    : Tables.T("btn_next", "下一位"));
            // **当前客人**（03 篇《界面规则》）：开业那一刻才有数（＝**今日客人**＝抽到的事件数），开业前不显示，之后随离场递减
            _leftCount.text = _state.Opened ? F("left_count_fmt", "候客 {0}", LeftCount()) : "";
            // v6 声望数显：各势力声望之和（四舍五入）；声望绿钮点开显示明细
            if (_reputeNum != null)
            {
                var repTotal = 0f;
                foreach (var fv in _state.Faction.Values) repTotal += fv;
                _reputeNum.text = Mathf.RoundToInt(repTotal).ToString();
            }
            RefreshMachineWindow();
            RefreshBookWindow();
            RefreshRecipePickerWindow();
            RefreshSaveUi();
            RefreshNight();
            RefreshDayUi();
            SyncDialogueTradeLock();
        }

        /// <summary>
        /// 交易面板的清单——**照 HTML 原型逐条搬**：
        /// 一行一件（左名称／右价格，客人不要的标灰并挂「不要」），
        /// **只要这件货有非默认的价格来源，就把「来源条 ＋ 修正行」列在它自己下面**。
        /// </summary>
        void RebuildPanelList(Mode mode)
        {
            foreach (var go in _listRows) Object.Destroy(go);
            _listRows.Clear();
            if (_listView == null || _listContent == null) return;
            var fg = Ink();
            var dim = UiSkin.ThemeColor("row_off_fg", new Color(0.55f, 0.51f, 0.44f));
            var sell = mode == Mode.Sell;

            string empty = null;
            if (mode == Mode.Closed) empty = Tables.T("open_hint", "开门后才接待客人");
            else
            {
                var staged = Staged();
                var shown = mode == Mode.Buy ? staged.FindAll(i => i.Origin == Zone.Npc) : staged.FindAll(i => i.Origin == Zone.Floor);
                if (shown.Count == 0) empty = Tables.T("no_trade", "台面上没有可交易的货");
                else
                {
                    var y = 0f;
                    var rowH = 34f;
                    foreach (var it in shown)
                    {
                        var ok = mode == Mode.Buy || _state.IsWanted(it);
                        var row = UiKit.Rect(_listContent, "row-" + it.Id, new Vector2(0f, y), new Vector2(_listContent.sizeDelta.x, rowH), new Vector2(0f, 1f));
                        UiKit.Label(row, "nm", it.Name, UiSkin.ThemePx("font_size_base", 17), ok ? fg : dim,
                                    new Vector2(14f, 0f), new Vector2(_listContent.sizeDelta.x - 110f, rowH));
                        UiKit.Label(row, "pr", ok ? (_state.Price(it, sell) + " μ") : "—", UiSkin.ThemePx("font_size_base", 17), ok ? fg : dim,
                                    new Vector2(_listContent.sizeDelta.x - 110f, 0f), new Vector2(96f, rowH), TextAnchor.MiddleRight);
                        if (!ok)
                            UiKit.Label(row, "off", Tables.T("tag_off", "不要"), 13, dim,
                                        new Vector2(_listContent.sizeDelta.x - 130f, 0f), new Vector2(48f, rowH), TextAnchor.MiddleRight);
                        _listRows.Add(row.gameObject);
                        y += rowH;

                        if (ok)
                        {
                            var (src, mods, hasMods) = PriceBreakdown(it, sell);
                            if (hasMods)
                            {
                                var detail = UiKit.Rect(_listContent, "detail-" + it.Id, new Vector2(10f, y), new Vector2(_listContent.sizeDelta.x - 20f, 0f), new Vector2(0f, 1f));
                                var srcBar = UiKit.Panel(detail, "src", Vector2.zero, new Vector2(_listContent.sizeDelta.x - 20f, 24f),
                                                         "mode_bar_bg", new Color(0.25f, 0.23f, 0.20f));
                                UiKit.Label(srcBar.transform, "src-text", src, 14, UiSkin.ThemeColor("mode_bar_fg", Color.white),
                                            new Vector2(0f, 0f), new Vector2(_listContent.sizeDelta.x - 20f, 24f), TextAnchor.MiddleCenter);
                                var my = 26f;
                                foreach (var m in mods)
                                {
                                    UiKit.Label(detail, "mod", m, 14, UiSkin.ThemeColor("panel_fg", fg),
                                                new Vector2(6f, my), new Vector2(_listContent.sizeDelta.x - 32f, 20f));
                                    my += 20f;
                                }
                                _listRows.Add(detail.gameObject);
                                y += my + 6f;
                            }
                        }
                    }
                    _listContent.sizeDelta = new Vector2(_listContent.sizeDelta.x, y);
                }
            }
            if (empty != null)
            {
                var t = UiKit.Label(_listContent, "empty", empty, UiSkin.ThemePx("font_size_base", 17), dim,
                                    new Vector2(0f, 150f), new Vector2(_listContent.sizeDelta.x, 30f), TextAnchor.MiddleCenter);
                _listRows.Add(t.gameObject);
            }
            _listContent.anchoredPosition = new Vector2(0f, 0f);
        }

        /// <summary>清单滚动（鼠标滚轮）。</summary>
        public void ScrollList(float delta)
        {
            if (_listContent == null) return;
            var max = Mathf.Max(0f, _listContent.sizeDelta.y - 350f);
            var y = Mathf.Clamp(_listContent.anchoredPosition.y - delta * 40f, 0f, max);
            _listContent.anchoredPosition = new Vector2(_listContent.anchoredPosition.x, y);
        }

        void DrawItem(ItemInstance it)
        {
            RectTransform zoneRt;
            float cp, gap;
            if (it.Zone == Zone.Bag)
            {
                var w = _wins.Find(x => x.Id == it.Parent);          // 窗口没开＝看不见（东西还在那件容器里）
                if (w == null || w.Grid == null) return;
                zoneRt = w.Grid; cp = w.Cell; gap = w.Gap;
            }
            else
            {
                if (it.Zone == Zone.Trash && !_trashOpen) return;     // 垃圾桶关着＝看不见（东西还在桶里）
                if (!_zones.TryGetValue(it.Zone, out zoneRt)) return;
                if (!Tables.Layout.ContainsKey(ZoneKey(it.Zone))) return;
                cp = GridCell; gap = GridGap;
            }
            var size = new Vector2(it.W * cp + (it.W - 1) * gap, it.H * cp + (it.H - 1) * gap);
            var pos = new Vector2(it.Col * (cp + gap), it.Row * (cp + gap));
            DrawItemView(it, zoneRt, pos, size, cp, gap);
        }

        /// <summary>
        /// 物品视图本体（图标＋名字＋选中／装备／目标描边＋角标＋挖空补齐）。
        /// 普通格子区与**招牌位**共用这一套画法，落位由调用方算（招牌位按"位"算坐标）。
        /// </summary>
        void DrawItemView(ItemInstance it, RectTransform zoneRt, Vector2 pos, Vector2 size, float cp, float gap)
        {
            var icon = UiSkin.ItemIcon(it.Def);
            var tintKey = it.Def != null && !string.IsNullOrEmpty(it.Def.Kind) ? "item_bg_" + it.Def.Kind : "item_bg";
            var img = UiKit.Panel(zoneRt, "item-" + it.Id, pos, size, tintKey, ItemTint(it.Def));
            img.raycastTarget = false;                         // 物品命中走 ItemAt（RectTransform），不走 uGUI 射线，省每帧遍历
            if (icon != null)
            {
                // 图标按 26px/格 精确画（不含格间 2px 缝），形状透明处露出格子底；父框只当命中区
                img.color = new Color(1f, 1f, 1f, 0f);
                var iw = it.Shape.W > 0 ? it.Shape.W : it.W;
                var ih = it.Shape.H > 0 ? it.Shape.H : it.H;
                var ic = UiKit.Panel(img.transform, "icon", Vector2.zero, new Vector2(iw * cp, ih * cp), "item_fg", Color.white);
                ic.sprite = icon; ic.color = Color.white; ic.type = Image.Type.Simple; ic.preserveAspect = false;
                ic.raycastTarget = false;
                _dynamic.Add(ic.gameObject);
            }
            // **招牌不写名字**（05 篇只说"显示图标与名字"，但一位只有 26 px 高：名字压在图标上、还会溢出到
            //  展示柜标题行。按本人 2026-12-12 定的下限：**只画图标 ＋ 悬停详情卡**，名字在详情卡第一行）
            var isSign = it.Zone == Zone.Signboard;
            var t = (isSign || icon != null) ? null : UiKit.Label(img.transform, "name", it.Name, UiSkin.ThemePx("font_size_small", 15),
                                UiSkin.ThemeColor("item_fg", new Color(0.94f, 0.91f, 0.82f)),
                                Vector2.zero, new Vector2(size.x, 20f), TextAnchor.MiddleCenter);
            // 选中高亮（照原型：选中件描边）
            if (Selected.Contains(it))
            {
                var ol = img.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.95f, 0.85f, 0.35f);
                ol.effectDistance = new Vector2(2f, 2f);
            }
            // **装备态**：粗框 ＋ 角标（02 篇《物品间交互规则》）
            if (it.Equipped)
            {
                var ol2 = img.gameObject.AddComponent<Outline>();
                ol2.effectColor = new Color(0.98f, 0.72f, 0.26f);
                ol2.effectDistance = new Vector2(3f, 3f);
                UiKit.Label(img.transform, "equipped", Tables.T("lbl_equipped", "已装备"),
                            UiSkin.ThemePx("font_size_small", 13), new Color(0.98f, 0.80f, 0.35f),
                            new Vector2(0f, 0f), new Vector2(size.x, 16f), TextAnchor.UpperLeft);
            }
            // **有"施加源"在场时（拖着／单击选中／装备态）：能被它作用的物品描绿边**（本人 2026-12-07）
            if (it != ActiveSource && it != _processTool && WouldHighlightAsTarget(it))
            {
                var og = img.gameObject.AddComponent<Outline>();
                og.effectColor = UiSkin.ThemeColor("target_ok", new Color(0.49f, 0.85f, 0.34f));
                og.effectDistance = new Vector2(3f, 3f);
            }
            // 台面上的货打「买/卖」标（照原型）
            if (it.Zone == Zone.Counter)
            {
                var isBuy = it.Origin == Zone.Npc;
                UiKit.Label(img.transform, "tag", isBuy ? Tables.T("tag_buy", "买") : Tables.T("tag_sell", "卖"),
                            UiSkin.ThemePx("font_size_small", 13),
                            isBuy ? new Color(0.63f, 0.82f, 0.55f) : new Color(0.93f, 0.72f, 0.45f),
                            new Vector2(size.x - 16f, 0f), new Vector2(16f, 16f), TextAnchor.UpperRight);
            }
            _itemViews[it.Id] = (RectTransform)img.transform;
            _dynamic.Add(img.gameObject);
            if (t != null) _dynamic.Add(t.gameObject);

            // 招牌位＝普通格子区：把格线补画在招牌上，一眼看出 4×2 的格子（本人 2026-12-12 的验收要求）
            if (it.Zone == Zone.Signboard)
            {
                var gridCol = new Color(0.09f, 0.11f, 0.09f, 0.55f);
                for (var gc = 1; gc < it.Shape.W; gc++)
                {
                    var ln = UiKit.Panel(img.transform, "cellline-v", new Vector2(gc * (cp + gap) - gap, 0f),
                                         new Vector2(gap, size.y), "slot_bg", gridCol);
                    ln.color = gridCol; ln.raycastTarget = false; _dynamic.Add(ln.gameObject);
                }
                for (var gr = 1; gr < it.Shape.H; gr++)
                {
                    var ln = UiKit.Panel(img.transform, "cellline-h", new Vector2(0f, gr * (cp + gap) - gap),
                                         new Vector2(size.x, gap), "slot_bg", gridCol);
                    ln.color = gridCol; ln.raycastTarget = false; _dynamic.Add(ln.gameObject);
                }
            }
            // 掏空的格子：把底色画回来，形状一眼能看出来（02 篇《入格规则》）
            for (var r = 0; r < it.Shape.H; r++)
                for (var c = 0; c < it.Shape.W; c++)
                {
                    if (it.Shape.IsSolid(c, r)) continue;
                    var hole = UiKit.Panel(img.transform, "hole", new Vector2(c * (cp + gap), r * (cp + gap)),
                                           new Vector2(cp, cp), "slot_bg", new Color(0.17f, 0.20f, 0.17f));
                    hole.raycastTarget = false;
                    _dynamic.Add(hole.gameObject);
                }
        }

        RectTransform _wantRow, _rejectRow;
        string _needsSig = "\u0000";

        /// <summary>一行里的一个"块"：标签＝有底框，物品名＝纯文字</summary>
        sealed class ChipSpec { public string Text; public Color? Bg; }

        Color TagColorOf(string tag, out string cn)
        {
            var row = Tables.TagColorOf(tag);
            cn = row != null && !string.IsNullOrEmpty(row.Cn) ? row.Cn : tag;
            var c = new Color(0.54f, 0.54f, 0.48f);
            if (row != null && !string.IsNullOrEmpty(row.Color)) ColorUtility.TryParseHtmlString(row.Color, out c);
            return c;
        }

        List<ChipSpec> ChipSpecs(List<string> tags, string kind, List<int> ids)
        {
            var list = new List<ChipSpec>();
            foreach (var t in tags) { var c0 = TagColorOf(t, out var cn0); list.Add(new ChipSpec { Text = cn0, Bg = c0 }); }
            if (!string.IsNullOrEmpty(kind)) { var c = TagColorOf(kind, out var cn1); list.Add(new ChipSpec { Text = cn1, Bg = c }); }
            foreach (var id in ids) { var d = Tables.Item(id); if (d != null) list.Add(new ChipSpec { Text = d.Name, Bg = null }); }
            return list;
        }

        /// <summary>
        /// 面板顶部两行（本人 2026-12-10）：**想要** 与 **不要**。
        /// **标签＝纯色圆角底框 ＋ 对比色文字**（色与中文名读 `tag_color`）；**物品名＝「」纯文字、不带底框**。
        /// 想要为空写「无」；**不要为空就整行隐藏**。
        /// </summary>
        void RebuildNeeds(Mode mode)
        {
            if (_wantRow == null || _rejectRow == null) return;
            var isSell = mode == Mode.Sell && _state.CurrentNpc != null;
            var sig = isSell
                ? string.Join(",", _state.WantTags) + "|" + _state.WantKind + "|" + string.Join(",", _state.WantItemIds) +
                  "#" + string.Join(",", _state.RejectTags) + "|" + _state.RejectKind + "|" + string.Join(",", _state.RejectItemIds)
                : "";
            if (sig == _needsSig) return;
            _needsSig = sig;

            foreach (Transform ch in _wantRow) Object.Destroy(ch.gameObject);
            foreach (Transform ch in _rejectRow) Object.Destroy(ch.gameObject);
            if (!isSell) { _wantRow.gameObject.SetActive(false); _rejectRow.gameObject.SetActive(false); return; }

            var fs = Mathf.Max(12, UiSkin.ThemePx("font_size_small", 15) - 2);
            var want = ChipSpecs(_state.WantTags, _state.WantKind, _state.WantItemIds);
            var rej = ChipSpecs(_state.RejectTags, _state.RejectKind, _state.RejectItemIds);
            BuildRow(_wantRow, "想要：", want, want.Count == 0 ? "无" : null, fs);
            if (rej.Count > 0) BuildRow(_rejectRow, "不要：", rej, null, fs);
            else _rejectRow.gameObject.SetActive(false);
        }

        void BuildRow(RectTransform row, string prefix, List<ChipSpec> chips, string emptyText, int fs)
        {
            row.gameObject.SetActive(true);
            var x = 0f;
            UiKit.Label(row, "prefix", prefix, fs, Ink(), new Vector2(0f, 0f), new Vector2(56f, 24f));
            x += 54f;
            if (emptyText != null)
            {
                UiKit.Label(row, "empty", emptyText, fs, Ink(), new Vector2(x, 0f), new Vector2(40f, 24f));
                return;
            }
            foreach (var c in chips)
            {
                var w = c.Text.Length * fs * 0.95f + 14f;
                if (c.Bg == null)                          // 物品名：纯文字，不带底框、不带色
                {
                    UiKit.Label(row, "name", "「" + c.Text + "」", fs, Ink(), new Vector2(x, 0f), new Vector2(w + 22f, 24f));
                    x += w + 24f;
                }
                else                                       // 标签：纯色圆角底框 ＋ 对比色文字
                {
                    var bg = c.Bg.Value;
                    var img = UiKit.Panel(row, "chip", new Vector2(x, 1f), new Vector2(w, 22f), "chip_bg", bg);
                    img.sprite = UiKit.RoundRect();
                    img.type = Image.Type.Sliced;
                    UiKit.Label(img.transform, "t", c.Text, fs, UiKit.InkOn(bg),
                                Vector2.zero, new Vector2(w, 22f), TextAnchor.MiddleCenter);
                    x += w + 6f;
                }
                if (x > row.sizeDelta.x) break;
            }
        }

        // ------------------------------------------------------------------ 规则（照 01 篇）
        Mode CurrentMode()
        {
            if (!_state.Opened) return Mode.Closed;
            var staged = Staged();
            if (staged.Exists(i => i.Origin == Zone.Npc)) return Mode.Buy;              // 买入优先
            if (staged.Exists(i => i.Origin == Zone.Floor && _state.IsWanted(i))) return Mode.Sell;
            return staged.Count > 0 ? Mode.Blocked : Mode.None;
        }

        List<ItemInstance> Staged() => _state.Items.FindAll(i => i.Zone == Zone.Counter);

        List<ItemInstance> Settleable(Mode mode)
        {
            var staged = Staged();
            if (mode == Mode.Buy) return staged.FindAll(i => i.Origin == Zone.Npc);
            if (mode == Mode.Sell) return staged.FindAll(i => i.Origin == Zone.Floor && _state.IsWanted(i));
            return new List<ItemInstance>();
        }

        int Total(Mode mode)
        {
            var sum = 0;
            var sell = mode == Mode.Sell;                    // 方向：卖出读 price_sell×加价，买入读 price_buy
            foreach (var it in Settleable(mode)) sum += _state.Price(it, sell);
            return sum;
        }

        string ModeText(Mode mode)
        {
            switch (mode)
            {
                case Mode.Buy: return Tables.T("mode_buy", "出售");      // 分区条写**客人的动作**
                case Mode.Sell: return Tables.T("mode_sell", "购买");
                case Mode.Blocked: return Tables.T("mode_blocked", "不可交易");
                case Mode.Closed: return Tables.T("mode_closed", "未开业");
                default: return Tables.T("mode_none", "无可交易");
            }
        }

        int LeftCount() => _state.RemainingToday();

        /// <summary>
        /// **结业是否解锁**（03 篇《结业收口规则》／01 篇《结束营业规则》，本人 2026-12-09）：
        /// **今天抽到的客人全部都上场接待过、并且都已离场**才算解锁；
        /// **结业必须玩家手动点**——解锁只是把按钮点亮，不会自动结业。
        /// </summary>
        public bool CanCloseNow => _state.CustomersDone >= _state.CustomersToday && !_state.CustomerPresent;

        // ------------------------------------------------------------------ 交互（先接三个，证明"代码生成的界面点得动"）
        // ---- 价格来源（照 HTML 的 priceBreakdown 逐条搬过来）----
        /// <summary>① 方向基准价（已含品质倍率，不含商店加价与需求倍率）。</summary>
        int BasePriceOf(ItemInstance it, bool sell) => _state.DirectionBasePrice(it, sell);

        /// <summary>商店默认加价（只对卖出有效）。</summary>
        float ShopMarkup => _state.ShopMarkup;

        /// <summary>来源条 + 修正行。**值为默认的不写、方向不对的不写**（照 01 篇）。</summary>
        (string src, List<string> mods, bool hasMods) PriceBreakdown(ItemInstance it, bool sell)
        {
            var src = sell ? Tables.T("src_market", "市场与商人")
                           : (_state.CurrentNpc != null ? _state.CurrentNpc.Name + " 的开价" : "客人开价");
            var mods = new List<string> { "基础价格 " + BasePriceOf(it, sell) + " μ" };
            if (sell && Mathf.Abs(ShopMarkup - 1f) > 0.0001f)
                mods.Add("− " + Tables.T("mod_markup", "商店默认加价") + " (+" + Mathf.RoundToInt((ShopMarkup - 1f) * 100f) + "%)");
            // 17 篇：环境事件修正逐条列在商店默认加价正下方（只列今天命中该物品该方向的生效状态）
            foreach (var m in EnvEngine.PriceModifiers(_state, it != null ? it.Def : null, sell))
            {
                var rate = m.sum;
                mods.Add("− 环境事件·" + (m.env != null ? m.env.Name : "?")
                         + " (" + (rate >= 0 ? "+" : "") + Mathf.RoundToInt(rate * 100f) + "%)");
            }
            if (_state.WantRateApplies(it))
                mods.Add("× 客人需求 (" + _state.CurrentEvent.WantRate.ToString("0.##") + ")");
            var factionRate = _state.CurrentNpc != null ? FactionEngine.PriceRate(_state, _state.CurrentNpc.Id, sell) : 0f;
            if (Mathf.Abs(factionRate) > 0.0001f)
                mods.Add("− 势力声望 (" + (factionRate >= 0 ? "+" : "") + Mathf.RoundToInt(factionRate * 100f) + "%)");
            return (src, mods, mods.Count > 1);
        }

        /// <summary>自测用：某件物品在当前面板方向下的价格修正行（不含来源条）。</summary>
        public List<string> PriceModsNow(ItemInstance it, bool sell) => PriceBreakdown(it, sell).mods;

        // ---- 给自测（命令行）用的公开接口 ----
        public Mode ModeNow => CurrentMode();
        public int TotalNow => Total(CurrentMode());
        public int LeftCountNow => LeftCount();
        /// <summary>右上角那行字（自测用）：**开业前是空串**——开业那一刻才有数。</summary>
        public string LeftTextNow => _leftCount != null ? _leftCount.text : "";
        public int SettleableNow => Settleable(CurrentMode()).Count;
        public void ClickShop() => OnShopButton();
        public void ClickNext() => OnNextCustomerClick();
        /// <summary>【赶走】按钮是否可见（它同时承担"请下一位"，已无独立的【下一位】按钮）。</summary>
        public bool NextButtonVisible => _btnLeave != null && _btnLeave.gameObject.activeSelf;

        /// <summary>那个合并按钮此刻的字（自测用：没人应显示"下一位"、有人应显示"赶走"）。</summary>
        public string LeaveButtonText => _btnLeave != null && _btnLeave.GetComponentInChildren<Text>() != null
            ? _btnLeave.GetComponentInChildren<Text>().text : "";

        /// <summary>确保回到"营业中 ＋ 客人在场"（自测用：营业中且没人时，先结束营业再开业）。</summary>
        public void ReopenWithCustomer()
        {
            if (_state.Opened && LeftCount() > 0) { Refresh(); return; }
            if (_state.Opened) OnShopButton();      // 先结束营业
            OnShopButton();                          // 再开业
        }
        public void ClickPrimary() => OnPrimary();
        public void ClickLeave() => OnLeaveClick();
        public void ClickSleep() => OnSleepClick();
        public void TogglePanel(bool open) { PanelOpen = open; Refresh(); }
        /// <summary>某件货的屏幕中心（给自测模拟框选/拖动）。</summary>
        public Vector2 ItemScreenPoint(ItemInstance it)
        {
            if (it == null || !_itemViews.TryGetValue(it.Id, out var rt)) return Vector2.zero;
            var w = rt.TransformPoint(new Vector3(rt.rect.width * 0.5f, -rt.rect.height * 0.5f, 0f));
            return RectTransformUtility.WorldToScreenPoint(null, w);
        }

        /// <summary>当前拖动带着几件（组拖用）。</summary>
        public int DragOffsets => _dragOffset.Count;

        public void SelectedAdd(ItemInstance it) { if (it != null && !Selected.Contains(it)) Selected.Add(it); }
        public int SelectedCount => Selected.Count;

        /// <summary>某区第 (col,row) 格中心的屏幕坐标（给自测精确落点用）。</summary>
        public Vector2 CellScreenPoint(Zone z, int col, int row)
        {
            if (!_zones.TryGetValue(z, out var rt)) return Vector2.zero;
            if (!_zoneRows.ContainsKey(z)) return Vector2.zero;
            float cp = GridCell, gap = GridGap;
            var local = new Vector3(col * (cp + gap) + cp * 0.5f, -(row * (cp + gap) + cp * 0.5f), 0f);
            return RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(local));
        }

        /// <summary>某件容器内第 (col,row) 格中心的屏幕坐标（自测用）。</summary>
        public Vector2 CellScreenPointInBox(ItemInstance container, int col, int row)
        {
            var w = _wins.Find(x => x.Container == container);
            if (w?.Grid == null) return Vector2.zero;
            var local = new Vector3(col * (w.Cell + w.Gap) + w.Cell * 0.5f, -(row * (w.Cell + w.Gap) + w.Cell * 0.5f), 0f);
            return RectTransformUtility.WorldToScreenPoint(null, w.Grid.TransformPoint(local));
        }

        /// <summary>某区域中心的屏幕坐标（给自测模拟拖动用）。</summary>
        public Vector2 ZoneCenterScreen(Zone z)
        {
            var rt = _zones[z];
            var world = rt.TransformPoint(new Vector3(rt.rect.width * 0.5f, -rt.rect.height * 0.5f, 0f));
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        /// <summary>立绘（含剪影）现在可见吗——自测用。</summary>
        /// <summary>NPC 物品柜台上现在有几件（自测用）。</summary>
        public int NpcShelfCount => _state.Items.FindAll(i => i.Zone == Zone.Npc).Count;

        public bool PortraitVisible =>
            (_portraitShape != null && _portraitShape.gameObject.activeSelf) ||
            _portraitParts.Exists(g => g != null && g.activeSelf);
        public string BubbleText => _bubble != null ? _bubble.text : "";
        public int TradeLogCount => TradeLog.Count;
        public string NameText => _npcName != null ? _npcName.text : "";

        public bool PanelVisible => _panel != null && _panel.gameObject.activeSelf;
        public bool OpenButtonVisible => _tpOpenBtn != null && _tpOpenBtn.gameObject.activeSelf;
        public bool HasButton(string name)
        {
            foreach (var t in _root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return true;
            return false;
        }

        /// <summary>自测用：按名字触发一个界面按钮的 onClick（等同于真的点一下）。</summary>
        public bool PressButton(string name)
        {
            foreach (var b in _root.GetComponentsInChildren<Button>(true))
                if (b.name == name && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return true; }
            return false;
        }

        void OnShopButton()
        {
            if (_state.GameOver) return;
            if (!_state.Opened)
            {
                // SY-19：夜间窗口遮住了主界面；调试/自测直接调用时等价于先回到白天再开业
                if (_state.NightStage != 0 || _nightWin != NightWindow.None) ExitNightToDay();
                _state.Opened = true;
                // **03 篇《开业抽取规则》：开业那一刻抽今天的事件（只抽这一次）**——今天接待几位 ＝ 事件数
                var drew = _state.BeginDay();
                Debug.Log($"[柜台] 开业：抽到今天 {drew} 件事（第 {_state.Day} 天）");
                // **开业只"开门"**：客人不会自己来（要玩家点【下一位】请他上场）——本人 2026-12-04
                _state.CustomerPresent = false;
                // 开业只"开门"：**客人不会自己来**，要玩家点【下一位】请他上场（本人 2026-12-04）
                if (_bubble != null) _bubble.text = Tables.T("bubble_opened", "开门了。点【下一位】请客人上场。");
                var shown = _state.Items.FindAll(i => i.Zone == Zone.Display).Count;
                Debug.Log($"[柜台] 开业：门开了；展示柜锁定 {shown} 件（展示加成按招牌篇算）。**客人要手动点【下一位】请**");
            }
            else
            {
                // 结业门控（本人 2026-12-09）：**没解锁就不响应点击**——原来"点了飘字「还有客人没走完」"已删
                if (!CanCloseNow) { Debug.Log("[柜台] 结束营业：未解锁（客人没全部接待过），点击不生效"); return; }
                _state.Opened = false;
                NightEnterAfterClose();                 // SY-19：进入 ③ 夜间行动并打开《夜间行动》
                Debug.Log("[柜台] 结束营业：进入夜间行动（手动结业）");
            }
            Refresh();
        }

        /// <summary>【赶走】按钮：**台上有人就赶走，没人就请下一位**（本人 2026-12-10 把【下一位】并进来了）</summary>
        void OnLeaveOrNext()
        {
            if (_state.GameOver) return;
            if (_state.CustomerPresent) OnLeaveClick();
            else OnNextCustomerClick();
        }

        /// <summary>点【窗口与立绘】区域＝推进对话（**对话按钮已删**，本人 2026-12-10）；遇到选项才停（等对话篇）</summary>
        void OnTalkAreaClick() => OnDialogClick();

        /// <summary>对话：走《对话与选项》（SY-09）。11 篇第 1 阶段：台词／选项／条件／效果已接（见 Core/Story.cs）。</summary>
        void OnDialogClick()
        {
            if (_state.GameOver) return;
            // ① 台词／选项进行中：点【窗口与立绘】＝翻下一句；遇到选项就停（等点选项按钮）
            if (_dlg != null && _dlg.Active)
            {
                if (_dlg.WaitingChoice) return;
                _dlg.Advance();
                RefreshDialogueUi();
                return;
            }
            // ② 离场告别台词（离开对话留在气泡里慢慢翻）
            if (_bubbleIdx + 1 < _bubbleLines.Count) { _bubbleIdx++; ShowBubbleLine(_bubbleLines[_bubbleIdx]); return; }
            // ③ 台上有人、没在播对话：开口闲聊（取满足条件、还没说过的 chat 里优先级最高的一段）
            if (_state.CustomerPresent && _state.CurrentNpc != null && _dlg != null)
            {
                _dlg.Format = FormatStoryLine;
                if (_dlg.StartChat(_state.CurrentNpc.Id)) { RefreshDialogueUi(); return; }
                Debug.Log("[柜台] 对话：「" + _state.CurrentNpc.Name + "」今天没什么想说的。");
                return;
            }
            Debug.Log("[柜台] 对话：柜台前没人。");
        }

        /// <summary>11 篇：把对话运行器此刻的状态画到气泡与选项按钮上。</summary>
        void RefreshDialogueUi()
        {
            if (_dlg == null) return;
            if (!_dlg.Active) { SetOptionButtons(null); SyncDialogueTradeLock(); return; }
            if (!string.IsNullOrEmpty(_dlg.CurrentLine))
            {
                var label = _dlg.CurrentSpeakerLabel;
                if (_bubble != null) _bubble.text = string.IsNullOrEmpty(label) ? _dlg.CurrentLine : label + "\n" + _dlg.CurrentLine;
            }
            SetOptionButtons(_dlg.Options);
            SyncDialogueTradeLock();
        }

        /// <summary>12 篇《对话与交易互斥规则》：对话播放期间交易主按钮隐藏。</summary>
        void SyncDialogueTradeLock()
        {
            if (_tpBtn != null) _tpBtn.gameObject.SetActive(!(_dlg != null && _dlg.Active));
        }

        void ShowBubbleLine(DialogueViewLine line)
        {
            if (_bubble == null) return;
            var label = line.SpeakerLabel ?? "";
            _bubble.text = string.IsNullOrEmpty(label) ? line.Text : label + "\n" + line.Text;
        }

        void SetOptionButtons(List<DialogueOption> opts)
        {
            if (_optBtns == null) return;
            for (var i = 0; i < _optBtns.Length; i++)
            {
                if (_optBtns[i] == null) continue;
                var on = opts != null && i < opts.Count;
                _optBtns[i].gameObject.SetActive(on);
                if (on) UiKit.SetLabel(_optBtns[i], opts[i].Text ?? "");
            }
        }

        void OnDialogueOption(int i)
        {
            if (_dlg == null) return;
            _dlg.Choose(i);
            if (_dlg.PendingLeave)
            {
                // 12 篇《强制离开规则》：选项 effect 含 leave → 立即中止对话并走离场
                var extras = _dlg.TakeForcedLeaveExtras();
                OnLeaveClick(extras);
                return;
            }
            RefreshDialogueUi();
        }

        /// <summary>台词占位符（{attract}／{items}）按台上这件事换中文——到来对话与运行器共用。</summary>
        string FormatStoryLine(string raw)
        {
            var ev = _state.CurrentEvent;
            var attract = ev != null ? string.Join("／", AttractNamesOf(ev)) : "";
            var items = ev != null ? ItemNamesOf(ev) : "";
            return (raw ?? "").Replace("{attract}", attract).Replace("{items}", items);
        }

        // 自测用：当前气泡／选项的状态
        public string DialogueCurrentLine => _dlg != null ? _dlg.CurrentLine : "";
        public bool DialogueActiveNow => _dlg != null && _dlg.Active;
        public bool DialogueWaitingChoice => _dlg != null && _dlg.WaitingChoice;
        public int DialogueOptionCountNow => _dlg != null && _dlg.Options != null ? _dlg.Options.Count : 0;
        public string DialogueOptionTextNow(int i)
            => _dlg != null && _dlg.Options != null && i >= 0 && i < _dlg.Options.Count ? (_dlg.Options[i].Text ?? "") : "";
        public void ClickDialogueOption(int i) => OnDialogueOption(i);
        public void ClickTalkArea() => OnDialogClick();

        /// <summary>睡袋：结束一天。夜里那两段（夜间行动／夜间生产）还没接。</summary>
        void OnSleepClick()
        {
            if (_state.GameOver) return;
            // SY-19 v2：白天禁睡——只有结束营业并进入夜晚（NightStage>=1）才允许跨天
            if (_state.Opened || _state.NightStage < 1)
            {
                ShowToast(Tables.T("night_sleep_day_blocked", "白天不能睡觉，先结束营业"));
                Debug.Log("[柜台] 睡袋：白天/未结束营业不能睡觉（需先结束营业进入夜间）");
                return;
            }
            if (_nightWin == NightWindow.Explore || (_state.Run != null && !_state.Run.IsFinished))
            {
                Debug.Log("[柜台] 睡袋：《探险进行中》不能离开，先完成本次探险");
                return;
            }
            // 新的一天：**清掉今天的计划**——今天演哪几件事，**次日【开业】那一刻再抽**（03 篇）
            _state.RollNightReport();
            _state.Day++;
            _state.ResetDay();
            EnvEngine.OnNewDay(_state);               // 17 篇：进入新的一天先做随机抽取与到期结算
            // 11 篇：新的一天清掉对话运行器的瞬时状态（熟识度／旗子照旧跨天保留）
            if (_dlg != null) _dlg.Reset();
            SetOptionButtons(null);
            _bubbleLines.Clear(); _bubbleIdx = 0;
            ExitNightToDay();                         // SY-19：关掉夜间窗口、清瞬时探险状态、NightStage=0
            ExpeditionEngine.OnNewDay(_state);        // SY-19：到期回池 → explored_tonight=0 → 刷候选
            if (_bubble != null) _bubble.text = $"第 {_state.Day} 天。点【开业】看今天要来几位。";
            // **过夜：垃圾桶清空**（02 篇《丢弃规则》——进新的一天那一刻永久移除）
            var cleared = _state.ClearTrash();
            // ★ 06《每晚工作量与进度规则》：过夜时在制活件推进一夜、扣维护费、满额当夜出品（07：处理过夜）
            var craftLog = CraftEngine.OnNight(_state);
            if (!string.IsNullOrEmpty(craftLog)) Debug.Log("[机械] 过夜：" + craftLog);
            if (_source != null && !_state.Items.Contains(_source)) _source = null;
            Selected.RemoveAll(x => !_state.Items.Contains(x));
            if (cleared > 0) ShowToast(Tables.T("toast_trash_cleared", "垃圾桶已清空"));
            Debug.Log($"[柜台] 睡袋：进入第 {_state.Day} 天；垃圾桶清掉 {cleared} 件（夜间两段还没接）");
            Refresh();
            AutoSaveOnNewDay();       // 18 篇：每天结束进入下一天完成时自动保存当前槽（静默）
        }

        /// <summary>客人离场：**立绘与剪影隐藏** ＋ 名字回「柜台空闲」＋ 播离场台词（01 篇《客人离开规则》）。</summary>
        void HideCustomer()
        {
            _state.CustomerPresent = false;
            if (_portraitShape != null) _portraitShape.gameObject.SetActive(false);
            foreach (var go in _portraitParts) if (go != null) go.SetActive(false);
            _portraitRealArt = false;
            if (_npcName != null) _npcName.text = Tables.T("npc_idle", "柜台空闲");
            if (_bubble != null) _bubble.text = Tables.T("bubble_leave", "「好，我先走了。」");
        }

        /// <summary>点【下一位】：把名单里的下一位请上场，并**把他的货摆上 NPC 物品柜台**（本人 2026-12-04）。</summary>
        // ---------- 到来对话（`event.dialogue_arrive` → `dialogue` 表，§3.21 骨架落地；本人 2026-12-12） ----------
        readonly List<DialogueViewLine> _bubbleLines = new List<DialogueViewLine>();
        int _bubbleIdx;
        Button[] _optBtns;      // 11 篇：对话选项按钮（3 个）
        DialogueRunner _dlg;    // 11 篇：对话运行器（台词／选项／条件／效果）
        public string BubbleLineNow => _bubble != null ? _bubble.text : "";
        public int BubbleLineCount => _bubbleLines.Count;

        /// <summary>
        /// 这段到来对话该说什么（自测也走这里）：**模板在 `dialogue.lines`**，`{attract}`／`{items}` 由代码拼——
        /// `{attract}` 读招牌 `attract_seller` 的 `kind`／`tags`，再用 `item_kind.cn`／`tag_color.cn` 变中文
        /// （05 篇《归因与随机散客区分规则》：台词要能看出"他是被招牌招来的"）。
        /// </summary>
        public List<string> ArriveLines(Game.Data.Event ev)
        {
            var lines = new List<string>();
            if (ev == null || ev.DialogueArrive <= 0) return lines;
            var d = Tables.DialogueOf(ev.DialogueArrive);
            if (d == null) return lines;
            var dlines = Tables.LinesOfDialogue(d.Id);
            if (dlines == null || dlines.Count == 0) return lines;
            var attract = string.Join("／", AttractNamesOf(ev));
            var items = ItemNamesOf(ev);
            foreach (var ln in dlines)
                lines.Add((ln.Text ?? "").Replace("{attract}", attract).Replace("{items}", items));
            return lines;
        }

        /// <summary>这块招牌收的类（中文名，读表）——只算**他带来的货真命中**的那些。</summary>
        List<string> AttractNamesOf(Game.Data.Event ev)
        {
            var names = new List<string>();
            foreach (var b in _state.Signboards())
            {
                if (b.Def == null) continue;
                foreach (var e in Tables.EffectsOf(b.Def.Id))
                {
                    if (e.EffectType != "attract_seller") continue;
                    foreach (var kv in (e.EffectParams ?? "").Split(';'))
                    {
                        var i = kv.IndexOf('=');
                        if (i <= 0) continue;
                        var k = kv.Substring(0, i).Trim();
                        var v = kv.Substring(i + 1).Trim();
                        if (k == "kind")
                            foreach (var kind in v.Split(new[] { ',', '，' }, System.StringSplitOptions.RemoveEmptyEntries))
                            {
                                var cn = Tables.KindCnOf(kind.Trim());
                                if (!names.Contains(cn) && MatchesEvent(ev, kind.Trim(), false)) names.Add(cn);
                            }
                        else if (k == "tags")
                            foreach (var tag in v.Split(new[] { ',', '，' }, System.StringSplitOptions.RemoveEmptyEntries))
                            {
                                var cn = TagCn(tag.Trim());
                                if (!names.Contains(cn) && MatchesEvent(ev, tag.Trim(), true)) names.Add(cn);
                            }
                    }
                }
            }
            return names;
        }

        static bool MatchesEvent(Game.Data.Event ev, string want, bool byTag)
        {
            if (ev?.ItemIds == null) return false;
            foreach (var id in ev.ItemIds)
            {
                var d = Tables.Item(id);
                if (d == null) continue;
                if (byTag ? ItemRules.HasTag(d, want) : d.Kind == want) return true;
            }
            return false;
        }

        string ItemNamesOf(Game.Data.Event ev)
        {
            var names = new List<string>();
            if (ev?.ItemIds != null)
                foreach (var id in ev.ItemIds)
                {
                    var d = Tables.Item(id);
                    if (d != null) names.Add(d.Name);
                }
            return string.Join("、", names);
        }

        /// <summary>
        /// **立绘显示规则（2026-12-27）**：立绘高 = portrait 框高 × zoom（全局 ui_theme.portrait_zoom，
        /// 再乘 npc_art_layout 按立绘名的倍率），顶端对齐、水平居中，再叠全局偏移与按立绘名偏移。
        /// 超出容器的部分由 RectMask2D 裁掉（下缘＝portrait_clip_y，一般是外侧 NPC 桌顶）。
        /// </summary>
        void LayoutPortrait(Sprite sp, string artName)
        {
            if (sp == null || _portraitShape == null) return;
            var zoom = UiSkin.ThemeFloat("portrait_zoom", 1f);
            var dx = UiSkin.ThemeFloat("portrait_offset_x", 0f);
            var dy = UiSkin.ThemeFloat("portrait_offset_y", 0f);
            var ov = Tables.ArtLayout(artName);
            if (ov != null)
            {
                if (ov.Zoom > 0f) zoom *= ov.Zoom;
                dx += ov.OffsetX;
                dy += ov.OffsetY;
            }
            zoom = Mathf.Max(0.05f, zoom);
            PortraitZoomNow = zoom;
            var h = _portraitFrameH * zoom;
            var aspect = sp.rect.height > 0f ? sp.rect.width / sp.rect.height : 1f;
            var w = h * aspect;
            var rt = _portraitShape.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2((_portraitFrameW - w) * 0.5f + dx, -dy);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>没立绘的演员：把立绘节点还原成占位底（整框、无色），剪影由 _portraitParts 画。</summary>
        void ResetPortraitPlaceholder()
        {
            PortraitZoomNow = 0f;
            if (_portraitShape == null) return;
            var rt = _portraitShape.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(_portraitFrameW, _portraitFrameH);
            _portraitShape.sprite = null;
            _portraitShape.preserveAspect = false;
            _portraitShape.color = new Color(0.30f, 0.34f, 0.30f);
        }

        void OnNextCustomerClick()
        {
            if (!_state.Opened) { Debug.Log("[柜台] 先【开业】。"); return; }
            if (_state.CustomerPresent) { Debug.Log("[柜台] 先把台上这位送走，再叫下一位。"); return; }
            if (_state.RemainingToday() == 0) { Debug.Log("[柜台] " + Tables.T("no_more_customers", "今天没有客人了。")); return; }
            // **03 篇《演出顺序规则》：取下一件事，由它的 `npc_id` 带出演员**；预算与期望都从事件读
            var ev = _state.TakeNext();
            if (ev == null) { Debug.Log("[柜台] " + Tables.T("no_more_customers", "今天没有客人了。")); return; }
            _state.CustomerPresent = true;
            // **他带来的货读事件**（`event.item_ids`，**可多件**；本人 2026-12-09 定"多人多件、不写死"）
            var placed = _state.StockUp(_map, ev.ItemIds);
            // **赠送**（03 篇《赠送事件规则》）：货先摆他的柜台、标成"待交付"，交付那一刻才移到交易柜台
            // ⚠️ 现在没有对话系统，所以**到来即交付**（Refresh 里立刻挪）；对话篇落地后改成"台词播完那一刻"
            if (ev.TradeKind == "gift")
                foreach (var it in placed) it.GiftPending = true;
            if (_portraitShape != null) _portraitShape.gameObject.SetActive(true);
            foreach (var go in _portraitParts) if (go != null) go.SetActive(true);
            // 正式立绘：**由事件决定这一场用哪张**（`event.npc_art`，留空＝`npc.art` 默认，本人 2026-12-10），
            // 前缀见 ui_theme.npc_sprite_prefix；并把剪影占位藏起来
            var artName = UiSkin.PortraitArtName(_state.CurrentNpc, ev.NpcArt);
            var portraitArt = UiSkin.NpcPortrait(_state.CurrentNpc, ev.NpcArt);
            if (portraitArt != null && _portraitShape != null)
            {
                _portraitRealArt = true;
                _portraitShape.sprite = portraitArt;
                _portraitShape.type = Image.Type.Simple;
                _portraitShape.preserveAspect = true;
                _portraitShape.color = Color.white;
                LayoutPortrait(portraitArt, artName);   // 全局放大/偏移 ＋ 按立绘名覆盖
                foreach (var go in _portraitParts) if (go != null) go.SetActive(false);
            }
            else
            {
                _portraitRealArt = false;      // 没立绘的演员：照旧用剪影占位
                ResetPortraitPlaceholder();
            }
            if (_npcName != null && _state.CurrentNpc != null) _npcName.text = _state.CurrentNpc.Name;
            // **到来台词**：有 `dialogue_arrive` 就交给对话运行器（会翻页、会停选项、会执行效果）；
            // 没有就退回原来的占位句。专属入场 `npc.entrance`（有的话）播在这段对话最前面。
            _bubbleLines.Clear(); _bubbleIdx = 0;
            if (_dlg != null) _dlg.Format = FormatStoryLine;
            var entrance = _state.CurrentNpc != null ? _state.CurrentNpc.Entrance : "";
            if (ev.DialogueArrive > 0 && _dlg != null && _dlg.Start(ev.DialogueArrive, entrance))
            {
                RefreshDialogueUi();
            }
            else
            {
                SetOptionButtons(null);
                // 12 篇《空对话与兜底规则》：没有可播段（id=0／查无此行／once 链全无可播段）
                // 显示默认占位句，不重显已播过的到来台词
                if (_bubble != null) _bubble.text = Tables.T("bubble_open", "「我看到了橱窗里的三瓶醒神药水。」");
            }
            Debug.Log($"[柜台] 下一位上场：{(_state.CurrentNpc != null ? _state.CurrentNpc.Name : "?")} · 事件 {ev.Id}（{ev.TradeKind}）· 带来 {placed.Count} 件货");
            SettleCalendarVisit(ev);            // 日历到访：首日提醒只说话；缴费日当场结算（04 篇）
            Refresh();
        }

        void OnLeaveClick(List<DialogueViewLine> extraAfter = null)
        {
            // 11 篇：离开对话当场结算效果（置旗／熟识度不会因为少点一下而丢），台词留着在气泡里慢慢翻。
            var evLeave = _state.CurrentEvent;
            List<DialogueViewLine> leaveLines = null;
            if (_dlg != null)
            {
                _dlg.Format = FormatStoryLine;
                leaveLines = evLeave != null && evLeave.DialogueLeave > 0
                    ? _dlg.PlayLeave(evLeave.DialogueLeave) : null;
                if (leaveLines == null) _dlg.Reset();
            }
            SetOptionButtons(null);
            // 离场：台面上的货按 origin 退回原处（01 篇《客人离开规则》）
            foreach (var it in _state.Items.FindAll(i => i.Zone == Zone.Counter))
            {
                var back = it.Origin ?? Zone.Floor;
                if (_map.FindSpot(back, it.Col, it.Row, it.W, it.H, it, out var c, out var r)) MoveItem(it, back, c, r);
            }
            HideCustomer();                       // 立绘隐藏 ＋ 名字回「柜台空闲」＋ 离场台词
            // **他把自己货架上剩下的、以及他买走的，全部带走**（01 篇《客人离开规则》）
            foreach (var it in _state.Items.FindAll(i => i.Zone == Zone.Npc))
            {
                // 被买走/带走的货不再参与任何交互（包括装备态附魔源）
                if (it.Equipped) it.Equipped = false;
                if (_source == it) _source = null;
                Selected.Remove(it);
                _state.Items.Remove(it);
            }
            _state.CustomersDone++;    // 这位已经结束交易（右上角的数字减一）
            // 11 篇：离开对话的第一句盖过默认的「好，我先走了。」（剩下的句子点窗口区域往下翻）
            if (extraAfter != null && extraAfter.Count > 0)
            {
                if (leaveLines == null || leaveLines.Count == 0)
                {
                    leaveLines = new List<DialogueViewLine>
                    {
                        new DialogueViewLine(Tables.T("bubble_leave", "「好，我先走了。」"), "")
                    };
                }
                leaveLines.AddRange(extraAfter);
            }
            if (leaveLines != null && leaveLines.Count > 0)
            {
                _bubbleLines.Clear(); _bubbleLines.AddRange(leaveLines); _bubbleIdx = 0;
                ShowBubbleLine(leaveLines[0]);
            }
            Debug.Log("[柜台] 客人离场");
            Refresh();
        }

        void OnPrimary()
        {
            if (_state.GameOver) return;
            // 12 篇《对话与交易互斥规则》：对话播放期间交易关闭
            if (_dlg != null && _dlg.Active) return;
            _budgetBefore = _state.Budget;        // 记下交易前的预算，供交易记录算"超出折算"
            var mode = CurrentMode();
            var batch = Settleable(mode);
            if (batch.Count == 0)
            {
                Debug.Log(mode == Mode.Blocked ? "[柜台] " + Tables.T("not_wanted", "台面上的货客人都不收")
                                               : "[柜台] " + Tables.T("no_trade", "台面上没有可交易的货"));
                return;
            }
            var total = Total(mode);
            if (mode == Mode.Buy)
            {
                if (_state.Cash < total) { ShowToast(Tables.T("cant_afford", "钱不够，买不下这件货")); return; }
                _state.Cash -= total;
                _state.RecordDeal(total, 0);
                // **预算是动态的**（03 篇《到访事件配置规则》）：玩家买走他的货 → **他的预算按成交额增加**
                _state.Budget += total;
                var kept = false;
                foreach (var it in batch)
                {
                    // **主物品栏满不影响买入**（本人 2026-12-07）：成交照常，放不下的**留在交易柜台**
                    if (_map.FindSpot(Zone.Floor, it.Col, it.Row, it.Shape.W, it.Shape.H, it, out var c, out var r))
                    {
                        MoveItem(it, Zone.Floor, c, r);
                        it.Origin = null;
                    }
                    else
                    {
                        // 已经买下＝玩家的货；留在台面也必须可拖回/Ctrl 回主物品栏，不能 Origin=null 卡死。
                        kept = true;
                        it.Origin = Zone.Floor;
                    }
                }
                if (kept) ShowToast(Tables.T("toast_floor_full_kept", "主物品栏满了，货先留在台面"));
            }
            else
            {
                // **卖出前先确认 NPC 物品柜台放得下**：放不下就不成交（本人 2026-12-07）
                var snap = new List<(ItemInstance it, Zone z, int c, int r, string tag, Zone? org)>();
                foreach (var it in batch)
                {
                    snap.Add((it, it.Zone, it.Col, it.Row, it.Tag, it.Origin));
                    if (_map.FindSpot(Zone.Npc, it.Col, it.Row, it.Shape.W, it.Shape.H, it, out var c, out var r))
                    {
                        MoveItem(it, Zone.Npc, c, r);
                        it.Tag = "买走";     // **只有"结算卖出"这一条路**会给货打上"买走"（本人 2026-12-10 修）
                        if (it.Equipped) it.Equipped = false;
                        if (_source == it) _source = null;
                        Selected.Remove(it);
                    }
                    else
                    {
                        foreach (var s in snap) { s.it.Zone = s.z; s.it.Col = s.c; s.it.Row = s.r; s.it.Tag = s.tag; s.it.Origin = s.org; }
                        ShowToast(Tables.T("toast_npc_full", "他那边放不下了"));
                        Refresh();
                        return;
                    }
                }
                var earned = Mathf.Min(_state.Budget, total);
                _state.Cash += earned;
                _state.Budget -= earned;
                _state.RecordDeal(0, earned);
                foreach (var it in batch) it.Origin = null;
            }
            var who = _state.CurrentNpc != null ? _state.CurrentNpc.Name : "?";
            var folded = mode == Mode.Sell ? Mathf.Max(0, total - _budgetBefore) : 0;
            var npcNow = _state.CurrentNpc;
            FactionEngine.ApplyNpcFactionEffects(_state, npcNow);
            FactionEngine.ApplyOverBudget(_state, npcNow, folded);
            var foldedFame = mode == Mode.Sell ? FactionEngine.OverBudgetFame(_state, npcNow, folded) : 0f;
            var rec = "第" + _state.Day + "天 · " + who
                      + " · 买入" + (mode == Mode.Buy ? batch.Count : 0)
                      + "件 / 卖出" + (mode == Mode.Sell ? batch.Count : 0)
                      + "件 · 合计 " + total + " μ · 超出折算 " + foldedFame.ToString("0.##") + " 势力声望";
            TradeLog.Add(rec);                                        // 01 篇《交易记录规则》：每次结算记一条
            if (_bubble != null) _bubble.text = Tables.T("bubble_deal", "「交易完成。还有别的货吗？」");   // 成交台词
            Debug.Log("[柜台] 结算：" + rec);
            // 11 篇：成交后的对话挂点（预算用完且有 broke 对话 → 播 broke；否则播 dealt）。
            // 对话里的选项、置旗、熟识度都由 Core/Story.cs 的 DialogueRunner 跑。
            var dealEv = _state.CurrentEvent;
            if (dealEv != null && _dlg != null)
            {
                _dlg.Format = FormatStoryLine;
                var hook = (_state.Budget <= 0 && dealEv.DialogueBroke > 0) ? dealEv.DialogueBroke : dealEv.DialogueDealt;
                if (hook > 0 && _dlg.Start(hook)) RefreshDialogueUi();
                else SetOptionButtons(null);
            }
            Refresh();
        }

        // ===================== 02 篇：飘字 / 详情卡 / 右键菜单 / 装备态 / 垃圾桶 =====================

        RectTransform _toastRt; Text _toastText; float _toastUntil;
        RectTransform _tipRt; Text _tipText; ItemInstance _hoverItem; int _hoverRecipeId; float _hoverAt; bool _tipOn;
        RectTransform _menuRt; readonly List<Text> _menuLabel = new List<Text>();        readonly List<System.Action> _menuAct = new List<System.Action>();
        readonly List<GameObject> _menuRows = new List<GameObject>();
        ItemInstance _source;                       // 当前的"施加源"（组合第一件／装备态的长期选中）
        ItemInstance _processTool;                  // 研磨/萃取工具：加工态（长期选中）或一次性使用
        bool _processOnce;

        public bool ProcessToolArmed => _processTool != null;

        void CancelProcessTool()
        {
            _processTool = null;
            _processOnce = false;
            Refresh();
        }

        void ActivateProcessTool(ItemInstance tool, bool once)
        {
            if (tool?.Def == null || !Tables.HasUse(tool.Def.Id, "process")) return;
            _source = null;
            _processTool = tool;
            _processOnce = once;
            SetSelected(new List<ItemInstance> { tool });
            ShowToast(once ? "再点一件要加工的材料（使用一次）" : "加工态：点击材料加工；右键取消");
            Refresh();
        }

        bool TryProcessTarget(ItemInstance target)
        {
            if (_processTool?.Def == null || target?.Def == null) return false;
            var res = ItemProcessing.ProcessOne(_state, _map, _processTool, target);
            ShowToast(res.Message);
            if (res.Ok && _processOnce)
            {
                _processTool = null;
                _processOnce = false;
                Selected.Clear();
            }
            Refresh();
            return res.Ok;
        }

        public ItemInstance SourceOf => _source;
        public int TrashCount { get { var n = 0; foreach (var i in _state.Items) if (i.Zone == Zone.Trash) n++; return n; } }
        public int EquippedCount { get { var n = 0; foreach (var i in _state.Items) if (i.Equipped) n++; return n; } }
        public bool TooltipOn => _tipOn;
        public string TooltipText => _tipText != null ? _tipText.text : "";
        /// <summary>当前菜单上真正显示的项（`a|b|`），自测与排查用。</summary>
        public string MenuTexts
        {
            get
            {
                var s = "";
                foreach (var t in _menuLabel) if (t != null && t.gameObject.activeSelf && t.text.Length > 0) s += t.text + "|";
                return s;
            }
        }
        public bool MenuOpen => _menuRt != null && _menuRt.gameObject.activeSelf;

        (float x, float y, float w, float h) LayoutOr(string key, float x, float y, float w, float h)
        {
            if (Tables.Layout.TryGetValue(key, out var r)) return (r.X, r.Y, r.W, r.H);
            return (x, y, w, h);
        }

        void BuildOverlays02()
        {
            var tc = LayoutOr("toast", 660f, 880f, 600f, 36f);
            _toastRt = UiKit.Panel(_root, "toast", new Vector2(tc.x, tc.y), new Vector2(tc.w, tc.h),
                                   "mode_bar_bg", new Color(0.24f, 0.21f, 0.18f, 0.94f)).rectTransform;
            _toastText = UiKit.Label(_toastRt, "text", "", UiSkin.ThemePx("font_size_base", 17),
                                     new Color(0.97f, 0.94f, 0.86f), Vector2.zero, new Vector2(tc.w, tc.h), TextAnchor.MiddleCenter);
            _toastRt.gameObject.SetActive(false);

            var tp = LayoutOr("tooltip", 0f, 0f, 300f, 240f);
            _tipRt = UiKit.Panel(_root, "tooltip", Vector2.zero, new Vector2(tp.w, 120f),
                                 "tooltip_bg", new Color(0.12f, 0.12f, 0.10f, 0.97f)).rectTransform;
            _tipText = UiKit.Label(_tipRt, "text", "", UiSkin.ThemePx("font_size_small", 15),
                                   UiSkin.ThemeColor("tooltip_fg", new Color(0.94f, 0.91f, 0.82f)),
                                   new Vector2(10f, 8f), new Vector2(tp.w - 20f, 200f), TextAnchor.UpperLeft);
            _tipRt.gameObject.SetActive(false);

            var mp = LayoutOr("menu", 0f, 0f, 160f, 140f);
            _menuRt = UiKit.Panel(_root, "menu", Vector2.zero, new Vector2(mp.w, 40f),
                                  "menu_bg", new Color(0.15f, 0.14f, 0.12f, 0.98f)).rectTransform;
            for (var i = 0; i < 6; i++)
            {
                var idx = i;
                var btn = UiKit.Btn(_menuRt, "menu-" + i, "", UiSkin.ThemePx("font_size_small", 15),
                                    new Vector2(4f, 4f + i * 32f), new Vector2(mp.w - 8f, 30f), () => OnMenuIndex(idx),
                                    "menu_bg", new Color(0.21f, 0.20f, 0.17f));
                var lbl = btn.GetComponentInChildren<Text>();
                if (lbl != null) lbl.color = UiSkin.ThemeColor("menu_fg", new Color(0.95f, 0.92f, 0.84f));
                _menuLabel.Add(lbl);
                _menuRows.Add(btn.gameObject);
            }
            _menuRt.gameObject.SetActive(false);
        }

        // ---------- 飘字 ----------

        public void ShowToast(string msg)
        {
            if (_toastText == null || string.IsNullOrEmpty(msg)) return;
            _toastText.text = msg;
            _toastRt.gameObject.SetActive(true);
            _toastRt.SetAsLastSibling();
            PositionToastForScreen();
            _toastUntil = Time.unscaledTime + 2.4f;
        }

        /// <summary>飘字当前显示的原文（自测用：验「收到了〈人名〉赠送的〈物品名〉」）。</summary>
        public string ToastNow => _toastText != null ? _toastText.text : "";

        /// <summary>状态卡上的"第 N 天 · 星期几 · 日期"（自测用）。</summary>
        public string CardDayNow => _cardDay != null ? _cardDay.text : "";
        /// <summary>状态卡上的"距交租还有 X 天"（自测用）。</summary>
        public string CardRentNow => _cardRent != null ? _cardRent.text : "";

        /// <summary>每帧由输入层调用：飘字到期就收（**界面上真的能看见飘字**）。</summary>
        public void TickOverlays()
        {
            if (_toastRt != null && _toastRt.gameObject.activeSelf && Time.unscaledTime > _toastUntil)
                _toastRt.gameObject.SetActive(false);
        }

        // ---------- 详情卡（0.4 秒延迟，跟随鼠标） ----------

        public void TickHover(Vector2 screen)
        {
            TickOverlays();
            if (Dragging != null) { HideTip(); return; }
            if (MenuOpen) { HideTip(); return; }        // **菜单开着时不弹详情**（本人 2026-12-07）
            var hit = ItemAt(screen);
            if (hit == null) hit = MachinePotItemAt(screen);          // 液体容器位的「锅」文字图标：悬停看锅详情
            int rid = hit == null ? RecipeCardAt(screen) : 0;          // 已解锁配方列表（2×2 格）悬停看配方详情
            if (hit != _hoverItem || rid != _hoverRecipeId)
            {
                _hoverItem = hit; _hoverRecipeId = rid; _hoverAt = Time.unscaledTime; HideTip();
            }
            if (hit == null && rid == 0) return;
            if (!_tipOn)
            {
                if (Time.unscaledTime - _hoverAt >= 0.4f)
                {
                    if (hit != null) ShowTip(hit); else ShowRecipeTip(rid);
                }
                return;
            }
            MoveTip(screen);
        }

        public void HideTip() { _tipOn = false; if (_tipRt != null) _tipRt.gameObject.SetActive(false); }

        public void ShowTip(ItemInstance it)
        {
            if (_tipRt == null || it == null || it.Def == null) return;
            _tipText.text = TipText(it);
            var lines = _tipText.text.Split('\n').Length;
            _tipRt.sizeDelta = new Vector2(_tipRt.sizeDelta.x, 16f + lines * 22f);
            _tipOn = true;
            _tipRt.gameObject.SetActive(true);
            _tipRt.SetAsLastSibling();                         // 动态容器窗口后建会盖住详情卡：显示时提到最上
        }

        /// <summary>详情卡是否显示在某个容器窗口之上（自测用）。</summary>
        public bool TooltipAboveWindow(ItemInstance container)
        {
            var w = _wins.Find(x => x.Container == container);
            return _tipRt != null && _tipOn && (w?.Rt == null || _tipRt.GetSiblingIndex() > w.Rt.GetSiblingIndex());
        }

        /// <summary>某件物品图标中心点的屏幕坐标（自测模拟悬停用）。</summary>
        public Vector2 ItemViewScreenPoint(ItemInstance it)
        {
            if (it == null || !_itemViews.TryGetValue(it.Id, out var rt) || rt == null) return Vector2.zero;
            return RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
        }

        /// <summary>商品格上是否还常驻名字标签（有图标后应为 false；自测用）。</summary>
        public bool HasItemNameLabel(ItemInstance it)
        {
            if (it == null || !_itemViews.TryGetValue(it.Id, out var rt) || rt == null) return false;
            return rt.Find("name") != null;
        }

        /// <summary>把详情卡放到某个屏幕点旁边（截图/自测用）。</summary>
        public void ShowTipAt(ItemInstance it, Vector2 screen)
        {
            ShowTip(it);
            MoveTip(screen);
        }

        /// <summary>详情卡的正文（02 篇《悬停看详情规则》：**不写形状行**）。</summary>
        public string TipText(ItemInstance it)
        {
            if (it?.Def == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(it.Name).Append("   ").Append(it.Shape.W).Append('×').Append(it.Shape.H).Append('\n');
            // 类型：**带 `item_kind.color` 上色**（本人 2026-12-12）；能读到色值就上色，读不到只写中文
            var kindCn = KindName(it.Def);
            if (!string.IsNullOrEmpty(kindCn))
            {
                var kcol = Tables.ItemKinds.TryGetValue(it.Def.Kind ?? "", out var krow) ? krow.Color : null;
                var shown = string.IsNullOrEmpty(kcol) ? kindCn : "<color=" + kcol + ">" + kindCn + "</color>";
                sb.Append(Tables.T("lbl_kind", "类型")).Append(' ').Append(shown).Append('\n');
            }
            // 标签：中文名读 `tag_color.cn`、各用自己的 `tag_color.color` 上色，多个并列（不留英文原值）
            var tagParts = new List<string>();
            foreach (var raw in (it.Def.Tags ?? new List<string>()))
            {
                var tag = raw.Trim();
                if (tag.Length == 0) continue;
                var tr = Tables.TagColorOf(tag);
                var cn = tr != null && !string.IsNullOrEmpty(tr.Cn) ? tr.Cn : tag;
                tagParts.Add(string.IsNullOrEmpty(tr?.Color) ? cn : "<color=" + tr.Color + ">" + cn + "</color>");
            }
            if (tagParts.Count > 0) sb.Append(string.Join("   ", tagParts)).Append('\n');
            // ★ 07 界面：悬停生料显示「魔性：炽性（配霜晶）」；品质档位也显示
            var desc = it.Def.Desc ?? "";
            int mi = desc.IndexOf("魔性：", System.StringComparison.Ordinal);
            if (mi >= 0)
            {
                int end = desc.IndexOf('。', mi);
                if (end < 0) end = desc.IndexOf('\n', mi);
                var line = end > mi ? desc.Substring(mi, end - mi) : desc.Substring(mi);
                sb.Append(line.Trim()).Append('\n');
            }
            var qrow = Tables.QualityByLevel(it.Quality > 0 ? it.Quality : 1);
            sb.Append("品质：").Append(it.Quality > 0 ? it.Quality : 1).Append(" 档")
              .Append(qrow != null ? "（" + qrow.Name + "）" : "").Append('\n');
            sb.Append(Tables.T("lbl_price_base", "基础价格")).Append(' ').Append(it.Def.PriceBase).Append('\n');
            if (it.Def.LiquidCapacity > 0) sb.Append("液体容量：").Append(it.Def.LiquidCapacity).Append(" ml\n");
            if (it.Def.LiquidMl > 0) sb.Append("剩余液体：").Append(CraftEngine.LiquidMlOf(it)).Append(" ml\n");
            if (it.Def.WorkPerNight > 0) sb.Append("每晚工作量：").Append(it.Def.WorkPerNight).Append(" 点\n");
            foreach (var e in Tables.EffectsOf(it.Def.Id))
                sb.Append(UseLine(e)).Append('\n');
            // 05 篇《界面 - 左墙的招牌位》：招牌的详情卡要写明"收哪几类、招几位"
            if (it.Def.Kind == "signboard") sb.Append(SignboardLine(it.Def)).Append('\n');
            if (it.Def.ChargeMax > 0)
                sb.Append(Tables.T("lbl_charge", "剩余")).Append(' ').Append(it.Charge).Append('/').Append(it.Def.ChargeMax)
                  .Append(ItemRules.IsShell(it) ? "   " + Tables.T("lbl_shell", "空壳") : "").Append('\n');
            if (it.Equipped) sb.Append(Tables.T("lbl_equipped", "已装备")).Append('\n');
            if (it.Enchanted) sb.Append(Tables.T("lbl_enchanted", "已附魔")).Append('\n');
            if (!string.IsNullOrEmpty(it.AttrsText())) sb.Append(it.AttrsText()).Append('\n');
            if (ItemRules.IsContainer(it.Def))
            {
                sb.Append(ContainerKindCn(it.Def)).Append(" · ").Append(it.Def.InnerGrid);
                if (OpenBagItem != null && OpenBagItem.Id == it.Id)
                    sb.Append(" · ").Append(Tables.T("lbl_container_in", "里面")).Append(' ')
                      .Append(BagItemCount).Append(' ').Append(Tables.T("lbl_pieces", "件"));
                sb.Append('\n');
            }
            if (it.Zone == Zone.Trash) sb.Append(Tables.T("toast_trash_clear_hint", "明天会被清空")).Append('\n');
            return sb.ToString().TrimEnd('\n');
        }

        static string UseLine(ItemEffect e)
        {
            if (e.UseKind == "process")
            {
                var p = ItemRules.ParseParams(e.EffectParams ?? "");
                int.TryParse(p.TryGetValue("from", out var fs) ? fs : "", out var from);
                int.TryParse(p.TryGetValue("to", out var ts) ? ts : "", out var to);
                var fd = Tables.Item(from); var td = Tables.Item(to);
                string verb = e.EffectType == "extract" ? "萃取" : "研磨";
                return "· " + verb + "：" + (fd != null ? fd.Name : from.ToString()) + "→" + (td != null ? td.Name : to.ToString());
            }
            var t = e.UseKind == "open" ? "打开" : e.UseKind == "use" ? "使用" : e.UseKind == "equip" ? "装备"
                  : e.UseKind == "enchant" ? "附魔" : e.UseKind == "place" ? "摆放" : e.UseKind == "hold" ? "持有" : e.UseKind;
            var obj = string.IsNullOrEmpty(e.TargetKind) || e.TargetKind == "none" ? "" : "（对象：" + TagCnOf(e.TargetKind) + "）";
            var cost = ItemRules.CostOf(e);
            // **不带 `desc`**：那一列是写给人和策划看的（表结构里写明"不参与判定"），不该出现在玩家卡片上
            return "· " + t + obj + (cost > 0 ? "  消耗 " + cost : "");
        }

        /// <summary>
        /// 05 篇《收购招牌规则》：这块招牌**收哪几类、招几位**——从 `item_effect` 的
        /// `attract_seller` 参数拼 `kind=`／`tags=`（用中文名），写进详情卡。
        /// </summary>
        public string SignboardLine(Item def)
        {
            if (def == null) return "";
            foreach (var e in Tables.EffectsOf(def.Id))
            {
                if (e.EffectType != "attract_seller") continue;
                var parts = new List<string>();
                var count = 1;
                foreach (var kv in (e.EffectParams ?? "").Split(';'))
                {
                    var i = kv.IndexOf('=');
                    if (i <= 0) continue;
                    var key = kv.Substring(0, i).Trim();
                    var val = kv.Substring(i + 1).Trim();
                    if (val.Length == 0) continue;
                    if (key == "kind")
                        foreach (var k in val.Split(new[] { ',', '，' }, System.StringSplitOptions.RemoveEmptyEntries))
                            parts.Add(Tables.KindCnOf(k.Trim()));
                    else if (key == "tags")
                        foreach (var t in val.Split(new[] { ',', '，' }, System.StringSplitOptions.RemoveEmptyEntries))
                            parts.Add(TagCn(t.Trim()));
                    else if (key == "count" && int.TryParse(val, out var n)) count = n < 0 ? 0 : n;
                }
                var body = parts.Count > 0 ? string.Join(" · ", parts) : Tables.T("sign_no_kind", "没写收哪几类");
                return Tables.T("sign_receive", "收购") + " " + body + " · " +
                       F("sign_count", "每块招 {0} 位", count);
            }
            return Tables.T("sign_no_effect", "这块招牌没有收法");
        }

        /// <summary>标签的中文名（读 `tag_color`；没登记就用原值）。</summary>
        public string TagCn(string tag) => TagCnOf(tag);

        /// <summary>同上，静态版：详情卡的「对象：武器」也走它（**卡片上不留英文原始值**，本人 2026-12-12）。</summary>
        public static string TagCnOf(string tag)
        {
            var row = Tables.TagColorOf(tag);
            return row != null && !string.IsNullOrEmpty(row.Cn) ? row.Cn : tag;
        }

        /// <summary>
        /// 物品类型的中文名：**读数据**——`item.kind_cn`（导出时由 `item_kind` 按 `kind` 解析，
        /// 见 `Tools/export-tables.py` 的 `FORMULA_LOOKUPS`）；这一列为空再退回 `item_kind.cn`。
        /// **代码里不再写一份 switch**（原来那份连带 `ui_text` 的 `kind_*` fallback，2026-12-12 删）。
        /// </summary>
        public static string KindName(Item def)
        {
            if (def == null) return "";
            return string.IsNullOrEmpty(def.KindCn) ? Tables.KindCnOf(def.Kind) : def.KindCn;
        }

        void MoveTip(Vector2 screen)
        {
            if (_tipRt == null) return;
            const float pad = 16f;
            var size = _rootRt.rect.size;
            var w = _tipRt.sizeDelta.x; var h = _tipRt.sizeDelta.y;
            var x = screen.x + pad; var y = screen.y + pad;
            if (x + w > size.x) x = screen.x - pad - w;      // 贴边改到光标另一侧
            if (y + h > size.y) y = screen.y - pad - h;
            var tl = RootTopLeftOf(screen);
            _tipRt.anchoredPosition = new Vector2(tl.x + (x - screen.x), -(tl.y + (y - screen.y)));
        }

        /// <summary>屏幕点 → _root 里"左上为原点、y 向下"的坐标。</summary>
        Vector2 RootTopLeftOf(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRt, screen, null, out var local);
            var size = _rootRt.rect.size;
            return new Vector2(local.x + size.x * 0.5f, size.y * 0.5f - local.y);
        }

        // ---------- 右键菜单（物品／区域两种） ----------

        void ShowMenu(Vector2 screen, List<(string text, System.Action act)> entries)
        {
            if (_menuRt == null) return;
            _menuAct.Clear();
            for (var i = 0; i < _menuRows.Count; i++)
            {
                var on = i < entries.Count;
                _menuRows[i].SetActive(on);
                _menuLabel[i].text = on ? entries[i].text : "";
            }
            for (var i = 0; i < entries.Count && i < 6; i++) _menuAct.Add(entries[i].act);
            _menuRt.sizeDelta = new Vector2(_menuRt.sizeDelta.x, 8f + entries.Count * 32f);
            var tl = RootTopLeftOf(screen);
            var size = _rootRt.rect.size;
            var w = _menuRt.sizeDelta.x; var h = _menuRt.sizeDelta.y;
            var x = tl.x + 4f; var y = tl.y + 4f;
            if (x + w > size.x) x = tl.x - w - 4f;
            if (y + h > size.y) y = tl.y - h - 4f;
            _menuRt.anchoredPosition = new Vector2(x, -y);
            _menuRt.gameObject.SetActive(true);
            _menuRt.SetAsLastSibling();                        // 菜单要压在同层容器窗口／机械窗上面
        }

        public void HideMenu() { if (_menuRt != null) _menuRt.gameObject.SetActive(false); }

        /// <summary>光标下的**容器物品**（排除正在拖的那件）——拖到它上面松手就放进去。</summary>
        public ItemInstance ContainerUnder(Vector2 screen, ItemInstance exclude)
        {
            foreach (var it in _state.Items)
            {
                if (it == exclude || it.Def == null || !ItemRules.IsContainer(it.Def)) continue;
                if (!_itemViews.TryGetValue(it.Id, out var rt) || rt == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null)) return it;
            }
            return null;
        }

        /// <summary>把这件容器的内网格规格登记进占位表（窗口没开也要能判"放不放得下"）。</summary>
        void EnsureBoxSize(ItemInstance container)
        {
            if (container?.Def == null || string.IsNullOrEmpty(container.Def.InnerGrid)) return;
            Tables.ParseSize(container.Def.InnerGrid, out var c, out var r);
            if (c > 0 && r > 0) _map.SetBoxSize(container.Id, c, r);
        }

        /// <summary>光标是不是压在菜单上（压在菜单上时左键要交给按钮，不许先把菜单藏了）。</summary>
        public bool PointerOverMenu(Vector2 screen)
            => _menuRt != null && _menuRt.gameObject.activeSelf
               && RectTransformUtility.RectangleContainsScreenPoint(_menuRt, screen, null);

        /// <summary>点菜单第 i 项（自测用；等于用户点那一下）。</summary>
        public void ClickMenuItem(int i) => OnMenuIndex(i);

        void OnMenuIndex(int i)
        {
            var act = (i >= 0 && i < _menuAct.Count) ? _menuAct[i] : null;
            HideMenu();
            act?.Invoke();
        }

        /// <summary>物品菜单：使用 / 装备（或取消装备）/ 丢弃。</summary>
        public void ShowItemMenu(ItemInstance it, Vector2 screen)
        {
            if (it?.Def == null) return;
            var list = new List<(string, System.Action)>();
            if (Tables.HasUse(it.Def.Id, "use") || Tables.HasUse(it.Def.Id, "enchant") || Tables.HasUse(it.Def.Id, "upgrade") || Tables.HasUse(it.Def.Id, "process"))
                list.Add((Tables.T("menu_use", "使用"), () => UseByMenu(it)));
            if (Tables.HasUse(it.Def.Id, "equip") || Tables.HasUse(it.Def.Id, "enchant"))
                list.Add(it.Equipped ? (Tables.T("menu_unequip", "取消装备"), (System.Action)(() => ToggleEquip(it)))
                                     : (Tables.T("menu_equip", "装备"), (System.Action)(() => ToggleEquip(it))));
            if (MachineWindowOpen && it.Zone != Zone.Machine)
            {
                if (CraftEngine.IsLiquid(it.Def))
                    list.Insert(0, ("加入锅底", () => TryOpenLiquidDialog(it)));
                else if (it.Def.Kind == "material")
                    list.Insert(0, ("放入输入区", () => TryAddItemToOpenMachine(it)));
            }
            list.Add((Tables.T("menu_discard", "丢弃"), () => Discard(it)));
            ShowMenu(screen, list);
            _menuZone = null;
            _menuBox = null;
        }

        /// <summary>区域菜单：整理物品 / 全选（起步两项）。**挂在容器窗口上时作用于那件容器的内部。**</summary>
        public void ShowAreaMenu(Zone zone, Vector2 screen, ItemInstance container = null)
        {
            var list = new List<(string, System.Action)>
            {
                (Tables.T("menu_tidy", "整理物品"), () =>
                {
                    if (container != null) TidyBox(container); else TidyZone(zone);
                    ShowToast(Tables.T("toast_tidy", "整理好了"));
                }),
                (Tables.T("menu_select_all", "全选"), () =>
                {
                    if (container != null) SelectAllInBox(container); else SelectAllIn(zone);
                    ShowToast(Tables.T("toast_select_all", "已全选"));
                }),
            };
            ShowMenu(screen, list);
            _menuZone = zone;
            _menuBox = container;
        }

        ItemInstance _menuBox;
        Zone? _menuZone;
        public Zone? MenuZone => _menuZone;
        public ItemInstance MenuBox => _menuBox;

        // ---------- 主交互（双击）／物品间交互 ----------

        /// <summary>
        /// **双击＝主交互**（02 篇）：打开（容器／机械）／使用（消耗品）／装备／附魔源进入装备态。
        /// </summary>
        public bool UsePrimary(ItemInstance it)
        {
            if (it?.Def == null) return false;
            if (MachineWindowOpen && it.Zone != Zone.Machine && TryAddItemToOpenMachine(it)) return true;
            if (it.Def.Kind == "recipe_book" || CraftEngine.IsFoodGuide(it.Def)) { OpenRecipeBook(it); return true; }
            if (CraftEngine.IsMachine(it.Def)) { ToggleMachine(it); return true; }
            if (Tables.HasUse(it.Def.Id, "process"))
            {
                if (_processTool == it) CancelProcessTool();
                else ActivateProcessTool(it, false);
                return true;
            }
            // **主交互按 use_kind 顺序取第一个：use → enchant → open → equip**（02 篇《单击与双击规则》）
            var use = ItemRules.EffectOf(it.Def.Id, "use");
            if (use != null) { ApplyUse(it, use); return true; }
            if (Tables.HasUse(it.Def.Id, "enchant"))
            {
                if (it.Equipped) { ToggleEquip(it); return true; }   // **双击装备中的自己＝取消装备**
                ArmSource(it); return true;
            }
            if (Tables.HasUse(it.Def.Id, "open")) return ToggleContainer(it);   // 双击容器＝一次开关（带去抖）
            if (Tables.HasUse(it.Def.Id, "equip")) { ToggleEquip(it); return true; }
            return false;
        }

        /// <summary>消耗品：跑一次效果，**再扣 1 件**（数量归 0 就移除）。</summary>
        void ApplyUse(ItemInstance it, ItemEffect e)
        {
            if (!FactionEngine.ItemConditionOk(_state, e))
            {
                ShowToast(Tables.T("cond_not_met", "条件不满足"));
                return;
            }
            var what = ItemRules.ApplyEffect(e, it);
            if (e.EffectType == "grant_money") _state.Cash += ItemRules.ParamInt(e.EffectParams, "value", 0);
            if (e.EffectType == "proficiency")
            {
                // 13 篇《通用成长效果规则》：item_effect.proficiency 参数 line_id=…;exp=…
                var lineId = ItemRules.ParamInt(e.EffectParams, "line_id", 0);
                var exp = ItemRules.ParamInt(e.EffectParams, "exp", 0);
                var line = Tables.SkillLine(lineId);
                if (line != null && exp > 0 && DemoState.IsSkillLineEnabled(_state, lineId))
                {
                    var before = _state.SkillLevelOf(lineId);
                    GrowthEngine.AddExp(_state, lineId, exp, out var after);
                    what = Tables.T("growth_toast_exp", "{0}熟练度 +{1}")
                        .Replace("{0}", line.Name).Replace("{1}", exp.ToString());
                    if (after > before)
                        what += " · " + CraftEngine.GrowthLevelToast(lineId, after);
                }
            }
            if (e.EffectType == "reputation")
            {
                var fid = ItemRules.ParamInt(e.EffectParams, "faction_id", 0);
                var val = ItemRules.ParamFloat(e.EffectParams, "value", 0f);
                FactionEngine.AddFaction(_state, fid, val);
                var fn = Tables.FactionOf(fid)?.Name ?? fid.ToString();
                what = Tables.T("faction_toast", "{0} 势力声望 {1}")
                    .Replace("{0}", fn).Replace("{1}", (val >= 0 ? "+" : "") + val.ToString("0.##"));
            }
            var name = it.Name;
            if (it.Equipped) it.Equipped = false;
            if (_source == it) _source = null;
            _state.Items.Remove(it);                       // 一件＝一个实例（堆叠系统还没做）
            Selected.Remove(it);
            ShowToast(e.EffectType == "notify" ? $"{name} {Tables.T("toast_used", "已使用")}" : $"{name}：{what}");
            Refresh();
        }

        /// <summary>拖着"施加源"时，这件东西会不会被描绿边（本人 2026-12-07；自测用）。</summary>
        public bool WouldHighlightAsTarget(ItemInstance it)
        {
            if (_processTool?.Def != null && it != _processTool)
                return it?.Def != null && ItemProcessing.CanProcess(_processTool.Def, it.Def);
            return IsEnchantTarget(it);
        }

        /// <summary>当前"在场的施加源"：**拖着的优先，其次是单击选中／装备态的那个**（本人 2026-12-07）。</summary>
        ItemInstance ActiveSource => Dragging ?? _source;

        /// <summary>这件东西现在能不能被施加源作用（**已附魔的不能**）。</summary>
        bool IsEnchantTarget(ItemInstance it)
        {
            if (it?.Def == null || it.Enchanted) return false;
            var src = ActiveSource;
            return src?.Def != null && src != it && ItemRules.EnchantFor(src.Def, it.Def) != null;
        }

        /// <summary>物品按类别上色（本人 2026-12-07：一眼能分辨，也方便测试）。颜色读 `ui_theme`。</summary>
        public static Color ItemTint(Item def)
        {
            var kind = def != null ? def.Kind : null;
            var key = string.IsNullOrEmpty(kind) ? "item_bg" : "item_bg_" + kind;
            return UiSkin.ThemeColor(key, UiSkin.ThemeColor("item_bg", new Color(0.49f, 0.55f, 0.42f)));
        }

        /// <summary>**一次性选中**施加源（右键「使用」走这条）：不进装备态，施加一次后自动取消。</summary>
        public void SelectSource(ItemInstance it)
        {
            if (it?.Def == null) return;
            _source = it;
            if (it.Equipped) { it.Equipped = false; }        // 「使用」不占装备态
            SetSelected(new List<ItemInstance> { it });
            ShowToast(Tables.HasUse(it.Def.Id, "enchant")
                ? Tables.T("hint_select_target", "再点一件要作用的对象")
                : "已选中");
            Refresh();
        }

        /// <summary>清掉"施加源＋选中"（自测与场景切换用；装备态下点自己也能清）。</summary>
        public void ClearSource()
        {
            _source = null;
            _processTool = null;
            _processOnce = false;
            SetSelected(new List<ItemInstance>());
        }

        /// <summary>附魔源进入**装备态**（长期选中）：之后连续单击别的物品就能逐件施加。</summary>
        public void ArmSource(ItemInstance it)
        {
            if (it == null) return;
            _source = it;
            it.Equipped = true;
            SetSelected(new List<ItemInstance> { it });
            ShowToast(Tables.T("hint_select_target", "再点一件要作用的对象"));
            Refresh();
        }

        /// <summary>装备／卸下（容器＝外出携带用的那个；工具＝装备态）。**装备位起步 1 个。**</summary>
        public void ToggleEquip(ItemInstance it)
        {
            if (it?.Def == null) return;
            if (!it.Equipped)
                foreach (var other in _state.Items)
                    if (other != it && other.Equipped) other.Equipped = false;      // 装备位＝1：装新的先卸旧的
            it.Equipped = !it.Equipped;
            if (it.Equipped) { _source = it; SetSelected(new List<ItemInstance> { it }); }
            else if (_source == it) _source = null;
            ShowToast(it.Equipped ? Tables.T("lbl_equipped", "已装备") : Tables.T("menu_unequip", "取消装备"));
            Refresh();
        }

        /// <summary>
        /// **单击一件物品**：容器＝开关窗口；其余＝选中成"施加源"，并按《物品间交互规则》配对象再执行。
        /// 返回 true 表示这一下已经"做完"（不用再走默认选中）。
        /// </summary>
        public bool ClickItem(ItemInstance it)
        {
            if (it?.Def == null) return false;
            if (_processTool != null)
            {
                if (it == _processTool) { CancelProcessTool(); return true; }
                if (ItemProcessing.CanProcess(_processTool.Def, it.Def) || it.Def.Kind == "material")
                { TryProcessTarget(it); return true; }
            }
            if (CraftEngine.IsLiquid(it.Def))
            {
                // 单击液体不再当作"已选中／已装备"；加入锅底＝把液体拖到锅图标（或双击／右键）
                return true;
            }
            if (CraftEngine.IsMachine(it.Def)) { ToggleMachine(it); return true; }
            if (it.Def.Kind == "recipe_book" || CraftEngine.IsFoodGuide(it.Def)) { OpenRecipeBook(it); return true; }
            if (ItemRules.IsContainer(it.Def)) { ToggleContainer(it); return true; }   // 单击＝开关（本人 2026-12-07）
            if (_source == null) { SelectSource(it); return true; }
            if (_source == it)
            {
                // **点自己＝取消**：装备态就取消装备，普通选中就取消选中（本人 2026-12-07）
                if (it.Equipped) ToggleEquip(it);
                else { _source = null; SetSelected(new List<ItemInstance>()); HideTip(); }
                return true;
            }
            var src = _source;
            var armed = src.Equipped;                          // 装备态才连做
            if (!TryApply(src, it)) return true;
            if (armed) { SetSelected(new List<ItemInstance> { src }); }
            else { _source = null; SetSelected(new List<ItemInstance>()); }
            return true;
        }

        /// <summary>
        /// 右键「使用」：**附魔源＝一次性选中**（施加 1 次后自动取消，本人 2026-12-07）；
        /// 消耗品＝直接用掉；扩建类＝选中当目标。
        /// </summary>
        void UseByMenu(ItemInstance it)
        {
            if (it?.Def == null) return;
            if (Tables.HasUse(it.Def.Id, "process")) { ActivateProcessTool(it, true); return; }
            if (Tables.HasUse(it.Def.Id, "enchant")) { SelectSource(it); return; }
            var use = ItemRules.EffectOf(it.Def.Id, "use");
            if (use != null) { ApplyUse(it, use); return; }
            if (Tables.HasUse(it.Def.Id, "upgrade")) SelectSource(it);
        }

        /// <summary>把 <paramref name="src"/> 施加到 <paramref name="dst"/>（附魔石头→剑）。</summary>
        public bool TryApply(ItemInstance src, ItemInstance dst)
        {
            if (src?.Def == null || dst?.Def == null || src == dst) return false;
            if (!Tables.HasUse(src.Def.Id, "enchant"))
            { ShowToast("这件物品不能作为附魔源"); return false; }
            if (dst.Enchanted) { ShowToast(Tables.T("toast_enchant_dup", "这件已经附过魔了")); return false; }
            var e = ItemRules.EnchantFor(src.Def, dst.Def);
            if (e == null) { ShowToast(Tables.T("toast_enchant_bad", "这个只能附在武器或护甲上")); return false; }
            if (!ItemRules.HasChargeFor(src, e)) { ShowToast(Tables.T("toast_shell", "空壳（要先充能才能再附魔）")); return false; }
            ItemRules.SpendCharge(src, e);
            var what = ItemRules.ApplyEffect(e, dst);
            dst.Enchanted = true;                                   // **附过就不能再附**（本人 2026-12-07）
            ShowToast($"{src.Name} → {dst.Name}：{what}");
            Refresh();
            return true;
        }

        /// <summary>框选一批对象：对框住的每一件各施加一次（**任一件不合法就整批不动**）。</summary>
        public int ApplyToSelection()
        {
            if (_source?.Def == null) return 0;
            if (!Tables.HasUse(_source.Def.Id, "enchant"))
            { ShowToast("这件物品不能作为附魔源"); return 0; }
            var plan = new List<(ItemInstance t, ItemEffect e)>();
            var totalCost = 0;
            foreach (var it in Selected)
            {
                if (it == _source || it?.Def == null) continue;
                var e = ItemRules.EnchantFor(_source.Def, it.Def);
                if (e == null) continue;
                if (it.Enchanted) { ShowToast(Tables.T("toast_enchant_dup", "这件已经附过魔了")); return 0; }
                plan.Add((it, e));
                totalCost += Mathf.Max(0, ItemRules.CostOf(e));
            }
            if (plan.Count == 0) { ShowToast(Tables.T("toast_enchant_bad", "这个只能附在武器或护甲上")); return 0; }
            if (_source.Charge < totalCost)
            {
                ShowToast(Tables.T("toast_shell", "空壳（要先充能才能再附魔）"));
                return 0;
            }
            foreach (var p in plan)
            {
                ItemRules.SpendCharge(_source, p.e);
                ItemRules.ApplyEffect(p.e, p.t);
                p.t.Enchanted = true;
            }
            ShowToast($"{_source.Name} → {plan.Count} 件（各按配置扣容量）");
            _source = _source.Equipped ? _source : null;
            Refresh();
            return plan.Count;
        }

        /// <summary>框选批量加工：加工态下对框住的一批材料各加工 1 件；任一件不合法或放不下则整批不动。</summary>
        public int ApplyProcessToSelection()
        {
            if (_processTool?.Def == null) return 0;
            var targets = new List<ItemInstance>();
            foreach (var it in Selected) if (it != null && it != _processTool) targets.Add(it);
            if (targets.Count == 0) return 0;
            var res = ItemProcessing.ProcessBatch(_state, _map, _processTool, targets);
            ShowToast(res.Message);
            if (res.Ok && _processOnce) { _processTool = null; _processOnce = false; Selected.Clear(); }
            Refresh();
            return res.Processed;
        }

        /// <summary>丢弃（Delete 或拖进垃圾桶）：进桶、不弹确认；桶满就弹回。</summary>
        public bool Discard(ItemInstance it)
        {
            if (it == null) return false;
            if (!_map.FindSpot(Zone.Trash, 0, 0, it.Shape.W, it.Shape.H, it, out var c, out var r))
            { ShowToast(Tables.T("toast_trash_full", "垃圾桶满了")); return false; }
            if (it.Equipped) it.Equipped = false;
            if (_source == it) _source = null;
            MoveItem(it, Zone.Trash, c, r);
            ShowToast(Tables.T("toast_discard", "已丢进垃圾桶"));
            Refresh();
            return true;
        }
    }
}
