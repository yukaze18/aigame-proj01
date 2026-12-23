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

        // 2026-12-17：窗口改版——高度减半、功能区横向一排、配方按钮＋容器式配方列表、窗口可拖动并记忆位置
        const float MWinW = 1360f, MWinH = 410f;
        const float MWinDefaultX = 280f, MWinDefaultY = 130f;
        const string MWinPrefX = "machine_win_x", MWinPrefY = "machine_win_y";
        const int RecipePageSize = 24, RecipeCardsPerRow = 8;
        const float RWinW = 480f, RWinH = 262f;
        bool _machineDragging;
        Vector2 _machineDragStart;
        RectTransform _recipeWin;
        readonly List<GameObject> _recipeDyn = new List<GameObject>();
        readonly List<(RectTransform rt, int id)> _recipeCards = new List<(RectTransform rt, int id)>();
        bool _recipePickerOpen;
        int _liquidDialogMachineId, _liquidDialogItemId, _liquidDialogAmountMl = 10;
        RectTransform _liquidDialog;
        readonly List<GameObject> _liquidDialogDyn = new List<GameObject>();
        Text _liquidAmountText;
        int _liquidDialogMaxMl;

        const int MCell = (int)GridCell, MGap = (int)GridGap, MAreaCols = 8, MAreaRows = 6;

        public bool MachineWindowOpen => _machineWin != null && _machineWin.gameObject.activeSelf && _openMachineId != 0;
        public bool BookWindowOpen => _openBookItemId != 0;
        public int OpenMachineId => _openMachineId;
        public string MachineStatusNow => _mStatusText != null ? _mStatusText.text : "";
        public string MachinePotLineNow { get; private set; } = "";
        public string MachineHeatLineNow { get; private set; } = "";
        public int MachineDynCount => _machineDynCount;
        public Vector2 MachineWindowSize => _machineWin != null ? _machineWin.sizeDelta : Vector2.zero;
        /// <summary>火源槽（能量槽）里画出来的格子数（应为 1×2＝2；自测用）。</summary>
        public int EnergyGridCells => _mEnergyRt != null ? _mEnergyRt.childCount : 0;
        /// <summary>机械窗左上角（画布坐标，y 向下）。</summary>
        public Vector2 MachineWindowPos => _machineWin != null ? new Vector2(_machineWin.anchoredPosition.x, -_machineWin.anchoredPosition.y) : Vector2.zero;
        public Vector2 MachineTitleCanvasPoint { get { var p = MachineWindowPos; return new Vector2(p.x + 24f, p.y + 18f); } }
        public bool RecipePickerOpen => _recipePickerOpen && _recipeWin != null && _recipeWin.gameObject.activeSelf;
        public int RecipePickerCardCount => _recipeCards.Count;
        public int RecipePickerPage => _recipePage;
        public List<int> RecipePickerCardIds { get { var ids = new List<int>(); foreach (var c in _recipeCards) ids.Add(c.id); return ids; } }
        public int RecipePickerTotal => UnlockedRecipes(_state, OpenMachineCraftId()).Count;
        public int RecipePickerPageCount => Math.Max(1, (RecipePickerTotal + RecipePageSize - 1) / RecipePageSize);

        int OpenMachineCraftId()
        {
            var m = OpenMachineItem();
            return m?.Def != null ? m.Def.CraftId : 0;
        }

        ProductionProfile ProfileOfMachine(ItemInstance machine)
            => RecipeRegistry.ProfileOfCraft(machine?.Def != null ? machine.Def.CraftId : 0);

        string CraftNameOfMachine(ItemInstance machine)
        {
            var c = machine?.Def != null ? Tables.Craft(machine.Def.CraftId) : null;
            return c != null && !string.IsNullOrEmpty(c.Name) ? c.Name : "生产";
        }

        public bool MachineWindowContains(Vector2 screen)
            => MachineWindowOpen && RectTransformUtility.RectangleContainsScreenPoint(_machineWin, screen, null);

        /// <summary>液体用量窗的前置校验（不飘字）：null＝可打开。</summary>
        string LiquidDialogBlockReason(ItemInstance liquid)
        {
            if (!MachineWindowOpen) return "先打开机器";
            var machine = OpenMachineItem();
            if (machine?.Def == null) return "先打开机器";
            var profile = ProfileOfMachine(machine);
            if (!profile.ShowLiquidUi) return profile.LiquidRejectHint;
            if (liquid?.Def == null || !CraftEngine.IsLiquid(liquid.Def)) return "不是这道配方的料";
            var ms = CraftEngine.MachineOf(_state, machine);
            return CraftEngine.LiquidAddReason(_state, machine, ms, liquid.Def.Id);
        }

        /// <summary>尝试为一份液体打开「液体用量」小窗（拖到锅图标／双击／右键走同一入口）；被拒时飘字原因。</summary>
        public bool TryOpenLiquidDialog(ItemInstance liquid)
        {
            if (liquid?.Def == null || !CraftEngine.IsLiquid(liquid.Def)) return false;
            var why = LiquidDialogBlockReason(liquid);
            if (why != null) { ShowToast(LastDropReason = why); return true; }
            OpenLiquidAmountDialog(liquid);
            return true;
        }

        /// <summary>双击／右键食材：直接放进当前打开的机器的输入区；液体则弹用量窗。返回是否已处理。</summary>
        public bool TryAddItemToOpenMachine(ItemInstance it)
        {
            if (!MachineWindowOpen || it?.Def == null || it.Zone == Zone.Machine) return false;
            if (CraftEngine.IsLiquid(it.Def)) return TryOpenLiquidDialog(it);
            if (it.Def.Kind != "material" && it.Def.Kind != "treasure") return false;
            var machine = OpenMachineItem();
            if (machine == null || machine == it) return false;
            if (!CraftEngine.PlaceInto(_state, machine, it, "input", 0, 0, out var msg))
            { ShowToast(LastDropReason = msg); return true; }
            if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
            Refresh();
            return true;
        }

        /// <summary>
        /// Ctrl 快捷移动：这台机器对这件东西的自动去处（"input"／"energy"／"rune"）。
        /// null＝这台机器收不了（在制、没选配方、液体、不是这台机器的料等）→ Ctrl 跳过它继续看后面的窗口。
        /// </summary>
        string CtrlMachineArea(ItemInstance machine, MachineState ms, ItemInstance it)
        {
            if (machine?.Def == null || ms == null || it?.Def == null || it == machine) return null;
            if (ms.Job != null || CraftEngine.IsLiquid(it.Def)) return null;
            if (CraftEngine.HasTag(it.Def, "fire"))
            {
                if (!CraftEngine.EnergyKindsAllow(machine.Def, it.Def)) return null;
                if (it.W != 1 || it.H != 2) return null;
                return "energy";
            }
            if (it.Def.Kind == "rune")
                return CraftEngine.MachineCols(machine.Def, "rune") > 0 ? "rune" : null;
            if ((it.Def.Kind != "material" && it.Def.Kind != "treasure") || !ms.SelectedRecipeId.HasValue) return null;
            var recipe = RecipeRegistry.Recipe(ms.SelectedRecipeId.Value);
            if (recipe == null) return null;
            return CraftEngine.AllowedSolidReason(_state, ms, recipe, it) == null ? "input" : null;
        }

        void OpenLiquidAmountDialog(ItemInstance liquid)
        {
            if (!MachineWindowOpen || liquid?.Def == null || !CraftEngine.IsLiquid(liquid.Def)) return;
            var machine = OpenMachineItem();
            if (machine == null) return;
            _liquidDialogMachineId = machine.Id;
            _liquidDialogItemId = liquid.Def.Id;
            _liquidDialogAmountMl = 10;
            _liquidDialogMaxMl = 10;
            RefreshLiquidDialog();
            _liquidDialog.gameObject.SetActive(true);
            _liquidDialog.SetAsLastSibling();
        }

        void CloseLiquidDialog()
        {
            _liquidDialogMachineId = 0;
            _liquidDialogItemId = 0;
            if (_liquidDialog != null) _liquidDialog.gameObject.SetActive(false);
            foreach (var go in _liquidDialogDyn) if (go != null) UnityEngine.Object.Destroy(go);
            _liquidDialogDyn.Clear();
            _liquidAmountText = null;
        }

        void RefreshLiquidDialog()
        {
            if (_liquidDialog == null || _liquidDialogMachineId == 0 || _liquidDialogItemId == 0) return;
            var machine = OpenMachineItem();
            if (machine == null) { CloseLiquidDialog(); return; }
            int stock = CraftEngine.LiquidStockMl(_state, machine, _liquidDialogItemId);
            if (stock <= 0) { CloseLiquidDialog(); return; }
            var ms = CraftEngine.MachineOf(_state, machine);
            int cap = machine.Def.LiquidCapacity > 0 ? machine.Def.LiquidCapacity : 600;
            int freeMl = Math.Max(0, cap - CraftEngine.TotalLiquidMl(ms));
            _liquidDialogMaxMl = Math.Max(0, Math.Min(stock, freeMl) / 10 * 10);
            if (_liquidDialogAmountMl > _liquidDialogMaxMl) _liquidDialogAmountMl = Math.Max(10, _liquidDialogMaxMl);
            if (_liquidDialogDyn.Count > 0)
            {
                if (_liquidAmountText != null)
                    _liquidAmountText.text = "本次加入 " + _liquidDialogAmountMl + " ml（每次 10 ml；可用 " + stock + " ml）";
                return;
            }
            var ldef = Tables.Item(_liquidDialogItemId);
            var title = UiKit.Label(_liquidDialog, "liquid-title", "加入锅底 · " + (ldef != null ? ldef.Name : "液体"), 18, MachineFg(),
                                    new Vector2(20f, 12f), new Vector2(330f, 30f));
            _liquidDialogDyn.Add(title.gameObject);
            _liquidAmountText = UiKit.Label(_liquidDialog, "liquid-amount", "本次加入 " + _liquidDialogAmountMl + " ml（每次 10 ml；可用 " + stock + " ml）", 17, MachineGold(),
                                            new Vector2(20f, 58f), new Vector2(360f, 32f), TextAnchor.MiddleCenter);
            _liquidDialogDyn.Add(_liquidAmountText.gameObject);
            var minus = UiKit.Btn(_liquidDialog, "liquid-minus", "− 10 ml", 16, new Vector2(30f, 106f), new Vector2(110f, 38f),
                                  () => { _liquidDialogAmountMl = Math.Max(10, _liquidDialogAmountMl - 10); RefreshLiquidDialog(); },
                                  "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            var plus = UiKit.Btn(_liquidDialog, "liquid-plus", "+ 10 ml", 16, new Vector2(260f, 106f), new Vector2(110f, 38f),
                                 () => { _liquidDialogAmountMl = Math.Min(Math.Max(10, _liquidDialogMaxMl), _liquidDialogAmountMl + 10); RefreshLiquidDialog(); },
                                 "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _liquidDialogDyn.Add(minus.gameObject);
            _liquidDialogDyn.Add(plus.gameObject);
            var ok = UiKit.Btn(_liquidDialog, "liquid-confirm", "加入锅中", 16, new Vector2(75f, 164f), new Vector2(130f, 38f),
                               () =>
                               {
                                   machine = OpenMachineItem();
                                   if (machine == null) { CloseLiquidDialog(); return; }
                                   if (CraftEngine.AddLiquidAmount(_state, machine, _liquidDialogItemId, _liquidDialogAmountMl, out var msg))
                                   {
                                       ShowToast("已加入 " + _liquidDialogAmountMl + " ml");
                                       CloseLiquidDialog();
                                       Refresh();
                                   }
                                   else
                                   {
                                       ShowToast(msg);
                                       if (msg == "液体不够") { CloseLiquidDialog(); Refresh(); }
                                   }
                               }, "mode_bar_bg", new Color(0.33f, 0.44f, 0.30f));
            var cancel = UiKit.Btn(_liquidDialog, "liquid-cancel", "取消", 16, new Vector2(210f, 164f), new Vector2(110f, 38f),
                                   () => CloseLiquidDialog(), "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _liquidDialogDyn.Add(ok.gameObject);
            _liquidDialogDyn.Add(cancel.gameObject);
        }

        public bool LiquidDialogOpen => _liquidDialog != null && _liquidDialog.gameObject.activeSelf;
        public bool CloseLiquidDialogOnEscape()
        {
            if (!LiquidDialogOpen) return false;
            CloseLiquidDialog();
            return true;
        }
        public bool TryHandleLiquidDialogClick(Vector2 screen)
        {
            if (!LiquidDialogOpen) return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(_liquidDialog, screen, null)) return true;
            CloseLiquidDialog();
            return true;
        }

        public bool TryHandleMachinePotClick(Vector2 screen)
        {
            if (!MachineWindowOpen || _mContainerRt == null || RecipePickerUnder(screen) || LiquidDialogOpen
                || ContainerWindowAboveMachineAt(screen)) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_mContainerRt, screen, null)) return false;
            return true;                    // 点锅图标不再弹"先选液体"提示；加液体改为把液体拖到锅图标上
        }

        public int LiquidDialogAmountMl => _liquidDialogAmountMl;
        public int LiquidDialogMaxMl => _liquidDialogMaxMl;

        void BuildMachineOverlay()
        {
            _machineWin = UiKit.Panel(_root, "machine-win", LoadMachineWindowPos(), new Vector2(MWinW, MWinH),
                                      "menu_bg", new Color(0.10f, 0.10f, 0.09f, 0.97f)).rectTransform;
            _machineWin.gameObject.SetActive(false);
            _bookWin = UiKit.Panel(_root, "book-win", new Vector2(460f, 220f), new Vector2(1000f, 640f),
                                   "menu_bg", new Color(0.11f, 0.10f, 0.09f, 0.98f)).rectTransform;
            _bookWin.gameObject.SetActive(false);
            _recipeWin = UiKit.Panel(_root, "recipe-win", new Vector2(700f, 560f), new Vector2(RWinW, RWinH),
                                     "menu_bg", new Color(0.11f, 0.10f, 0.09f, 0.98f)).rectTransform;
            _recipeWin.gameObject.SetActive(false);
            _liquidDialog = UiKit.Panel(_root, "liquid-dialog", new Vector2(740f, 400f), new Vector2(400f, 220f),
                                        "menu_bg", new Color(0.11f, 0.10f, 0.09f, 0.98f)).rectTransform;
            _liquidDialog.gameObject.SetActive(false);
        }

        Vector2 LoadMachineWindowPos()
        {
            var root = UiSkin.Stage;
            float x = PlayerPrefs.GetFloat(MWinPrefX, MWinDefaultX);
            float y = PlayerPrefs.GetFloat(MWinPrefY, MWinDefaultY);
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, root.x - MWinW));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, root.y - MWinH));
            return new Vector2(x, y);
        }

        void SaveMachineWindowPos()
        {
            var p = MachineWindowPos;
            PlayerPrefs.SetFloat(MWinPrefX, p.x);
            PlayerPrefs.SetFloat(MWinPrefY, p.y);
            PlayerPrefs.Save();
        }

        /// <summary>机械窗回到默认位置（自测／截图用，也清掉记下的位置）。</summary>
        public void ResetMachineWindowPos()
        {
            if (_machineWin != null) _machineWin.anchoredPosition = new Vector2(MWinDefaultX, -MWinDefaultY);
            PlayerPrefs.SetFloat(MWinPrefX, MWinDefaultX);
            PlayerPrefs.SetFloat(MWinPrefY, MWinDefaultY);
            PlayerPrefs.Save();
        }

        ItemInstance OpenMachineItem()
        {
            if (_openMachineId == 0) return null;
            foreach (var it in _state.Items) if (it.Id == _openMachineId) return it;
            return null;
        }

        static List<RecipeSpec> UnlockedRecipes(DemoState st, int craftId)
        {
            var list = new List<RecipeSpec>();
            if (st == null) return list;
            foreach (var r in RecipeRegistry.VisibleRecipes(st, craftId))
                if (RecipeRegistry.IsRead(st, r)) list.Add(r);
            return list;
        }

        void CloseMachine()
        {
            CloseRecipePicker();
            _openMachineId = 0;
            RemoveCtrlPlace(CtrlPlaceKind.Machine, 0);          // 关掉机械窗＝从最近窗口栈移除
            if (_machineWin != null) _machineWin.gameObject.SetActive(false);
            ClearMachineDynamic();
            _itemViews.Clear();
            Refresh();
        }

        void ClearMachineDynamic()
        {
            foreach (var go in _machineDyn)
                if (go != null)
                {
                    go.SetActive(false);
                    go.name = "_old_machine_dyn";
                    UnityEngine.Object.Destroy(go);
                }
            _machineDyn.Clear();
            _mRuneRt = _mInputRt = _mOutputRt = _mEnergyRt = _mContainerRt = null;
            _mStatusText = _mCashText = null;
        }

        void ClearRecipeDyn()
        {
            foreach (var go in _recipeDyn) if (go != null) UnityEngine.Object.Destroy(go);
            _recipeDyn.Clear();
            _recipeCards.Clear();
        }

        void CloseRecipePicker()
        {
            _recipePickerOpen = false;
            ClearRecipeDyn();
            if (_recipeWin != null) _recipeWin.gameObject.SetActive(false);
        }

        void OpenRecipePicker()
        {
            if (!MachineWindowOpen || _recipeWin == null) return;
            _recipePickerOpen = true;
            _recipePage = 0;
            PositionRecipePicker();
            _recipeWin.gameObject.SetActive(true);
            _recipeWin.SetAsLastSibling();
        }

        void PositionRecipePicker()
        {
            if (_recipeWin == null || _machineWin == null) return;
            var root = _rootRt != null && _rootRt.rect.width > 1f ? _rootRt.rect.size : UiSkin.Stage;
            var tl = MachineWindowPos;
            float x = Mathf.Clamp(tl.x + (MWinW - RWinW) * 0.5f, 0f, Mathf.Max(0f, root.x - RWinW));
            float y = tl.y + MWinH + 10f;
            if (y + RWinH > root.y - 10f) y = tl.y - RWinH - 10f;
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, root.y - RWinH));
            _recipeWin.anchoredPosition = new Vector2(x, -y);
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
            CloseRecipePicker();
            _openMachineId = machine.Id;
            _recipePage = 0;
            _cancelArmed = false;
            if (_bookWin != null) _bookWin.gameObject.SetActive(false);
            _openBookItemId = 0; _bookDetailId = 0;
            Refresh();
            BringMachineWindowToFront();                        // 容器窗口后建会压住机械窗：打开魔锅／机器时提上来
            Debug.Log("[机械] 打开 " + machine.Name);
        }

        /// <summary>
        /// 把机械窗提到最上层（与容器窗口共用 _root 兄弟层级）；它自己的配方列表／配方书／液体用量窗跟在它上面。
        /// 点机械窗、打开机械窗、从容器里打开魔锅都走这条（2026-12-20 本人反馈）。
        /// </summary>
        public void BringMachineWindowToFront()
        {
            if (_machineWin == null || !_machineWin.gameObject.activeSelf) return;
            _machineWin.SetAsLastSibling();
            if (_openMachineId != 0) TouchCtrlStack(CtrlPlaceKind.Machine, _openMachineId);
            if (_recipePickerOpen && _recipeWin != null && _recipeWin.gameObject.activeSelf) _recipeWin.SetAsLastSibling();
            if (_openBookItemId != 0 && _bookWin != null && _bookWin.gameObject.activeSelf) _bookWin.SetAsLastSibling();
            if (_liquidDialog != null && _liquidDialog.gameObject.activeSelf) _liquidDialog.SetAsLastSibling();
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

        Text MDynLabel(string name, string text, float x, float y, float w, float h, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var t = UiKit.Label(_machineWin, name, text, size, color, new Vector2(x, y), new Vector2(w, h), anchor);
            _machineDyn.Add(t.gameObject);
            return t;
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
            var machine = OpenMachineItem();
            if (machine == null || !CraftEngine.IsMachine(machine.Def))
            {
                CloseRecipePicker();
                _openMachineId = 0;
                _machineWin.gameObject.SetActive(false);
                ClearMachineDynamic();
                return;
            }
            _machineWin.gameObject.SetActive(true);
            ClearMachineDynamic();
            var ms = CraftEngine.MachineOf(_state, machine);
            var def = machine.Def;
            var fg = MachineFg();
            int eff = CraftEngine.Efficiency(_state, ms);
            int sub = CraftEngine.Sublimation(_state, ms);
            int amp = CraftEngine.Amplify(_state, ms);
            int wpn = CraftEngine.WorkPerNight(def, amp);
            int colsIn = CraftEngine.MachineCols(def, "input"), rowsIn = CraftEngine.MachineRows(def, "input");
            int colsRune = CraftEngine.MachineCols(def, "rune"), rowsRune = CraftEngine.MachineRows(def, "rune");
            int colsOut = CraftEngine.MachineCols(def, "output"), rowsOut = CraftEngine.MachineRows(def, "output");
            var profile = ProfileOfMachine(machine);
            var sel = ms.SelectedRecipeId.HasValue ? RecipeRegistry.Recipe(ms.SelectedRecipeId.Value) : null;

            // 顶栏
            MDynPanel("m-title-bg", 0, 0, MWinW, 44, new Color(0.23f, 0.21f, 0.18f));
            MDynLabel("m-title", machine.Name + " · " + CraftNameOfMachine(machine) + " · 第 " + _state.CraftLevelOf(def.CraftId) + " 级    效率 " + eff +
                      "／升华 " + sub + "／增幅 " + amp + " · 每晚 " + wpn + " 点", 24, 6, 1230, 32, 19, fg);
            var close = MButton("m-close", "×", 1316, 6, 36, 32, CloseMachine);
            close.GetComponentInChildren<Text>().fontSize = 20;

            // 锅底液体行
            if (profile.ShowLiquidUi)
            {
                var potLine = CraftEngine.PotLine(machine, ms);
                MachinePotLineNow = potLine;
                int cap = def.LiquidCapacity > 0 ? def.LiquidCapacity : 600;
                bool potFull = CraftEngine.TotalLiquidMl(ms) >= cap;
                MDynLabel("m-pot", potLine, 24, 46, 600, 28, 16, potFull ? new Color(0.95f, 0.45f, 0.38f) : MachineGold());
            }
            else
            {
                MachinePotLineNow = "";
            }

            // 横向一排功能区：输入区 → 符文区 → 锅 → 能量 → 配方按钮 → 输出区 → 火候调整 → 执行按钮
            const float inputX = 22f, runeX = 260f, potX = 470f, energyX = 568f, recipeX = 638f, outputX = 782f, heatX = 1020f, execX = 1198f;
            const float labelY = 78f, areaTop = 102f;
            const float inputW = 230f, runeW = 202f, potW = 90f, energyW = 62f, recipeW = 136f, outputW = 230f, heatW = 170f, execW = 140f;

            // 输入区
            MDynLabel("m-input-lbl", "输入区 " + colsIn + "×" + rowsIn, inputX, labelY, inputW, 22, 15, fg);
            BuildArea("m-input", inputX, areaTop, colsIn, rowsIn, new Color(0.17f, 0.19f, 0.16f), out _mInputRt);
            // 符文区
            MDynLabel("m-rune-lbl", "符文区 " + colsRune + "×" + rowsRune, runeX, labelY, runeW, 22, 15, fg);
            BuildArea("m-rune", runeX, areaTop, colsRune, rowsRune, new Color(0.15f, 0.17f, 0.16f), out _mRuneRt);
            // 锅/釜（无格子；只显示文字图标，悬停看详情；不再接收液体容器）
            MDynLabel("m-container-lbl", profile.VesselGlyph, potX, labelY, potW, 22, 15, fg);
            MDynPanel("m-container-bg", potX, areaTop, potW, 174f, new Color(0.16f, 0.18f, 0.19f));
            _mContainerRt = UiKit.Rect(_machineWin, "m-container", new Vector2(potX + 4f, areaTop + 4f),
                                       new Vector2(potW - 8f, 166f), new Vector2(0f, 1f));
            _machineDyn.Add(_mContainerRt.gameObject);
            var icon = UiKit.Label(_machineWin, "m-pot-icon", profile.VesselGlyph, 54, MachineGold(),
                                   new Vector2(potX, areaTop + 34f), new Vector2(potW, 80f), TextAnchor.MiddleCenter);
            _machineDyn.Add(icon.gameObject);
            MDynLabel("m-pot-name", def.Name, potX, areaTop + 130f, potW, 24f, 13, MachineDim(), TextAnchor.MiddleCenter);

            // 能量（放在锅的右侧，2026-12-17 口径）
            string ekindCn = "";
            foreach (var raw in (def.EnergyKinds ?? "").Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (ekindCn.Length > 0) ekindCn += "/";
                ekindCn += TagCnOf(raw.Trim());
            }
            MDynLabel("m-energy-lbl", "火源槽 1×2", energyX, labelY, energyW, 22, 12, fg);
            // 火源槽＝明确的 1×2 格子（两格 26×26，和输入／符文／输出区同一套格子画法）
            BuildArea("m-energy", energyX + 16f, areaTop, 1, 2, new Color(0.18f, 0.21f, 0.19f), out _mEnergyRt);
            MDynLabel("m-energy-kind", ekindCn.Length > 0 ? "仅收" + ekindCn : "收任意能量", energyX, areaTop + 60f, 66f, 28f, 11, MachineDim(), TextAnchor.MiddleCenter);
            foreach (var e in CraftEngine.ItemsIn(_state, ms.MachineId, "energy")) DrawMachineItem(e, _mEnergyRt, MCell, MGap, 1, 2);

            // 配方按钮（点开已解锁配方列表）
            var recipeBtn = MButton("m-recipe-open", "配方", recipeX, areaTop, recipeW, 174f, () =>
            {
                if (RecipePickerOpen) CloseRecipePicker();
                else OpenRecipePicker();
                Refresh();
            }, true);
            recipeBtn.GetComponent<Image>().color = new Color(0.30f, 0.26f, 0.19f);
            var recipeBtnText = recipeBtn.GetComponentInChildren<Text>();
            if (recipeBtnText != null)
            {
                recipeBtnText.fontSize = 20;
                recipeBtnText.rectTransform.offsetMin = new Vector2(0f, 100f);
                recipeBtnText.rectTransform.offsetMax = new Vector2(0f, 0f);
            }
            var selLabel = UiKit.Label(recipeBtn.transform, "m-recipe-sel",
                sel != null ? sel.Name : "未选配方" + (char)10 + "（点击选择）", 12,
                sel != null ? MachineGold() : MachineDim(), new Vector2(4f, 66f), new Vector2(recipeW - 8f, 98f), TextAnchor.MiddleCenter);
            selLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            selLabel.verticalOverflow = VerticalWrapMode.Overflow;
            _machineDyn.Add(selLabel.gameObject);

            // 输出区
            MDynLabel("m-output-lbl", "输出区 " + colsOut + "×" + rowsOut, outputX, labelY, outputW, 22, 15, fg);
            BuildArea("m-output", outputX, areaTop, colsOut, rowsOut, new Color(0.18f, 0.16f, 0.15f), out _mOutputRt);

            // 火候调整
            MDynLabel("m-heat-lbl", "火候调整", heatX, labelY, heatW, 22, 15, fg);
            var energy = CraftEngine.EnergyItemOf(_state, ms.MachineId);
            bool magicFire = CraftEngine.IsMagicFire(energy);
            int stdHeat = sel != null ? sel.HeatLevel : 0;
            string heatLine = sel == null ? "火候 " + ms.Heat + " · 标准 —" : "火候 " + ms.Heat + " · 标准 " + stdHeat + (magicFire ? "（魔火）" : "");
            MachineHeatLineNow = heatLine;
            MDynLabel("m-heat-line", heatLine, heatX, areaTop, heatW, 28, 13,
                      (sel != null && ms.Heat != stdHeat) ? new Color(0.95f, 0.80f, 0.45f) : fg);
            bool heatLocked = ms.Job != null;
            MButton("m-heat-minus", "火 −", heatX, areaTop + 34f, 82f, 36f, () =>
            {
                CraftEngine.AdjustHeat(_state, machine, -1, out var msg);
                if (msg.Length > 0) ShowToast(msg);
                Refresh();
            }, !heatLocked);
            MButton("m-heat-plus", "火 ＋", heatX + 88f, areaTop + 34f, 82f, 36f, () =>
            {
                CraftEngine.AdjustHeat(_state, machine, +1, out var msg);
                if (msg.Length > 0) ShowToast(msg);
                Refresh();
            }, !heatLocked);

            // 执行 / 取消
            string execLabel = ms.Job != null ? (_cancelArmed ? "确认取消" : "取消") : "执行";
            var execBtn = MButton("m-exec", execLabel, execX, areaTop, execW, 56f, () =>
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
                var gmsg = res.GrowthLineId > 0 && res.GrowthExp > 0
                    ? CraftEngine.GrowthToast(res.GrowthLineId, res.GrowthExp) : "";
                if (res.GrowthLineId > 0 && res.GrowthNewLevel > 1)
                    gmsg += (gmsg.Length > 0 ? " · " : "") + CraftEngine.GrowthLevelToast(res.GrowthLineId, res.GrowthNewLevel);
                ShowToast(string.IsNullOrEmpty(gmsg) ? res.Message : res.Message + " · " + gmsg);
                _cancelArmed = false;
                Refresh();
            }, true);
            execBtn.GetComponent<Image>().color = ms.Job != null ? new Color(0.48f, 0.27f, 0.24f) : new Color(0.33f, 0.44f, 0.30f);

            // 状态行 ＋ 当前现金
            var status = CraftEngine.StatusLine(_state, machine);
            _mStatusText = UiKit.Label(_machineWin, "m-status", status, 17,
                                       status == "好了，取走它" ? MachineGold() : fg,
                                       new Vector2(24f, 284f), new Vector2(920f, 28f));
            _machineDyn.Add(_mStatusText.gameObject);
            _mCashText = UiKit.Label(_machineWin, "m-cash", "当前现金 " + _state.Cash + " μ", 16, fg,
                                     new Vector2(1040f, 286f), new Vector2(296f, 26f), TextAnchor.MiddleRight);
            _machineDyn.Add(_mCashText.gameObject);

            // 选中配方说明
            if (sel != null)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append("制作说明：");
                if (sel.MainItemId > 0)
                {
                    var md = sel.MainDef;
                    sb.Append("胚子：").Append(md != null ? md.Name : "?").Append("×1；附加材：");
                    foreach (var a in sel.Addons)
                    {
                        var ad = Tables.Item(a.ItemId);
                        if (ad != null) sb.Append(ad.Name).Append("×").Append(a.Count).Append("、");
                    }
                    sb.Append("；标准火候 ").Append(sel.HeatLevel).Append(" · 工作量 ").Append(sel.WorkNeed)
                      .Append(" 点 · 锻打 ").Append(sel.StrikeTimes).Append(" 次；");
                }
                else
                {
                    foreach (var s in sel.AllRequirements())
                    {
                        var d = Tables.Item(s.ItemId);
                        if (d == null) continue;
                        sb.Append(CraftEngine.IsLiquid(d) ? d.Name + " " + s.Count + " 份（" + (s.Count * 10) + " ml）" : d.Name + "×" + s.Count).Append("；");
                    }
                    if (sel.Seasonings != null && sel.Seasonings.Count > 0)
                    {
                        sb.Append("调味：");
                        foreach (var ss in sel.Seasonings)
                        {
                            var sd = Tables.Item(ss.ItemId);
                            if (sd != null) sb.Append(sd.Name).Append("、");
                        }
                    }
                    sb.Append("；");
                }
                sb.Append(RecipeQualityText(sel));
                var det = MDynLabel("m-detail", sb.ToString(), 24f, 316f, 1300f, 56f, 13, MachineDim(), TextAnchor.UpperLeft);
                det.horizontalOverflow = HorizontalWrapMode.Wrap;
                det.verticalOverflow = VerticalWrapMode.Overflow;
            }
            if (sel != null && sel.WorkNeed > 0)
            {
                var cr = CraftEngine.Craft(sel.CraftId);
                int maint = CraftEngine.MaintenanceAfter(cr != null ? cr.MaintenanceCost : 0, eff);
                MDynLabel("m-maint", "维护费 " + maint + " μ／夜（已扣第一晚）", 24f, 378f, 500f, 22f, 13, MachineDim());
            }

            // 倒空（右下角）
            if (profile.ShowLiquidUi)
            {
                MButton("m-empty-pot", "倒空", 1236f, 360f, 100f, 34f, () =>
                {
                    if (ms.Job != null) { ShowToast("这台还在用"); return; }
                    CraftEngine.EmptyPot(ms);
                    _state.CraftLog.Add("第 " + _state.Day + " 天：倒空锅底（不返还）");
                    ShowToast("锅底已倒空（不返还）");
                    Refresh();
                }, ms.Job == null);
            }

            // 画区内的物品
            foreach (var it in CraftEngine.ItemsIn(_state, ms.MachineId, "rune")) DrawMachineItem(it, _mRuneRt, MCell, MGap, colsRune, rowsRune);
            foreach (var it in CraftEngine.ItemsIn(_state, ms.MachineId, "input")) DrawMachineItem(it, _mInputRt, MCell, MGap, colsIn, rowsIn);
            foreach (var it in CraftEngine.ItemsIn(_state, ms.MachineId, "output")) DrawMachineItem(it, _mOutputRt, MCell, MGap, colsOut, rowsOut);

            _machineDynCount = _machineDyn.Count;
        }

        // ------------------------------------------------------------------ 配方列表（容器式，2×2 格一个配方，可翻页）
        void RefreshRecipePickerWindow()
        {
            if (_recipeWin == null) return;
            if (!_recipePickerOpen || !MachineWindowOpen)
            {
                if (_recipeWin.gameObject.activeSelf) _recipeWin.gameObject.SetActive(false);
                if (_recipeDyn.Count > 0 || _recipeCards.Count > 0) ClearRecipeDyn();
                return;
            }
            ClearRecipeDyn();
            _recipeWin.gameObject.SetActive(true);
            var machine = OpenMachineItem();
            if (machine == null) return;
            var ms = CraftEngine.MachineOf(_state, machine);
            var fg = MachineFg();
            var unlocked = UnlockedRecipes(_state, machine.Def.CraftId);
            int pages = Math.Max(1, (unlocked.Count + RecipePageSize - 1) / RecipePageSize);
            if (_recipePage >= pages) _recipePage = pages - 1;
            if (_recipePage < 0) _recipePage = 0;

            var title = UiKit.Label(_recipeWin, "rp-title", "配方 · 已解锁 " + unlocked.Count + " 条", 16, fg,
                                    new Vector2(14f, 8f), new Vector2(380f, 26f));
            _recipeDyn.Add(title.gameObject);
            var close = UiKit.Btn(_recipeWin, "rp-close", "×", 18, new Vector2(RWinW - 38f, 4f), new Vector2(32f, 30f),
                                  () => { CloseRecipePicker(); Refresh(); }, "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _recipeDyn.Add(close.gameObject);

            // 容器式格子底：16×6 格（每格 26，间距 2）；一个配方占 2×2 格（54×54）
            const float gx = 17f, gy = 44f;
            for (int r = 0; r < 6; r++)
                for (int c = 0; c < 16; c++)
                {
                    var cell = UiKit.Panel(_recipeWin, "rp-cell", new Vector2(gx + c * (MCell + MGap), gy + r * (MCell + MGap)),
                                           new Vector2(MCell, MCell), "slot_bg", new Color(0.16f, 0.19f, 0.17f));
                    cell.raycastTarget = false;
                    _recipeDyn.Add(cell.gameObject);
                }
            int start = _recipePage * RecipePageSize;
            for (int i = start; i < unlocked.Count && i < start + RecipePageSize; i++)
            {
                var r = unlocked[i];
                int idx = i - start;
                int col = idx % RecipeCardsPerRow;
                int row = idx / RecipeCardsPerRow;
                var od = Tables.Item(r.OutputItemId);
                bool levelOk = CraftEngine.LevelOk(_state, r);
                bool isSel = ms.SelectedRecipeId.HasValue && ms.SelectedRecipeId.Value == r.Id;
                var rid = r.Id;
                var card = UiKit.Btn(_recipeWin, "rp-card-" + rid, r.Name, 12,
                    new Vector2(gx + col * 2f * (MCell + MGap), gy + row * 2f * (MCell + MGap)),
                    new Vector2(2f * MCell + MGap, 2f * MCell + MGap),
                    () =>
                    {
                        if (!CraftEngine.SetRecipe(_state, machine, rid, out var msg)) { ShowToast(msg); return; }
                        CloseRecipePicker();
                        _cancelArmed = false;
                        if (msg.Length > 0) ShowToast(msg);
                        Refresh();
                    },
                    "mode_bar_bg", isSel ? new Color(0.42f, 0.35f, 0.20f) : levelOk ? new Color(0.24f, 0.22f, 0.18f) : new Color(0.18f, 0.18f, 0.17f, 0.85f));
                var txt = card.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.fontSize = 12;
                    txt.color = levelOk ? (isSel ? MachineGold() : fg) : MachineDim();
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    txt.verticalOverflow = VerticalWrapMode.Truncate;
                    txt.rectTransform.offsetMin = new Vector2(2f, 2f);
                    txt.rectTransform.offsetMax = new Vector2(-2f, -2f);
                }
                _recipeDyn.Add(card.gameObject);
                _recipeCards.Add((card.GetComponent<RectTransform>(), rid));
            }
            if (unlocked.Count == 0)
            {
                var none = UiKit.Label(_recipeWin, "rp-empty", "还没有已解锁的配方：先去配方书里读过一条", 13, MachineDim(),
                                       new Vector2(gx, 100f), new Vector2(446f, 40f), TextAnchor.MiddleCenter);
                _recipeDyn.Add(none.gameObject);
            }
            var prev = UiKit.Btn(_recipeWin, "rp-prev", "▲ 上一页", 14, new Vector2(gx, 216f), new Vector2(90f, 30f),
                                 () => { if (_recipePage > 0) { _recipePage--; Refresh(); } }, "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _recipeDyn.Add(prev.gameObject);
            var pg = UiKit.Label(_recipeWin, "rp-page", "第 " + (_recipePage + 1) + " / " + pages + " 页 · 共 " + unlocked.Count + " 条", 13, fg,
                                 new Vector2(gx + 92f, 216f), new Vector2(264f, 30f), TextAnchor.MiddleCenter);
            _recipeDyn.Add(pg.gameObject);
            var next = UiKit.Btn(_recipeWin, "rp-next", "下一页 ▼", 14, new Vector2(gx + 358f, 216f), new Vector2(90f, 30f),
                                 () => { if (_recipePage + 1 < pages) { _recipePage++; Refresh(); } }, "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _recipeDyn.Add(next.gameObject);
        }

        int RecipeCardAt(Vector2 screen)
        {
            if (!RecipePickerOpen || _recipeWin == null) return 0;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_recipeWin, screen, null)) return 0;
            foreach (var c in _recipeCards)
                if (c.rt != null && RectTransformUtility.RectangleContainsScreenPoint(c.rt, screen, null)) return c.id;
            return 0;
        }

        bool RecipePickerUnder(Vector2 screen)
            => RecipePickerOpen && _recipeWin != null && RectTransformUtility.RectangleContainsScreenPoint(_recipeWin, screen, null);

        public ItemInstance MachinePotItemAt(Vector2 screen)
        {
            if (!MachineWindowOpen || _mContainerRt == null || RecipePickerUnder(screen)) return null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_mContainerRt, screen, null)) return null;
            return OpenMachineItem();
        }

        public Vector2 MachinePotScreenPoint
        {
            get
            {
                if (_mContainerRt == null) return Vector2.zero;
                var sz = _mContainerRt.sizeDelta;
                return RectTransformUtility.WorldToScreenPoint(null, _mContainerRt.TransformPoint(new Vector3(sz.x * 0.5f, -sz.y * 0.5f, 0f)));
            }
        }

        public Vector2 MachineEnergyScreenPoint
        {
            get
            {
                if (_mEnergyRt == null) return Vector2.zero;
                var sz = _mEnergyRt.sizeDelta;
                return RectTransformUtility.WorldToScreenPoint(null, _mEnergyRt.TransformPoint(new Vector3(sz.x * 0.5f, -sz.y * 0.5f, 0f)));
            }
        }

        void ShowRecipeTip(int recipeId)
        {
            var r = RecipeRegistry.Recipe(recipeId);
            if (r == null || _tipRt == null || _tipText == null) return;
            _tipText.text = RecipeTooltipText(r);
            var lines = _tipText.text.Split(new[] { (char)13, (char)10 }, StringSplitOptions.RemoveEmptyEntries).Length;
            _tipRt.sizeDelta = new Vector2(_tipRt.sizeDelta.x, 16f + lines * 22f);
            _tipOn = true;
            _tipRt.gameObject.SetActive(true);
        }

        Item MachineDefOfCraft(int craftId)
        {
            var c = Tables.Craft(craftId);
            return c != null ? Tables.Item(c.MachineItemId) : null;
        }

        static string WorkText(RecipeSpec r, Item machineDef)
        {
            if (r == null) return "";
            var p = RecipeRegistry.ProfileOfRecipe(r);
            if (r.WorkNeed <= 0) return "立即";
            if (r.MainItemId > 0) return r.WorkNeed + " 点，锻打 " + r.StrikeTimes + " 次";
            if (p.HeatIsMinimum) return r.WorkNeed + " 点";
            return CraftEngine.NightsOf(r, machineDef) + " 晚（" + r.WorkNeed + " 点）";
        }

        string RecipeTooltipText(RecipeSpec r)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(r.Name).Append((char)10);
            var profile = RecipeRegistry.ProfileOfRecipe(r);
            if (r.MainItemId > 0)
                sb.Append("工作量 " + r.WorkNeed + " 点 · 锻打 " + r.StrikeTimes + " 次 · 最低火候 " + r.HeatLevel).Append((char)10);
            else
                sb.Append(profile.HeatIsMinimum ? "工作量 " + r.WorkNeed + " 点" : (r.WorkNeed > 0 ? "过夜 · " + CraftEngine.NightsOf(r, MachineDefOfCraft(r.CraftId)) + " 晚（" + r.WorkNeed + " 点）" : "立即出菜"))
                  .Append(" · ").Append(profile.HeatIsMinimum ? "最低火候 " : "标准火候 ").Append(r.HeatLevel).Append((char)10);
            foreach (var s in r.AllRequirements())
            {
                var d = Tables.Item(s.ItemId);
                if (d == null) continue;
                sb.Append("· ").Append(d.Name).Append(" ×").Append(s.Count);
                if (CraftEngine.IsLiquid(d)) sb.Append("（").Append(s.Count * 10).Append(" ml）");
                sb.Append((char)10);
            }
            if (r.Seasonings != null && r.Seasonings.Count > 0)
            {
                sb.Append("· 调味：");
                bool first = true;
                foreach (var ss in r.Seasonings)
                {
                    var sd = Tables.Item(ss.ItemId);
                    if (sd == null) continue;
                    if (!first) sb.Append("、");
                    sb.Append(sd.Name);
                    first = false;
                }
                sb.Append((char)10);
            }
            return sb.ToString().TrimEnd((char)10);
        }

        public string RecipeQualityText(RecipeSpec r)
        {
            if (r == null) return "品质条件：无（默认 1 档）";
            var lines = new List<string>();
            foreach (var rule in r.Rules)
            {
                var clauses = new List<string>();
                foreach (var raw in (rule.CondKey ?? "").Split('&'))
                {
                    var c = raw.Trim();
                    if (c.Length == 0) continue;
                    string op = c.Contains(">=") ? ">=" : c.Contains("<=") ? "<=" : c.Contains("=") ? "=" : "";
                    var parts = op.Length > 0 ? c.Split(new[] { op }, StringSplitOptions.None) : new string[0];
                    if (parts.Length != 2 || !int.TryParse(parts[1].Trim(), out var val)) { clauses.Add(c); continue; }
                    string comp = op == ">=" ? "至少" : op == "<=" ? "至多" : "等于";
                    string key;
                    switch (parts[0].Trim())
                    {
                        case "magic": key = "使用魔火"; clauses.Add(val == 1 ? key : "不使用魔火"); break;
                        case "heat": key = "火候"; clauses.Add(key + comp + val + "档"); break;
                        case "input_quality": key = "输入最低品质"; clauses.Add(key + comp + val + "档"); break;
                        case "input_magic": key = "不同魔物素材"; clauses.Add(key + comp + val + "种"); break;
                        case "portion": key = "投料比例"; clauses.Add(key + comp + val + "倍"); break;
                        default: clauses.Add(c); break;
                    }
                }
                var cond = clauses.Count == 0 ? "无附加条件" : string.Join("且", clauses);
                lines.Add(cond + " → " + CraftEngine.QualityLevelOfId(rule.QualityId) + "档");
            }
            return lines.Count == 0 ? "品质条件：无（默认 1 档）" : "品质条件：" + string.Join("；", lines);
        }

        // ------------------------------------------------------------------ 机械窗拖动 ＋ 位置记忆
        Vector2 ScreenFromRootTopLeft(Vector2 canvasPt)
        {
            var size = _rootRt.rect.size;
            var local = new Vector2(canvasPt.x - size.x * 0.5f, size.y * 0.5f - canvasPt.y);
            return RectTransformUtility.WorldToScreenPoint(null, _rootRt.TransformPoint(new Vector3(local.x, local.y, 0f)));
        }

        /// <summary>
        /// 拖机械窗：点窗口内任意空白处（标题栏、空白底、没有按钮/物品的地方）都能拖；
        /// 按钮交给按钮，物品交给物品操作，别的窗口盖在机械窗上时不抢它们的点击。
        /// </summary>
        public bool StartMachineWindowDrag(Vector2 screen)
        {
            if (!MachineWindowOpen || _machineWin == null) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_machineWin, screen, null)) return false;
            if (RecipePickerUnder(screen)) return false;
            var myIdx = _machineWin.GetSiblingIndex();
            foreach (var w in _wins)
                if (w.Rt != null && w.Rt.GetSiblingIndex() > myIdx
                    && RectTransformUtility.RectangleContainsScreenPoint(w.Rt, screen, null)) return false;
            if (_bookWin != null && _bookWin.gameObject.activeSelf &&
                _bookWin.GetSiblingIndex() > myIdx && RectTransformUtility.RectangleContainsScreenPoint(_bookWin, screen, null)) return false;
            if (_liquidDialog != null && _liquidDialog.gameObject.activeSelf
                && _liquidDialog.GetSiblingIndex() > myIdx
                && RectTransformUtility.RectangleContainsScreenPoint(_liquidDialog, screen, null)) return false;
            foreach (var b in _machineWin.GetComponentsInChildren<Button>(true))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                var brt = b.transform as RectTransform;
                if (brt != null && RectTransformUtility.RectangleContainsScreenPoint(brt, screen, null)) return false;
            }
            if (ItemAt(screen) != null) return false;       // 压在机械窗里的物品上＝操作物品
            BringMachineWindowToFront();                    // 点到机械窗就置顶
            _machineDragging = true;
            _machineDragStart = _machineWin.anchoredPosition;
            return true;
        }

        public bool StartMachineWindowDragAtCanvas(Vector2 canvasPt)
            => StartMachineWindowDrag(ScreenFromRootTopLeft(canvasPt));

        public void DragMachineWindowBy(Vector2 canvasDelta)
        {
            if (!_machineDragging || _machineWin == null) return;
            SetMachineWindowAnchored(_machineDragStart + new Vector2(canvasDelta.x, -canvasDelta.y));
        }

        public void DragMachineWindowTo(Vector2 screen, Vector2 screenDelta)
        {
            if (!_machineDragging || _machineWin == null) return;
            var k = _rootRt.rect.size.x / Mathf.Max(1f, Screen.width);
            // 屏幕 y 向上、anchoredPosition y 也向上：同号（此前取反 → 向下拖会跳到顶上）
            SetMachineWindowAnchored(_machineDragStart + new Vector2(screenDelta.x * k, screenDelta.y * k));
        }

        void SetMachineWindowAnchored(Vector2 anchored)
        {
            var root = UiSkin.Stage;
            float x = Mathf.Clamp(anchored.x, 0f, Mathf.Max(0f, root.x - MWinW));
            float top = Mathf.Clamp(-anchored.y, 0f, Mathf.Max(0f, root.y - MWinH));
            _machineWin.anchoredPosition = new Vector2(x, -top);
        }

        public void EndMachineWindowDrag()
        {
            if (!_machineDragging) return;
            _machineDragging = false;
            SaveMachineWindowPos();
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
            var profile = ProfileOfMachine(machine);
            if (CraftEngine.IsLiquid(item.Def))
            {
                if (!profile.ShowLiquidUi) { handledMsg = profile.LiquidRejectHint; return true; }
                bool onPot = _mContainerRt != null && RectTransformUtility.RectangleContainsScreenPoint(_mContainerRt, screen, null);
                if (!onPot) { handledMsg = "把" + item.Name + "拖到" + profile.VesselWord + "图标上加入"; return true; }
                var lwhy = LiquidDialogBlockReason(item);
                if (lwhy != null) { handledMsg = lwhy; return true; }
                OpenLiquidAmountDialog(item);
                handledMsg = "";
                return true;
            }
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
            // 拖到机械窗其它位置（含锅图标、空白处）＝像容器窗口一样自动放进输入区找空位
            if (!CraftEngine.PlaceInto(_state, machine, item, "input", 0, 0, out var autoWhy))
            { handledMsg = autoWhy; return true; }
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
            foreach (var r in RecipeRegistry.RecipesOfBook(_state, book.Def.Id)) _bookRecipeIds.Add(r.Id);
            _openMachineId = 0;
            if (_machineWin != null) _machineWin.gameObject.SetActive(false);
            ClearMachineDynamic();
            Refresh();
            if (_bookWin != null) _bookWin.SetAsLastSibling();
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

        public string RecipeQualityText(Cook r)
            => RecipeQualityText(r != null ? RecipeRegistry.Recipe(r.Id) : null);

        public string RecipeDetailText(Cook r)
            => RecipeDetailText(r != null ? RecipeRegistry.Recipe(r.Id) : null);

        public string RecipeDetailText(RecipeSpec r)
        {
            if (r == null) return "";
            var profile = RecipeRegistry.ProfileOfRecipe(r);
            var machineDef = MachineDefOfCraft(r.CraftId);
            var sb = new System.Text.StringBuilder();
            sb.Append(r.Name).Append("\n");
            sb.Append("要什么料：");
            if (r.MainItemId > 0)
            {
                var main = r.MainDef;
                sb.Append("胚子 ").Append(main != null ? main.Name : "?").Append("×1；");
                AppendStackText(sb, "附加材 ", r.Addons);
            }
            else if (r.BaseItems.Count > 0 || r.AuxItems.Count > 0)
            {
                if (r.BaseItems.Count > 0) AppendStackText(sb, "主药 ", r.BaseItems);
                if (r.AuxItems.Count > 0) AppendStackText(sb, "辅料 ", r.AuxItems);
            }
            else
            {
                foreach (var s in r.Solids)
                {
                    var d = Tables.Item(s.ItemId);
                    if (d == null) continue;
                    sb.Append(d.Name + "×" + s.Count).Append("；");
                }
            }
            AppendStackText(sb, profile.RequireBaseLiquid ? "基底与萃取液 " : "锅底液体 ", r.Liquids);
            if (r.Seasonings != null) foreach (var ss in r.Seasonings) { var sd = Tables.Item(ss.ItemId); if (sd != null) sb.Append("调味 " + sd.Name + "；"); }
            sb.Append("\n要多少工作量：").Append(WorkText(r, machineDef));
            sb.Append("\n能量类型：火源（fire）");
            var od = Tables.Item(r.OutputItemId);
            sb.Append("\n产出物与件数：").Append(od != null ? od.Name : r.OutputItemId.ToString()).Append(" ×").Append(r.OutputCount);
            if (od != null && od.LiquidMl > 0) sb.Append("（每件 " + od.LiquidMl + " ml）");
            if (profile.ShowFailureInfo && r.FailDef != null)
                sb.Append("\n失败产物：").Append(r.FailDef.Name).Append(" ×1（品质 1 档；火候不足或配比过量时产出）");
            sb.Append("\n是否要自备容器：").Append(od != null && od.LiquidMl > 0 ? "否（液体产物直接留在锅里，共 " + (r.OutputCount * od.LiquidMl) + " ml）" : "否");
            sb.Append("\n").Append(RecipeQualityText(r));
            return sb.ToString();
        }

        static void AppendStackText(System.Text.StringBuilder sb, string label, List<ItemStack> stacks)
        {
            if (stacks == null || stacks.Count == 0) return;
            sb.Append(label);
            bool first = true;
            foreach (var s in stacks)
            {
                var d = Tables.Item(s.ItemId);
                if (d == null) continue;
                if (!first) sb.Append("、");
                sb.Append(CraftEngine.IsLiquid(d) ? d.Name + " " + s.Count + " 份＝" + (s.Count * 10) + " ml" : d.Name + "×" + s.Count);
                first = false;
            }
            sb.Append("；");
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
            bool isGuide = CraftEngine.IsFoodGuide(book.Def);
            var titleText = isGuide ? book.Name + "（魔物食材怎么处理）" : book.Name + "（点击一条看制作说明；读过才可用）";
            var title = UiKit.Label(_bookWin, "b-title", titleText, 19, fg, new Vector2(20, 12), new Vector2(860, 32));
            _bookDyn.Add(title.gameObject);
            var close = UiKit.Btn(_bookWin, "b-close", "×", 20, new Vector2(956, 10), new Vector2(34, 32), CloseBookWindow, "mode_bar_bg", new Color(0.26f, 0.24f, 0.20f));
            _bookDyn.Add(close.gameObject);
            if (isGuide)
            {
                var gbg = UiKit.Panel(_bookWin, "b-guide-bg", new Vector2(40, 60), new Vector2(920, 560), "menu_bg", new Color(0.16f, 0.15f, 0.13f, 0.98f));
                _bookDyn.Add(gbg.gameObject);
                var gt = UiKit.Label(gbg.transform, "b-guide", FoodGuideText(), 14, fg, new Vector2(24, 16), new Vector2(872, 528), TextAnchor.UpperLeft);
                gt.horizontalOverflow = HorizontalWrapMode.Wrap;
                gt.verticalOverflow = VerticalWrapMode.Overflow;
                _bookDyn.Add(gt.gameObject);
                return;
            }
            if (_bookDetailId != 0)
            {
                var r = RecipeRegistry.Recipe(_bookDetailId);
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
                var r = RecipeRegistry.Recipe(rid);
                if (r == null) continue;
                var id = rid;
                var rp = RecipeRegistry.ProfileOfRecipe(r);
                string workLabel = r.WorkNeed <= 0 ? "立即" : (rp.HeatIsMinimum ? r.WorkNeed + " 点" : CraftEngine.NightsOf(r, MachineDefOfCraft(r.CraftId)) + " 晚");
                string label = r.Name + " · " + (rp.HeatIsMinimum ? "最低火候 " : "火候 ") + r.HeatLevel + " · " + workLabel +
                               " · " + (RecipeRegistry.IsRead(_state, r) ? "已读" : "未读");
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

        /// <summary>食材处理指南弹窗的文字（魔性→辅料、处理步骤、生料一览；内容从表里算）。</summary>
        public string FoodGuideText()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("魔物生料带魔性，不能直接做正式菜：先在魔锅选「镇魔·…」处理法过夜，次日取出同名的镇魔后食材，才能拿去做菜。\n");
            sb.Append("处理法收在《魔物采食图鉴》里：读过那一条，魔锅【配方】弹窗里才会出现。\n\n");
            sb.Append("【魔性 → 对应辅料】炽性→霜晶（标准火候 3）｜滞性→焰髓（2）｜眠性→苦艾草（2）｜蚀性→净化盐（3）\n");
            sb.Append("【处理步骤】\n");
            sb.Append("① 双击魔锅 → 点【配方】选「镇魔·〈辅料〉·〈生料名〉」\n");
            sb.Append("② 把净水等液体拖到锅图标上注入锅底（用量看配方）\n");
            sb.Append("③ 把生料和对应辅料（1 件）拖进输入区\n");
            sb.Append("④ 火源槽放 1×2 火源（凡火最高 3 档／魔火可到 4 档），调到标准火候\n");
            sb.Append("⑤ 点【执行】过夜 1–2 晚 → 次日双击魔锅取出处理产物\n");
            sb.Append("⑥ 用处理产物做魔物料理；魔物料理必须投 1 件净化调味（月光盐）\n");
            sb.Append("\n");
            sb.Append("【生料一览】\n");
            var machineDef = MachineDefOfCraft(CraftEngine.CookCraftId);
            var raws = new List<Item>();
            foreach (var def in Tables.Items.Values)
                if (def.Kind == "material" && ItemRules.HasTag(def, "magic") && (def.Desc ?? "").Contains("魔性：")) raws.Add(def);
            raws.Sort((a, b) => a.Level != b.Level ? a.Level.CompareTo(b.Level) : a.Id.CompareTo(b.Id));
            foreach (var raw in raws)
            {
                var magic = (raw.Desc ?? "").Split('。')[0].Replace("魔性：", "");
                RecipeSpec aux = null;
                foreach (var r in RecipeRegistry.All)
                {
                    if (!CraftEngine.IsProcessingSpec(r) || r.CraftId != CraftEngine.CookCraftId || !r.HasSolid(raw.Id)) continue;
                    aux = r;
                }
                sb.Append("· ").Append(raw.Name).Append("（").Append(raw.Level).Append(" 级）｜").Append(magic);
                if (aux != null) sb.Append("｜处理 ").Append(CraftEngine.NightsOf(aux, machineDef)).Append(" 晚·火候 ").Append(aux.HeatLevel);
                sb.Append("\n");
            }
            return sb.ToString();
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
