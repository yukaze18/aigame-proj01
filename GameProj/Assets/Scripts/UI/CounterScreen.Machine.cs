using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Data;

namespace Game.UI
{
    /// <summary>06 机械功能弹窗（共用层五区＋右侧按钮）＋ 07 魔法烹饪外壳（锅底液体行、火候、倒空、配方书）。</summary>
    public partial class CounterScreen
    {
        RectTransform _machineWin;
        readonly List<GameObject> _machineDyn = new List<GameObject>();
        readonly List<GameObject> _bookDyn = new List<GameObject>();
        RectTransform _bookWin;
        int _openMachineId;
        int _openBookItemId;
        int _bookDetailId;
        readonly HashSet<int> _bookRecipeIds = new HashSet<int>();
        int _recipePage;
        bool _cancelArmed;
        float _cancelArmAt;
        RectTransform _mRuneRt, _mInputRt, _mOutputRt, _mEnergyRt, _mContainerRt;
        Text _mStatusText, _mCashText;
        int _machineDynCount;

        const int MCell = 26, MGap = 2, MAreaCols = 8, MAreaRows = 6;

        public bool MachineWindowOpen => _machineWin != null && _machineWin.gameObject.activeSelf && _openMachineId != 0;
        public bool BookWindowOpen => _openBookItemId != 0;
        public int OpenMachineId => _openMachineId;
        public string MachineStatusNow => _mStatusText != null ? _mStatusText.text : "";
        public string MachinePotLineNow { get; private set; } = "";
        public string MachineHeatLineNow { get; private set; } = "";
        public int MachineDynCount => _machineDynCount;

        public bool MachineWindowContains(Vector2 screen)
            => MachineWindowOpen && RectTransformUtility.RectangleContainsScreenPoint(_machineWin, screen, null);

        void BuildMachineOverlay()
        {
            _machineWin = UiKit.Panel(_root, "machine-win", new Vector2(280f, 130f), new Vector2(1360f, 820f),
                                      "menu_bg", new Color(0.10f, 0.10f, 0.09f, 0.97f)).rectTransform;
            _machineWin.gameObject.SetActive(false);
            _bookWin = UiKit.Panel(_root, "book-win", new Vector2(460f, 220f), new Vector2(1000f, 640f),
                                   "menu_bg", new Color(0.11f, 0.10f, 0.09f, 0.98f)).rectTransform;
            _bookWin.gameObject.SetActive(false);
        }

        void CloseMachine()
        {
            _openMachineId = 0;
            if (_machineWin != null) _machineWin.gameObject.SetActive(false);
            ClearMachineDynamic();
            _itemViews.Clear();
            Refresh();
        }

        void ClearMachineDynamic()
        {
            foreach (var go in _machineDyn) if (go != null) UnityEngine.Object.Destroy(go);
            _machineDyn.Clear();
            _mRuneRt = _mInputRt = _mOutputRt = _mEnergyRt = _mContainerRt = null;
            _mStatusText = _mCashText = null;
        }

        void ClearBookDynamic()
        {
            foreach (var go in _bookDyn) if (go != null) UnityEngine.Object.Destroy(go);
            _bookDyn.Clear();
        }

        public void ToggleMachine(ItemInstance machine)
        {
            if (machine == null) return;
            if (_openMachineId == machine.Id)
            {
                CloseMachine();
                return;
            }
            _openMachineId = machine.Id;
            _recipePage = 0;
            _cancelArmed = false;
            if (_bookWin != null) _bookWin.gameObject.SetActive(false);
            _openBookItemId = 0; _bookDetailId = 0;
            Refresh();
            Debug.Log("[机械] 打开 " + machine.Name);
        }

        public void CloseMachineForTest() => CloseMachine();
        public void CloseBookForTest() => CloseBookWindow();
        public void ShowRecipeDetailForStage(int recipeId) { _bookDetailId = recipeId; Refresh(); }

        static Color MachineFg() => UiSkin.ThemeColor("tooltip_fg", new Color(0.94f, 0.91f, 0.82f));
        static Color MachineDim() => new Color(0.55f, 0.53f, 0.48f);
        static Color MachineGold() => new Color(0.95f, 0.80f, 0.45f);

        Button MButton(string name, string text, float x, float y, float w, float h, Action onClick, bool enabled = true)
        {
            var b = UiKit.Btn(_machineWin, name, text, 15, new Vector2(x, y), new Vector2(w, h), onClick,
                              "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            if (!enabled)
            {
                var img = b.GetComponent<Image>();
                if (img != null) img.color = new Color(0.22f, 0.21f, 0.19f, 0.75f);
                var t = b.GetComponentInChildren<Text>();
                if (t != null) t.color = MachineDim();
            }
            _machineDyn.Add(b.gameObject);
            return b;
        }

        void MDynLabel(string name, string text, float x, float y, float w, float h, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var t = UiKit.Label(_machineWin, name, text, size, color, new Vector2(x, y), new Vector2(w, h), anchor);
            _machineDyn.Add(t.gameObject);
        }

        void MDynPanel(string name, float x, float y, float w, float h, Color color)
        {
            var p = UiKit.Panel(_machineWin, name, new Vector2(x, y), new Vector2(w, h), "menu_bg", color);
            p.raycastTarget = false;
            _machineDyn.Add(p.gameObject);
        }

        void BuildArea(string name, float x, float y, int cols, int rows, Color bg, out RectTransform rt)
        {
            MDynPanel(name + "-bg", x, y, cols * MCell + (cols - 1) * MGap + 8, rows * MCell + (rows - 1) * MGap + 8, bg);
            rt = UiKit.Rect(_machineWin, name, new Vector2(x + 4, y + 4),
                            new Vector2(cols * MCell + (cols - 1) * MGap, rows * MCell + (rows - 1) * MGap), new Vector2(0f, 1f));
            _machineDyn.Add(rt.gameObject);
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var cell = UiKit.Panel(rt, "cell", new Vector2(c * (MCell + MGap), r * (MCell + MGap)),
                                           new Vector2(MCell, MCell), "slot_bg", new Color(0.16f, 0.19f, 0.17f));
                    cell.raycastTarget = false;
                    _machineDyn.Add(cell.gameObject);
                }
        }

        void DrawMachineItem(ItemInstance it, RectTransform rt, float cp, float gap, int maxCols, int maxRows)
        {
            if (it == null || rt == null) return;
            if (maxCols > 0 && it.Col >= maxCols) return;      // 防止越界显示
            if (maxRows > 0 && it.Row >= maxRows) return;
            var size = new Vector2(it.W * cp + (it.W - 1) * gap, it.H * cp + (it.H - 1) * gap);
            var pos = new Vector2(it.Col * (cp + gap), it.Row * (cp + gap));
            DrawItemView(it, rt, pos, size, cp, gap);
        }

        void RefreshMachineWindow()
        {
            if (_machineWin == null || _openMachineId == 0) return;
            ItemInstance machine = null;
            foreach (var it in _state.Items) if (it.Id == _openMachineId) { machine = it; break; }
            if (machine == null || !CraftEngine.IsMachine(machine.Def))
            {
                _openMachineId = 0;
                _machineWin.gameObject.SetActive(false);
                ClearMachineDynamic();
                return;
            }
            _machineWin.gameObject.SetActive(true);
            ClearMachineDynamic();
            _mRuneRt = _mInputRt = _mOutputRt = _mEnergyRt = _mContainerRt = null;
            var ms = CraftEngine.MachineOf(_state, machine);
            var def = machine.Def;
            var fg = MachineFg();
            int eff = CraftEngine.Efficiency(_state, ms);
            int sub = CraftEngine.Sublimation(_state, ms);
            int amp = CraftEngine.Amplify(_state, ms);
            int wpn = CraftEngine.WorkPerNight(def, amp);
            int colsIn = CraftEngine.MachineCols(def, "input"), rowsIn = CraftEngine.MachineRows(def, "input");
            int colsRun = CraftEngine.MachineCols(def, "rune"), rowsRun = CraftEngine.MachineRows(def, "rune");
            int colsOut = CraftEngine.MachineCols(def, "output"), rowsOut = CraftEngine.MachineRows(def, "output");

            // 顶栏
            MDynPanel("m-title-bg", 0, 0, 1360, 44, new Color(0.23f, 0.21f, 0.18f));
            MDynLabel("m-title", machine.Name + " · 魔法烹饪 · 第 " + _state.CraftLevelOf(CraftEngine.CookCraftId) + " 级    效率 " + eff +
                      "／升华 " + sub + "／增幅 " + amp + " · 每晚 " + wpn + " 点",
                      18, 6, 1180, 32, 19, fg);
            var close = MButton("m-close", "×", 1316, 6, 36, 32, CloseMachine);
            close.GetComponentInChildren<Text>().fontSize = 20;

            // 锅底液体行（标题栏下方）
            var sel = ms.SelectedRecipeId.HasValue ? Tables.Cook(ms.SelectedRecipeId.Value) : null;
            var potLine = CraftEngine.PotLine(machine, ms);
            MachinePotLineNow = potLine;
            int cap = def.LiquidCapacity > 0 ? def.LiquidCapacity : 600;
            bool potFull = CraftEngine.TotalLiquidMl(ms) >= cap;
            MDynLabel("m-pot", potLine, 18, 48, 660, 28, 16, potFull ? new Color(0.95f, 0.45f, 0.38f) : MachineGold());

            // 锅底液体按钮（按选中配方的液体种类生成）＋【倒空】
            float lx = 670f;
            if (sel != null)
            {
                var seenLiquids = new HashSet<int>();
                foreach (var s in CraftEngine.Stacks(sel))
                {
                    var ldef = Tables.Item(s.ItemId);
                    if (!CraftEngine.IsLiquid(ldef) || !seenLiquids.Add(s.ItemId)) continue;
                    var lid = s.ItemId;
                    var why = CraftEngine.LiquidAddReason(_state, machine, ms, lid);
                    bool can = why == null;
                    var lb = MButton("m-liq-" + lid, ldef.Name + " ＋10 ml", lx, 46, 154, 32, () =>
                    {
                        if (CraftEngine.AddLiquid(_state, machine, lid, out var msg)) ShowToast(msg.Length > 0 ? msg : "＋10 ml " + ldef.Name);
                        else ShowToast(msg);
                        Refresh();
                    }, can);
                    if (!can) lb.GetComponent<Button>().onClick.AddListener(() => ShowToast(why));
                    lx += 160f;
                    if (lx > 1220f) break;
                }
            }
            MButton("m-empty-pot", "倒空", 1250, 46, 92, 32, () =>
            {
                if (ms.Job != null) { ShowToast("这台还在用"); return; }
                CraftEngine.EmptyPot(ms);
                _state.CraftLog.Add("第 " + _state.Day + " 天：倒空锅底（不返还）");
                ShowToast("锅底已倒空（不返还）");
                Refresh();
            }, ms.Job == null);

            // 能量来源
            MDynLabel("m-energy-lbl", "能量来源（" + (def.EnergyKinds ?? "") + "）", 20, 86, 220, 22, 15, fg);
            MDynPanel("m-energy-bg", 20, 112, 42, 42, new Color(0.18f, 0.21f, 0.19f));
            _mEnergyRt = UiKit.Rect(_machineWin, "m-energy", new Vector2(28, 120), new Vector2(26, 26), new Vector2(0, 1));
            _machineDyn.Add(_mEnergyRt.gameObject);
            foreach (var e in CraftEngine.ItemsIn(_state, ms.MachineId, "energy")) DrawMachineItem(e, _mEnergyRt, 26, 0, 1, 1);

            // 符文区
            MDynLabel("m-rune-lbl", "符文区 " + colsRun + "×" + rowsRun + " · 效率 " + eff + "／升华 " + sub + "／增幅 " + amp, 20, 160, 320, 22, 15, fg);
            BuildArea("m-rune", 20, 186, colsRun, rowsRun, new Color(0.15f, 0.17f, 0.16f), out _mRuneRt);
            // 输入区
            MDynLabel("m-input-lbl", "输入区 " + colsIn + "×" + rowsIn, 266, 86, 230, 22, 15, fg);
            BuildArea("m-input", 266, 112, colsIn, rowsIn, new Color(0.17f, 0.19f, 0.16f), out _mInputRt);
            // 输出区
            MDynLabel("m-output-lbl", "输出区 " + colsOut + "×" + rowsOut, 20, 380, 230, 22, 15, fg);
            BuildArea("m-output", 20, 406, colsOut, rowsOut, new Color(0.18f, 0.16f, 0.15f), out _mOutputRt);
            // 容器位
            MDynLabel("m-container-lbl", "液体容器位 52×52", 266, 380, 230, 22, 15, fg);
            MDynPanel("m-container-bg", 266, 406, 60, 60, new Color(0.16f, 0.18f, 0.19f));
            _mContainerRt = UiKit.Rect(_machineWin, "m-container", new Vector2(272, 412), new Vector2(52, 52), new Vector2(0, 1));
            _machineDyn.Add(_mContainerRt.gameObject);
            foreach (var c in CraftEngine.ItemsIn(_state, ms.MachineId, "container")) DrawMachineItem(c, _mContainerRt, 52, 0, 1, 1);

            // 画区内的物品
            foreach (var it in CraftEngine.ItemsIn(_state, ms.MachineId, "rune")) DrawMachineItem(it, _mRuneRt, MCell, MGap, colsRun, rowsRun);
            foreach (var it in CraftEngine.ItemsIn(_state, ms.MachineId, "input")) DrawMachineItem(it, _mInputRt, MCell, MGap, colsIn, rowsIn);
            foreach (var it in CraftEngine.ItemsIn(_state, ms.MachineId, "output")) DrawMachineItem(it, _mOutputRt, MCell, MGap, colsOut, rowsOut);

            // 配方列表
            MDynLabel("m-recipe-lbl", "配方（已读可选；未读／等级不足为灰）", 560, 86, 360, 22, 15, fg);
            MDynPanel("m-recipe-bg", 560, 112, 410, 620, new Color(0.13f, 0.14f, 0.13f));
            var visible = CraftEngine.VisibleRecipes(_state);
            const int pageSize = 14;
            int pages = Math.Max(1, (visible.Count + pageSize - 1) / pageSize);
            if (_recipePage >= pages) _recipePage = pages - 1;
            if (_recipePage < 0) _recipePage = 0;
            int start = _recipePage * pageSize;
            float ry = 118f;
            for (int i = start; i < visible.Count && i < start + pageSize; i++)
            {
                var r = visible[i];
                bool read = CraftEngine.IsRead(_state, r);
                var od = Tables.Item(r.OutputItemId);
                bool levelOk = od == null || od.Level <= _state.CraftLevelOf(r.CraftId);
                bool selectable = read && levelOk && ms.Job == null;
                bool isSel = ms.SelectedRecipeId.HasValue && ms.SelectedRecipeId.Value == r.Id;
                string work = r.WorkNeed > 0 ? CraftEngine.NightsOf(r, def) + " 晚" : "立即";
                int maxQ = 1;
                foreach (var q in CraftEngine.Rules(r)) maxQ = Math.Max(maxQ, CraftEngine.QualityLevelOfId(q.QualityId));
                string label = (isSel ? "▶ " : "") + r.Name + " · 火候 " + r.HeatLevel + " · " + work + " · 最高品质 " + maxQ +
                               (!read ? "（未读）" : !levelOk ? "（等级不足）" : "");
                var rid = r.Id;
                var btn = UiKit.Btn(_machineWin, "m-recipe-" + rid, label, 14,
                                    new Vector2(568, ry), new Vector2(394, 34), () =>
                                    {
                                        if (!read) { ShowToast("先看配方书"); return; }
                                        if (!levelOk) { ShowToast("等级还不够，做不了这件"); return; }
                                        if (CraftEngine.SetRecipe(_state, machine, rid, out var msg))
                                        {
                                            _cancelArmed = false;
                                            if (msg.Length > 0) ShowToast(msg);
                                        }
                                        else ShowToast(msg);
                                        Refresh();
                                    },
                                    "mode_bar_bg", isSel ? new Color(0.42f, 0.35f, 0.20f) : new Color(0.21f, 0.20f, 0.17f));
                var bimg = btn.GetComponent<Image>();
                if (!selectable) bimg.color = new Color(0.20f, 0.20f, 0.18f, 0.82f);
                var btxt = btn.GetComponentInChildren<Text>();
                btxt.color = read && levelOk ? (isSel ? MachineGold() : fg) : MachineDim();
                btxt.alignment = TextAnchor.MiddleLeft;
                btxt.rectTransform.offsetMin = new Vector2(8f, 0f);
                _machineDyn.Add(btn.gameObject);
                ry += 36f;
            }
            // 翻页
            MButton("m-prev", "▲ 上一页", 568, 690, 120, 30, () => { if (_recipePage > 0) { _recipePage--; Refresh(); } }, _recipePage > 0);
            MDynLabel("m-page", (_recipePage + 1) + " / " + pages + "（共 " + visible.Count + " 条）", 700, 690, 180, 30, 14, fg, TextAnchor.MiddleCenter);
            MButton("m-next", "下一页 ▼", 880, 690, 92, 30, () => { if (_recipePage + 1 < pages) { _recipePage++; Refresh(); } }, _recipePage + 1 < pages);

            // 右侧：火候
            var energy = CraftEngine.EnergyItemOf(_state, ms.MachineId);
            bool magicFire = CraftEngine.IsMagicFire(energy);
            int stdHeat = sel != null ? sel.HeatLevel : 0;
            string heatLine = sel == null ? "火候 " + ms.Heat + " · 标准 —" : "火候 " + ms.Heat + " · 标准 " + stdHeat + (magicFire ? "（魔火）" : "");
            MachineHeatLineNow = heatLine;
            MDynLabel("m-heat-line", heatLine, 1000, 102, 330, 28, 17,
                      (sel != null && ms.Heat != stdHeat) ? new Color(0.95f, 0.80f, 0.45f) : fg);
            bool heatLocked = ms.Job != null;
            MButton("m-heat-minus", "火 −", 1000, 136, 120, 36, () =>
            {
                CraftEngine.AdjustHeat(_state, machine, -1, out var msg);
                if (msg.Length > 0) ShowToast(msg);
                Refresh();
            }, !heatLocked);
            MButton("m-heat-plus", "火 ＋", 1132, 136, 120, 36, () =>
            {
                CraftEngine.AdjustHeat(_state, machine, +1, out var msg);
                if (msg.Length > 0) ShowToast(msg);
                Refresh();
            }, !heatLocked);

            // 右侧：执行 / 取消
            string execLabel = ms.Job != null ? (_cancelArmed ? "确认取消" : "取消") : "执行";
            var execBtn = MButton("m-exec", execLabel, 1000, 200, 252, 52, () =>
            {
                if (ms.Job != null)
                {
                    if (!_cancelArmed || Time.unscaledTime - _cancelArmAt > 3f)
                    {
                        _cancelArmed = true; _cancelArmAt = Time.unscaledTime;
                        ShowToast("再点一次确认：取消后材料退回输入区，能量与维护费不退");
                        Refresh();
                        return;
                    }
                    CraftEngine.Cancel(_state, machine, out var cmsg);
                    _cancelArmed = false;
                    ShowToast(cmsg);
                    Refresh();
                    return;
                }
                var res = CraftEngine.Execute(_state, machine);
                ShowToast(res.Message);
                _cancelArmed = false;
                Refresh();
            }, true);
            execBtn.GetComponent<Image>().color = ms.Job != null ? new Color(0.48f, 0.27f, 0.24f) : new Color(0.33f, 0.44f, 0.30f);

            // 状态行 ＋ 当前现金
            var status = CraftEngine.StatusLine(_state, machine);
            _mStatusText = UiKit.Label(_machineWin, "m-status", status, 17,
                                       status == "好了，取走它" ? MachineGold() : fg,
                                       new Vector2(1000, 268), new Vector2(340, 30));
            _machineDyn.Add(_mStatusText.gameObject);
            _mCashText = UiKit.Label(_machineWin, "m-cash", "当前现金 " + _state.Cash + " μ", 16, fg,
                                     new Vector2(1000, 300), new Vector2(340, 26));
            _machineDyn.Add(_mCashText.gameObject);

            // 选中配方说明（料／调味／液体）
            if (sel != null)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append("制作说明：");
                foreach (var s in CraftEngine.Stacks(sel))
                {
                    var d = Tables.Item(s.ItemId);
                    if (d == null) continue;
                    sb.Append(CraftEngine.IsLiquid(d) ? d.Name + " " + s.Count + " 份（" + (s.Count * 10) + " ml）" : d.Name + "×" + s.Count).Append("；");
                }
                if (sel.SeasoningIds != null && sel.SeasoningIds.Count > 0)
                {
                    sb.Append("调味：");
                    foreach (var sid in sel.SeasoningIds)
                    {
                        var sd = Tables.Item(sid);
                        if (sd != null) sb.Append(sd.Name).Append("、");
                    }
                }
                MDynLabel("m-detail", sb.ToString(), 1000, 340, 340, 90, 14, MachineDim());
            }
            // 制作费用提示
            if (sel != null && sel.WorkNeed > 0)
            {
                var cr = CraftEngine.Craft(sel.CraftId);
                int maint = CraftEngine.MaintenanceAfter(cr != null ? cr.MaintenanceCost : 0, eff);
                MDynLabel("m-maint", "维护费 " + maint + " μ／夜（已扣第一晚）", 1000, 430, 340, 24, 14, MachineDim());
            }
            _machineDynCount = _machineDyn.Count;
        }

        // ------------------------------------------------------------------ 拖放：进机械 / 出机械
        bool AreaCell(RectTransform rt, Vector2 screen, int cols, int rows, out int col, out int row)
        {
            col = row = -1;
            if (rt == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local)) return false;
            float x = local.x, y = -local.y;
            if (x < 0 || y < 0) return false;
            col = Mathf.FloorToInt(x / (MCell + MGap));
            row = Mathf.FloorToInt(y / (MCell + MGap));
            return col >= 0 && row >= 0 && col < cols && row < rows;
        }

        bool TryDropIntoMachineAt(Vector2 screen, ItemInstance item, out string handledMsg)
        {
            handledMsg = null;
            ItemInstance machine = null;
            foreach (var it in _state.Items) if (it.Id == _openMachineId) { machine = it; break; }
            if (machine == null || item == null) return false;
            var ms = CraftEngine.MachineOf(_state, machine);
            if (item.Zone == Zone.Machine && item.MachineId == ms.MachineId && ms.Job != null)
            { handledMsg = "这台还在用"; return true; }
            var def = machine.Def;
            if (_mEnergyRt != null && RectTransformUtility.RectangleContainsScreenPoint(_mEnergyRt, screen, null))
            {
                if (!CraftEngine.PlaceInto(_state, machine, item, "energy", 0, 0, out var why)) { handledMsg = why; return true; }
                handledMsg = why;
                return true;
            }
            if (AreaCell(_mInputRt, screen, CraftEngine.MachineCols(def, "input"), CraftEngine.MachineRows(def, "input"), out var ic, out var ir))
            {
                if (!CraftEngine.PlaceInto(_state, machine, item, "input", ic, ir, out var why)) { handledMsg = why; return true; }
                handledMsg = why; return true;
            }
            if (AreaCell(_mRuneRt, screen, CraftEngine.MachineCols(def, "rune"), CraftEngine.MachineRows(def, "rune"), out var rc, out var rr))
            {
                if (!CraftEngine.PlaceInto(_state, machine, item, "rune", rc, rr, out var why)) { handledMsg = why; return true; }
                handledMsg = why; return true;
            }
            if (_mContainerRt != null && RectTransformUtility.RectangleContainsScreenPoint(_mContainerRt, screen, null))
            {
                if (!CraftEngine.PlaceInto(_state, machine, item, "container", 0, 0, out var why)) { handledMsg = why; return true; }
                handledMsg = why; return true;
            }
            // 拖到弹窗其它位置（配方列表等）＝无效落点，弹回
            handledMsg = "";
            return true;
        }

        /// <summary>DropAt 的前置钩子：返回 true ＝ 本次落点已处理（进机械／被拒）；false ＝ 继续原来的格子落位。</summary>
        bool TryMachineDropPre(Vector2 screen, ItemInstance it, List<ItemInstance> dragMembers)
        {
            if (it == null) return false;
            // 机械本身在跑活时不能被拖走
            if (it.Def != null && CraftEngine.IsMachine(it.Def))
            {
                var ms0 = CraftEngine.MachineOf(_state, it);
                if (ms0.Job != null)
                {
                    ShowToast(LastDropReason = "这台还在用");
                    return true;
                }
            }
            bool inMachineWin = MachineWindowContains(screen);
            bool fromMachine = it.Zone == Zone.Machine;
            if (fromMachine)
            {
                var ms = CraftEngine.MachineOf(_state, it.MachineId);
                if (ms != null && ms.Job != null)
                {
                    ShowToast(LastDropReason = "这台还在用");
                    return true;
                }
                if (inMachineWin)
                {
                    if (dragMembers != null && dragMembers.Count > 1)
                    {
                        ShowToast(LastDropReason = "机械窗一次只拖一件");
                        return true;
                    }
                    if (TryDropIntoMachineAt(screen, it, out var msg))
                    {
                        if (!string.IsNullOrEmpty(msg)) ShowToast(LastDropReason = msg);
                        return true;
                    }
                    return true;
                }
                // 非在制：从机械窗拖回店铺（输出区取货 / 输入区撤回 / 符文取下 / 能量取下）
                it.Zone = Zone.Floor;
                it.Parent = 0;
                it.MachineId = 0;
                it.MachineArea = "";
                it.Col = 0; it.Row = 0;
                // 继续走通用落位判定（Floor → Counter/Display/Floor/Bag）
                if (!string.IsNullOrEmpty(LastDropReason)) { ShowToast(LastDropReason); return true; }
                return false;
            }
            if (inMachineWin)
            {
                if (dragMembers != null && dragMembers.Count > 1)
                {
                    ShowToast(LastDropReason = "机械窗一次只拖一件");
                    return true;
                }
                if (TryDropIntoMachineAt(screen, it, out var msg))
                {
                    if (!string.IsNullOrEmpty(msg)) ShowToast(LastDropReason = msg);
                    return true;
                }
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ 配方书 / 制作说明
        public void OpenRecipeBook(ItemInstance book)
        {
            if (book?.Def == null) return;
            _openBookItemId = book.Id;
            _bookDetailId = 0;
            _bookRecipeIds.Clear();
            foreach (var r in CraftEngine.RecipesOfBook(_state, book.Def.Id)) _bookRecipeIds.Add(r.Id);
            _openMachineId = 0;
            if (_machineWin != null) _machineWin.gameObject.SetActive(false);
            ClearMachineDynamic();
            Refresh();
        }

        void CloseBookWindow()
        {
            _openBookItemId = 0;
            _bookDetailId = 0;
            if (_bookWin != null) _bookWin.gameObject.SetActive(false);
            ClearBookDynamic();
            Refresh();
        }

        void MarkBookDetailRead()
        {
            if (_bookDetailId != 0)
            {
                CraftEngine.MarkRead(_state, _bookDetailId);
                _state.CraftLog.Add("第 " + _state.Day + " 天：阅读配方 " + _bookDetailId);
                _bookDetailId = 0;
            }
        }

        public string RecipeDetailText(Cook r)
        {
            if (r == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(r.Name).Append("\n");
            sb.Append("要什么料：");
            foreach (var s in CraftEngine.Stacks(r))
            {
                var d = Tables.Item(s.ItemId);
                if (d == null) continue;
                sb.Append(CraftEngine.IsLiquid(d) ? d.Name + " " + s.Count + " 份＝" + (s.Count * 10) + " ml" : d.Name + "×" + s.Count).Append("；");
            }
            if (r.SeasoningIds != null) foreach (var sid in r.SeasoningIds) { var sd = Tables.Item(sid); if (sd != null) sb.Append("调味 " + sd.Name + "；"); }
            sb.Append("\n要多少工作量：").Append(r.WorkNeed > 0 ? CraftEngine.NightsOf(r, Tables.Item(CraftEngine.PotItemId)) + " 晚（" + r.WorkNeed + " 点）" : "立即");
            sb.Append("\n能量类型：火源（fire）");
            var od = Tables.Item(r.OutputItemId);
            sb.Append("\n产出物与件数：").Append(od != null ? od.Name : r.OutputItemId.ToString()).Append(" ×").Append(r.OutputCount);
            if (od != null && od.LiquidMl > 0) sb.Append("（每件 " + od.LiquidMl + " ml）");
            sb.Append("\n是否要自备容器：").Append(od != null && od.LiquidMl > 0 ? "是（液体产物，输出容量 ≥ " + (r.OutputCount * od.LiquidMl) + " ml）" : "否");
            sb.Append("\n品质条件：");
            foreach (var q in CraftEngine.Rules(r)) sb.Append(q.CondKey).Append(" → ").Append(CraftEngine.QualityLevelOfId(q.QualityId)).Append(" 档；");
            return sb.ToString();
        }

        void RefreshBookWindow()
        {
            if (_bookWin == null) return;
            if (_openBookItemId == 0)
            {
                _bookWin.gameObject.SetActive(false);
                ClearBookDynamic();
                return;
            }
            ItemInstance book = null;
            foreach (var it in _state.Items) if (it.Id == _openBookItemId) { book = it; break; }
            if (book?.Def == null) { _openBookItemId = 0; _bookWin.gameObject.SetActive(false); ClearBookDynamic(); return; }
            _bookWin.gameObject.SetActive(true);
            ClearBookDynamic();
            var fg = MachineFg();
            var title = UiKit.Label(_bookWin, "b-title", book.Name + "（点击一条看制作说明；读过才可用）", 19, fg, new Vector2(20, 12), new Vector2(860, 32));
            _bookDyn.Add(title.gameObject);
            var close = UiKit.Btn(_bookWin, "b-close", "×", 20, new Vector2(956, 10), new Vector2(34, 32), CloseBookWindow, "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _bookDyn.Add(close.gameObject);
            if (_bookDetailId != 0)
            {
                var r = Tables.Cook(_bookDetailId);
                var bg = UiKit.Panel(_bookWin, "b-detail-bg", new Vector2(40, 60), new Vector2(920, 540), "menu_bg", new Color(0.16f, 0.15f, 0.13f, 0.98f));
                _bookDyn.Add(bg.gameObject);
                var dt = UiKit.Label(bg.transform, "b-detail", RecipeDetailText(r), 17, fg, new Vector2(24, 20), new Vector2(872, 440), TextAnchor.UpperLeft);
                _bookDyn.Add(dt.gameObject);
                var ok = UiKit.Btn(bg.transform, "b-read", "记下了", 17, new Vector2(360, 480), new Vector2(200, 44), () =>
                {
                    MarkBookDetailRead();
                    Refresh();
                }, "mode_bar_bg", new Color(0.33f, 0.44f, 0.30f));
                _bookDyn.Add(ok.gameObject);
                return;
            }
            float y = 56f;
            foreach (var rid in _bookRecipeIds)
            {
                var r = Tables.Cook(rid);
                if (r == null) continue;
                var id = rid;
                string label = r.Name + " · 火候 " + r.HeatLevel + " · " + (r.WorkNeed > 0 ? CraftEngine.NightsOf(r, Tables.Item(CraftEngine.PotItemId)) + " 晚" : "立即") +
                               " · " + (CraftEngine.IsRead(_state, r) ? "已读" : "未读");
                var btn = UiKit.Btn(_bookWin, "b-row-" + id, label, 15, new Vector2(20, y), new Vector2(960, 34), () =>
                {
                    _bookDetailId = id;
                    Refresh();
                }, "mode_bar_bg", new Color(0.21f, 0.20f, 0.17f));
                btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                _bookDyn.Add(btn.gameObject);
                y += 36f;
                if (y > 580f) break;
            }
        }

        // ------------------------------------------------------------------ 自测接口（直接走规则层，不经屏幕坐标）
        public bool MachineTestPlace(ItemInstance machine, ItemInstance item, string area, int col, int row, out string msg)
            => CraftEngine.PlaceInto(_state, machine, item, area, col, row, out msg);
        public bool MachineTestAddLiquid(ItemInstance machine, int liquidId, out string msg)
            => CraftEngine.AddLiquid(_state, machine, liquidId, out msg);
        public bool MachineTestSelect(ItemInstance machine, int recipeId, out string msg)
            => CraftEngine.SetRecipe(_state, machine, recipeId, out msg);
        public bool MachineTestHeat(ItemInstance machine, int delta, out string msg)
            => CraftEngine.AdjustHeat(_state, machine, delta, out msg);
        public CraftOutcome MachineTestExecute(ItemInstance machine) => CraftEngine.Execute(_state, machine);
        public bool MachineTestCancel(ItemInstance machine, out string msg) => CraftEngine.Cancel(_state, machine, out msg);
        public string MachineTestTip(ItemInstance it) => TipText(it);
    }
}
