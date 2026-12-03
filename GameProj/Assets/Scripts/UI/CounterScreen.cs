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
    public class CounterScreen
    {
        public enum Mode { Closed, None, Blocked, Buy, Sell }

        readonly DemoState _state;
        readonly Transform _root;
        readonly Dictionary<Zone, RectTransform> _zones = new Dictionary<Zone, RectTransform>();

        Image _panel;
        Text _npcName, _modeBar, _needs, _totalLabel, _totalValue, _totalNote;
        Text _shopBtnLabel, _leftCount, _cardMoney, _bubble;
        Button _shopBtn, _tpBtn, _tpOpen, _btnDialog, _btnLeave;
        readonly List<GameObject> _dynamic = new List<GameObject>();
        readonly Dictionary<int, RectTransform> _itemViews = new Dictionary<int, RectTransform>();
        readonly Dictionary<Zone, UiLayout> _zoneRows = new Dictionary<Zone, UiLayout>();
        public bool PanelOpen = true;
        public readonly List<ItemInstance> Selected = new List<ItemInstance>();
        public ItemInstance Dragging;
        readonly Dictionary<int, Vector2Int> _dragOffset = new Dictionary<int, Vector2Int>();
        RectTransform _marquee; Image _bagModal; RectTransform _bagGrid; bool _bagOpen;
        Image _tpOpenBtn;
        ZoneMap _map;

        CounterScreen(Transform root, DemoState state)
        {
            _root = root;
            _state = state;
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

            // 背景（正式资源到位后换图：ui_theme.stage_bg / sprite）
            UiKit.Panel(_root, "BG", Vector2.zero, stage, "stage_bg", new Color(0.16f, 0.19f, 0.17f));

            BuildSceneDressing();
            BuildZoneMap();
            BuildConsole();
            BuildBagModal();

            // 四个格子区（坐标与格数全部读表）
            foreach (var zone in new[] { Zone.Display, Zone.Npc, Zone.Counter, Zone.Floor })
            {
                var key = ZoneKey(zone);
                if (!Tables.Layout.TryGetValue(key, out var row)) continue;
                // 外框先画（它必须在格子下面——uGUI 里后加的子节点在上层）
                UiKit.Panel(_root, "frame-" + key, new Vector2(row.X - 3f, row.Y - 3f), new Vector2(row.W + 6f, row.H + 6f),
                            "zone_frame", new Color(0.29f, 0.34f, 0.28f));
                var zoneRt = UiKit.Rect(_root, "zone-" + key, new Vector2(row.X, row.Y), new Vector2(row.W, row.H), new Vector2(0f, 1f));
                // 区域标题放在**区域上方**（原来放在区域里，被格子盖住了）
                UiKit.Label(zoneRt, "label", row.Cn + "  " + row.Cols + "×" + row.Rows, UiSkin.ThemePx("font_size_title", 15),
                            new Color(0.85f, 0.87f, 0.78f), new Vector2(0f, -22f), new Vector2(row.W, 22f));
                BuildCells(zoneRt, zone, row);
                _zones[zone] = zoneRt;
                _zoneRows[zone] = row;
            }

            // 右上：开业／结束营业 ＋ 剩余客人
            if (Tables.Layout.TryGetValue("shop_btn", out var sb))
            {
                _shopBtn = UiKit.Btn(_root, "shop-btn", Tables.T("open_shop", "开业"), UiSkin.ThemePx("font_size_base", 17),
                                     new Vector2(sb.X, sb.Y), new Vector2(sb.W, sb.H), OnShopButton,
                                     "btn_open_bg", new Color(0.44f, 0.60f, 0.37f));
                _shopBtnLabel = _shopBtn.GetComponentInChildren<Text>();
            }
            if (Tables.Layout.TryGetValue("left_count", out var lc))
            {
                UiKit.Panel(_root, "left-count", new Vector2(lc.X, lc.Y), new Vector2(lc.W, lc.H), "mode_bar_bg", new Color(0.13f, 0.13f, 0.11f));
                _leftCount = UiKit.Label(_root, "left-count-text", "0", UiSkin.ThemePx("font_size_name", 21),
                                         new Color(0.94f, 0.91f, 0.82f),
                                         new Vector2(lc.X, lc.Y), new Vector2(lc.W, lc.H), TextAnchor.MiddleCenter);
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
                _needs = UiKit.Label(pt, "needs", "", UiSkin.ThemePx("font_size_small", 15), Ink(),
                                     new Vector2(22f, 88f), new Vector2(p.W - 44f, 22f));
                UiKit.Panel(pt, "list-bg", new Vector2(22f, 118f), new Vector2(p.W - 44f, 350f), "list_bg", new Color(0.87f, 0.82f, 0.71f));
                _totalLabel = UiKit.Label(pt, "total-label", "-", UiSkin.ThemePx("font_size_base", 17), Ink(),
                                          new Vector2(22f, 482f), new Vector2((p.W - 44f) * 0.6f, 26f));
                _totalValue = UiKit.Label(pt, "total-money", "-", UiSkin.ThemePx("font_size_base", 17), Ink(),
                                          new Vector2(p.W - 22f - (p.W - 44f) * 0.4f, 482f), new Vector2((p.W - 44f) * 0.4f, 26f), TextAnchor.MiddleRight);
                UiKit.Label(pt, "lbl-total", Tables.T("label_total", "总计"), UiSkin.ThemePx("font_size_base", 17), Ink(),
                            new Vector2(22f, 516f), new Vector2((p.W - 44f) * 0.6f, 26f));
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
                var openBtn = UiKit.Btn(_root, "tp-open", Tables.T("btn_trade_detail", "交易详情"), UiSkin.ThemePx("font_size_base", 17),
                          new Vector2(1637f, 878f), new Vector2(150f, 40f),
                          () => { PanelOpen = true; Refresh(); }, "list_bg", new Color(0.81f, 0.75f, 0.63f));
                _tpOpenBtn = openBtn.GetComponent<Image>();
            }

            // 台面下的两个按钮 ＋ 睡袋
            if (Tables.Layout.TryGetValue("btn_dialog", out var bd))
            {
                UiKit.Btn(_root, "btn-dialog", Tables.T("btn_dialog", "对话"),
                          UiSkin.ThemePx("font_size_base", 17), new Vector2(bd.X, bd.Y), new Vector2(bd.W, bd.H), OnDialogClick,
                          "list_bg", new Color(0.77f, 0.72f, 0.61f));
            }
            if (Tables.Layout.TryGetValue("btn_leave", out var bl))
            {
                _btnLeave = UiKit.Btn(_root, "btn-leave", Tables.T("btn_leave", "赶走"), UiSkin.ThemePx("font_size_base", 17),
                                      new Vector2(bl.X, bl.Y), new Vector2(bl.W, bl.H), OnLeaveClick,
                                      "btn_close_bg", new Color(0.61f, 0.29f, 0.26f));
            }
            if (Tables.Layout.TryGetValue("sleep", out var sl))
            {
                UiKit.Btn(_root, "sleep", Tables.T("btn_sleep", "睡袋 · 结束一天"), UiSkin.ThemePx("font_size_base", 17),
                          new Vector2(sl.X, sl.Y), new Vector2(sl.W, sl.H), OnSleepClick,
                          "list_bg", new Color(0.5f, 0.44f, 0.38f));
            }
        }

        /// <summary>
        /// 布景：台面、窗口与立绘（占位）、台词气泡、状态卡、声望页签、展示柜外框。
        /// 全部按 `ui_layout` 的坐标 ＋ `ui_theme` 的颜色画；**正式美术资源到位后，
        /// 把对应的 sprite 名填进 ui_theme（或 npc.art / item.art）就自动换成图**。
        /// </summary>
        void BuildSceneDressing()
        {
            // 台面那一片（中/下两块格子区坐在这上面）
            if (Tables.Layout.TryGetValue("desk", out var d))
            {
                UiKit.Panel(_root, "desk", new Vector2(d.X, d.Y), new Vector2(d.W, d.H), "desk_bg", new Color(0.23f, 0.29f, 0.27f));
                UiKit.Panel(_root, "desk-edge", new Vector2(d.X, d.Y), new Vector2(d.W, 4f), "desk_edge", new Color(0.33f, 0.41f, 0.37f));
            }

            // 窗口 ＋ 立绘占位 ＋ 名字
            if (Tables.Layout.TryGetValue("window", out var w))
            {
                UiKit.Panel(_root, "window-frame", new Vector2(w.X - 8f, w.Y - 8f), new Vector2(w.W + 16f, w.H + 16f),
                            "window_frame", new Color(0.4f, 0.36f, 0.31f));
                UiKit.Panel(_root, "window", new Vector2(w.X, w.Y), new Vector2(w.W, w.H), "window_bg", new Color(0.18f, 0.23f, 0.21f));
            }
            if (Tables.Layout.TryGetValue("portrait", out var po))
            {
                // 正式立绘：ui_theme 里 portrait_bg 填了 sprite 名就用图；没填就画"人的剪影"占位
                var sp = UiSkin.ThemeSprite("portrait_bg");
                if (sp != null)
                {
                    var img = UiKit.Panel(_root, "portrait", new Vector2(po.X, po.Y), new Vector2(po.W, po.H), "portrait_bg", Color.white);
                    img.sprite = sp;
                    img.type = Image.Type.Simple;
                }
                else
                {
                    UiKit.Panel(_root, "portrait", new Vector2(po.X, po.Y), new Vector2(po.W, po.H), "portrait_bg", new Color(0.30f, 0.34f, 0.30f));
                    var skin = UiSkin.ThemeColor("portrait_skin", new Color(0.62f, 0.55f, 0.46f));
                    var cloth = UiSkin.ThemeColor("portrait_cloth", new Color(0.30f, 0.38f, 0.42f));
                    var cx = po.X + po.W * 0.5f;
                    // 肩
                    UiKit.Panel(_root, "portrait-shoulder", new Vector2(cx - po.W * 0.34f, po.Y + po.H * 0.52f),
                                new Vector2(po.W * 0.68f, po.H * 0.42f), "portrait_cloth", cloth);
                    // 脖子
                    UiKit.Panel(_root, "portrait-neck", new Vector2(cx - po.W * 0.06f, po.Y + po.H * 0.44f),
                                new Vector2(po.W * 0.12f, po.H * 0.10f), "portrait_skin", skin);
                    // 头
                    UiKit.Panel(_root, "portrait-head", new Vector2(cx - po.W * 0.14f, po.Y + po.H * 0.18f),
                                new Vector2(po.W * 0.28f, po.H * 0.30f), "portrait_skin", skin);
                    // 头发
                    UiKit.Panel(_root, "portrait-hair", new Vector2(cx - po.W * 0.15f, po.Y + po.H * 0.15f),
                                new Vector2(po.W * 0.30f, po.H * 0.09f), "mode_bar_bg", new Color(0.25f, 0.23f, 0.20f));
                    UiKit.Label(_root, "portrait-hint", Tables.T("portrait_hint", "（立绘占位）"), UiSkin.ThemePx("font_size_small", 15),
                                new Color(0.85f, 0.87f, 0.78f), new Vector2(po.X, po.Y + po.H - 24f), new Vector2(po.W, 22f), TextAnchor.MiddleCenter);
                }
            }
            if (Tables.Layout.TryGetValue("bubble", out var bub))
            {
                UiKit.Panel(_root, "bubble", new Vector2(bub.X, bub.Y), new Vector2(bub.W, bub.H), "bubble_bg", new Color(0.16f, 0.16f, 0.14f));
                _bubble = UiKit.Label(_root, "bubble-text", "", UiSkin.ThemePx("font_size_small", 15),
                                      new Color(0.94f, 0.91f, 0.82f), new Vector2(bub.X + 12f, bub.Y + 10f), new Vector2(bub.W - 24f, bub.H - 20f));
            }

            // 状态卡：金额 ＋ 日期 ＋ 距交租
            if (Tables.Layout.TryGetValue("stat_card", out var c))
            {
                UiKit.Panel(_root, "stat-card", new Vector2(c.X, c.Y), new Vector2(c.W, c.H), "card_bg", new Color(0.9f, 0.86f, 0.76f));
                var fg = UiSkin.ThemeColor("card_fg", new Color(0.18f, 0.16f, 0.14f));
                UiKit.Label(_root, "card-money-label", Tables.T("card_money", "当前金额"), UiSkin.ThemePx("font_size_small", 15), fg,
                            new Vector2(c.X + 14f, c.Y + 12f), new Vector2(c.W - 28f, 22f));
                _cardMoney = UiKit.Label(_root, "card-money", "0 μ", UiSkin.ThemePx("font_size_name", 21), fg,
                                         new Vector2(c.X + 14f, c.Y + 36f), new Vector2(c.W - 28f, 30f));
                UiKit.Label(_root, "card-day", Tables.T("card_day", "第 1 天"), UiSkin.ThemePx("font_size_small", 15), fg,
                            new Vector2(c.X + 14f, c.Y + 76f), new Vector2(c.W - 28f, 22f));
                UiKit.Label(_root, "card-rent", Tables.T("card_rent", "距交租还有 4 天"), UiSkin.ThemePx("font_size_small", 15), fg,
                            new Vector2(c.X + 14f, c.Y + 102f), new Vector2(c.W - 28f, 22f));
            }

            // 左边缘声望页签
            if (Tables.Layout.TryGetValue("repute", out var r))
            {
                UiKit.Panel(_root, "repute", new Vector2(r.X, r.Y), new Vector2(r.W, r.H), "repute_bg", new Color(0.24f, 0.2f, 0.18f));
                UiKit.Label(_root, "repute-text", Tables.T("repute_tab", "声望"), UiSkin.ThemePx("font_size_base", 17),
                            UiSkin.ThemeColor("repute_fg", new Color(0.94f, 0.91f, 0.82f)),
                            new Vector2(r.X, r.Y), new Vector2(r.W, r.H), TextAnchor.MiddleCenter);
            }
        }

        void BuildZoneMap()
        {
            var sizes = new Dictionary<Zone, (int, int)>();
            foreach (var z in Zones.All)
                if (Tables.Layout.TryGetValue(Zones.Key(z), out var r)) sizes[z] = (r.Cols, r.Rows);
            _map = new ZoneMap(_state, sizes);
        }

        /// <summary>屏幕控制台（照原型：控制台默认打开）——最近几行日志直接看得见。</summary>
        void BuildConsole()
        {
            var c = _console = UiKit.Panel(_root, "console", new Vector2(24f, 900f), new Vector2(1000f, 160f),
                                           "bubble_bg", new Color(0.10f, 0.10f, 0.09f, 0.86f));
            _consoleText = UiKit.Label(_console.transform, "console-text", "", 14,
                                       new Color(0.85f, 0.87f, 0.78f), new Vector2(12f, 8f), new Vector2(976f, 144f));
            Application.logMessageReceived += OnLog;
        }

        Image _console; Text _consoleText;
        readonly List<string> _lines = new List<string>();

        void OnLog(string msg, string stack, LogType type)
        {
            if (msg.StartsWith("[自测]") || msg.StartsWith("[Tables]") || msg.StartsWith("[AppBootstrap]")) return;
            _lines.Add(msg);
            while (_lines.Count > 6) _lines.RemoveAt(0);
            if (_consoleText != null) _consoleText.text = string.Join("\n", _lines);
        }

        /// <summary>背包（容器）弹窗：双击容器物品打开，里面是 inner_grid 的内网格，可往里拖放（照原型）。</summary>
        void BuildBagModal()
        {
            float w = 300f, h = 260f, x = 1408f, y = 640f;
            if (Tables.Layout.TryGetValue("bag_modal", out var m)) { x = m.X; y = m.Y; w = m.W; h = m.H; }
            _bagModal = UiKit.Panel(_root, "bag-modal", new Vector2(x, y), new Vector2(w, h), "panel_bg", new Color(0.91f, 0.86f, 0.76f), "panel_bg_sprite");
            var fg = UiSkin.ThemeColor("panel_fg", new Color(0.18f, 0.16f, 0.14f));
            UiKit.Label(_bagModal.transform, "bag-title", Tables.T("bag_title", "背包（容器 · 内网格）"), UiSkin.ThemePx("font_size_small", 15), fg,
                        new Vector2(14f, 12f), new Vector2(w - 60f, 22f));
            UiKit.Btn(_bagModal.transform, "bag-close", Tables.T("panel_close", "×"), 18, new Vector2(w - 44f, 8f), new Vector2(34f, 34f),
                      () => { _bagOpen = false; Refresh(); }, "mode_bar_bg", new Color(0.25f, 0.23f, 0.2f));
            var grid = UiKit.Rect(_bagModal.transform, "bag-grid", new Vector2(14f, 46f), new Vector2(w - 28f, h - 60f), new Vector2(0f, 1f));
            _bagGrid = grid;
            float cell = 34f, gap = 2f;
            int cols = 3, rows = 3;
            foreach (var it in _state.Items)
                if (it.Def != null && !string.IsNullOrEmpty(it.Def.InnerGrid))
                {
                    Tables.ParseSize(it.Def.InnerGrid, out cols, out rows);
                    break;
                }
            if (_map != null) _map.SetSize(Zone.Bag, cols, rows);
            _bagCols = cols; _bagRows = rows; _bagCell = cell; _bagGap = gap;
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                    UiKit.Panel(grid, "bag-cell", new Vector2(c * (cell + gap), r * (cell + gap)), new Vector2(cell, cell),
                                "slot_bg", new Color(0.17f, 0.20f, 0.17f));
            _zones[Zone.Bag] = grid;
            _bagModal.gameObject.SetActive(false);

            // 选框（照原型：虚线框 + 淡填充）
            _marquee = UiKit.Rect(_root, "marquee", Vector2.zero, Vector2.zero, new Vector2(0f, 1f));
            var mimg = _marquee.gameObject.AddComponent<Image>();
            mimg.color = new Color(0.73f, 0.57f, 0.20f, 0.16f);
            mimg.raycastTarget = false;
            _marquee.gameObject.SetActive(false);
        }

        int _bagCols = 3, _bagRows = 3; float _bagCell = 34f, _bagGap = 2f;
        public bool BagOpen => _bagOpen;
        public int BagCells => _bagRows * _bagCols;
        public int BagItemCount => _state.Items.FindAll(i => i.Zone == Zone.Bag).Count;

        /// <summary>双击容器物品：开／关背包内网格（照原型"双击背包打开内网格"）。</summary>
        public bool ToggleBagFor(ItemInstance it)
        {
            if (it == null || it.Def == null || string.IsNullOrEmpty(it.Def.InnerGrid)) return false;
            _bagOpen = !_bagOpen;
            Refresh();
            return true;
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
            var rect = new Rect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
            Selected.Clear();
            foreach (var it in _state.Items)
            {
                if (!_itemViews.TryGetValue(it.Id, out var rt)) continue;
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
                if (rect.Overlaps(new Rect(minX, minY, maxX - minX, maxY - minY))) Selected.Add(it);   // 相交即选中
            }
            Refresh();
            return Selected.Count;
        }

        public void MarqueeShow(Vector2 a, Vector2 b, bool show)
        {
            if (_marquee == null) return;
            _marquee.gameObject.SetActive(show);
            if (!show) return;
            var rt = (RectTransform)_root;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, a, null, out var la)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, b, null, out var lb)) return;
            var size = rt.rect.size;
            var p1 = new Vector2(la.x + size.x * 0.5f, size.y * 0.5f - la.y);
            var p2 = new Vector2(lb.x + size.x * 0.5f, size.y * 0.5f - lb.y);
            var pos = new Vector2(Mathf.Min(p1.x, p2.x), Mathf.Min(p1.y, p2.y));
            _marquee.anchoredPosition = new Vector2(pos.x, -pos.y);
            _marquee.sizeDelta = new Vector2(Mathf.Abs(p1.x - p2.x), Mathf.Abs(p1.y - p2.y));
        }

        /// <summary>屏幕点落在哪个格子区（没有就 null）。</summary>
        public Zone? ZoneAt(Vector2 screen)
        {
            foreach (var z in Zones.All)
            {
                if (z == Zone.Bag && !_bagOpen) continue;
                if (_zones.TryGetValue(z, out var rt) && RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null))
                    return z;
            }
            return null;
        }

        /// <summary>屏幕点落在该区的第几格。</summary>
        public bool CellAt(Zone z, Vector2 screen, out int col, out int row)
        {
            col = row = -1;
            if (!_zones.TryGetValue(z, out var rt) || !_zoneRows.TryGetValue(z, out var r)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local)) return false;
            var x = local.x;
            var y = -local.y;                       // rt 的 pivot 在左上：local.y 向上为正
            col = Mathf.FloorToInt(x / (r.Cell + r.Gap));
            row = Mathf.FloorToInt(y / (r.Cell + r.Gap));
            return col >= 0 && row >= 0 && col < r.Cols && row < r.Rows;
        }

        public ItemInstance ItemAt(Vector2 screen)
        {
            foreach (var it in _state.Items)
            {
                if (!_itemViews.TryGetValue(it.Id, out var rt)) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null)) return it;
            }
            return null;
        }

        void MoveItem(ItemInstance it, Zone to, int col, int row)
        {
            var from = it.Zone;
            if (to == Zone.Counter && from != Zone.Counter) it.Origin = from;
            if (from == Zone.Counter && to != Zone.Counter)
            {
                if (to == Zone.Npc) it.Tag = "买走";
                it.Origin = null;
            }
            it.Zone = to;
            it.Col = col;
            it.Row = row;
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
                if (!_map.Allowed(it, Zone.Counter)) { Debug.Log("[柜台] 这件货不上台面（他刚买走的）"); return; }
                if (_map.FindSpot(Zone.Counter, 0, 0, it.W, it.H, it, out var c, out var r)) MoveItem(it, Zone.Counter, c, r);
                else Debug.Log("[柜台] 交易柜台没有地方放这个");
            }
            Refresh();
        }

        /// <summary>没拖动时按 Q／E：旋转所有选中的货（照原型）。</summary>
        public void RotateSelected()
        {
            foreach (var g in Selected) { var w0 = g.W; g.W = g.H; g.H = w0; }
            if (Selected.Count > 0) Refresh();
        }

        public void BeginDrag(ItemInstance it)
        {
            if (it == null) return;
            Dragging = it;
            _dragOffset.Clear();
            if (Selected.Count > 1 && Selected.Contains(it))
            {
                foreach (var s in Selected) _dragOffset[s.Id] = new Vector2Int(s.Col - it.Col, s.Row - it.Row);
            }
            else
            {
                _dragOffset[it.Id] = Vector2Int.zero;
            }
            if (_itemViews.TryGetValue(it.Id, out var rt))
            {
                rt.SetParent(_root, true);
                rt.SetAsLastSibling();
                var img = rt.GetComponent<Image>();
                if (img != null) img.color = new Color(img.color.r, img.color.g, img.color.b, 0.75f);
            }
        }

        public void DragTo(Vector2 screen)
        {
            if (Dragging == null) return;
            if (!_itemViews.TryGetValue(Dragging.Id, out var rt)) return;
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)_root, screen, null, out var world)) return;
            rt.position = world - new Vector3(rt.sizeDelta.x * 0.5f, rt.sizeDelta.y * 0.5f, 0f);
        }

        public void RotateDragged()
        {
            if (Dragging == null) return;
            var group = (Selected.Count > 1 && Selected.Contains(Dragging)) ? Selected : new List<ItemInstance> { Dragging };
            foreach (var g in group) { var w0 = g.W; g.W = g.H; g.H = w0; }
            var w = Dragging.W;
            Dragging.W = Dragging.H;
            Dragging.H = w;
            if (_itemViews.TryGetValue(Dragging.Id, out var rt))
            {
                var cp = _zoneRows.ContainsKey(Dragging.Zone) ? _zoneRows[Dragging.Zone].Cell : 26f;
                var gap = _zoneRows.ContainsKey(Dragging.Zone) ? _zoneRows[Dragging.Zone].Gap : 2f;
                rt.sizeDelta = new Vector2(Dragging.W * cp + (Dragging.W - 1) * gap,
                                           Dragging.H * cp + (Dragging.H - 1) * gap);
            }
        }

        /// <summary>放手：落在允许的区、且放得下 → 落格；否则找就近空格；再不行就弹回原处。</summary>
        List<(ItemInstance it, int col, int row)> _lastPlan;
        string _planWhy = "";

        /// <summary>按"锚点 + 相对偏移"试着给整组排位；成功返回 true 并把结果放 _lastPlan。</summary>
        bool TryPlan(Zone to, ref int anchorC, ref int anchorR, List<ItemInstance> members, List<int> groupIds)
        {
            _lastPlan = new List<(ItemInstance it, int col, int row)>();
            _planWhy = "";
            var baseIt = members.Count > 0 ? members[0] : null;
            if (baseIt == null) return false;
            var bOff = _dragOffset[baseIt.Id];
            foreach (var m in members)
            {
                var off = _dragOffset[m.Id];
                var tc = anchorC + (off.x - bOff.x);
                var tr = anchorR + (off.y - bOff.y);
                if (!_map.CanPlaceIgnoring(to, tc, tr, m.W, m.H, groupIds))
                { _planWhy = m.Name + " 落点被别的货占了"; return false; }
                foreach (var q in _lastPlan)
                    if (tc < q.col + q.it.W && q.col < tc + m.W && tr < q.row + q.it.H && q.row < tr + m.H)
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
            var to = ZoneAt(screen);
            if (to.HasValue && _map.Allowed(it, to.Value))
            {
                if (!CellAt(to.Value, screen, out var c, out var r))
                {
                    if (!_map.FindSpot(to.Value, 0, 0, it.W, it.H, it, out c, out r)) { Refresh(); return; }
                }
                // 整组：先把每件按相对偏移算好落点，**全都放得下才搬**（放不下整组弹回）
                // 整组落格：先按"落点 + 相对偏移"试；不成就**在目标区里扫一个能整体放下的位置**
                var groupIds = new List<int>(_dragOffset.Keys);
                var members = new List<ItemInstance>();
                foreach (var kv in _dragOffset)
                {
                    var m = _state.Items.Find(x => x.Id == kv.Key);
                    if (m != null) members.Add(m);
                }
                List<(ItemInstance it, int col, int row)> plan = null;
                int anchorC = c, anchorR = r;
                if (TryPlan(to.Value, ref anchorC, ref anchorR, members, groupIds)) plan = _lastPlan;
                if (plan == null && _map.Size(to.Value).cols > 0)
                {
                    // 全扫：从离落点最近的格子开始，找第一处能整体放下的
                    var (cols, rows) = _map.Size(to.Value);
                    var best = int.MaxValue;
                    for (var rr = 0; rr < rows; rr++)
                    for (var cc = 0; cc < cols; cc++)
                    {
                        var ac = cc; var ar = rr;
                        if (!TryPlan(to.Value, ref ac, ref ar, members, groupIds)) continue;
                        var d = (cc - c) * (cc - c) + (rr - r) * (rr - r);
                        if (d >= best) continue;
                        best = d; plan = new List<(ItemInstance it, int col, int row)>(_lastPlan);
                    }
                }
                if (plan != null)
                    foreach (var p in plan) MoveItem(p.it, to.Value, p.col, p.row);
                else
                    Debug.Log($"[柜台] 这组放不下（{_planWhy}）→ 整组弹回。落点 {c},{r} · 组内 {_dragOffset.Count} 件");
            }
            _dragOffset.Clear();
            Refresh();
        }

        static Color Ink() => UiSkin.ThemeColor("panel_fg", new Color(0.18f, 0.16f, 0.14f));

        static string ZoneKey(Zone z)
        {
            switch (z)
            {
                case Zone.Npc: return "npc";
                case Zone.Counter: return "counter";
                case Zone.Floor: return "floor";
                default: return "display";
            }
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
                    var img = UiKit.Panel(grid, "cell", new Vector2(c * (row.Cell + row.Gap), r * (row.Cell + row.Gap)),
                                          new Vector2(row.Cell, row.Cell), "slot_bg", bg);
                    var outline = img.gameObject.AddComponent<Outline>();
                    outline.effectColor = line;
                    outline.effectDistance = new Vector2(1f, 1f);
                }
            }
        }

        // ------------------------------------------------------------------ 动态刷新
        public void Refresh()
        {
            // 货：清掉上一轮，按状态重画
            foreach (var go in _dynamic) Object.Destroy(go);
            _dynamic.Clear();
            _itemViews.Clear();
            foreach (var it in _state.Items) DrawItem(it);

            var mode = CurrentMode();
            _npcName.text = _state.CurrentNpc != null ? _state.CurrentNpc.Name : "-";
            _modeBar.text = ModeText(mode);
            _needs.text = mode == Mode.Sell ? "感兴趣的商品：" + NeedsText() : "";

            _totalLabel.text = Tables.T(mode == Mode.Buy ? "label_money" : "label_budget",
                                        mode == Mode.Buy ? "你的资金" : "顾客预算");
            _totalValue.text = (mode == Mode.Buy ? _state.Cash : _state.Budget) + " μ";
            var total = Total(mode);
            _totalNote.text = mode == Mode.Blocked
                ? Tables.T("not_wanted", "台面上的货客人都不收")
                : (total > 0 ? Tables.T("label_total", "总计") + " " + total + " μ" : Tables.T("no_trade", "台面上没有可交易的货"));

            var batch = Settleable(mode).Count;
            _tpBtn.GetComponentInChildren<Text>().text = mode == Mode.Buy ? Tables.T("btn_buy", "购买") + " " + batch + " 物品"
                : mode == Mode.Sell ? Tables.T("btn_sell", "出售") + " " + batch + " 物品"
                : mode == Mode.Blocked ? Tables.T("mode_blocked", "不可交易")
                : mode == Mode.Closed ? Tables.T("mode_closed", "未开业") : Tables.T("mode_none", "无可交易");
            var live = batch > 0;
            _tpBtn.GetComponent<Image>().color = live
                ? UiSkin.ThemeColor("btn_bg", new Color(0.25f, 0.23f, 0.2f))
                : UiSkin.ThemeColor("btn_dead_bg", new Color(0.81f, 0.75f, 0.63f));

            if (_bagModal != null) _bagModal.gameObject.SetActive(_bagOpen);
            if (_panel != null) _panel.gameObject.SetActive(PanelOpen);
            if (_tpOpenBtn != null) _tpOpenBtn.gameObject.SetActive(!PanelOpen);
            if (_bagModal != null) _bagModal.gameObject.SetActive(_bagOpen);
            if (_panel != null) _panel.gameObject.SetActive(PanelOpen);
            if (_tpOpenBtn != null) _tpOpenBtn.gameObject.SetActive(!PanelOpen);
            if (_cardMoney != null) _cardMoney.text = _state.Cash.ToString("N0") + " μ";
            if (_bubble != null)
                _bubble.text = _state.Opened
                    ? (_state.CurrentNpc != null ? "「我看到了橱窗里的三瓶醒神药水。」" : "")
                    : "点右上角【开业】，开始今天的营业。";

            _shopBtnLabel.text = _state.Opened ? Tables.T("close_shop", "结束营业") : Tables.T("open_shop", "开业");
            _shopBtn.GetComponent<Image>().color = UiSkin.ThemeColor(_state.Opened ? "btn_close_bg" : "btn_open_bg",
                _state.Opened ? new Color(0.61f, 0.29f, 0.26f) : new Color(0.44f, 0.60f, 0.37f));
            _leftCount.text = LeftCount() + "\n" + Tables.T("left_count_cap", "客人");
        }

        void DrawItem(ItemInstance it)
        {
            if (!_zones.TryGetValue(it.Zone, out var zoneRt)) return;
            float cp, gap;
            if (it.Zone == Zone.Bag) { cp = _bagCell; gap = _bagGap; }        // 背包内网格按弹窗尺寸
            else if (Tables.Layout.TryGetValue(ZoneKey(it.Zone), out var row)) { cp = row.Cell; gap = row.Gap; }
            else return;
            var size = new Vector2(it.W * cp + (it.W - 1) * gap, it.H * cp + (it.H - 1) * gap);
            var pos = new Vector2(it.Col * (cp + gap), it.Row * (cp + gap));
            var icon = UiSkin.ItemIcon(it.Def);
            var img = UiKit.Panel(zoneRt, "item-" + it.Id, pos, size, "item_bg", new Color(0.49f, 0.55f, 0.42f));
            if (icon != null) { img.sprite = icon; img.color = Color.white; }
            var t = UiKit.Label(img.transform, "name", it.Name, UiSkin.ThemePx("font_size_small", 15),
                                UiSkin.ThemeColor("item_fg", new Color(0.94f, 0.91f, 0.82f)),
                                Vector2.zero, new Vector2(size.x, 20f), TextAnchor.MiddleCenter);
            // 选中高亮（照原型：选中件描边）
            if (Selected.Contains(it))
            {
                var ol = img.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.95f, 0.85f, 0.35f);
                ol.effectDistance = new Vector2(2f, 2f);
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
            _dynamic.Add(t.gameObject);
        }

        string NeedsText()
        {
            var parts = new List<string>(_state.WantTags);
            foreach (var id in _state.WantItemIds)
            {
                var d = Tables.Item(id);
                if (d != null) parts.Add(d.Name);
            }
            return string.Join(" · ", parts);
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
            foreach (var it in Settleable(mode)) sum += _state.Price(it);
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

        int LeftCount() => _state.Opened ? (_state.CustomerPresent ? 1 : 0) : 1;

        // ------------------------------------------------------------------ 交互（先接三个，证明"代码生成的界面点得动"）
        // ---- 给自测（命令行）用的公开接口 ----
        public Mode ModeNow => CurrentMode();
        public int TotalNow => Total(CurrentMode());
        public int LeftCountNow => LeftCount();
        public int SettleableNow => Settleable(CurrentMode()).Count;
        public void ClickShop() => OnShopButton();
        public void ClickPrimary() => OnPrimary();
        public void ClickLeave() => OnLeaveClick();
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
            float cp, gap;
            if (z == Zone.Bag) { cp = _bagCell; gap = _bagGap; }
            else if (_zoneRows.TryGetValue(z, out var r)) { cp = r.Cell; gap = r.Gap; }
            else return Vector2.zero;
            var local = new Vector3(col * (cp + gap) + cp * 0.5f, -(row * (cp + gap) + cp * 0.5f), 0f);
            return RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(local));
        }

        /// <summary>某区域中心的屏幕坐标（给自测模拟拖动用）。</summary>
        public Vector2 ZoneCenterScreen(Zone z)
        {
            var rt = _zones[z];
            var world = rt.TransformPoint(new Vector3(rt.rect.width * 0.5f, -rt.rect.height * 0.5f, 0f));
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        public bool PanelVisible => _panel != null && _panel.gameObject.activeSelf;
        public bool OpenButtonVisible => _tpOpenBtn != null && _tpOpenBtn.gameObject.activeSelf;
        public bool HasButton(string name)
        {
            foreach (var t in _root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return true;
            return false;
        }

        void OnShopButton()
        {
            if (!_state.Opened)
            {
                _state.Opened = true;
                _state.CustomerPresent = true;
                var shown = _state.Items.FindAll(i => i.Zone == Zone.Display).Count;
                Debug.Log($"[柜台] 开业：第一位客人上场；展示柜锁定 {shown} 件（展示加成按招牌篇算）");
            }
            else
            {
                if (LeftCount() > 0) { Debug.Log("[柜台] " + Tables.T("still_customers", "还有客人没走完")); return; }
                _state.Opened = false;
                Debug.Log("[柜台] 结束营业：进入夜间行动");
            }
            Refresh();
        }

        /// <summary>对话：走《对话与选项》（SY-09）。现在只回一句，等那个系统落地。</summary>
        void OnDialogClick()
        {
            Debug.Log(_state.CurrentNpc != null
                ? "[柜台] 对话：「" + _state.CurrentNpc.Name + "」看着你，等你开口。（对话与选项系统还没接）"
                : "[柜台] 对话：柜台前没人。");
        }

        /// <summary>睡袋：结束一天。夜里那两段（夜间行动／夜间生产）还没接。</summary>
        void OnSleepClick()
        {
            Debug.Log(_state.Opened
                ? "[柜台] 睡袋：先【结束营业】再睡。"
                : "[柜台] 睡袋：结束一天 → 夜间行动／夜间生产（还没接）。");
        }

        void OnLeaveClick()
        {
            // 离场：台面上的货按 origin 退回原处（01 篇《客人离开规则》）
            foreach (var it in _state.Items.FindAll(i => i.Zone == Zone.Counter))
            {
                var back = it.Origin ?? Zone.Floor;
                if (_map.FindSpot(back, it.Col, it.Row, it.W, it.H, it, out var c, out var r)) MoveItem(it, back, c, r);
            }
            _state.CustomerPresent = false;
            Debug.Log("[柜台] 客人离场");
            Refresh();
        }

        void OnPrimary()
        {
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
                if (_state.Cash < total) { Debug.Log("[柜台] " + Tables.T("cant_afford", "钱不够，买不下这件货")); return; }
                _state.Cash -= total;
                foreach (var it in batch) { it.Zone = Zone.Floor; it.Origin = null; }
            }
            else
            {
                var earned = Mathf.Min(_state.Budget, total);
                _state.Cash += earned;
                _state.Budget -= earned;
                foreach (var it in batch) { it.Zone = Zone.Npc; it.Origin = null; }
            }
            Debug.Log($"[柜台] 结算：{(mode == Mode.Buy ? "买入" : "卖出")} {batch.Count} 件，共 {total} μ（只搬这一批）");
            Refresh();
        }
    }
}
