using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Data;

namespace Game.UI
{
    /// <summary>
    /// SY-19 夜晚行动（15 篇第五版）：5 个夜间窗口 ＋ 确认弹窗 ＋ 夜间进入生产流程的界面与输入。
    ///   · 《夜间行动》《小队与雇佣》《探险进行中》《探险结果》全屏叠在夜景店铺上，同一时刻只开一个；
    ///   · 《小队背包》是容器式叠窗，可在 ③／④ 叠在夜间／小队窗上，也可直接叠在店铺上（店铺区域仍可见可拖）；
    ///   · 规则与数据全部走 <see cref="ExpeditionEngine"/>／<see cref="ZoneMap"/>／ui_layout／ui_text／ui_theme；
    ///   · 不新增场景、不新增 MonoBehaviour；输入由 CounterInput 在夜间模式下整块交给 <see cref="NightTick"/>。
    /// </summary>
    public partial class CounterScreen
    {
        public enum NightWindow { None, Night, Squad, Explore, Result, Bag }
        enum NightConfirmKind { None, Fire, TempLeft }

        const float NightCell = GridCell;                 // 全游戏格径唯一（26 px／gap 2）：与店铺、容器、机械、临时区同一个数
        const float NightGap = GridGap;
        const float NightLongPress = 0.3f;

        // ---------- 层与窗口状态 ----------
        RectTransform _nightLayer, _nightContent, _nightDragLayer;
        Button _nightEntryBtn;
        NightWindow _nightWin = NightWindow.None;
        NightWindow _nightBagReturn = NightWindow.None;
        NightConfirmKind _nightConfirm = NightConfirmKind.None;
        int _nightPendingFireId;
        int _nightSelectedSpotId;
        string _nightInvalidReason = "";

        // 滚动偏移
        float _nightTempScroll, _nightHiredScroll, _nightBagInfoScroll, _nightBagScroll;
        float _nightTempMaxScroll, _nightHiredMaxScroll, _nightBagInfoMaxScroll, _nightBagMaxScroll;
        // SY-19 v2：临时战利品格（ui_layout.explore_temp 的 cols/rows/cell/gap）
        int _nightTempCols = 10, _nightTempMinRows = 6;
        float _nightTempCellPx = NightCell, _nightTempGapPx = NightGap;

        // 命中用矩形（画布坐标：左上原点、y 向下）
        readonly Dictionary<int, Rect> _nightItemRects = new Dictionary<int, Rect>();
        Rect _nightTempViewRect, _nightBagGridRect, _nightBagViewRect, _nightHiredViewRect, _nightBagInfoRect;
        int _nightBagGridCols = 6, _nightBagGridRows, _nightBagGridCells;
        float _nightBagGridX, _nightBagGridY;
        float _nightBagCellPx = NightCell, _nightBagGapPx = NightGap;
        float _nightBagViewH;

        // 鼠标交互
        ItemInstance _nightPressed, _nightDrag;
        bool _nightPressing, _nightMarquee;
        Vector2 _nightPressCanvas, _nightMarqueeStart, _nightGrabOffset;
        float _nightPressAt;
        Rect _nightShopPressRect;
        readonly List<int> _nightDragIds = new List<int>();
        readonly Dictionary<int, Vector2Int> _nightDragOffset = new Dictionary<int, Vector2Int>();
        readonly Dictionary<int, ItemShape> _nightDragOrigShape = new Dictionary<int, ItemShape>();
        readonly Dictionary<int, bool> _nightDragOrigRotated = new Dictionary<int, bool>();
        readonly List<int> _nightSelected = new List<int>();
        RectTransform _nightGhostRoot, _nightMarqueeRt;
        Zone _nightMarqueeZone = Zone.ExpeditionTemp;

        // 自测可读的界面文本/状态
        public string NightStatusNow { get; private set; } = "";
        public string NightTitleNow { get; private set; } = "";
        public string NightConfirmTextNow { get; private set; } = "";
        public string NightResultSummaryNow { get; private set; } = "";
        public string NightResultUnlockNow { get; private set; } = "";
        public string NightWindowNow => _nightWin.ToString();
        public int NightSelectedSpotIdNow => _nightSelectedSpotId;
        public int NightBagRowsNow => _nightBagGridRows;
        public int NightBagCellsNow => _nightBagGridCells;
        /// <summary>当前小队背包格径（自测/验收：必须恒等于 <see cref="GridCell"/>，不随行数缩小）。</summary>
        public float NightBagCellPxNow => _nightBagCellPx;
        public float NightBagScrollNow => _nightBagScroll;
        public float NightBagMaxScrollNow => _nightBagMaxScroll;
        public float NightBagViewHNow => _nightBagViewH;
        public bool NightConfirmOpenNow => _nightConfirm != NightConfirmKind.None;
        public bool NightBagOpenNow => _nightWin == NightWindow.Bag;
        public bool NightExploreOpenNow => _nightWin == NightWindow.Explore;
        public bool NightResultOpenNow => _nightWin == NightWindow.Result;
        public bool NightSquadOpenNow => _nightWin == NightWindow.Squad;
        public bool NightActionOpenNow => _nightWin == NightWindow.Night;
        public bool NightWindowVisible => _nightWin != NightWindow.None;
        public bool NightInputActive => _nightConfirm != NightConfirmKind.None || _nightWin != NightWindow.None;
        public bool NightBlocksSave => _nightConfirm != NightConfirmKind.None || _nightWin == NightWindow.Explore
                                       || _nightDrag != null || _nightMarquee || _nightPressing;
        public bool NightBlocksMenu => _nightConfirm != NightConfirmKind.None || _nightWin == NightWindow.Explore;

        static readonly Color NightBtnBg = new Color(0.25f, 0.23f, 0.20f);
        static readonly Color NightPanelBg = new Color(0.914f, 0.863f, 0.761f);
        static readonly Color NightFgFallback = new Color(0.949f, 0.918f, 0.839f);
        static readonly Color NightMutedFallback = new Color(0.769f, 0.694f, 0.584f);
        static readonly Color NightGoodFallback = new Color(0.494f, 0.851f, 0.341f);
        static readonly Color NightBadFallback = new Color(0.878f, 0.282f, 0.235f);
        static readonly Color NightGoldFallback = new Color(0.949f, 0.769f, 0.239f);
        static readonly Color NightCardFallback = new Color(0.141f, 0.196f, 0.188f);
        static readonly Color NightPaperFallback = new Color(0.149f, 0.169f, 0.153f);
        static readonly Color NightHeadFallback = new Color(0.102f, 0.133f, 0.133f);
        static readonly Color NightBgFallback = new Color(0.071f, 0.090f, 0.086f);

        // ================================================================== 基础工具

        int NFS(string key, int fb) => UiSkin.ThemePx(key, fb);
        Color NC(string key, Color fb) => UiSkin.ThemeColor(key, fb);
        Color NightFg => NC("night_card_fg", NightFgFallback);
        Color NightMuted => NC("night_muted", NightMutedFallback);
        Color NightGood => NC("night_good", NightGoodFallback);
        Color NightBad => NC("night_bad", NightBadFallback);
        Color NightGold => NC("night_gold", NightGoldFallback);
        Color NightCard => NC("night_card_bg", NightCardFallback);
        Color NightPaper => NC("night_paper", NightPaperFallback);
        Color NightPaperFg => NC("night_paper_fg", new Color(0.914f, 0.863f, 0.761f));

        // ---------- 2026-12-21 第二轮：事件稀有度（蓝／紫／金）----------
        static string RarityKey(string rarity)
        {
            var r = (rarity ?? "").Trim().ToLowerInvariant();
            return r == "purple" || r == "gold" ? r : "blue";
        }
        Color RarityColor(string rarity)
        {
            switch (RarityKey(rarity))
            {
                case "purple": return NC("rarity_purple", new Color(0.706f, 0.506f, 1f));
                case "gold": return NC("rarity_gold", new Color(0.949f, 0.757f, 0.306f));
                default: return NC("rarity_blue", new Color(0.373f, 0.659f, 1f));
            }
        }
        static string RarityCn(string rarity)
        {
            switch (RarityKey(rarity))
            {
                case "purple": return Tables.T("rarity_purple", "稀有 · 紫");
                case "gold": return Tables.T("rarity_gold", "珍稀 · 金");
                default: return Tables.T("rarity_blue", "普通 · 蓝");
            }
        }
        static string RarityHint(string rarity)
        {
            switch (RarityKey(rarity))
            {
                case "purple": return Tables.T("night_rarity_hint_purple", "稀有事件：有值得争取的高阶材料，可酌情多投入。");
                case "gold": return Tables.T("night_rarity_hint_gold", "珍稀事件：高阶材料密集，值得投入额外行动值。");
                default: return Tables.T("night_rarity_hint_blue", "普通事件：高阶材料稀少，行动值尽量省着用。");
            }
        }

        // ---------- 2026-12-21 第四轮：生产线天赋（烹饪／炼金／锻造）----------
        static string TalentCn(string talent)
        {
            switch ((talent ?? "").Trim().ToLowerInvariant())
            {
                case "cook": return Tables.T("talent_cook", "烹饪");
                case "alchemy": return Tables.T("talent_alchemy", "炼金");
                case "forge": return Tables.T("talent_forge", "锻造");
                default: return "";
            }
        }

        Rect NightL(string key, float fx, float fy, float fw, float fh)
        {
            if (Tables.Layout.TryGetValue(key, out var r)) return new Rect(r.X, r.Y, r.W, r.H);
            return new Rect(fx, fy, fw, fh);
        }

        Text NightLabel(Transform parent, string name, string text, int fs, Color col, float x, float y, float w, float h,
                        TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var t = UiKit.Label(parent, name, text, fs, col, new Vector2(x, y), new Vector2(w, h), anchor);
            if (wrap)
            {
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            return t;
        }

        Button NightBtn(Transform parent, string name, string label, Rect r, Action onClick, bool primary = false, int fs = 0)
        {
            return NightBtn(parent, name, label, new Vector2(r.x, r.y), new Vector2(r.width, r.height), onClick, primary, fs);
        }

        Button NightBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Action onClick, bool primary = false, int fs = 0)
        {
            if (fs <= 0) fs = NFS("font_size_base", 17);
            var b = UiKit.Btn(parent, name, label, fs, pos, size, onClick,
                              primary ? "btn_open_bg" : "btn_bg",
                              primary ? new Color(0.44f, 0.60f, 0.37f) : NightBtnBg);
            return b;
        }

        static void NightTint(Button b, Color col)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>();
            if (img != null) img.color = col;
        }

        static void NightClearChildren(Transform t)
        {
            if (t == null) return;
            for (var i = t.childCount - 1; i >= 0; i--)
            {
                var go = t.GetChild(i).gameObject;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }

        static Rect NightNormRect(Vector2 a, Vector2 b)
        {
            var x0 = Mathf.Min(a.x, b.x); var y0 = Mathf.Min(a.y, b.y);
            return new Rect(x0, y0, Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        // ================================================================== 建层（BuildStatic 末尾调用）

        void BuildNightUi()
        {
            var stage = UiSkin.Stage;
            _nightLayer = UiKit.Rect(_root, "night-layer", Vector2.zero, stage, new Vector2(0f, 1f));
            _nightContent = UiKit.Rect(_nightLayer, "night-content", Vector2.zero, stage, new Vector2(0f, 1f));
            _nightDragLayer = UiKit.Rect(_nightLayer, "night-drag-layer", Vector2.zero, stage, new Vector2(0f, 1f));
            _nightLayer.gameObject.SetActive(false);

            // 主界面入口（入夜后显示）
            var er = NightL("night_entry_btn", 1432, 966, 170, 72);
            _nightEntryBtn = NightBtn(_root, "night-entry", Tables.T("night_entry_btn", "夜间行动"), er, OnNightEntryClick);
            if (UiKit.UseSprite(_nightEntryBtn, "prop_lantern")) UiKit.Caption(_nightEntryBtn, 13);
            _nightEntryBtn.gameObject.SetActive(false);

            // 层序：店铺 → 入口 → 夜景层 → 飘字/详情/菜单/标题/系统菜单/确认
            if (_toastRt != null) _nightLayer.SetSiblingIndex(_toastRt.GetSiblingIndex());
            else _nightLayer.SetAsLastSibling();
            _nightEntryBtn.transform.SetSiblingIndex(_nightLayer.GetSiblingIndex());
        }

        // ================================================================== 状态同步 / 生命周期钩子

        /// <summary>Refresh() 末尾调用：同步入口按钮并重画当前夜间窗口。</summary>
        void RefreshNight()
        {
            if (_nightLayer == null) return;
            var showEntry = _state != null && !_atTitle && !_state.GameOver && _nightWin == NightWindow.None;
            if (_nightEntryBtn != null && _nightEntryBtn.gameObject.activeSelf != showEntry)
                _nightEntryBtn.gameObject.SetActive(showEntry);
            if (showEntry)
            {
                UiKit.SetLabel(_nightEntryBtn, Tables.T("night_entry_btn", "夜间行动"));
                var canNight = _state.NightStage >= 1;
                var ni = _nightEntryBtn.GetComponent<Image>();
                if (ni != null && ni.sprite != null)
                    ni.color = canNight ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
                else
                    NightTint(_nightEntryBtn, canNight ? NC("btn_open_bg", new Color(0.44f, 0.60f, 0.37f))
                                                      : NC("btn_dead_bg", new Color(0.81f, 0.75f, 0.63f)));
            }

            var active = _nightWin != NightWindow.None || _nightConfirm != NightConfirmKind.None;
            if (_nightLayer.gameObject.activeSelf != active) _nightLayer.gameObject.SetActive(active);
            NightClearChildren(_nightContent);
            _nightItemRects.Clear();
            _nightTempMaxScroll = _nightHiredMaxScroll = _nightBagInfoMaxScroll = _nightBagMaxScroll = 0f;
            _nightTempViewRect = _nightBagGridRect = _nightBagViewRect = _nightHiredViewRect = _nightBagInfoRect = new Rect(0f, 0f, 0f, 0f);
            if (!active) return;

            if (_map != null && _state != null) ExpeditionEngine.SyncSquadBagSize(_state, _map);

            switch (_nightWin)
            {
                case NightWindow.Night: DrawNightAction(); break;
                case NightWindow.Squad: DrawNightSquad(); break;
                case NightWindow.Explore: DrawNightExplore(); break;
                case NightWindow.Result: DrawNightResult(); break;
                case NightWindow.Bag: DrawNightBag(); break;
            }
            if (_nightConfirm != NightConfirmKind.None) DrawNightConfirm();
        }

        /// <summary>Esc 在游戏内（无系统级弹窗时）先给夜间窗口。返回 true＝已处理（含探险中吞掉 Esc）。</summary>
        bool NightEscape()
        {
            if (_atTitle || _state == null || _state.GameOver) return false;
            if (_nightConfirm != NightConfirmKind.None) { CancelNightConfirm(); return true; }
            if (_nightWin == NightWindow.None) return false;
            if (_nightDrag != null || _nightPressing || _nightMarquee) return true;      // 拖动中不响应
            switch (_nightWin)
            {
                case NightWindow.Explore:
                    return true;                                                        // 探险中 Esc 不响应
                case NightWindow.Result:
                    NightEnterProduction();
                    return true;
                case NightWindow.Bag:
                    NightCloseBag();
                    return true;
                case NightWindow.Squad:
                    NightBackToNight();
                    return true;
                case NightWindow.Night:
                    NightCloseToMain();
                    return true;
            }
            return false;
        }

        /// <summary>读档成功后调用：清瞬时探险状态、同步小队背包并回到对应夜间状态。</summary>
        void NightPrepareAfterLoad()
        {
            _state.Run = null;
            _state.Items.RemoveAll(i => i.Zone == Zone.ExpeditionTemp);
            if (_map != null) ExpeditionEngine.SyncSquadBagSize(_state, _map);
            _nightWin = NightWindow.None;
            _nightBagReturn = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            _nightPendingFireId = 0;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            ClearNightInteraction();
            if (_state.NightStage >= 1 && !_state.Opened)
            {
                _nightWin = NightWindow.Night;
                AutoSelectSpot(false);
            }
        }

        /// <summary>新游戏写入后调用。</summary>
        void NightPrepareAfterNewGame()
        {
            if (_map != null) ExpeditionEngine.SyncSquadBagSize(_state, _map);
            _nightWin = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            ClearNightInteraction();
        }

        /// <summary>ResetGameRuntime 调用：关掉所有夜间界面并清掉瞬时探险状态（Run / 临时战利品）。</summary>
        void NightResetRuntime()
        {
            _nightWin = NightWindow.None;
            _nightBagReturn = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            _nightPendingFireId = 0;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            _nightTempScroll = _nightHiredScroll = _nightBagInfoScroll = _nightBagScroll = 0f;
            ClearNightInteraction();
            if (_state == null) return;
            _state.Run = null;
            _state.Items.RemoveAll(i => i.Zone == Zone.ExpeditionTemp);
        }

        // ================================================================== 动作（关闭营业 / 睡袋 / 入口）

        /// <summary>OnShopButton 结束营业分支调用：进入 ③，主界面出现【夜间行动】入口；不强制打开，玩家可不去。</summary>
        void NightEnterAfterClose()
        {
            ExpeditionEngine.EnterNightAction(_state);     // NightStage=1
            _nightWin = NightWindow.None;                 // 本人口径：关门后只出现入口按钮，玩家可选择不去
            _nightBagReturn = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            _nightPendingFireId = 0;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            _nightTempScroll = _nightHiredScroll = _nightBagInfoScroll = _nightBagScroll = 0f;
            ClearNightInteraction();
            AutoSelectSpot(false);
            ShowToast(Tables.T("night_entry_hint", "结束营业：可点右下角【夜间行动】去探险，也可直接休息"));
            Debug.Log("[夜间行动] 结束营业 → 主界面出现【夜间行动】入口（可不去）；预选：" + (_nightSelectedSpotId != 0 ? Tables.Spot(_nightSelectedSpotId)?.Name : "无"));
        }

        /// <summary>回到白天（开店 / 过夜共用）：关夜间界面、清瞬时探险状态、NightStage=0。</summary>
        void ExitNightToDay()
        {
            _nightWin = NightWindow.None;
            _nightBagReturn = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            _nightPendingFireId = 0;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            _nightTempScroll = _nightHiredScroll = _nightBagInfoScroll = _nightBagScroll = 0f;
            ClearNightInteraction();
            ExpeditionEngine.ExitNightToNewDay(_state);    // 清 Run/Temp、ExploredTonight=0、NightStage=0
        }

        void OnNightEntryClick()
        {
            if (_atTitle || _state.GameOver) return;
            if (_state.Opened || _state.NightStage < 1)
            {
                ShowToast(Tables.T("night_entry_day", "结束营业后才能进行夜间行动"));
                return;
            }
            _nightWin = NightWindow.Night;
            _nightConfirm = NightConfirmKind.None;
            ClearNightInteraction();
            AutoSelectSpot(true);
            Refresh();
        }

        /// <summary>主界面【夜间行动】入口（自测用入口）。</summary>
        public bool NightOpenEntry()
        {
            if (_atTitle || _state.GameOver || _state.NightStage < 1 || _state.Opened) return false;
            OnNightEntryClick();
            return _nightWin == NightWindow.Night;
        }

        void NightCloseToMain()
        {
            if (_nightWin != NightWindow.Night) return;
            _nightWin = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            ClearNightInteraction();
            Refresh();
        }

        void NightCloseBag()
        {
            if (_nightWin != NightWindow.Bag) return;
            _nightWin = _nightBagReturn;
            _nightBagReturn = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            ClearNightInteraction();
            Refresh();
        }

        void NightEnterProduction()
        {
            if (_state.ExploredTonight == 0) return;
            ExpeditionEngine.EnterNightProduction(_state); // NightStage=2、清瞬时 Run/Temp（已进小队背包的不动）
            _nightWin = NightWindow.None;
            _nightBagReturn = NightWindow.None;
            _nightConfirm = NightConfirmKind.None;
            _nightPendingFireId = 0;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            ClearNightInteraction();
            Debug.Log("[夜间行动] 进入 ④ 夜间生产；小队背包物品保留，当晚可取用");
            Refresh();
        }

        // ================================================================== 地点选择 / 状态行

        void AutoSelectSpot(bool keepLast)
        {
            if (_state.ExploredTonight != 0) { _nightSelectedSpotId = 0; _nightInvalidReason = ""; return; }
            var spots = ExpeditionEngine.ListedSpots(_state);
            if (keepLast && _nightSelectedSpotId != 0)
            {
                var keep = Tables.Spot(_nightSelectedSpotId);
                if (keep != null && spots != null && spots.Contains(keep) && ExpeditionEngine.SpotState(_state, keep) == 0)
                { _nightInvalidReason = ""; return; }
            }
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            if (spots == null) return;
            foreach (var sp in spots)
                if (sp != null && ExpeditionEngine.SpotState(_state, sp) == 0) { _nightSelectedSpotId = sp.Id; break; }
        }

        void ValidateNightSelection()
        {
            if (_state.ExploredTonight != 0) { _nightSelectedSpotId = 0; _nightInvalidReason = ""; return; }
            if (_nightSelectedSpotId == 0) return;
            var sp = Tables.Spot(_nightSelectedSpotId);
            if (sp == null) { _nightSelectedSpotId = 0; _nightInvalidReason = Tables.T("night_status_pick", "先选一个探险地点"); return; }
            var st = ExpeditionEngine.SpotState(_state, sp);
            if (st == 0) return;
            _nightSelectedSpotId = 0;
            _nightInvalidReason = st == 1 ? Tables.T("night_status_power", "战力不足，去不了这里")
                                          : Tables.T("night_status_attr", "属性不足，去不了这里");
        }

        string NightStatusText()
        {
            if (_state.ExploredTonight != 0) return Tables.T("night_status_already", "今晚已探险");
            if (_nightSelectedSpotId == 0)
                return string.IsNullOrEmpty(_nightInvalidReason)
                    ? Tables.T("night_status_pick", "先选一个探险地点") : _nightInvalidReason;
            var sp = Tables.Spot(_nightSelectedSpotId);
            if (sp == null) return Tables.T("night_status_pick", "先选一个探险地点");
            var st = ExpeditionEngine.SpotState(_state, sp);
            if (st == 0) return F("night_status_selected", "已选：{0} · 总战力要求 {1}", sp.Name, sp.NeedPower)
                               + Tables.T("night_v3_status_suffix", "　｜　关闭后右下角仍保留【夜间行动】");
            return st == 1 ? Tables.T("night_status_power", "战力不足，去不了这里")
                           : Tables.T("night_status_attr", "属性不足，去不了这里");
        }

        string SpotNeedLine(ExpeditionSpot sp)
        {
            var parts = new List<string>();
            if (sp.NeedAtk > 0) parts.Add(F("night_loc_need_item", "{0} {1}（当前 {2}）", Tables.T("night_attr_atk", "攻击"), sp.NeedAtk, 0));
            if (sp.NeedDef > 0) parts.Add(F("night_loc_need_item", "{0} {1}（当前 {2}）", Tables.T("night_attr_def", "防御"), sp.NeedDef, 0));
            if (sp.NeedVit > 0) parts.Add(F("night_loc_need_item", "{0} {1}（当前 {2}）", Tables.T("night_attr_vit", "体魄"), sp.NeedVit, 0));
            return parts.Count == 0 ? Tables.T("night_loc_need_none", "无")
                                    : F("night_loc_need_attr", "攻击 {0}／防御 {1}／体魄 {2}", sp.NeedAtk, sp.NeedDef, sp.NeedVit);
        }

        string SpotNeedDetail(ExpeditionSpot sp, TeamInfo team)
        {
            var need = new List<string>();
            var cur = new List<string>();
            if (sp.NeedAtk > team.Atk) { need.Add(F("night_loc_need_item", "{0} {1}", Tables.T("night_attr_atk", "攻击"), sp.NeedAtk)); cur.Add(team.Atk.ToString()); }
            if (sp.NeedDef > team.Def) { need.Add(F("night_loc_need_item", "{0} {1}", Tables.T("night_attr_def", "防御"), sp.NeedDef)); cur.Add(team.Def.ToString()); }
            if (sp.NeedVit > team.Vit) { need.Add(F("night_loc_need_item", "{0} {1}", Tables.T("night_attr_vit", "体魄"), sp.NeedVit)); cur.Add(team.Vit.ToString()); }
            var needText = string.Join("／", need.ToArray());
            var curText = string.Join("／", cur.ToArray());
            return F("night_loc_reason_attr", "属性不足：需要{0}（当前{1}）", needText, curText);
        }

        void OnSpotCardClick(int spotId)
        {
            if (_state.ExploredTonight != 0)
            {
                ShowToast(Tables.T("night_toast_already", "今晚已探险"));
                return;
            }
            var sp = Tables.Spot(spotId);
            if (sp == null) return;
            if (sp.UnlockExpeditions > _state.ExpeditionCount)
            {
                ShowToast(F("night_toast_locked", "需累计 {0} 次探险后才能去这里", sp.UnlockExpeditions));
                return;
            }
            var st = ExpeditionEngine.SpotState(_state, sp);
            if (st == 0)
            {
                _nightSelectedSpotId = spotId;
                _nightInvalidReason = "";
                RefreshNight();
                return;
            }
            ShowToast(st == 1 ? Tables.T("night_status_power", "战力不足，去不了这里")
                              : Tables.T("night_status_attr", "属性不足，去不了这里"));
        }

        void OnNightMainClick()
        {
            if (_state.ExploredTonight != 0) { NightEnterProduction(); return; }
            var spotId = _nightSelectedSpotId;
            var v = ExpeditionEngine.ValidateDepart(_state, spotId);
            if (v != 0)
            {
                string msg = v == 1 ? Tables.T("night_toast_already", "今晚已探险")
                           : v == 2 ? Tables.T("night_status_pick", "先选一个探险地点")
                           : v == 3 ? Tables.T("night_status_power", "战力不足，去不了这里")
                                    : Tables.T("night_status_attr", "属性不足，去不了这里");
                if (v == 3 || v == 4) _nightInvalidReason = msg;
                ShowToast(msg);
                RefreshNight();
                return;
            }
            var run = ExpeditionEngine.StartRun(_state, spotId);
            if (run == null) { ShowToast(Tables.T("night_status_pick", "先选一个探险地点")); return; }
            _nightSelectedSpotId = 0;
            _nightInvalidReason = "";
            _nightConfirm = NightConfirmKind.None;
            _nightTempScroll = 0f;
            ClearNightInteraction();
            _nightWin = NightWindow.Explore;
            if (_map != null) ExpeditionEngine.SyncSquadBagSize(_state, _map);
            Debug.Log("[夜间行动] 出发成功 → 打开《探险进行中》");
            Refresh();
        }

        void OnNightSquadClick()
        {
            if (_nightWin != NightWindow.Night) return;
            _nightWin = NightWindow.Squad;
            _nightConfirm = NightConfirmKind.None;
            ClearNightInteraction();
            Refresh();
        }

        void OnNightBagClick()
        {
            if (_nightWin != NightWindow.Night && _nightWin != NightWindow.Squad) return;
            _nightBagReturn = _nightWin;
            _nightWin = NightWindow.Bag;
            _nightConfirm = NightConfirmKind.None;
            ClearNightInteraction();
            Refresh();
        }

        void NightBackToNight()
        {
            if (_nightWin != NightWindow.Squad) return;
            _nightWin = NightWindow.Night;
            _nightConfirm = NightConfirmKind.None;
            ClearNightInteraction();
            Refresh();
        }

        // ================================================================== 绘制：公共外壳

        void NightChrome(string title, string sub, bool closable, Action onClose)
        {
            NightTitleNow = title;
            var bg = UiKit.Panel(_nightContent, "night-window-bg", Vector2.zero, UiSkin.Stage, "night_bg", NightBgFallback);
            bg.raycastTarget = true;
            var hr = NightL("night_head", 0f, 0f, 1920f, 96f);
            UiKit.Panel(_nightContent, "night-head", Vector2.zero, new Vector2(hr.width, hr.height), "night_head_bg", NightHeadFallback);
            var tr = NightL("night_title", 54f, 18f, 900f, 48f);
            NightLabel(_nightContent, "night-title", title, NFS("font_size_name", 21) + 7, NightFg, tr.x, tr.y, tr.width, tr.height);
            var sr = NightL("night_sub", 54f, 66f, 1100f, 26f);
            if (!string.IsNullOrEmpty(sub))
                NightLabel(_nightContent, "night-sub", sub, NFS("font_size_small", 15), NightMuted, sr.x, sr.y, sr.width, sr.height);
            if (closable)
            {
                var cr = NightL("night_close", 1824f, 24f, 48f, 44f);
                NightBtn(_nightContent, "night-close", Tables.T("panel_close", "×"), cr, onClose, false, 20);
            }
        }

        // ================================================================== 绘制：《夜间行动》

        void DrawNightAction()
        {
            var team = ExpeditionEngine.Team(_state);
            var done = _state.ExploredTonight != 0;
            var bagRows = team.BagRows > 0 ? team.BagRows : ExpeditionEngine.SquadBagRows(_state);
            var bagCols = team.BagCols > 0 ? team.BagCols : 1;
            var bagCells = bagCols * bagRows;
            NightTitleNow = Tables.T("night_title", "夜间行动");
            var activeSpot = !done && _nightSelectedSpotId != 0 ? Tables.Spot(_nightSelectedSpotId) : null;

            // ---- 整屏背景：当前选中地点的原画（无图/未选 → 深色占位 + 占位文字）----
            NightSceneBg(activeSpot != null ? activeSpot.Art : null,
                         Tables.T("night_spot_art", "地点原画"),
                         Tables.T("night_spot_art_none", "未选择地点"),
                         NightL("night_spot_art", 500f, 430f, 920f, 110f),
                         0.30f, 0.88f);

            // ---- 左上标题 + 副标题 ----
            var tr = NightL("night_v3_title", 56f, 26f, 760f, 56f);
            NightLabel(_nightContent, "night-title", Tables.T("night_title", "夜间行动"), 40, NightFg, tr.x, tr.y, tr.width, tr.height);
            var sr = NightL("night_v3_sub", 58f, 86f, 1000f, 26f);
            NightLabel(_nightContent, "night-sub", F("night_v3_sub", "第 {0} 天 · 夜晚　·　可选地点，也可直接休息", _state.Day),
                       NFS("font_size_small", 15), NightMuted, sr.x, sr.y, sr.width, sr.height);

            // ---- 右上角关闭（摘要已并入底部小队面板）----
            var closeR = NightL("night_close", 1840f, 24f, 48f, 44f);
            var closeBtn = NightBtn(_nightContent, "night-close", Tables.T("panel_close", "×"), closeR, NightCloseToMain, false, 20);
            NightTint(closeBtn, new Color(0.05f, 0.08f, 0.09f, 0.78f));

            // ---- 左侧竖列地点卡（5 个；未解锁置灰；仍可点选/飘字）----
            var ltr = NightL("night_loc_title", 56f, 124f, 390f, 26f);
            NightLabel(_nightContent, "night-loc-title", Tables.T("night_loc_title", "探险地点"),
                       NFS("font_size_title", 15) + 1, NightGold, ltr.x, ltr.y, ltr.width, ltr.height);

            var spots = new List<ExpeditionSpot>(Tables.ExpeditionSpots ?? new List<ExpeditionSpot>());
            spots.Sort((a, b) => a.Id.CompareTo(b.Id));
            var listR = NightL("night_loc_list", 56f, 154f, 390f, 530f);
            const float locGap = 10f;
            const float cardH = 96f;
            var cardW = listR.width;
            var spotsTop = listR.y + (done ? 30f : 0f);
            if (done)
                NightLabel(_nightContent, "night-loc-banner", Tables.T("night_locs_banner", "今晚已探险 · 不能再选第二个地点"),
                           NFS("font_size_base", 17), NightGold, listR.x, listR.y, listR.width, 26f);

            for (var i = 0; i < spots.Count && i < 5; i++)
            {
                var sp = spots[i];
                if (sp == null) continue;
                var cy = spotsTop + i * (cardH + locGap);
                var locked = sp.UnlockExpeditions > _state.ExpeditionCount;
                var st = done ? 3 : (locked ? 4 : ExpeditionEngine.SpotState(_state, sp));
                var available = st == 0;
                var selected = !done && _nightSelectedSpotId == sp.Id;
                var card = NightBtn(_nightContent, "spot-card-" + sp.Id, "", new Vector2(listR.x, cy), new Vector2(cardW, cardH),
                                    () => OnSpotCardClick(sp.Id), false, 1);
                var cimg = card.GetComponent<Image>();
                if (selected) cimg.color = new Color(0.10f, 0.19f, 0.155f, 0.94f);
                else if (available) cimg.color = new Color(0.035f, 0.075f, 0.085f, 0.86f);
                else cimg.color = new Color(0.035f, 0.06f, 0.07f, 0.64f);
                if (selected)
                {
                    var ol = card.gameObject.AddComponent<Outline>();
                    ol.effectColor = NightGold;
                    ol.effectDistance = new Vector2(2f, -2f);
                }
                var lbl = card.GetComponentInChildren<Text>();
                if (lbl != null) lbl.text = "";

                NightLabel(card.transform, "loc-name", sp.Name, 19, available ? NightFg : NightMuted, 14f, 8f, cardW - 140f, 28f);
                var badgeText = done ? Tables.T("night_loc_badge_done", "今晚已探险")
                              : locked ? F("night_loc_badge_lock", "需累计 {0} 次", sp.UnlockExpeditions)
                              : st == 0 ? Tables.T("night_loc_badge_ok", "可出发")
                              : st == 1 ? Tables.T("night_loc_badge_power", "战力不足")
                                        : Tables.T("night_loc_badge_attr", "属性不足");
                var badgeCol = done ? NightMuted : st == 0 ? NightGood : (locked ? NightGold : NightBad);
                NightLabel(card.transform, "loc-badge", badgeText, 12, badgeCol, cardW - 130f, 10f, 118f, 24f, TextAnchor.MiddleRight);
                NightLabel(card.transform, "loc-desc", string.IsNullOrEmpty(sp.Desc) ? "" : sp.Desc, 12,
                           available ? NightFg : NightMuted, 14f, 38f, cardW - 28f, 34f, TextAnchor.UpperLeft, true);
                var metaText = locked
                    ? F("night_v3_card_need", "总战力 {0} · 攻 {1}／防 {2}／体 {3}", sp.NeedPower, sp.NeedAtk, sp.NeedDef, sp.NeedVit)
                    : F("night_v3_card_meta", "累计 ≥ {0} 次 · 总战力 {1} · 事件 {2}", sp.UnlockExpeditions, sp.NeedPower, sp.EventCount);
                NightLabel(card.transform, "loc-meta", metaText, 11, NightMuted, 14f, 74f, cardW - 28f, 18f);
            }
            if (spots.Count == 0)
                NightLabel(_nightContent, "night-loc-empty", Tables.T("night_loc_empty", "暂无可去地点"), 15, NightMuted,
                           listR.x, listR.y, listR.width, 30f);

            // ---- 底部：本次小队（玩家＋佣兵＋空位；空位＝可雇佣）＋ 战力/背包/行动值集中显示 ----
            var sqR = NightL("night_squad", 54f, 688f, 1380f, 282f);
            var sqBg = UiKit.Panel(_nightContent, "night-squad-bg", new Vector2(sqR.x, sqR.y), new Vector2(sqR.width, sqR.height), "night_paper", NightPaper);
            sqBg.color = new Color(0.02f, 0.045f, 0.05f, 0.86f);
            sqBg.raycastTarget = false;
            var hiredList = NightHiredList();
            var squadMercs = NightSquadMercs();
            var mercSlots = ExpeditionEngine.SquadMercSlots(_state);
            var emptySlots = Mathf.Max(0, mercSlots - hiredList.Count);
            NightLabel(_nightContent, "night-squad-title", Tables.T("night_squad_title", "本次小队"),
                       NFS("font_size_name", 21) - 2, NightGold, sqR.x + 16f, sqR.y + 8f, 300f, 26f);
            NightLabel(_nightContent, "night-squad-sub",
                       F("night_squad_sub_slots", "总战力 {0} · 攻 {1}／防 {2}／体 {3} · 佣兵 {4}／{5}（空位 {6}）",
                         team.Power, team.Atk, team.Def, team.Vit, hiredList.Count, mercSlots, emptySlots),
                       14, NightMuted, sqR.x + 16f, sqR.y + 36f, sqR.width - 32f, 22f);
            var members = new List<Explorer>();
            if (Tables.PlayerExplorer != null) members.Add(Tables.PlayerExplorer);
            foreach (var m in squadMercs) if (m != null) members.Add(m);
            var cardCount = Mathf.Max(1 + mercSlots, members.Count);   // 空位＝可雇佣；旧档超编也全部显示
            const float sGap = 10f;
            var sCardW = (sqR.width - 32f - (cardCount - 1) * sGap) / cardCount;
            const float sCardH = 188f;
            var sY = sqR.y + 64f;
            for (var i = 0; i < cardCount; i++)
            {
                var sx = sqR.x + 16f + i * (sCardW + sGap);
                var card = UiKit.Panel(_nightContent, "night-squad-card-" + i, new Vector2(sx, sY), new Vector2(sCardW, sCardH), "night_card_bg", NightCard);
                card.raycastTarget = false;
                if (i < members.Count)
                {
                    var e = members[i];
                    card.color = e.IsPlayer == 1 ? new Color(0.11f, 0.18f, 0.165f, 0.94f) : new Color(0.085f, 0.145f, 0.135f, 0.86f);
                    if (e.IsPlayer == 1)
                    {
                        var mol = card.gameObject.AddComponent<Outline>();
                        mol.effectColor = new Color(NightGold.r, NightGold.g, NightGold.b, 0.55f);
                        mol.effectDistance = new Vector2(1f, -1f);
                    }
                    NightLabel(card.transform, "name", e.Name, 17, NightFg, 12f, 8f, sCardW - 24f, 24f);
                    NightLabel(card.transform, "stats",
                               F("night_party_stats_short", "攻{0} 防{1} 体{2}", e.Atk, e.Def, e.Vit),
                               12, NightFg, 12f, 36f, sCardW - 24f, 20f);
                    NightLabel(card.transform, "power",
                               F("night_party_power", "战力 {0}", ExpeditionEngine.PersonalPower(e)),
                               12, NightFg, 12f, 58f, sCardW - 24f, 20f);
                    NightLabel(card.transform, "bag", BagBonusText(e), 12, NightGold, 12f, 80f, sCardW - 24f, 20f);
                    NightLabel(card.transform, "bonus",
                               F("night_bonus_short_short", "烹+{0} 炼+{1} 锻+{2} 全+{3}", e.BonusCook, e.BonusAlchemy, e.BonusForge, e.BonusAll),
                               11, NightMuted, 12f, 106f, sCardW - 24f, 20f);
                    NightLabel(card.transform, "role", MercRoleText(e),
                               12, NightGood, 12f, sCardH - 28f, sCardW - 24f, 20f);
                }
                else
                {
                    card.color = new Color(0.055f, 0.085f, 0.09f, 0.55f);
                    NightLabel(card.transform, "empty", Tables.T("squad_empty_slot_title", "空位 · 可雇佣"),
                               14, NightGold, 12f, sCardH * 0.5f - 22f, sCardW - 24f, 24f, TextAnchor.MiddleCenter);
                    NightLabel(card.transform, "empty-hint", Tables.T("squad_empty_slot_hint", "从下方今日候选雇佣"),
                               11, NightMuted, 12f, sCardH * 0.5f + 4f, sCardW - 24f, 20f, TextAnchor.MiddleCenter);
                }
            }

            var sideR = NightL("night_side", 1450f, 688f, 416f, 282f);
            var sideBg = UiKit.Panel(_nightContent, "night-side-bg", new Vector2(sideR.x, sideR.y), new Vector2(sideR.width, sideR.height), "night_card_bg", NightCard);
            sideBg.color = new Color(0.03f, 0.055f, 0.06f, 0.88f);
            sideBg.raycastTarget = false;
            var px = 14f; var sw = sideR.width - 28f;
            NightLabel(sideBg.transform, "side-ap",
                       F("night_side_ap", "行动值 {0}／{1}", team.ActionPointsMax, ExpeditionEngine.ActionCap),
                       19, NightGold, px, 8f, sw, 28f);
            NightLabel(sideBg.transform, "side-ap-sub",
                       F("night_side_ap_sub", "玩家基础 {0} + 出战 {1}×{2}（上限 {3}）",
                         ExpeditionEngine.ActionBase, team.MercCount, ExpeditionEngine.ActionPerMercenary, ExpeditionEngine.ActionCap),
                       12, NightMuted, px, 38f, sw, 20f);
            NightLabel(sideBg.transform, "side-bag",
                       F("night_side_bag", "小队背包 {0}×{1} = {2} 格", team.BagCols, team.BagRows, team.BagCells),
                       17, NightFg, px, 66f, sw, 24f);
            NightLabel(sideBg.transform, "side-bag-sub",
                       F("night_side_bag_sub", "玩家 {0}×{1} + 佣兵加成（每人独立累加）",
                         Tables.PlayerExplorer != null ? Tables.PlayerExplorer.BagCols : 0,
                         Tables.PlayerExplorer != null ? Tables.PlayerExplorer.BagRows : 0),
                       12, NightMuted, px, 94f, sw, 20f);
            NightLabel(sideBg.transform, "side-unlock",
                       F("night_side_unlock", "已解锁地点 {0}／{1} · 累计探险 {2} 次",
                         ExpeditionEngine.UnlockedSpotCount(_state),
                         Tables.ExpeditionSpots != null ? Tables.ExpeditionSpots.Count : 0, _state.ExpeditionCount),
                       14, NightFg, px, 122f, sw, 22f);
            NightLabel(sideBg.transform, "side-cand",
                       F("night_side_cand", "每日候选上限 {0} 名", ExpeditionEngine.HireWindowCap(_state)),
                       14, NightFg, px, 148f, sw, 22f);
            NightLabel(sideBg.transform, "side-ap-cost",
                       F("night_side_event_cost", "每个事件基础消耗 {0} 行动值", ExpeditionEngine.EventBaseCost),
                       13, NightMuted, px, 174f, sw, 20f);
            NightLabel(sideBg.transform, "side-rule",
                       Tables.T("night_side_rule", "普通事件省着用，珍稀事件值得多投入。"),
                       12, NightMuted, px, 200f, sw, 36f, TextAnchor.UpperLeft, true);
            NightLabel(sideBg.transform, "side-slot-rule",
                       F("night_side_slot_rule", "空位 {0}：每解锁 1 个地点多 1 个佣兵空位", emptySlots),
                       12, NightGold, px, 238f, sw, 20f);

            // ---- 底部左状态行 ----
            var status = NightStatusText();
            NightStatusNow = status;
            var stR = NightL("night_status", 56f, 996f, 920f, 48f);
            var stBg = UiKit.Panel(_nightContent, "night-status-bg", new Vector2(stR.x, stR.y), new Vector2(stR.width, stR.height), "night_card_bg", NightCard);
            stBg.color = new Color(0.025f, 0.05f, 0.055f, 0.80f);
            stBg.raycastTarget = false;
            var stCol = done ? NightMuted : (_nightSelectedSpotId != 0 ? NightFg : (string.IsNullOrEmpty(_nightInvalidReason) ? NightMuted : NightBad));
            NightLabel(stBg.transform, "night-status", status, NFS("font_size_base", 17), stCol, 16f, 0f, stR.width - 32f, stR.height);

            // ---- 底部右按钮【佣兵列表】（出发前不显示【小队背包】；出发后/领奖后显示【小队背包】）【出发/进入夜间生产】----
            var sbR = NightL("night_btn_squad", 1270f, 990f, 190f, 58f);
            if (!done) sbR.x = 1472f;                 // 出发前：佣兵列表靠右对齐到【出发】左侧
            var sqBtn = NightBtn(_nightContent, "night-squad", Tables.T("btn_squad", "佣兵列表"), sbR, OnNightSquadClick, false, NFS("font_size_name", 21));
            NightTint(sqBtn, new Color(0.035f, 0.07f, 0.08f, 0.88f));
            if (done)
            {
                var bbR = NightL("night_btn_bag", 1472f, 990f, 190f, 58f);
                var bagBtn = NightBtn(_nightContent, "night-bag", Tables.T("btn_squad_bag", "小队背包"), bbR, OnNightBagClick, false, NFS("font_size_name", 21));
                NightTint(bagBtn, new Color(0.035f, 0.07f, 0.08f, 0.88f));
            }
            var mainR = NightL("night_main", 1674f, 990f, 190f, 58f);
            var toProd = done;
            var mainBtn = NightBtn(_nightContent, "night-main",
                                   toProd ? Tables.T("btn_enter_production", "进入夜间生产") : Tables.T("btn_depart", "出发"),
                                   mainR, OnNightMainClick, true, NFS("font_size_name", 21));
            if (!toProd)
            {
                var sel = _nightSelectedSpotId != 0 ? Tables.Spot(_nightSelectedSpotId) : null;
                var canGo = sel != null && sel.UnlockExpeditions <= _state.ExpeditionCount && ExpeditionEngine.SpotState(_state, sel) == 0;
                if (!canGo) NightTint(mainBtn, new Color(0.23f, 0.22f, 0.20f, 1f));
            }
        }

        // ================================================================== 绘制：《小队与雇佣》

        List<KeyValuePair<HiredExplorer, Explorer>> NightHiredList()
        {
            var list = new List<KeyValuePair<HiredExplorer, Explorer>>();
            if (_state.HiredExplorers == null) return list;
            foreach (var h in _state.HiredExplorers)
            {
                if (h == null) continue;
                if (Tables.Explorers.TryGetValue(h.ExplorerId, out var e) && e != null) list.Add(new KeyValuePair<HiredExplorer, Explorer>(h, e));
            }
            return list;
        }

        List<Explorer> NightCandidateList()
        {
            var list = new List<Explorer>();
            if (_state.HireWindowIds == null) return list;
            var hired = new HashSet<int>();
            if (_state.HiredExplorers != null)
                foreach (var h in _state.HiredExplorers) if (h != null) hired.Add(h.ExplorerId);
            foreach (var id in _state.HireWindowIds)
            {
                if (id == 0 || hired.Contains(id)) continue;
                if (!Tables.Explorers.TryGetValue(id, out var e) || e == null || e.IsPlayer == 1) continue;
                if (e.OpenDay > _state.Day) continue;
                if (!list.Contains(e)) list.Add(e);
            }
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        List<Explorer> NightSquadMercs()
        {
            var list = new List<Explorer>();
            if (_state.SquadExplorerIds == null) return list;
            var hired = new HashSet<int>();
            if (_state.HiredExplorers != null)
                foreach (var h in _state.HiredExplorers) if (h != null) hired.Add(h.ExplorerId);
            foreach (var id in _state.SquadExplorerIds)
            {
                if (!hired.Contains(id)) continue;
                if (Tables.Explorers.TryGetValue(id, out var e) && e != null && e.IsPlayer == 0 && !list.Contains(e)) list.Add(e);
            }
            return list;
        }

        /// <summary>佣兵/玩家带来的背包属性文案（关键属性）：玩家显示基础尺寸，佣兵显示各自 +列/+行。</summary>
        string BagBonusText(Explorer e)
        {
            if (e == null) return "";
            if (e.IsPlayer == 1) return F("merc_bag_base", "背包基础 {0}×{1}", e.BagCols, e.BagRows);
            string add;
            if (e.BagCols > 0 && e.BagRows > 0) add = F("merc_bag_bonus_both", "+{0}列 +{1}行", e.BagCols, e.BagRows);
            else if (e.BagCols > 0) add = F("merc_bag_bonus_cols", "+{0}列", e.BagCols);
            else if (e.BagRows > 0) add = F("merc_bag_bonus_rows", "+{0}行", e.BagRows);
            else add = "+0";
            return F("merc_bag_bonus", "背包加成 {0}", add);
        }
        string TalentBadgeText(Explorer e)
        {
            var t = e != null ? TalentCn(e.Talent) : "";
            return string.IsNullOrEmpty(t) ? Tables.T("squad_tag_mercenary", "佣兵") : F("talent_badge", "{0}天赋", t);
        }
        string MercRoleText(Explorer e)
        {
            if (e == null) return "";
            if (e.IsPlayer == 1) return Tables.T("night_party_role_player", "玩家");
            var t = TalentCn(e.Talent);
            return string.IsNullOrEmpty(t) ? Tables.T("talent_generic_name", "佣兵") : F("night_role_mercenary_talent", "佣兵 · 天赋：{0}", t);
        }
        string BagTalentText(Explorer e)
        {
            if (e == null) return "";
            var t = TalentCn(e.Talent);
            return string.IsNullOrEmpty(t) ? BagBonusText(e) : F("card_bag_talent", "{0} · {1}天赋", BagBonusText(e), t);
        }

        void OnFireClick(int explorerId)
        {
            _nightConfirm = NightConfirmKind.Fire;
            _nightPendingFireId = explorerId;
            RefreshNight();
        }

        void OnHireClick(int explorerId)
        {
            if (_state.ExploredTonight != 0)
            {
                ShowToast(Tables.T("squad_toast_already_departed", "今晚已出发 · 明晚可再雇佣"));
                return;
            }
            var res = ExpeditionEngine.Hire(_state, explorerId);
            if (res == -2) { ShowToast(Tables.T("squad_toast_no_money", "钱不够，雇不了这个人")); return; }
            if (res == -3)
            {
                ShowToast(F("squad_toast_hire_cap", "空位已满（{0} 名）：探索解锁新地点后可雇更多", ExpeditionEngine.SquadMercSlots(_state)));
                return;
            }
            if (res != 0)
            {
                ShowToast(Tables.T("squad_toast_hire_invalid", "这位已不在今日候选中"));
                return;
            }
            if (_map != null) ExpeditionEngine.SyncSquadBagSize(_state, _map);
            ValidateNightSelection();
            var e = Tables.Explorers.TryGetValue(explorerId, out var ex) ? ex : null;
            ShowToast(F("squad_toast_hired", "已雇佣 {0}", e != null ? e.Name : ""));
            Refresh();
        }

        void DrawNightSquad()
        {
            var team = ExpeditionEngine.Team(_state);
            var hired = NightHiredList();
            var done = _state.ExploredTonight != 0;
            var mercSlots = ExpeditionEngine.SquadMercSlots(_state);
            var emptySlots = Mathf.Max(0, mercSlots - hired.Count);
            NightChrome(Tables.T("squad_title", "佣兵列表"),
                        F("squad_sub_slots", "佣兵 {0} 名 · 空位 {1} 名", hired.Count, emptySlots), true, NightBackToNight);

            // 横幅 / 已雇标题
            if (done)
            {
                var br = NightL("squad_banner", 54f, 104f, 1812f, 44f);
                UiKit.Panel(_nightContent, "squad-banner-bg", new Vector2(br.x, br.y), new Vector2(br.width, br.height), "night_card_bg", NightCard);
                NightLabel(_nightContent, "squad-banner", Tables.T("squad_banner", "今晚已出发 · 明晚可再雇佣"),
                           NFS("font_size_base", 17), NightGold, br.x + 20f, br.y, br.width - 40f, br.height);
            }
            else
            {
                var ht = NightL("squad_hired_title", 54f, 112f, 600f, 32f);
                NightLabel(_nightContent, "squad-hired-title", Tables.T("squad_hired_title", "已雇成员"),
                           NFS("font_size_name", 21), NightFg, ht.x, ht.y, ht.width, ht.height);
            }

            // 已雇列表（可滚动；只画进入视口的卡，避免遮挡区还能点到）
            var lr = NightL("squad_hired_list", 54f, 152f, 1812f, 628f);
            if (done) { lr.y = 154f; lr.height = 838f; }
            _nightHiredViewRect = lr;
            UiKit.Panel(_nightContent, "squad-hired-bg", new Vector2(lr.x, lr.y), new Vector2(lr.width, lr.height), "night_paper", NightPaper).raycastTarget = false;
            var view = UiKit.Rect(_nightContent, "squad-hired-view", new Vector2(lr.x, lr.y), new Vector2(lr.width, lr.height), new Vector2(0f, 1f));
            view.gameObject.AddComponent<RectMask2D>();

            const int hCols = 5, hGap = 14;
            const float hCardH = 200f;
            var hCardW = (lr.width - (hCols - 1) * hGap) / (float)hCols;
            var hRowH = hCardH + hGap;
            var totalSlots = Mathf.Max(1 + mercSlots, hired.Count + 1);   // 玩家 + 佣兵空位（空位＝可雇佣）
            var hRows = (totalSlots + hCols - 1) / hCols;
            var hContentH = hRows * hRowH - hGap;
            _nightHiredMaxScroll = Mathf.Max(0f, hContentH - lr.height);
            _nightHiredScroll = Mathf.Clamp(_nightHiredScroll, 0f, _nightHiredMaxScroll);

            for (var i = 0; i < totalSlots; i++)
            {
                var row = i / hCols; var col = i % hCols;
                var localY = row * hRowH - _nightHiredScroll;
                if (localY + hCardH <= 0f || localY >= lr.height) continue;
                var localX = col * (hCardW + hGap);
                if (i == 0)
                {
                    var p = Tables.PlayerExplorer;
                    var pCard = UiKit.Panel(view, "player-card", new Vector2(localX, localY), new Vector2(hCardW, hCardH), "night_card_bg", NightCard);
                    NightLabel(pCard.transform, "hc-name", p != null ? p.Name : Tables.T("night_party_role_player", "玩家"), 18, NightFg, 15f, 10f, hCardW - 106f, 28f);
                    NightLabel(pCard.transform, "hc-badge", Tables.T("squad_tag_active", "出战"), 14, NightGood, hCardW - 96f, 12f, 82f, 24f, TextAnchor.MiddleRight);
                    if (p != null)
                    {
                        NightLabel(pCard.transform, "hc-stats", F("night_party_stats", "攻 {0}／防 {1}／体 {2} · 战力 {3}", p.Atk, p.Def, p.Vit, ExpeditionEngine.PersonalPower(p)),
                                   14, NightFg, 15f, 44f, hCardW - 30f, 22f);
                        NightLabel(pCard.transform, "hc-bag", BagBonusText(p), 14, NightGold, 15f, 70f, hCardW - 30f, 22f);
                        NightLabel(pCard.transform, "hc-bonus", F("night_bonus_short", "烹 +{0}% · 炼 +{1}% · 锻 +{2}% · 全 +{3}%", p.BonusCook, p.BonusAlchemy, p.BonusForge, p.BonusAll),
                                   13, NightMuted, 15f, 96f, hCardW - 30f, 22f);
                    }
                    NightLabel(pCard.transform, "hc-role", Tables.T("night_party_role_player", "玩家"), 14, NightMuted, 15f, 124f, hCardW - 30f, 22f);
                }
                else if (i <= hired.Count)
                {
                    var h = hired[i - 1].Key; var e = hired[i - 1].Value;
                    var card = UiKit.Panel(view, "hired-card-" + e.Id, new Vector2(localX, localY), new Vector2(hCardW, hCardH), "night_card_bg", NightCard);
                    card.raycastTarget = false;
                    var cardT = card.transform;
                    NightLabel(cardT, "hc-name", e.Name, 18, NightFg, 15f, 10f, hCardW - 106f, 28f);
                    NightLabel(cardT, "hc-badge", TalentBadgeText(e),
                               14, NightGood, hCardW - 96f, 12f, 82f, 24f, TextAnchor.MiddleRight);
                    NightLabel(cardT, "hc-stats", F("night_party_stats", "攻 {0}／防 {1}／体 {2} · 战力 {3}", e.Atk, e.Def, e.Vit, ExpeditionEngine.PersonalPower(e)),
                               14, NightFg, 15f, 44f, hCardW - 30f, 22f);
                    NightLabel(cardT, "hc-bag", BagBonusText(e), 14, NightGold, 15f, 70f, hCardW - 30f, 22f);
                    NightLabel(cardT, "hc-bonus", F("night_bonus_short", "烹 +{0}% · 炼 +{1}% · 锻 +{2}% · 全 +{3}%", e.BonusCook, e.BonusAlchemy, e.BonusForge, e.BonusAll),
                               13, NightMuted, 15f, 96f, hCardW - 30f, 22f);
                    var remain = ExpeditionEngine.RemainingDays(_state, h);
                    NightLabel(cardT, "hc-remain", F("squad_remain_days", "剩余 {0} 天", remain), 14, NightMuted, 15f, 124f, hCardW - 130f, 22f);
                    var fireR = new Rect(hCardW - 96f, hCardH - 42f, 84f, 32f);
                    NightBtn(cardT, "hired-fire-" + e.Id, Tables.T("btn_fire", "解雇"), fireR, () => OnFireClick(e.Id), false, 13);
                }
                else
                {
                    var empty = UiKit.Panel(view, "empty-slot-" + (i - 1 - hired.Count), new Vector2(localX, localY), new Vector2(hCardW, hCardH), "night_card_bg", NightCard);
                    empty.color = new Color(0.05f, 0.075f, 0.08f, 0.55f);
                    empty.raycastTarget = false;
                    NightLabel(empty.transform, "e-title", Tables.T("squad_empty_slot_title", "空位 · 可雇佣"),
                               17, NightGold, 15f, hCardH * 0.5f - 28f, hCardW - 30f, 26f, TextAnchor.MiddleCenter);
                    NightLabel(empty.transform, "e-hint", Tables.T("squad_empty_slot_hint", "从下方今日候选雇佣"),
                               13, NightMuted, 15f, hCardH * 0.5f + 4f, hCardW - 30f, 22f, TextAnchor.MiddleCenter);
                }
            }
            // 候选区（仅出发前）
            if (!done)
            {
                var cr = NightL("squad_cand", 54f, 700f, 1812f, 292f);
                var candCap = Mathf.Max(1, ExpeditionEngine.HireWindowCap(_state));
                NightLabel(_nightContent, "squad-cand-title",
                           F("squad_cand_title", "今日候选（最多 {0} 名，按 id 升序；仅【出发】前显示）", candCap),
                           NFS("font_size_name", 21), NightFg, cr.x, cr.y, cr.width, 30f);
                var cand = NightCandidateList();
                if (cand.Count == 0)
                {
                    NightLabel(_nightContent, "squad-cand-empty", Tables.T("squad_cand_empty", "今日暂无可雇候选"),
                               15, NightMuted, cr.x, cr.y + 52f, cr.width, 28f);
                }
                else
                {
                    const int cGap = 16;
                    var cw = (cr.width - (candCap - 1) * cGap) / (float)candCap;
                    var ch = 244f;
                    var cy = cr.y + 40f;
                    for (var i = 0; i < cand.Count && i < candCap; i++)
                    {
                        var e = cand[i];
                        var cx = cr.x + i * (cw + cGap);
                        var card = UiKit.Panel(_nightContent, "cand-card-" + e.Id, new Vector2(cx, cy), new Vector2(cw, ch), "night_card_bg", NightCard);
                        NightLabel(card.transform, "cand-name", e.Name, 18, NightFg, 15f, 12f, cw - 140f, 28f);
                        NightLabel(card.transform, "cand-talent", TalentBadgeText(e), 14, NightGold, cw - 136f, 14f, 122f, 22f, TextAnchor.MiddleRight);
                        NightLabel(card.transform, "cand-stats", F("night_party_stats", "攻 {0}／防 {1}／体 {2} · 战力 {3}", e.Atk, e.Def, e.Vit, ExpeditionEngine.PersonalPower(e)),
                                   14, NightFg, 15f, 40f, cw - 30f, 22f);
                        NightLabel(card.transform, "cand-bag", BagBonusText(e), 14, NightGold, 15f, 64f, cw - 30f, 22f);
                        NightLabel(card.transform, "cand-bonus", F("night_bonus_short", "烹 +{0}% · 炼 +{1}% · 锻 +{2}% · 全 +{3}%", e.BonusCook, e.BonusAlchemy, e.BonusForge, e.BonusAll),
                                   12, NightMuted, 15f, 88f, cw - 30f, 22f);
                        NightLabel(card.transform, "cand-desc", string.IsNullOrEmpty(e.Desc) ? "" : e.Desc, 12, NightMuted, 15f, 112f, cw - 30f, 42f, TextAnchor.UpperLeft, true);
                        NightLabel(card.transform, "cand-price", F("squad_hire_price", "周雇佣价 {0} μ", e.HirePrice),
                                   14, NightGold, 15f, ch - 80f, cw - 30f, 24f);
                        var hireR = new Rect(15f, ch - 48f, cw - 30f, 36f);
                        var atHireCap = hired.Count >= ExpeditionEngine.SquadMercSlots(_state);
                        var hireBtn = NightBtn(card.transform, "cand-hire-" + e.Id,
                                 atHireCap ? Tables.T("btn_hire_full", "空位已满")
                                           : Tables.T("btn_hire", "雇佣") + " · " + e.HirePrice + " μ",
                                 hireR, () => OnHireClick(e.Id), !atHireCap, 15);
                        if (atHireCap) NightTint(hireBtn, new Color(0.23f, 0.22f, 0.20f, 1f));
                    }
                }
            }

            // 底部
            var fr = NightL("squad_foot", 54f, 1000f, 1812f, 78f);
            if (!done)
            {
                var cashR = NightL("squad_cash", 54f, 1000f, 1100f, 60f);
                NightLabel(_nightContent, "squad-cash", F("squad_cash", "当前现金：{0} μ（候选区只在出发前显示）", _state.Cash),
                           NFS("font_size_name", 21), NightGold, cashR.x, cashR.y, cashR.width, cashR.height);
            }
            var backR = NightL("squad_back", 1646f, 1006f, 220f, 56f);
            NightBtn(_nightContent, "squad-back", Tables.T("btn_back", "返回"), backR, NightBackToNight, false, NFS("font_size_name", 21));
        }

        // ================================================================== 绘制：《探险进行中》

        string EventKindCn(string kind)
        {
            switch (kind)
            {
                case "gather": return Tables.T("explore_kind_gather", "采集");
                case "battle": return Tables.T("explore_kind_battle", "魔物遭遇");
                case "explore": return Tables.T("explore_kind_explore", "探索");
                case "treasure": return Tables.T("explore_kind_treasure", "奇遇");
                default: return string.IsNullOrEmpty(kind) ? Tables.T("event_kind_unknown", "事件") : kind;
            }
        }

        List<ItemInstance> NightTempItems()
        {
            var list = new List<ItemInstance>();
            foreach (var it in _state.Items) if (it.Zone == Zone.ExpeditionTemp) list.Add(it);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        List<ItemInstance> NightSquadBagItems()
        {
            var list = new List<ItemInstance>();
            foreach (var it in _state.Items) if (it.Zone == Zone.SquadBag) list.Add(it);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        int NightBagOccupied()
        {
            var n = 0;
            foreach (var it in _state.Items) if (it.Zone == Zone.SquadBag) n += Mathf.Max(0, it.W) * Mathf.Max(0, it.H);
            return n;
        }

        int NightBagOverflowCount(int cols, int rows)
        {
            var n = 0;
            foreach (var it in _state.Items)
            {
                if (it.Zone != Zone.SquadBag) continue;
                if (it.Col < 0 || it.Row < 0 || it.Col + it.W > cols || it.Row + it.H > rows) n++;
            }
            return n;
        }

        void DrawNightExplore()
        {
            var run = _state.Run;
            if (run == null) { _nightWin = NightWindow.None; return; }
            var spot = Tables.Spot(run.SpotId);
            var spotName = spot != null ? spot.Name : "";
            var ev = run.CurrentEvent;
            var idx = run.EventIndex + 1;
            var total = run.EventCount > 0 ? run.EventCount : 1;
            var pending = run.PendingStrategy;
            var resolved = run.EventResolved;
            var kindCn = ev != null ? EventKindCn(ev.Kind) : "";
            var rarity = ev != null ? ev.Rarity : "blue";
            var rarCol = RarityColor(rarity);
            var team = ExpeditionEngine.Team(_state);
            var bagRows = team.BagRows > 0 ? team.BagRows : ExpeditionEngine.SquadBagRows(_state);
            var bagCols = team.BagCols > 0 ? team.BagCols : 1;
            var bagCells = bagCols * bagRows;
            var temp = NightTempItems();
            NightTitleNow = F("explore_title_fmt", "{0} · 事件 {1}／{2}", spotName, idx, total);

            // ---- 1) 整屏背景 = 当前事件原画（无图 → 深色占位 + 占位文字）----
            NightSceneBg(ev != null ? ev.Art : null,
                         Tables.T("explore_event_art", "事件原画"),
                         Tables.T("night_art_none", "未配置原画"),
                         NightL("explore_event_art", 54f, 130f, 480f, 100f),
                         0.16f, 0.84f);

            // ---- 2) 顶部：左「地点 · 事件 i/N」+ 事件大标题；右「类型 chip + 行动值 AP/MAX + 进度点」----
            var crumbR = NightL("explore_crumb", 54f, 20f, 1200f, 24f);
            NightLabel(_nightContent, "explore-crumb",
                       run.IsLastEvent
                           ? F("explore_v3_crumb_last", "{0} · 事件 {1} ／ {2} · 最后事件", spotName, idx, total)
                           : F("explore_v3_crumb", "{0} · 事件 {1} ／ {2} · 夜间行动", spotName, idx, total),
                       NFS("font_size_small", 15), NightMuted, crumbR.x, crumbR.y, crumbR.width, crumbR.height);
            var titleR = NightL("explore_event_title", 54f, 44f, 1400f, 56f);
            NightLabel(_nightContent, "explore-event-title", ev != null ? ev.Name : "…", 40, NightFg,
                       titleR.x, titleR.y, titleR.width, titleR.height);
            var hintR = NightL("explore_rarity_hint", 54f, 102f, 1400f, 26f);
            NightLabel(_nightContent, "explore-rarity-hint", RarityHint(rarity), 15, rarCol,
                       hintR.x, hintR.y, hintR.width, hintR.height);

            var kindR = NightL("explore_kind_chip", 1466f, 26f, 180f, 38f);
            var kindBg = UiKit.Panel(_nightContent, "explore-kind-chip-bg", new Vector2(kindR.x, kindR.y), new Vector2(kindR.width, kindR.height), "night_card_bg", NightCard);
            kindBg.color = new Color(0.03f, 0.055f, 0.06f, 0.78f);
            kindBg.raycastTarget = false;
            var kindOl = kindBg.gameObject.AddComponent<Outline>();
            kindOl.effectColor = new Color(rarCol.r, rarCol.g, rarCol.b, 0.85f);
            kindOl.effectDistance = new Vector2(1f, -1f);
            NightLabel(kindBg.transform, "explore-event-kind",
                       F("explore_rarity_kind", "{0} · {1}", RarityCn(rarity), kindCn), 15, rarCol,
                       0f, 0f, kindR.width, kindR.height, TextAnchor.MiddleCenter);

            var apR = NightL("explore_ap", 1652f, 22f, 156f, 44f);
            var apBg = UiKit.Panel(_nightContent, "explore-ap-bg", new Vector2(apR.x, apR.y), new Vector2(apR.width, apR.height), "night_card_bg", NightCard);
            apBg.color = new Color(0.03f, 0.055f, 0.06f, 0.82f);
            apBg.raycastTarget = false;
            var apOl = apBg.gameObject.AddComponent<Outline>();
            apOl.effectColor = new Color(NightGold.r, NightGold.g, NightGold.b, 0.70f);
            apOl.effectDistance = new Vector2(1f, -1f);
            NightLabel(apBg.transform, "explore-ap", F("explore_action_points", "行动值 {0}／{1}", run.ActionPoints, run.MaxActionPoints),
                       19, run.ActionPoints > 0 ? NightGold : NightBad, 0f, 0f, apR.width, apR.height, TextAnchor.MiddleCenter);

            var pr = NightL("explore_progress", 1816f, 39f, 48f, 12f);
            var dotN = Mathf.Max(1, total);
            const float dotSize = 12f, dotGap = 6f;
            var dotsW = dotN * dotSize + (dotN - 1) * dotGap;
            for (var i = 0; i < dotN; i++)
            {
                var dotCol = i < run.EventIndex ? new Color(0.61f, 0.84f, 0.49f, 1f)
                           : i == run.EventIndex ? new Color(0.94f, 0.83f, 0.54f, 1f)
                                                 : new Color(0.35f, 0.44f, 0.38f, 1f);
                var dot = UiKit.Panel(_nightContent, "prog-dot-" + i,
                                      new Vector2(pr.x + (pr.width - dotsW) + i * (dotSize + dotGap), pr.y),
                                      new Vector2(dotSize, dotSize), "night_card_bg", dotCol);
                dot.color = dotCol;
                dot.raycastTarget = false;
            }

            // ---- 3) AVG 对话框（底部常驻栏上方，x≈230..1690，bottom≈206，高≈134）----
            var dlgR = NightL("explore_dialog", 230f, 740f, 1460f, 134f);
            var dlg = UiKit.Panel(_nightContent, "explore-dialog-bg", new Vector2(dlgR.x, dlgR.y), new Vector2(dlgR.width, dlgR.height), "night_paper", NightPaper);
            dlg.color = new Color(0.025f, 0.05f, 0.055f, 0.94f);
            dlg.raycastTarget = false;
            var dlgOl = dlg.gameObject.AddComponent<Outline>();
            dlgOl.effectColor = new Color(rarCol.r, rarCol.g, rarCol.b, 0.55f);
            dlgOl.effectDistance = new Vector2(1f, -1f);
            var accent = UiKit.Panel(_nightContent, "explore-dialog-accent", new Vector2(dlgR.x, dlgR.y), new Vector2(4f, dlgR.height), "night_gold", NightGold);
            accent.color = new Color(rarCol.r, rarCol.g, rarCol.b, 1f);
            accent.raycastTarget = false;

            string who;
            if (pending) who = F("explore_v3_who_pending", "{0} · {1}", ev != null ? ev.Name : "…", kindCn);
            else who = F("explore_v3_who_chosen", "{0} · 已选择", string.IsNullOrEmpty(run.ChosenStrategyName) ? (ev != null ? ev.Name : "…") : run.ChosenStrategyName);
            NightLabel(_nightContent, "explore-dialog-who", who, 15, NightGold, dlgR.x + 30f, dlgR.y + 12f, dlgR.width - 60f, 22f);

            if (!pending && resolved)
            {
                var tagR = new Rect(dlgR.x + 30f, dlgR.y + 38f, 190f, 26f);
                var tagBg = UiKit.Panel(_nightContent, "explore-feedback-tag-bg", new Vector2(tagR.x, tagR.y), new Vector2(tagR.width, tagR.height), "night_card_bg", NightCard);
                tagBg.color = new Color(0.95f, 0.83f, 0.54f, 0.10f);
                tagBg.raycastTarget = false;
                var tagOl = tagBg.gameObject.AddComponent<Outline>();
                tagOl.effectColor = new Color(NightGold.r, NightGold.g, NightGold.b, 0.45f);
                tagOl.effectDistance = new Vector2(1f, -1f);
                NightLabel(tagBg.transform, "explore-feedback-bonus", F("explore_feedback_bonus", "高阶材料概率 +{0}%", run.LastHighTierBonus),
                           14, NightGold, 0f, 0f, tagR.width, tagR.height, TextAnchor.MiddleCenter);
                NightLabel(_nightContent, "explore-dialog-text", run.ChosenFeedback ?? "", 22, NightFg,
                           dlgR.x + 30f, dlgR.y + 68f, dlgR.width - 60f, 54f, TextAnchor.UpperLeft, true);
            }
            else
            {
                var dlgText = ev != null && !string.IsNullOrEmpty(ev.Desc) ? ev.Desc : "";
                NightLabel(_nightContent, "explore-dialog-text", dlgText, 22, NightFg,
                           dlgR.x + 30f, dlgR.y + 44f, dlgR.width - 60f, 74f, TextAnchor.UpperLeft, true);
            }

            // ---- 4) 弹窗：策略阶段 → 三策略选择弹窗；选定后 → 临时战利品区弹窗；未选策略不显示战利品弹窗 ----
            if (pending)
            {
                var popR = NightL("explore_choice_pop", 580f, 238f, 760f, 404f);
                var pop = UiKit.Panel(_nightContent, "explore-choice-pop-bg", new Vector2(popR.x, popR.y), new Vector2(popR.width, popR.height), "night_paper", NightPaper);
                pop.color = new Color(0.03f, 0.06f, 0.065f, 0.975f);
                pop.raycastTarget = true;
                var popOl = pop.gameObject.AddComponent<Outline>();
                popOl.effectColor = new Color(0.9f, 0.75f, 0.48f, 0.58f);
                popOl.effectDistance = new Vector2(1f, -1f);
                NightLabel(_nightContent, "explore-choice-title", Tables.T("explore_v3_choice_title", "选择应对方式"), 24, NightFg,
                           popR.x + 26f, popR.y + 16f, 200f, 32f);
                NightLabel(_nightContent, "explore-choice-sub", Tables.T("explore_v3_choice_sub", "选择后关闭；行动值由此扣除"), 13, NightMuted,
                           popR.x + 226f, popR.y + 22f, popR.width - 252f, 24f);
                var rule = UiKit.Panel(_nightContent, "explore-choice-rule", new Vector2(popR.x + 26f, popR.y + 56f), new Vector2(popR.width - 52f, 1f), "night_card_line", new Color(0.9f, 0.75f, 0.48f));
                rule.color = new Color(0.9f, 0.75f, 0.48f, 0.45f);
                rule.raycastTarget = false;

                var strategies = ev != null ? Tables.StrategiesForKind(ev.Kind) : null;
                if (strategies != null && strategies.Count > 0)
                {
                    var exploreTeam = run.TeamSnapshot ?? ExpeditionEngine.Team(_state);
                    var generic = new List<ExpeditionStrategy>();
                    var talentOpts = new List<ExpeditionStrategy>();
                    foreach (var st0 in strategies)
                    {
                        if (st0 == null) continue;
                        if (string.IsNullOrEmpty((st0.RequiredTalent ?? "").Trim())) generic.Add(st0); else talentOpts.Add(st0);
                    }
                    const float optH = 136f, optGap = 10f;
                    var colGap = 16f;
                    var colW = (popR.width - 52f - colGap) * 0.5f;
                    var headerY = popR.y + 62f;
                    var optY0 = popR.y + 92f;
                    NightLabel(_nightContent, "explore-strategy-hdr-generic", Tables.T("strategy_generic_title", "通用策略"), 15, NightGold,
                               popR.x + 26f, headerY, colW, 22f);
                    NightLabel(_nightContent, "explore-strategy-hdr-talent", Tables.T("strategy_talent_title", "天赋策略（需队伍中有对应天赋佣兵）"), 15, NightGold,
                               popR.x + 26f + colW + colGap, headerY, colW, 22f);
                    for (var ci = 0; ci < 2; ci++)
                    {
                        var colList = ci == 0 ? generic : talentOpts;
                        var colX = popR.x + 26f + ci * (colW + colGap);
                        for (var i = 0; i < colList.Count && i < 3; i++)
                        {
                            var st = colList[i];
                            var reqTalent = (st.RequiredTalent ?? "").Trim().ToLowerInvariant();
                            var hasTalent = reqTalent == "" || ExpeditionEngine.TeamHasTalent(exploreTeam, reqTalent);
                            var enoughAp = run.ActionPoints >= st.ActionCost;
                            var can = hasTalent && enoughAp;
                            var oy = optY0 + i * (optH + optGap);
                            var sid = st.Id;
                            var btn = NightBtn(_nightContent, "explore-strategy-" + st.Id, "", new Vector2(colX, oy), new Vector2(colW, optH),
                                               () => OnStrategyClick(sid), false, 1);
                            btn.interactable = can;
                            NightTint(btn, can ? (reqTalent != "" ? new Color(0.13f, 0.19f, 0.14f, 0.97f) : new Color(0.115f, 0.20f, 0.18f, 0.96f))
                                               : new Color(0.10f, 0.115f, 0.105f, 0.86f));
                            var lbl = btn.GetComponentInChildren<Text>();
                            if (lbl != null) lbl.text = "";
                            var nameCol = can ? NightFg : NightMuted;
                            var descCol = can ? new Color(0.75f, 0.70f, 0.61f, 1f) : new Color(0.50f, 0.47f, 0.42f, 1f);
                            NightLabel(btn.transform, "s-name", st.Name, 20, nameCol, 14f, 8f, colW - 150f, 28f);
                            if (reqTalent != "")
                                NightLabel(btn.transform, "s-talent", F("talent_badge", "{0}天赋", TalentCn(reqTalent)), 13,
                                           hasTalent ? NightGold : NightBad, colW - 136f, 10f, 122f, 22f, TextAnchor.MiddleRight);
                            NightLabel(btn.transform, "s-desc", string.IsNullOrEmpty(st.Desc) ? "" : st.Desc, 12, descCol,
                                       14f, 36f, colW - 28f, 34f, TextAnchor.UpperLeft, true);
                            var totalCost = ExpeditionEngine.EventBaseCost + st.ActionCost;
                            var costText = st.ActionCost > 0
                                ? F("explore_strategy_total_cost_extra", "本次共消耗 {0} 行动值（基础 1 + 额外 {1}）", totalCost, st.ActionCost)
                                : F("explore_strategy_total_cost", "本次共消耗 {0} 行动值（基础）", totalCost);
                            NightLabel(btn.transform, "s-cost", costText, 13, can ? NightGold : NightMuted, 14f, 72f, colW - 28f, 20f);
                            NightLabel(btn.transform, "s-boost", F("explore_strategy_bonus", "高阶材料权重 +{0}%", st.HighTierBonus), 13,
                                       can ? new Color(0.62f, 0.82f, 0.51f, 1f) : new Color(0.48f, 0.52f, 0.44f, 1f),
                                       14f, 92f, colW - 28f, 20f);
                            if (reqTalent != "")
                            {
                                if (!hasTalent)
                                    NightLabel(btn.transform, "s-lack", F("strategy_talent_require_missing", "需要 {0} 天赋（队伍中没有）", TalentCn(reqTalent)),
                                               12, NightBad, 14f, 112f, colW - 28f, 20f);
                                else if (!enoughAp)
                                    NightLabel(btn.transform, "s-lack", Tables.T("explore_strategy_lack", "行动值不足"), 12, NightBad, 14f, 112f, colW - 28f, 20f);
                                else
                                    NightLabel(btn.transform, "s-grant", F("strategy_talent_grant", "必得 {0} 次{1}材料产出", st.GrantDraws, TalentCn(reqTalent)),
                                               12, new Color(0.95f, 0.86f, 0.55f, 1f), 14f, 112f, colW - 28f, 20f);
                            }
                            else if (!enoughAp)
                                NightLabel(btn.transform, "s-lack", Tables.T("explore_strategy_lack", "行动值不足"), 12, NightBad, 14f, 112f, colW - 28f, 20f);
                        }
                    }
                }
                else
                {
                    NightLabel(_nightContent, "explore-strategy-empty", Tables.T("explore_strategy_empty", "这个事件没有可用策略"), 15, NightMuted,
                               popR.x + 26f, popR.y + 90f, popR.width - 52f, 40f);
                }
            }
            else if (resolved)
            {
                // 临时战利品区弹窗（宽约 930，位于 AVG 对话框上方）：10×6 真实格子 + 说明
                var popR = NightL("explore_loot_pop", 495f, 164f, 930f, 272f);
                var pop = UiKit.Panel(_nightContent, "explore-loot-pop-bg", new Vector2(popR.x, popR.y), new Vector2(popR.width, popR.height), "night_paper", NightPaper);
                pop.color = new Color(0.03f, 0.06f, 0.065f, 0.975f);
                pop.raycastTarget = true;
                var popOl = pop.gameObject.AddComponent<Outline>();
                popOl.effectColor = new Color(0.9f, 0.75f, 0.48f, 0.58f);
                popOl.effectDistance = new Vector2(1f, -1f);
                NightLabel(_nightContent, "explore-temp-title", Tables.T("explore_v3_loot_title", "临时战利品区"), 24, NightFg,
                           popR.x + 26f, popR.y + 18f, 160f, 32f);
                NightLabel(_nightContent, "explore-temp-sub", Tables.T("explore_v3_loot_sub", "仅当前事件 · 继续后未分配将留在野外"), 13, NightMuted,
                           popR.x + 190f, popR.y + 24f, popR.width - 216f, 24f);
                var rule = UiKit.Panel(_nightContent, "explore-loot-rule", new Vector2(popR.x + 26f, popR.y + 58f), new Vector2(popR.width - 52f, 1f), "night_card_line", new Color(0.9f, 0.75f, 0.48f));
                rule.color = new Color(0.9f, 0.75f, 0.48f, 0.45f);
                rule.raycastTarget = false;

                var tr = NightL("explore_temp", 521f, 247f, 278f, 166f);
                var tl = Tables.Layout.TryGetValue("explore_temp", out var tlRow) ? tlRow : null;
                _nightTempCols = tl != null && tl.Cols > 0 ? tl.Cols : Mathf.Max(1, Tables.GInt("expedition_temp_cols", 10));
                _nightTempMinRows = tl != null && tl.Rows > 0 ? tl.Rows : 6;
                // 格径不读表：全游戏格子区统一为 GridCell／GridGap（表里的 cell/gap 仅作表内参考与自测校验）
                _nightTempCellPx = GridCell;
                _nightTempGapPx = GridGap;
                var totalTempRows = Mathf.Max(_nightTempMinRows, ExpeditionEngine.TempRows(_state, run));
                var gridW = _nightTempCols * (_nightTempCellPx + _nightTempGapPx) - _nightTempGapPx;
                var viewH = _nightTempMinRows * (_nightTempCellPx + _nightTempGapPx) - _nightTempGapPx;
                var contentH = totalTempRows * (_nightTempCellPx + _nightTempGapPx) - _nightTempGapPx;
                _nightTempMaxScroll = Mathf.Max(0f, contentH - viewH);
                _nightTempScroll = Mathf.Clamp(_nightTempScroll, 0f, _nightTempMaxScroll);
                var view = new Rect(tr.x, tr.y, gridW, viewH);
                _nightTempViewRect = view;
                DrawNightTempGrid(view, temp, totalTempRows, contentH);

                var sideR = NightL("explore_temp_side", 825f, 247f, 574f, 166f);
                NightLabel(_nightContent, "explore-temp-lead",
                           Tables.T("explore_v3_loot_lead", "战利品按真实形状占格，从弹窗拖入下方常驻的小队背包，或 Ctrl＋单击 自动入包。"),
                           15, NightFg, sideR.x, sideR.y, sideR.width, 46f, TextAnchor.UpperLeft, true);
                var tagBg = UiKit.Panel(_nightContent, "explore-temp-tag-bg", new Vector2(sideR.x, sideR.y + 52f), new Vector2(58f, 24f), "night_card_bg", NightCard);
                tagBg.color = new Color(0.95f, 0.83f, 0.54f, 0.10f);
                tagBg.raycastTarget = false;
                var tagOl = tagBg.gameObject.AddComponent<Outline>();
                tagOl.effectColor = new Color(NightGold.r, NightGold.g, NightGold.b, 0.40f);
                tagOl.effectDistance = new Vector2(1f, -1f);
                NightLabel(tagBg.transform, "explore-temp-tag", Tables.T("explore_v3_tag_event", "本事件"), 12, NightGold, 0f, 0f, 58f, 24f, TextAnchor.MiddleCenter);
                NightLabel(_nightContent, "explore-temp-info",
                           F("explore_v3_loot_count", "临时区 {0} 件 · 本次已入包 {1} 件", temp.Count, run.NewAddedCount),
                           13, NightGold, sideR.x + 68f, sideR.y + 52f, sideR.width - 68f, 24f);
                NightLabel(_nightContent, "explore-temp-drag",
                           Tables.T("explore_v3_loot_keys", "Q / E 旋转　·　长按 0.3 秒拖动"),
                           13, NightFg, sideR.x, sideR.y + 86f, sideR.width, 22f);
                NightLabel(_nightContent, "explore-temp-rule",
                           Tables.T("explore_v3_loot_rule", "放不下会整批弹回；未分配的留在野外。"),
                           13, NightMuted, sideR.x, sideR.y + 110f, sideR.width, 22f);
                NightLabel(_nightContent, "explore-temp-rule2",
                           Tables.T("explore_v3_loot_rule2", "空白处按住拉框可多选 · 超出可见行可滚轮滚动"),
                           13, NightMuted, sideR.x, sideR.y + 134f, sideR.width, 22f);
            }

            // ---- 5) 底部常驻栏（y 900..1080，始终可见）----
            var dockR = NightL("explore_dock", 0f, 900f, 1920f, 180f);
            var dock = UiKit.Panel(_nightContent, "explore-dock-bg", new Vector2(dockR.x, dockR.y), new Vector2(dockR.width, dockR.height), "night_paper", NightPaper);
            dock.color = new Color(0.02f, 0.042f, 0.048f, 0.985f);
            dock.raycastTarget = true;
            var dockLine = UiKit.Panel(_nightContent, "explore-dock-line", new Vector2(dockR.x, dockR.y), new Vector2(dockR.width, 1f), "night_card_line", new Color(0.9f, 0.75f, 0.48f));
            dockLine.color = new Color(0.9f, 0.75f, 0.48f, 0.42f);
            dockLine.raycastTarget = false;

            // 5a) 本次小队
            var sqR = NightL("explore_dock_squad", 30f, 914f, 770f, 154f);
            NightLabel(_nightContent, "dock-squad-title", Tables.T("explore_side_title", "本次小队"), 14, NightGold, sqR.x, sqR.y, 74f, 20f);
            NightLabel(_nightContent, "dock-squad-sub",
                       F("explore_v3_squad_sub", "玩家＋{0} 名雇员 · 总战力 {1} · 攻 {2}／防 {3}／体 {4}", team.MercCount, team.Power, team.Atk, team.Def, team.Vit),
                       12, NightMuted, sqR.x + 74f, sqR.y + 2f, sqR.width - 74f, 20f);
            var members = new List<Explorer>();
            if (Tables.PlayerExplorer != null) members.Add(Tables.PlayerExplorer);
            foreach (var m in NightSquadMercs()) members.Add(m);
            var mc = Mathf.Max(1, members.Count);
            const float mGap = 8f;
            var mW = (sqR.width - (mc - 1) * mGap) / mc;
            const float mH = 126f;
            var mY = sqR.y + 26f;
            for (var i = 0; i < members.Count; i++)
            {
                var e = members[i];
                if (e == null) continue;
                var mx = sqR.x + i * (mW + mGap);
                var card = UiKit.Panel(_nightContent, "dock-member-" + e.Id, new Vector2(mx, mY), new Vector2(mW, mH), "night_card_bg", NightCard);
                card.color = e.IsPlayer == 1 ? new Color(0.11f, 0.18f, 0.165f, 0.92f) : new Color(0.095f, 0.16f, 0.15f, 0.80f);
                card.raycastTarget = false;
                if (e.IsPlayer == 1)
                {
                    var mol = card.gameObject.AddComponent<Outline>();
                    mol.effectColor = new Color(NightGold.r, NightGold.g, NightGold.b, 0.55f);
                    mol.effectDistance = new Vector2(1f, -1f);
                }
                NightLabel(card.transform, "m-name", e.Name, 16, NightFg, 10f, 6f, mW - 20f, 24f);
                NightLabel(card.transform, "m-stats",
                           F("night_party_stats", "攻 {0}／防 {1}／体 {2} · 战力 {3}", e.Atk, e.Def, e.Vit, ExpeditionEngine.PersonalPower(e)),
                           12, NightMuted, 10f, 32f, mW - 20f, 20f);
                NightLabel(card.transform, "m-bonus",
                           F("night_bonus_short", "烹 +{0}% · 炼 +{1}% · 锻 +{2}% · 全 +{3}%", e.BonusCook, e.BonusAlchemy, e.BonusForge, e.BonusAll),
                           11, NightMuted, 10f, 54f, mW - 20f, 20f);
                NightLabel(card.transform, "m-bag", BagTalentText(e), 11, NightGold, 10f, 76f, mW - 20f, 20f);
            }

            // 5b) 小队背包（真实 C×R 格：玩家 8×4 + 各成员背包加成独立累加；格径恒为 GridCell=26px，超出行数时滚动）
            var bagR = NightL("explore_dock_bag", 824f, 914f, 792f, 154f);
            NightLabel(_nightContent, "dock-bag-title", Tables.T("explore_v3_bag_title", "小队背包"), 14, NightGold, bagR.x, bagR.y, 70f, 20f);
            NightLabel(_nightContent, "dock-bag-sub",
                       F("explore_v3_bag_sub", "{0}×{1} · {2} 格 · 全队共用", bagCols, bagRows, bagCells),
                       12, NightMuted, bagR.x + 70f, bagR.y + 2f, bagR.width - 70f, 20f);
            var gridArea = NightL("explore_dock_bag_grid", 848f, 940f, 166f, 138f);
            DrawNightBagGrid(gridArea.x, gridArea.y, bagCols, bagRows, "explore-bag", NightCell, NightGap, gridArea.height);
            var bagGridW = bagCols * NightCell + (bagCols - 1) * NightGap;
            var infoX = gridArea.x + bagGridW + 18f;
            var infoW = Mathf.Max(120f, bagR.x + bagR.width - infoX);
            NightLabel(_nightContent, "dock-bag-info1", Tables.T("explore_v3_bag_info1", "全队共用一只包，不按成员分片。"), 12, NightMuted, infoX, gridArea.y - 2f, infoW, 20f);
            NightLabel(_nightContent, "dock-bag-info2", Tables.T("explore_v3_bag_info2", "Ctrl＋单击 可把临时战利品自动入包。"), 12, NightFg, infoX, gridArea.y + 22f, infoW, 20f);
            NightLabel(_nightContent, "dock-bag-occ", F("explore_v3_bag_occ", "已占 {0} 格 · 容量 {1} 格", NightBagOccupied(), bagCells), 12, NightGold, infoX, gridArea.y + 46f, infoW, 20f);
            NightLabel(_nightContent, "dock-bag-ap", F("explore_v3_bag_ap", "剩余行动值：{0} / {1}", run.ActionPoints, run.MaxActionPoints), 12, NightMuted, infoX, gridArea.y + 70f, infoW, 20f);
            if (_nightBagMaxScroll > 0f)
                NightLabel(_nightContent, "dock-bag-scroll",
                           F("explore_v3_bag_scroll", "滚轮上下查看全部 {0} 行", bagRows),
                           12, NightGold, infoX, gridArea.y + 94f, infoW, 20f);
            NightLabel(_nightContent, "dock-bag-discard",
                       Tables.T("explore_v3_bag_discard", "拖出小队背包到空白处／战利品区可丢弃"),
                       12, NightMuted, infoX, gridArea.y + (_nightBagMaxScroll > 0f ? 118f : 94f), infoW, 20f);

            // 5c) 本事件提示 + 【继续】/【返回】
            var actR = NightL("explore_dock_action", 1640f, 914f, 250f, 154f);
            NightLabel(_nightContent, "dock-act-title", Tables.T("explore_v3_event_title", "本事件"), 14, NightGold, actR.x, actR.y, actR.width, 20f);
            string dockTip;
            if (pending) dockTip = Tables.T("explore_strategy_first", "先选择应对策略");
            else if (temp.Count > 0) dockTip = Tables.T("explore_v3_tip_left", "临时区有剩余，继续将留在野外");
            else if (!run.IsLastEvent && ExpeditionEngine.ContinueEndsRun(run)) dockTip = Tables.T("explore_ap_bankrupt_tip", "行动值不足，继续将提前返回");
            else dockTip = Tables.T("explore_v3_tip_ok", "临时区已清空，可继续");
            NightStatusNow = dockTip;
            NightLabel(_nightContent, "dock-act-tip", dockTip, 13, pending || temp.Count > 0 ? NightGold : NightMuted,
                       actR.x, actR.y + 26f, actR.width, 44f, TextAnchor.UpperLeft, true);
            var mR = NightL("explore_main", 1640f, 1012f, 250f, 56f);
            var mainLabel = run.IsLastEvent
                ? Tables.T("btn_return_settle", "返回结算")
                : (ExpeditionEngine.ContinueEndsRun(run) ? Tables.T("btn_return_early", "提前返回") : Tables.T("btn_continue", "继续"));
            var mainBtn = NightBtn(_nightContent, "explore-main", mainLabel,
                                   mR, OnExploreMainClick, true, 20);
            if (pending)
            {
                mainBtn.interactable = false;
                NightTint(mainBtn, new Color(0.22f, 0.21f, 0.19f, 1f));
            }
        }

        // ---------- 原画位（事件原画 / 地点原画）：有图显示图，无图显示「原画」+ art 名 ----------

        static readonly Dictionary<string, Sprite> NightArtCache = new Dictionary<string, Sprite>();

        static Sprite NightArtSprite(string art)
        {
            if (string.IsNullOrWhiteSpace(art)) return null;
            var key = art.Trim();
            if (NightArtCache.TryGetValue(key, out var hit)) return hit;
            Sprite sp = Resources.Load<Sprite>(key);
            if (sp == null) sp = Resources.Load<Sprite>("Art/" + key);
            if (sp == null) sp = Resources.Load<Sprite>("Art/Night/" + key);
            NightArtCache[key] = sp;
            return sp;
        }


        /// <summary>SY-19 v3 整屏背景：有原画则全屏铺满（preserveAspect=false），无图则深色占位 + 占位文字。</summary>
        void NightSceneBg(string art, string placeholderTitle, string placeholderLine, Rect placeholderRect, float dim, float brightness)
        {
            var bg = UiKit.Panel(_nightContent, "night-scene-bg", Vector2.zero, UiSkin.Stage, "night_bg", NightBgFallback);
            bg.raycastTarget = false;
            var sp = NightArtSprite(art);
            if (sp != null)
            {
                bg.sprite = sp;
                bg.type = Image.Type.Simple;
                // 原画按 cover 铺满（保持比例，居中裁切），避免 3:2 图被拉成 16:9
                var iw = Mathf.Max(1f, sp.rect.width);
                var ih = Mathf.Max(1f, sp.rect.height);
                var cover = Mathf.Max(UiSkin.Stage.x / iw, UiSkin.Stage.y / ih);
                var bw = iw * cover;
                var bh = ih * cover;
                bg.rectTransform.sizeDelta = new Vector2(bw, bh);
                bg.rectTransform.anchoredPosition = new Vector2((UiSkin.Stage.x - bw) * 0.5f, -(UiSkin.Stage.y - bh) * 0.5f);
                bg.preserveAspect = true;
                bg.color = new Color(brightness, brightness, Mathf.Min(1f, brightness + 0.03f), 1f);
            }
            else
            {
                bg.color = new Color(0.045f, 0.065f, 0.075f, 1f);
            }
            var dimImg = UiKit.Panel(_nightContent, "night-scene-dim", Vector2.zero, UiSkin.Stage, "night_dim", new Color(0.02f, 0.03f, 0.035f, 1f));
            dimImg.color = new Color(0.02f, 0.03f, 0.035f, Mathf.Clamp01(dim));
            dimImg.raycastTarget = false;
            if (sp == null)
            {
                NightLabel(_nightContent, "night-scene-ph-title", placeholderTitle, 22, NightMuted,
                           placeholderRect.x, placeholderRect.y, placeholderRect.width, 34f, TextAnchor.MiddleCenter);
                var artLine = string.IsNullOrWhiteSpace(art) ? placeholderLine : art.Trim();
                NightLabel(_nightContent, "night-scene-ph-art", artLine, 14, NightMuted,
                           placeholderRect.x, placeholderRect.y + 38f, placeholderRect.width, 24f, TextAnchor.MiddleCenter);
            }
        }

        void DrawNightArtSlot(string nodeName, Rect r, string art, string title, string noneText)
        {
            var frame = UiKit.Panel(_nightContent, nodeName + "-frame", new Vector2(r.x - 3f, r.y - 3f), new Vector2(r.width + 6f, r.height + 6f),
                                    "night_card_line", new Color(0.48f, 0.39f, 0.29f));
            frame.raycastTarget = false;
            var sp = NightArtSprite(art);
            var bg = UiKit.Panel(_nightContent, nodeName + "-bg", new Vector2(r.x, r.y), new Vector2(r.width, r.height), "night_card_bg", NightCard);
            bg.raycastTarget = false;
            if (sp != null)
            {
                bg.sprite = sp;
                bg.type = Image.Type.Simple;
                bg.color = Color.white;
                bg.preserveAspect = true;
                return;
            }
            bg.color = new Color(0.08f, 0.10f, 0.10f, 1f);
            NightLabel(_nightContent, nodeName + "-title", title, 18, NightMuted, r.x, r.y + r.height * 0.5f - 28f, r.width, 30f, TextAnchor.MiddleCenter);
            var artLine = string.IsNullOrWhiteSpace(art) ? noneText : art.Trim();
            NightLabel(_nightContent, nodeName + "-art", artLine, 13, NightMuted, r.x, r.y + r.height * 0.5f + 4f, r.width, 24f, TextAnchor.MiddleCenter);
        }

        // ---------- 临时战利品格子（真实形状 + RectMask2D 滚动）----------

        void DrawNightTempGrid(Rect view, List<ItemInstance> temp, int totalRows, float contentH)
        {
            var cell = _nightTempCellPx; var gap = _nightTempGapPx; var cols = _nightTempCols;
            var scroll = _nightTempScroll;
            var tView = UiKit.Rect(_nightContent, "explore-temp-view", new Vector2(view.x, view.y), new Vector2(view.width, view.height), new Vector2(0f, 1f));
            tView.gameObject.AddComponent<RectMask2D>();
            var frame = UiKit.Panel(tView, "explore-temp-frame", new Vector2(-4f, -4f), new Vector2(view.width + 8f, contentH + 8f),
                                    "night_card_line", new Color(0.48f, 0.39f, 0.29f));
            frame.raycastTarget = false;
            var firstRow = Mathf.Max(0, Mathf.FloorToInt(scroll / (cell + gap)));
            var lastRow = Mathf.Min(totalRows - 1, Mathf.CeilToInt((scroll + view.height) / (cell + gap)));
            if (lastRow < firstRow) lastRow = firstRow;
            for (var r = firstRow; r <= lastRow; r++)
                for (var c = 0; c < cols; c++)
                {
                    var cellImg = UiKit.Panel(tView, "explore-temp-cell-" + r + "-" + c,
                                              new Vector2(c * (cell + gap), r * (cell + gap) - scroll),
                                              new Vector2(cell, cell), "slot_bg", new Color(0.17f, 0.20f, 0.17f));
                    cellImg.raycastTarget = false;
                }
            foreach (var it in temp) DrawNightTempGridItem(tView, it, view);
        }

        void DrawNightTempGridItem(Transform parent, ItemInstance it, Rect view)
        {
            if (it == null) return;
            var cell = _nightTempCellPx; var gap = _nightTempGapPx;
            // ItemShape 是 struct：没有 null 态，W/H 为 0 时退回物品实例的 W/H
            var sw = it.Shape.W > 0 ? Mathf.Max(1, it.Shape.W) : Mathf.Max(1, it.W);
            var sh = it.Shape.H > 0 ? Mathf.Max(1, it.Shape.H) : Mathf.Max(1, it.H);
            var size = new Vector2(sw * cell + (sw - 1) * gap, sh * cell + (sh - 1) * gap);
            var lx = it.Col * (cell + gap);
            var ly = it.Row * (cell + gap) - _nightTempScroll;
            if (ly + size.y < 0f || ly >= view.height) return;
            var tintKey = it.Def != null && !string.IsNullOrEmpty(it.Def.Kind) ? "item_bg_" + it.Def.Kind : "item_bg";
            var img = UiKit.Panel(parent, "explore-temp-item-" + it.Id, new Vector2(lx, ly), size, tintKey, ItemTint(it.Def));
            img.raycastTarget = false;
            var icon = UiSkin.ItemIcon(it.Def);
            if (icon != null)
            {
                img.color = new Color(1f, 1f, 1f, 0f);
                var ic = UiKit.Panel(img.transform, "icon", Vector2.zero, new Vector2(sw * cell, sh * cell), "item_fg", Color.white);
                ic.sprite = icon; ic.color = Color.white; ic.type = Image.Type.Simple; ic.preserveAspect = false;
                ic.raycastTarget = false;
            }
            else
                NightLabel(img.transform, "name", it.Name, 12, NC("item_fg", NightFg), 0f, 0f, size.x, Mathf.Min(20f, size.y), TextAnchor.MiddleCenter);
            if (_nightSelected.Contains(it.Id))
            {
                var ol = img.gameObject.AddComponent<Outline>();
                ol.effectColor = NightGold;
                ol.effectDistance = new Vector2(2f, 2f);
            }
            if (it.Shape.W > 0 && it.Shape.H > 0)
                for (var r = 0; r < it.Shape.H; r++)
                    for (var c = 0; c < it.Shape.W; c++)
                    {
                        if (it.Shape.IsSolid(c, r)) continue;
                        var hole = UiKit.Panel(img.transform, "hole", new Vector2(c * (cell + gap), r * (cell + gap)),
                                               new Vector2(cell, cell), "slot_bg", new Color(0.17f, 0.20f, 0.17f));
                        hole.raycastTarget = false;
                    }
            _nightItemRects[it.Id] = new Rect(view.x + lx, view.y + ly, Mathf.Max(size.x, cell), Mathf.Max(size.y, cell));
        }

        // ================================================================== 小队背包格（探索内嵌 / 《小队背包》共用）

        /// <summary>
        /// 小队背包格：**格径恒为传入的 cell（=GridCell 26px）**。maxViewH &gt; 0 时只在可视区（RectMask2D）内显示，
        /// 超出部分用滚轮上下滚动（_nightBagScroll），绝不按行数缩小格子；maxViewH &lt;= 0 时整包显示（《小队背包》窗口）。
        /// </summary>
        void DrawNightBagGrid(float gx, float gy, int cols, int rows, string prefix, float cell, float gap, float maxViewH = 0f)
        {
            _nightBagGridX = gx; _nightBagGridY = gy;
            _nightBagCellPx = cell; _nightBagGapPx = gap;
            _nightBagGridCols = Mathf.Max(1, cols); _nightBagGridRows = Mathf.Max(1, rows);
            _nightBagGridCells = _nightBagGridCols * _nightBagGridRows;
            var gw = _nightBagGridCols * (cell + gap) - gap;
            var gh = _nightBagGridRows * (cell + gap) - gap;
            var viewH = maxViewH > 0f ? Mathf.Min(maxViewH, gh) : gh;
            _nightBagViewH = viewH;
            _nightBagMaxScroll = Mathf.Max(0f, gh - viewH);
            _nightBagScroll = Mathf.Clamp(_nightBagScroll, 0f, _nightBagMaxScroll);
            _nightBagGridRect = new Rect(gx, gy, gw, gh);
            _nightBagViewRect = new Rect(gx, gy, gw, viewH);
            var frame = UiKit.Panel(_nightContent, prefix + "-grid-frame", new Vector2(gx - 4f, gy - 4f), new Vector2(gw + 8f, viewH + 8f), "night_card_line", new Color(0.48f, 0.39f, 0.29f));
            frame.raycastTarget = false;
            var view = UiKit.Rect(_nightContent, prefix + "-grid-view", new Vector2(gx, gy), new Vector2(gw, viewH), new Vector2(0f, 1f));
            view.gameObject.AddComponent<RectMask2D>();
            var firstRow = Mathf.Max(0, Mathf.FloorToInt(_nightBagScroll / (cell + gap)));
            var lastRow = Mathf.Min(_nightBagGridRows - 1, Mathf.CeilToInt((_nightBagScroll + viewH) / (cell + gap)));
            if (lastRow < firstRow) lastRow = firstRow;
            for (var r = firstRow; r <= lastRow; r++)
                for (var c = 0; c < _nightBagGridCols; c++)
                {
                    var cellImg = UiKit.Panel(view, prefix + "-cell-" + r + "-" + c,
                                              new Vector2(c * (cell + gap), r * (cell + gap) - _nightBagScroll),
                                              new Vector2(cell, cell), "slot_bg", new Color(0.17f, 0.20f, 0.17f));
                    cellImg.raycastTarget = false;
                }
            foreach (var it in NightSquadBagItems()) DrawNightGridItem(it, prefix, view, gx, gy, cell, gap);
        }

        void DrawNightGridItem(ItemInstance it, string prefix, Transform parent, float gx, float gy, float cp, float gap)
        {
            var w = Mathf.Max(1, it.W); var h = Mathf.Max(1, it.H);
            var localPos = new Vector2(it.Col * (cp + gap), it.Row * (cp + gap) - _nightBagScroll);
            var size = new Vector2(w * cp + (w - 1) * gap, h * cp + (h - 1) * gap);
            var tintKey = it.Def != null && !string.IsNullOrEmpty(it.Def.Kind) ? "item_bg_" + it.Def.Kind : "item_bg";
            var img = UiKit.Panel(parent, prefix + "-item-" + it.Id, localPos, size, tintKey, ItemTint(it.Def));
            img.raycastTarget = false;
            var icon = UiSkin.ItemIcon(it.Def);
            if (icon != null)
            {
                img.color = new Color(1f, 1f, 1f, 0f);
                var ic = UiKit.Panel(img.transform, "icon", Vector2.zero, new Vector2(w * cp, h * cp), "item_fg", Color.white);
                ic.sprite = icon; ic.color = Color.white; ic.type = Image.Type.Simple; ic.preserveAspect = false;
                ic.raycastTarget = false;
            }
            else
                NightLabel(img.transform, "name", it.Name, 13, NC("item_fg", NightFg), 0f, 0f, size.x, Mathf.Min(20f, size.y), TextAnchor.MiddleCenter);
            if (_nightSelected.Contains(it.Id))
            {
                var ol = img.gameObject.AddComponent<Outline>();
                ol.effectColor = NightGold;
                ol.effectDistance = new Vector2(2f, 2f);
            }
            for (var r = 0; r < it.Shape.H; r++)
                for (var c = 0; c < it.Shape.W; c++)
                {
                    if (it.Shape.IsSolid(c, r)) continue;
                    var hole = UiKit.Panel(img.transform, "hole", new Vector2(c * (cp + gap), r * (cp + gap)),
                                           new Vector2(cp, cp), "slot_bg", new Color(0.17f, 0.20f, 0.17f));
                    hole.raycastTarget = false;
                }
            // 命中矩形用画布绝对坐标（已含滚动偏移）；可视裁剪由 _nightBagViewRect 再判一次
            _nightItemRects[it.Id] = new Rect(gx + localPos.x, gy + localPos.y, Mathf.Max(size.x, cp), Mathf.Max(size.y, cp));
        }

        // ================================================================== 绘制：《探险结果》

        int NightResultAdded(ExpeditionRun run)
        {
            if (run == null) return 0;
            // 引擎按"本次 Run 生成且当前在小队背包里"计数（不含此前已在包里的物品）
            return Mathf.Max(0, run.NewAddedCount);
        }

        void DrawNightResult()
        {
            var run = _state.Run;
            if (run == null) { _nightWin = NightWindow.None; return; }
            var spot = Tables.Spot(run.SpotId);
            var spotName = spot != null ? spot.Name : "";
            NightChrome(Tables.T("result_title", "探险结果"), spotName, false, null);
            var mr = NightL("result_menu", 1736f, 120f, 130f, 48f);
            NightBtn(_nightContent, "result-menu", Tables.T("btn_menu", "菜单"), mr, OpenSystemMenu, false, NFS("font_size_base", 17));

            var pr = NightL("result_paper", 300f, 148f, 1320f, 760f);
            UiKit.Panel(_nightContent, "result-paper-bg", new Vector2(pr.x, pr.y), new Vector2(pr.width, pr.height), "night_paper", NightPaper).raycastTarget = false;

            var plr = NightL("result_place", 354f, 190f, 1212f, 34f);
            NightLabel(_nightContent, "result-place", F("result_place", "地点：{0} · 本次累计探险次数 {1} → {2}", spotName, run.CountBefore, _state.ExpeditionCount),
                       NFS("font_size_base", 17), NightPaperFg, plr.x, plr.y, plr.width, plr.height);

            var eventsDone = ExpeditionEngine.CompletedEvents(run);
            var added = NightResultAdded(run);
            var left = Mathf.Max(0, run.LeftInFieldCount);

            var boxes = new[]
            {
                (NightL("result_box1", 354f, 254f, 390f, 200f), eventsDone.ToString(), Tables.T("result_box_events", "完成事件数"), NightGold),
                (NightL("result_box2", 764f, 254f, 390f, 200f), added.ToString(), Tables.T("result_box_added", "新放入小队背包"), NightGood),
                (NightL("result_box3", 1174f, 254f, 390f, 200f), left.ToString(), Tables.T("result_box_left", "留在野外"), NightMuted),
            };
            for (var i = 0; i < boxes.Length; i++)
            {
                var (r, num, cap, col) = boxes[i];
                UiKit.Panel(_nightContent, "result-box-" + i, new Vector2(r.x, r.y), new Vector2(r.width, r.height), "night_card_bg", NightCard);
                NightLabel(_nightContent, "result-box-num-" + i, num, NFS("font_size_name", 21) * 2, col, r.x, r.y + 30f, r.width, 84f, TextAnchor.MiddleCenter);
                NightLabel(_nightContent, "result-box-cap-" + i, cap, NFS("font_size_base", 17), NightFg, r.x, r.y + 126f, r.width, 32f, TextAnchor.MiddleCenter);
            }

            var ur = NightL("result_unlock", 354f, 478f, 1212f, 150f);
            var summary = F("result_summary", "完成 {0} 个事件 · 新放入小队背包 {1} 件 · 留在野外 {2} 件", eventsDone, added, left);
            NightResultSummaryNow = summary;
            NightLabel(_nightContent, "result-summary", summary, NFS("font_size_base", 17), NightPaperFg, ur.x, ur.y, ur.width, 30f);
            var unlockLines = new List<string>();
            if (run.NewUnlockedSpotIds != null)
                foreach (var id in run.NewUnlockedSpotIds)
                {
                    var sp = Tables.Spot(id);
                    if (sp != null) unlockLines.Add(F("result_unlock_fmt", "新地点解锁：{0}", sp.Name));
                }
            NightResultUnlockNow = string.Join("\n", unlockLines.ToArray());
            for (var i = 0; i < unlockLines.Count && i < 4; i++)
                NightLabel(_nightContent, "result-unlock-" + i, unlockLines[i], NFS("font_size_base", 17), NightGold,
                           ur.x, ur.y + 34f + i * 28f, ur.width, 28f);

            var nr = NightL("result_note", 354f, 640f, 1212f, 90f);
            NightLabel(_nightContent, "result-note", Tables.T("result_note", "本次带回物品已放入小队背包，当晚可在 ④ 夜间生产取用。"),
                       NFS("font_size_base", 17), NightPaperFg, nr.x, nr.y, nr.width, 60f, TextAnchor.UpperLeft, true);
            var svr = NightL("result_save", 354f, 744f, 1212f, 40f);
            NightLabel(_nightContent, "result-save", Tables.T("result_save_tip", "F5／右上角【菜单】可保存当前状态 · Esc 与【继续】等效 · 结果页本身不恢复"),
                       NFS("font_size_small", 15), NightMuted, svr.x, svr.y, svr.width, svr.height);

            var hr = NightL("result_hint", 54f, 988f, 1530f, 58f);
            NightLabel(_nightContent, "result-hint", Tables.T("result_save_tip", "F5／右上角【菜单】可保存当前状态 · Esc 与【继续】等效 · 结果页本身不恢复"),
                       NFS("font_size_small", 15), NightMuted, hr.x, hr.y, hr.width, hr.height);
            var cr = NightL("result_continue", 1606f, 988f, 260f, 58f);
            NightBtn(_nightContent, "result-continue", Tables.T("btn_continue", "继续"), cr, NightEnterProduction, true, NFS("font_size_name", 21));
        }

        // ================================================================== 绘制：《小队背包》（容器式叠窗，店铺可见可拖）

        void DrawNightBag()
        {
            var dr = NightL("bag_dim", 0f, 0f, 1920f, 1080f);
            var dim = UiKit.Panel(_nightContent, "bag-dim", new Vector2(dr.x, dr.y), new Vector2(dr.width, dr.height), "night_dim", new Color(0.04f, 0.05f, 0.05f));
            dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, 0.55f);
            dim.raycastTarget = true;

            var pr = NightL("bag_panel", 1320f, 100f, 580f, 840f);
            UiKit.Panel(_nightContent, "bag-panel", new Vector2(pr.x, pr.y), new Vector2(pr.width, pr.height), "night_paper", NightPaper);

            var team = ExpeditionEngine.Team(_state);
            var bagRows = team.BagRows > 0 ? team.BagRows : ExpeditionEngine.SquadBagRows(_state);
            var bagCols = team.BagCols > 0 ? team.BagCols : 1;
            var bagCells = bagCols * bagRows;
            var tr = NightL("bag_title", 1344f, 112f, 440f, 36f);
            NightLabel(_nightContent, "bag-title", F("bag_title_fmt", "小队背包 · {0}×{1}（{2} 格）", bagCols, bagRows, bagCells),
                       NFS("font_size_name", 21), NightPaperFg, tr.x, tr.y, tr.width, tr.height);
            var cr = NightL("bag_close", 1840f, 112f, 44f, 36f);
            NightBtn(_nightContent, "bag-close", Tables.T("panel_close", "×"), cr, NightCloseBag, false, 18);

            var gr = NightL("bag_grid", 1344f, 170f, 166f, 200f);
            DrawNightBagGrid(gr.x, gr.y, bagCols, bagRows, "bag-win", NightCell, NightGap);

            // 说明区（可滚动、纯文字；按格裁剪）
            var ir = NightL("bag_info", 1344f, 420f, 532f, 436f);
            ir.y = Mathf.Max(ir.y, _nightBagGridRect.yMax + 14f);
            var backR = NightL("bag_back", 1680f, 884f, 196f, 44f);
            ir.height = Mathf.Max(60f, backR.y - 8f - ir.y);
            _nightBagInfoRect = ir;
            var view = UiKit.Rect(_nightContent, "bag-info-view", new Vector2(ir.x, ir.y), new Vector2(ir.width, ir.height), new Vector2(0f, 1f));
            view.gameObject.AddComponent<RectMask2D>();

            var over = NightBagOverflowCount(bagCols, bagRows);
            var bagItems = NightSquadBagItems();
            float y = 0f;
            var heading = F("bag_heading", "{0}×{1} · 全队共用 · 已占 {2} 格", bagCols, bagRows, NightBagOccupied());
            NightLabel(view, "bag-heading", heading, NFS("font_size_base", 17), NightFg, 0f, y, ir.width, 26f); y += 30f;
            var formula = F("bag_formula", "容量 = 玩家基础 8×4 + 各成员背包加成独立累加（合计 {0}×{1}）", bagCols, bagRows);
            NightLabel(view, "bag-formula", formula, 14, NightMuted, 0f, y, ir.width, 46f, TextAnchor.UpperLeft, true); y += 48f;
            if (over > 0)
            {
                var warn = F("bag_warn_shrink", "容量缩小：已有 {0} 件物品超出当前 {1}×{2}（{3} 格）。它们不丢失、不自动移动／落位、不清理，只能取出；当前不能继续放入。", over, bagCols, bagRows, bagCells);
                NightLabel(view, "bag-warn", warn, 14, NightBad, 0f, y, ir.width, 62f, TextAnchor.UpperLeft, true); y += 66f;
            }
            NightLabel(view, "bag-shop-tip", Tables.T("bag_shop_tip",
                       "可把物品拖到店铺的主物品栏／展示柜／容器，也可把店铺物品拖入（小队背包全收，拒收储藏类容器）；不提供 Ctrl／Alt／丢弃／垃圾桶。"),
                       13, NightMuted, 0f, y, ir.width, 48f, TextAnchor.UpperLeft, true); y += 52f;
            NightLabel(view, "bag-list-title", F("bag_list_title", "包内物品（{0} 件）", bagItems.Count), 15, NightFg, 0f, y, ir.width, 24f); y += 28f;
            if (bagItems.Count == 0)
            {
                NightLabel(view, "bag-list-empty", Tables.T("bag_list_empty", "小队背包目前为空。探险中的战利品拖入后会出现在这里。"),
                           13, NightMuted, 0f, y, ir.width, 44f, TextAnchor.UpperLeft, true); y += 48f;
            }
            else
            {
                foreach (var it in bagItems)
                {
                    var overIt = it.Col < 0 || it.Row < 0 || it.Col + it.W > bagCols || it.Row + it.H > bagRows;
                    var rowText = overIt
                        ? F("bag_list_row_over", "{0} · {1}×{2}（占 {3} 格） · 超出容量 · 原位 第 {4} 行第 {5} 列", it.Name, it.W, it.H, Mathf.Max(0, it.W) * Mathf.Max(0, it.H), it.Row + 1, it.Col + 1)
                        : F("bag_list_row", "{0} · {1}×{2}（占 {3} 格） · 第 {4} 行第 {5} 列", it.Name, it.W, it.H, Mathf.Max(0, it.W) * Mathf.Max(0, it.H), it.Row + 1, it.Col + 1);
                    NightLabel(view, "bag-row-" + it.Id, rowText, 13, overIt ? NightBad : NightFg, 0f, y, ir.width, 24f);
                    y += 26f;
                }
            }
            _nightBagInfoMaxScroll = Mathf.Max(0f, y - ir.height);
            _nightBagInfoScroll = Mathf.Clamp(_nightBagInfoScroll, 0f, _nightBagInfoMaxScroll);
            view.anchoredPosition = new Vector2(ir.x, -ir.y + _nightBagInfoScroll);

            NightBtn(_nightContent, "bag-back", Tables.T("btn_back", "返回"), backR, NightCloseBag, false, NFS("font_size_base", 17));
        }

        // ================================================================== 确认弹窗

        void DrawNightConfirm()
        {
            if (_nightConfirm == NightConfirmKind.None) return;
            var blocker = UiKit.Panel(_nightContent, "night-confirm-blocker", Vector2.zero, UiSkin.Stage, "night_dim", new Color(0f, 0f, 0f));
            blocker.color = new Color(0f, 0f, 0f, 0.45f);
            blocker.raycastTarget = true;

            var r = NightL("night_confirm", 660f, 410f, 600f, 260f);
            UiKit.Panel(_nightContent, "night-confirm-panel", new Vector2(r.x, r.y), new Vector2(r.width, r.height),
                        "panel_bg", NightPanelBg, "panel_bg_sprite");
            string text; string okLabel; var danger = false;
            if (_nightConfirm == NightConfirmKind.Fire)
            {
                var name = "";
                if (_state.HiredExplorers != null)
                    foreach (var h in _state.HiredExplorers)
                        if (h != null && h.ExplorerId == _nightPendingFireId && Tables.Explorers.TryGetValue(h.ExplorerId, out var e) && e != null) { name = e.Name; break; }
                if (string.IsNullOrEmpty(name) && Tables.Explorers.TryGetValue(_nightPendingFireId, out var e2) && e2 != null) name = e2.Name;
                text = F("squad_fire_confirm", "解雇{0}？已付的雇佣费不退还。", name);
                okLabel = Tables.T("night_confirm_ok_fire", "解雇");
                danger = true;
            }
            else
            {
                var n = NightTempItems().Count;
                text = F("explore_confirm_left", "临时区还有 {0} 件未分配，继续将留在野外。", n);
                okLabel = _state.Run != null && _state.Run.IsLastEvent ? Tables.T("btn_return", "返回") : Tables.T("btn_continue", "继续");
            }
            NightConfirmTextNow = text;
            var tr = NightL("night_confirm_text", 690f, 452f, 540f, 90f);
            NightLabel(_nightContent, "night-confirm-text", text, NFS("font_size_base", 17), Ink(), tr.x, tr.y, tr.width, tr.height, TextAnchor.MiddleCenter, true);

            var okR = NightL("night_confirm_ok", 760f, 580f, 180f, 54f);
            var ok = NightBtn(_nightContent, "night-confirm-ok", okLabel, okR, ConfirmNightOk, !danger, NFS("font_size_base", 17));
            if (danger) NightTint(ok, NC("btn_close_bg", new Color(0.61f, 0.29f, 0.26f)));
            var ccR = NightL("night_confirm_cancel", 980f, 580f, 180f, 54f);
            NightBtn(_nightContent, "night-confirm-cancel", Tables.T("night_confirm_cancel", "取消"), ccR, CancelNightConfirm, false, NFS("font_size_base", 17));
        }

        void CancelNightConfirm()
        {
            if (_nightConfirm == NightConfirmKind.None) return;
            _nightConfirm = NightConfirmKind.None;
            _nightPendingFireId = 0;
            ClearNightDragOnly();
            RefreshNight();
        }

        void ConfirmNightOk()
        {
            if (_nightConfirm == NightConfirmKind.Fire)
            {
                var id = _nightPendingFireId;
                _nightConfirm = NightConfirmKind.None;
                _nightPendingFireId = 0;
                if (id != 0) ExpeditionEngine.Fire(_state, id);
                if (_map != null) ExpeditionEngine.SyncSquadBagSize(_state, _map);
                ValidateNightSelection();
                Refresh();
                return;
            }
            if (_nightConfirm == NightConfirmKind.TempLeft)
            {
                _nightConfirm = NightConfirmKind.None;
                NightAdvanceExplore();
            }
        }

        // ================================================================== 探险推进

        void OnExploreMainClick()
        {
            if (_nightWin != NightWindow.Explore || _state.Run == null) return;
            // SY-19 v2：未选策略前【继续】/【返回】不推进，只提示
            if (_state.Run.PendingStrategy)
            {
                ShowToast(Tables.T("explore_strategy_first", "先选择应对策略"));
                return;
            }
            if (NightTempItems().Count > 0)
            {
                _nightConfirm = NightConfirmKind.TempLeft;
                RefreshNight();
                return;
            }
            NightAdvanceExplore();
        }

        /// <summary>临时区未分配确认后（或临时区为空时）：推进到下一事件 / 结束并打开结果。</summary>
        void NightAdvanceExplore()
        {
            var run = _state.Run;
            if (run == null) return;
            if (run.PendingStrategy) return;                 // 未选策略绝不推进
            var last = run.IsLastEvent;
            ExpeditionEngine.NextEvent(_state, run);
            _nightConfirm = NightConfirmKind.None;
            _nightTempScroll = 0f;
            _nightSelected.Clear();
            ClearNightInteraction();
            if (last || run.IsFinished)
            {
                _nightWin = NightWindow.Result;
                Debug.Log("[探险进行中] 最后一个事件结束 → 打开《探险结果》");
            }
            else
            {
                Debug.Log("[探险进行中] 进入下一事件：" + (run.EventIndex + 1) + "／" + run.EventCount);
            }
            Refresh();
        }

        /// <summary>策略按钮点击：扣行动值 → 生成本事件战利品（引擎 ChooseStrategy）→ 显示反馈与战利品格子。</summary>
        void OnStrategyClick(int strategyId)
        {
            if (_nightWin != NightWindow.Explore) return;
            var run = _state.Run;
            if (run == null || run.IsFinished || !run.PendingStrategy) return;
            var ev = run.CurrentEvent;
            ExpeditionStrategy st = null;
            if (ev != null)
                foreach (var x in Tables.StrategiesForKind(ev.Kind))
                    if (x != null && x.Id == strategyId) { st = x; break; }
            if (st == null) return;
            if (run.ActionPoints < st.ActionCost)
            {
                ShowToast(Tables.T("explore_strategy_lack_toast", "行动值不足，选不了这个策略"));
                return;
            }
            if (!ExpeditionEngine.ChooseStrategy(_state, run, strategyId)) return;
            _nightTempScroll = 0f;
            ClearNightInteraction();
            Debug.Log("[探险进行中] 选择策略：" + st.Name + "（行动值 -" + st.ActionCost + "，剩余 " + run.ActionPoints + "／" + run.MaxActionPoints + "）");
            Refresh();
        }

        // ================================================================== 输入分发（CounterInput 在夜间模式整块调用）

        public void NightTick(Vector2 screen)
        {
            if (_state == null || _atTitle) return;

            // ---- F5：探险中/拖动/确认弹窗不响应；其余走 PressF5（CanQuickSaveNow 再判） ----
            if (Input.GetKeyDown(KeyCode.F5))
            {
                if (!NightBlocksSave && !_nightPressing) PressF5();
                return;
            }
            // ---- Esc：确认弹窗取消 / 结果=继续 / 夜间·小队·背包=关闭 / 探险=吞掉 ----
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                NightEscape();
                return;
            }
            // 确认弹窗为模态：点按只交给弹窗按钮，不触发下层
            if (_nightConfirm != NightConfirmKind.None) return;
            if (_nightWin == NightWindow.None) return;

            var c = RootPointOf(screen);

            // ---- 滚轮：列表滚动 ----
            var wheel = Input.mouseScrollDelta.y;
            if (_nightDrag == null && _nightPressed == null && Mathf.Abs(wheel) > 0.01f) NightScroll(c, wheel);

            // ---- 右键：取消选中 ----
            if (Input.GetMouseButtonDown(1))
            {
                if (_nightDrag == null && _nightSelected.Count > 0)
                {
                    _nightSelected.Clear();
                    RefreshNight();
                }
                return;
            }

            // ---- 未拖动时 Q/E：旋转选中的格子物品（探索内嵌小队背包 / 小队背包窗口） ----
            if (_nightDrag == null && _nightPressed == null && !_nightMarquee
                && (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E))
                && _nightSelected.Count > 0 && (_nightWin == NightWindow.Explore || _nightWin == NightWindow.Bag))
            {
                foreach (var id in _nightSelected)
                {
                    var m = NightFindItem(id);
                    if (m != null && m.Zone == Zone.SquadBag) Rotate(m);
                }
                Refresh();
                return;
            }

            // ---- 拖动中 ----
            if (_nightDrag != null)
            {
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E)) NightRotateDragged();
                if (Input.GetMouseButton(0)) NightMoveGhost(c);
                if (Input.GetMouseButtonUp(0)) NightDrop(screen, c);
                return;
            }

            // ---- 按下中（长按 0.3 秒或移动 > 6px 进入拖动） ----
            if (_nightPressing && _nightPressed != null)
            {
                var moved = (c - _nightPressCanvas).magnitude > 6f;
                if (Input.GetMouseButton(0) && (moved || Time.unscaledTime - _nightPressAt >= NightLongPress))
                {
                    var p = _nightPressed;
                    _nightPressing = false;
                    _nightPressed = null;
                    NightBeginDrag(p);
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    var p = _nightPressed;
                    _nightPressing = false;
                    _nightPressed = null;
                    NightItemClick(p);
                }
                return;
            }

            // ---- 框选进行中 ----
            if (_nightMarquee)
            {
                if (Input.GetMouseButton(0)) NightShowMarquee(c);
                else if (Input.GetMouseButtonUp(0)) NightFinishMarquee(c);
                return;
            }

            // ---- 左键按下 ----
            if (Input.GetMouseButtonDown(0)) NightMouseDown(screen, c);
        }

        void ClearNightDragOnly()
        {
            _nightPressed = null; _nightPressing = false;
            _nightDrag = null;
            _nightDragIds.Clear(); _nightDragOffset.Clear(); _nightDragOrigShape.Clear(); _nightDragOrigRotated.Clear();
            _nightMarquee = false;
            if (_nightDragLayer != null) NightClearChildren(_nightDragLayer);
            _nightGhostRoot = null; _nightMarqueeRt = null;
        }

        void ClearNightInteraction()
        {
            ClearNightDragOnly();
            _nightSelected.Clear();
            _nightTempScroll = _nightHiredScroll = _nightBagInfoScroll = _nightBagScroll = 0f;
            _nightShopPressRect = new Rect(0f, 0f, 0f, 0f);
        }

        // ---------- 注意：NightClearChildren 会 SetActive(false) + Destroy；拖动层只清一次 ----------

        void NightScroll(Vector2 c, float wheel)
        {
            if (_nightWin == NightWindow.Explore)
            {
                if (_nightTempViewRect.Contains(c) && _nightTempMaxScroll > 0f)
                {
                    _nightTempScroll = Mathf.Clamp(_nightTempScroll - wheel * 60f, 0f, _nightTempMaxScroll);
                    RefreshNight();
                }
                else if (_nightBagViewRect.Contains(c) && _nightBagMaxScroll > 0f)
                {
                    _nightBagScroll = Mathf.Clamp(_nightBagScroll - wheel * 60f, 0f, _nightBagMaxScroll);
                    RefreshNight();
                }
            }
            else if (_nightWin == NightWindow.Squad)
            {
                if (_nightHiredViewRect.Contains(c) && _nightHiredMaxScroll > 0f)
                {
                    _nightHiredScroll = Mathf.Clamp(_nightHiredScroll - wheel * 60f, 0f, _nightHiredMaxScroll);
                    RefreshNight();
                }
            }
            else if (_nightWin == NightWindow.Bag)
            {
                if (_nightBagInfoRect.Contains(c) && _nightBagInfoMaxScroll > 0f)
                {
                    _nightBagInfoScroll = Mathf.Clamp(_nightBagInfoScroll - wheel * 60f, 0f, _nightBagInfoMaxScroll);
                    RefreshNight();
                }
            }
        }

        /// <summary>自测用：按画布坐标（左上原点）模拟滚轮，wheel &gt; 0 向上滚。</summary>
        public void NightScrollAt(Vector2 canvasPoint, float wheel) => NightScroll(canvasPoint, wheel);

        bool NightOverButton(Vector2 c)
        {
            if (_nightWin == NightWindow.Night)
            {
                var listR = NightL("night_loc_list", 56f, 154f, 390f, 530f);
                if (listR.Contains(c)) return true;
                if (NightL("night_close", 1840f, 24f, 48f, 44f).Contains(c)) return true;
                if (NightL("night_btn_squad", _state.ExploredTonight != 0 ? 1270f : 1472f, 990f, 190f, 58f).Contains(c)) return true;
                if (_state.ExploredTonight != 0 && NightL("night_btn_bag", 1472f, 990f, 190f, 58f).Contains(c)) return true;
                if (NightL("night_main", 1674f, 990f, 190f, 58f).Contains(c)) return true;
                return false;
            }
            if (_nightWin == NightWindow.Squad)
            {
                if (_nightHiredViewRect.Contains(c)) return true;
                if (NightL("squad_cand", 54f, 700f, 1812f, 292f).Contains(c)) return true;
                if (NightL("squad_back", 1646f, 1006f, 220f, 56f).Contains(c)) return true;
                if (NightL("night_close", 1840f, 24f, 48f, 44f).Contains(c)) return true;
                return false;
            }
            if (_nightWin == NightWindow.Explore)
                return NightL("explore_main", 1640f, 1012f, 250f, 56f).Contains(c)
                       || NightL("explore_dialog", 230f, 740f, 1460f, 134f).Contains(c)
                       || (_state.Run != null && _state.Run.PendingStrategy
                           && NightL("explore_choice_pop", 580f, 238f, 760f, 404f).Contains(c))
                       || (_state.Run != null && !_state.Run.PendingStrategy
                           && NightL("explore_loot_pop", 495f, 164f, 930f, 272f).Contains(c));
            if (_nightWin == NightWindow.Result)
                return NightL("result_continue", 1606f, 988f, 260f, 58f).Contains(c)
                       || NightL("result_menu", 1736f, 120f, 130f, 48f).Contains(c);
            if (_nightWin == NightWindow.Bag)
                return NightL("bag_close", 1840f, 112f, 44f, 36f).Contains(c)
                       || NightL("bag_back", 1680f, 884f, 196f, 44f).Contains(c);
            return false;
        }

        ItemInstance NightFindItem(int id)
        {
            foreach (var it in _state.Items) if (it.Id == id) return it;
            return null;
        }

        Rect NightViewRect(RectTransform rt)
        {
            if (rt == null) return new Rect(0f, 0f, 0f, 0f);
            var tl = RootTopLeftOf(WorldTopLeftOf(rt));
            return new Rect(tl.x, tl.y, rt.sizeDelta.x, rt.sizeDelta.y);
        }

        Rect NightRectOf(ItemInstance it)
        {
            if (_nightItemRects.TryGetValue(it.Id, out var r)) return r;
            if (_itemViews.TryGetValue(it.Id, out var rt) && rt != null) return NightViewRect(rt);
            return new Rect(_nightPressCanvas.x, _nightPressCanvas.y, 28f, 28f);
        }

        ItemInstance NightItemAt(Vector2 c, Vector2 screen)
        {
            if (_nightWin != NightWindow.Explore && _nightWin != NightWindow.Bag) return null;
            foreach (var kv in _nightItemRects)
            {
                if (!kv.Value.Contains(c)) continue;
                var it = NightFindItem(kv.Key);
                if (it == null) continue;
                if (it.Zone == Zone.ExpeditionTemp)
                {
                    if (!_nightTempViewRect.Contains(c)) continue;
                    if (_nightWin == NightWindow.Explore && _state.Run != null && _state.Run.PendingStrategy) continue;   // 未选策略不能拖
                }
                // 探索窗底部的小队背包是带滚动的裁剪可视区：被滚出可视区的行不能点中
                if (it.Zone == Zone.SquadBag && _nightWin == NightWindow.Explore && !_nightBagViewRect.Contains(c)) continue;
                if (it.Zone != Zone.ExpeditionTemp && it.Zone != Zone.SquadBag) continue;
                return it;
            }
            if (_nightWin == NightWindow.Bag)
            {
                var panelR = NightL("bag_panel", 1320f, 100f, 580f, 840f);
                if (!panelR.Contains(c))
                {
                    var hit = ItemAt(screen);
                    if (hit != null && hit.Zone != Zone.SquadBag && hit.Zone != Zone.ExpeditionTemp) return hit;
                }
            }
            return null;
        }

        void NightMouseDown(Vector2 screen, Vector2 c)
        {
            if (_nightWin != NightWindow.Explore && _nightWin != NightWindow.Bag) return;
            var pendingStrategy = _nightWin == NightWindow.Explore && _state.Run != null && _state.Run.PendingStrategy;
            var hit = NightItemAt(c, screen);
            if (hit != null)
            {
                // SY-19 v2：Ctrl＋点击临时战利品 → 按真实形状 first-fit 自动放进小队背包（不触发店铺 Ctrl 分派）
                var ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                if (ctrl && _nightWin == NightWindow.Explore && hit.Zone == Zone.ExpeditionTemp)
                {
                    _nightPressed = null; _nightPressing = false;
                    NightCtrlMoveTempToBag(hit);
                    return;
                }
                _nightPressed = hit;
                _nightPressing = true;
                _nightPressCanvas = c;
                _nightPressAt = Time.unscaledTime;
                if (hit.Zone != Zone.ExpeditionTemp && hit.Zone != Zone.SquadBag)
                    _nightShopPressRect = NightRectOf(hit);
                return;
            }
            // 空白处：可拉框的区域起框选；点一下清空选中
            var canBox = _nightWin == NightWindow.Explore
                ? ((!pendingStrategy && _nightTempViewRect.Contains(c)) || _nightBagViewRect.Contains(c))
                : _nightBagViewRect.Contains(c);
            if (canBox)
            {
                if (_nightWin == NightWindow.Explore && !pendingStrategy && _nightTempViewRect.Contains(c)) _nightMarqueeZone = Zone.ExpeditionTemp;
                else _nightMarqueeZone = Zone.SquadBag;
                _nightMarquee = true;
                _nightMarqueeStart = c;
                var had = _nightSelected.Count > 0;
                _nightSelected.Clear();
                if (had) RefreshNight();          // 空白空格里没有 uGUI 按钮，重画安全
                return;
            }
            if (_nightSelected.Count > 0 && !NightOverButton(c))
            {
                _nightSelected.Clear();
                RefreshNight();
            }
            else if (_nightSelected.Count > 0)
            {
                _nightSelected.Clear();
            }
        }

        void NightItemClick(ItemInstance it)
        {
            if (it == null) return;
            if (_nightWin == NightWindow.Bag && it.Zone != Zone.ExpeditionTemp && it.Zone != Zone.SquadBag)
            {
                // 背包窗口里单击店铺容器＝开关它的容器窗口（拖出到容器 / 从容器拖入都靠它）
                if (ItemRules.IsContainer(it.Def)) ToggleContainer(it);
                return;
            }
            if (it.Zone != Zone.ExpeditionTemp && it.Zone != Zone.SquadBag) return;
            if (_nightWin != NightWindow.Explore && _nightWin != NightWindow.Bag) return;
            if (_nightWin == NightWindow.Explore && _state.Run != null && _state.Run.PendingStrategy && it.Zone == Zone.ExpeditionTemp) return;
            _nightSelected.Clear();
            _nightSelected.Add(it.Id);
            RefreshNight();
        }

        /// <summary>Ctrl＋点击临时区战利品：按真实形状 first-fit 放进小队背包；拒收/放不下弹回并提示。</summary>
        void NightCtrlMoveTempToBag(ItemInstance it)
        {
            if (it == null || it.Zone != Zone.ExpeditionTemp) return;
            var run = _state.Run;
            if (run == null || run.PendingStrategy || !run.EventResolved) return;
            if (!ExpeditionEngine.SquadBagAccepts(it))
            {
                ShowToast(Tables.T("night_toast_bag_reject", "小队背包不收储藏类容器"));
                return;
            }
            var cols = _nightBagGridCols; var rows = _nightBagGridRows;
            var sw = it.Shape.W > 0 ? it.Shape.W : it.W;
            var sh = it.Shape.H > 0 ? it.Shape.H : it.H;
            var ignore = new List<int> { it.Id };
            var found = false; var bc = 0; var br = 0;
            for (var r = 0; r < rows && !found; r++)
                for (var c = 0; c < cols; c++)
                {
                    if (c + sw > cols || r + sh > rows) continue;
                    if (_map == null || !_map.CanPlaceIgnoring(Zone.SquadBag, c, r, it, ignore, 0)) continue;
                    bc = c; br = r; found = true; break;
                }
            if (!found)
            {
                string msg;
                if (NightBagOverflowCount(cols, rows) > 0) msg = Tables.T("night_toast_bag_shrink", "小队背包容量不足");
                else if (sw > cols || sh > rows) msg = Tables.T("night_toast_shape_fail", "形状放不下");
                else msg = Tables.T("night_toast_no_space", "没有连片空格");
                ShowToast(msg);
                return;
            }
            it.Zone = Zone.SquadBag;
            it.Col = bc; it.Row = br;
            it.Parent = 0;
            it.Origin = null;
            _nightSelected.Remove(it.Id);
            ShowToast(Tables.T("night_toast_put_bag", "放进了小队背包"));
            Refresh();
        }

        void NightBeginDrag(ItemInstance anchor)
        {
            if (anchor == null) return;
            _nightDrag = anchor;
            _nightDragIds.Clear(); _nightDragOffset.Clear(); _nightDragOrigShape.Clear(); _nightDragOrigRotated.Clear();
            var anchorRect = NightRectOf(anchor);
            _nightGrabOffset = _nightPressCanvas - new Vector2(anchorRect.x, anchorRect.y);
            _nightGrabOffset.x = Mathf.Clamp(_nightGrabOffset.x, 0f, Mathf.Max(1f, anchorRect.width - 2f));
            _nightGrabOffset.y = Mathf.Clamp(_nightGrabOffset.y, 0f, Mathf.Max(1f, anchorRect.height - 2f));

            var members = new List<ItemInstance>();
            var groupable = anchor.Zone == Zone.ExpeditionTemp || anchor.Zone == Zone.SquadBag;
            if (groupable && _nightSelected.Count > 1 && _nightSelected.Contains(anchor.Id))
            {
                foreach (var id in _nightSelected)
                {
                    var m = NightFindItem(id);
                    if (m == null || m.Zone != anchor.Zone) continue;
                    members.Add(m);
                }
            }
            if (!members.Contains(anchor)) { members.Clear(); members.Add(anchor); }
            members.Remove(anchor); members.Insert(0, anchor);
            foreach (var m in members)
            {
                _nightDragIds.Add(m.Id);
                _nightDragOffset[m.Id] = new Vector2Int(m.Col - anchor.Col, m.Row - anchor.Row);
                _nightDragOrigShape[m.Id] = m.Shape;
                _nightDragOrigRotated[m.Id] = m.Rotated;
            }
            NightBuildGhost();
            NightMoveGhost(_nightPressCanvas);
        }

        void NightRotateDragged()
        {
            foreach (var id in _nightDragIds)
            {
                var m = NightFindItem(id);
                if (m != null) Rotate(m);
            }
            NightBuildGhost();
        }

        void NightBuildGhost()
        {
            NightClearChildren(_nightDragLayer);
            if (_nightDrag == null) return;
            var stage = UiSkin.Stage;
            _nightGhostRoot = UiKit.Rect(_nightDragLayer, "night-ghost", Vector2.zero, stage, new Vector2(0f, 1f));
            var anchor = _nightDrag;
            var idx = 0;
            foreach (var id in _nightDragIds)
            {
                var m = NightFindItem(id);
                if (m == null) continue;
                var ghostCell = m.Zone == Zone.ExpeditionTemp ? _nightTempCellPx : _nightBagCellPx;
                var ghostGap = m.Zone == Zone.ExpeditionTemp ? _nightTempGapPx : _nightBagGapPx;
                float dx, dy;
                if (anchor.Zone == Zone.SquadBag && m.Zone == Zone.SquadBag)
                { dx = (m.Col - anchor.Col) * (ghostCell + ghostGap); dy = (m.Row - anchor.Row) * (ghostCell + ghostGap); }
                else if (idx == 0) { dx = dy = 0f; }
                else { dx = dy = idx * 16f; }
                var w = Mathf.Max(1, m.W); var h = Mathf.Max(1, m.H);
                var size = new Vector2(w * ghostCell + (w - 1) * ghostGap, h * ghostCell + (h - 1) * ghostGap);
                var tintKey = m.Def != null && !string.IsNullOrEmpty(m.Def.Kind) ? "item_bg_" + m.Def.Kind : "item_bg";
                var img = UiKit.Panel(_nightGhostRoot, "ghost-" + m.Id, new Vector2(dx, dy), size, tintKey, ItemTint(m.Def));
                img.raycastTarget = false;
                var col = img.color; col.a = 0.8f; img.color = col;
                NightLabel(img.transform, "name", m.Name, 13, NC("item_fg", NightFg), 0f, 0f, size.x, Mathf.Min(20f, size.y), TextAnchor.MiddleCenter);
                idx++;
            }
        }

        void NightMoveGhost(Vector2 c)
        {
            if (_nightGhostRoot == null) return;
            var tl = c - _nightGrabOffset;
            _nightGhostRoot.anchoredPosition = new Vector2(tl.x, -tl.y);
        }

        void NightShowMarquee(Vector2 c)
        {
            var r = NightNormRect(_nightMarqueeStart, c);
            if (_nightMarqueeRt == null)
            {
                var img = UiKit.Panel(_nightDragLayer, "night-marquee", new Vector2(r.x, r.y), new Vector2(r.width, r.height), "marquee_ok", new Color(0.95f, 0.77f, 0.24f));
                img.color = new Color(img.color.r, img.color.g, img.color.b, 0.25f);
                img.raycastTarget = false;
                _nightMarqueeRt = img.rectTransform;
            }
            _nightMarqueeRt.anchoredPosition = new Vector2(r.x, -r.y);
            _nightMarqueeRt.sizeDelta = new Vector2(r.width, r.height);
        }

        void NightFinishMarquee(Vector2 c)
        {
            var r = NightNormRect(_nightMarqueeStart, c);
            _nightSelected.Clear();
            if (r.width > 3f || r.height > 3f)
            {
                foreach (var kv in _nightItemRects)
                {
                    var it = NightFindItem(kv.Key);
                    if (it == null || it.Zone != _nightMarqueeZone) continue;
                    if (_nightMarqueeZone == Zone.ExpeditionTemp && !_nightTempViewRect.Overlaps(kv.Value)) continue;
                    if (_nightMarqueeZone == Zone.SquadBag && _nightWin == NightWindow.Explore && !_nightBagViewRect.Overlaps(kv.Value)) continue;
                    if (kv.Value.Overlaps(r)) _nightSelected.Add(it.Id);
                }
            }
            _nightMarquee = false;
            if (_nightDragLayer != null) NightClearChildren(_nightDragLayer);
            _nightMarqueeRt = null;
            RefreshNight();
        }

        // ---------- 放手 ----------

        void NightDrop(Vector2 screen, Vector2 c)
        {
            var anchor = _nightDrag;
            var members = new List<ItemInstance>();
            foreach (var id in _nightDragIds)
            {
                var m = NightFindItem(id);
                if (m != null) members.Add(m);
            }
            if (anchor == null || members.Count == 0) { NightEndDrag(false); return; }
            anchor = members[0];
            var placed = false;
            if (_nightWin == NightWindow.Explore)
            {
                // 2026-12-21：小队背包里的东西可随时拖出丢弃——拖到空白区域／战利品区域等任何非背包可视区都算丢弃
                if (anchor.Zone == Zone.SquadBag && !_nightBagViewRect.Contains(c))
                    placed = NightDiscardBagItems(members) > 0;
                else
                    placed = NightDropIntoBag(members, anchor, c, false);
            }
            else if (_nightWin == NightWindow.Bag) placed = NightDropBagWindow(screen, c, members, anchor);
            if (placed)
            {
                _nightSelected.Clear();
                NightEndDrag(true);
            }
            else NightEndDrag(false);
        }

        /// <summary>丢弃小队背包内的物品（含其容器内后代）：从状态中永久移除并提示；返回移除件数。</summary>
        int NightDiscardBagItems(List<ItemInstance> members)
        {
            var doomed = new HashSet<int>();
            foreach (var m in members) if (m != null) doomed.Add(m.Id);
            if (doomed.Count == 0) return 0;
            var changed = true;
            while (changed)
            {
                changed = false;
                foreach (var it in _state.Items)
                    if (it != null && it.Zone == Zone.Bag && doomed.Contains(it.Parent) && doomed.Add(it.Id)) changed = true;
            }
            var n = 0;
            foreach (var it in _state.Items) if (it != null && doomed.Contains(it.Id)) n++;
            _state.Items.RemoveAll(i => i != null && doomed.Contains(i.Id));
            _nightSelected.Clear();
            if (n > 0) ShowToast(F("night_toast_discard", "已丢弃 {0} 件物品", n));
            return n;
        }

        void NightEndDrag(bool placed)
        {
            if (!placed)
            {
                foreach (var kv in _nightDragOrigShape)
                {
                    var m = NightFindItem(kv.Key);
                    if (m == null) continue;
                    m.Shape = kv.Value; m.W = kv.Value.W; m.H = kv.Value.H;
                    if (_nightDragOrigRotated.TryGetValue(kv.Key, out var rot)) m.Rotated = rot;
                }
            }
            _nightDrag = null; _nightDragIds.Clear(); _nightDragOffset.Clear(); _nightDragOrigShape.Clear(); _nightDragOrigRotated.Clear();
            _nightPressed = null; _nightPressing = false;
            if (_nightDragLayer != null) NightClearChildren(_nightDragLayer);
            _nightGhostRoot = null;
            if (placed) Refresh(); else RefreshNight();
        }

        /// <summary>拖进小队背包格（探索内嵌 / 背包窗口共用）：成员全过收容 + 整批放得下，否则整批弹回。</summary>
        bool NightDropIntoBag(List<ItemInstance> members, ItemInstance anchor, Vector2 c, bool fromBagWindow)
        {
            var anchor2 = anchor ?? members[0];
            var anchorIndex = members.IndexOf(anchor2);
            if (anchorIndex < 0) anchorIndex = 0;

            // 1) 收容：storage 类一律拒收（小队背包写死）
            foreach (var m in members)
                if (!ExpeditionEngine.SquadBagAccepts(m))
                {
                    ShowToast(Tables.T("night_toast_bag_reject", "小队背包不收储藏类容器"));
                    return false;
                }

            var cols = _nightBagGridCols; var rows = _nightBagGridRows;
            var ignore = new List<int>();
            foreach (var m in members) ignore.Add(m.Id);
            var plan = NightPlanBag(members, anchor2, anchorIndex, c, cols, rows, ignore, out var reason);
            if (plan == null)
            {
                ShowToast(string.IsNullOrEmpty(reason) ? Tables.T("night_toast_no_space", "没有连片空格") : reason);
                return false;
            }
            foreach (var kv in plan)
            {
                var m = kv.Key;
                m.Zone = Zone.SquadBag;
                m.Col = kv.Value.x; m.Row = kv.Value.y;
                m.Parent = 0;
            }
            ShowToast(Tables.T("night_toast_put_bag", "放进了小队背包"));
            return true;
        }

        /// <summary>给整组在小队背包格里找落点；返回 null＝整批放不下。</summary>
        Dictionary<ItemInstance, Vector2Int> NightPlanBag(List<ItemInstance> members, ItemInstance anchor, int anchorIndex,
                                                          Vector2 c, int cols, int rows, List<int> ignore, out string reason)
        {
            reason = "";
            if (anchor.W > cols || anchor.H > rows || cols <= 0 || rows <= 0)
            {
                reason = Tables.T("night_toast_shape_fail", "形状放不下");
                return null;
            }
            // 只能落在当前可视区内；纵向坐标加上滚动偏移再换算行号（可视区外/滚出视野的行不算）
            var inGrid = _nightBagViewRect.Contains(c);
            var wantC = inGrid ? Mathf.Clamp(Mathf.FloorToInt((c.x - _nightBagGridX) / (_nightBagCellPx + _nightBagGapPx)), 0, Mathf.Max(0, cols - 1)) : 0;
            var wantR = inGrid ? Mathf.Clamp(Mathf.FloorToInt((c.y - _nightBagGridY + _nightBagScroll) / (_nightBagCellPx + _nightBagGapPx)), 0, Mathf.Max(0, rows - 1)) : 0;
            if (!inGrid)
            {
                reason = Tables.T("night_toast_region", "这里放不下这个东西");
                return null;
            }

            // 组内是否按"袋内相对位置"整组移动（成员原先都在小队背包里）
            var allFromBag = true;
            foreach (var m in members) if (m.Zone != Zone.SquadBag) { allFromBag = false; break; }

            // 在 (ac,ar) 处试排：anchor 落 (ac,ar)，其余按相对偏移（袋内）或依次找最近空位（临时区卡片）
            Dictionary<ItemInstance, Vector2Int> TryAt(int ac, int ar, bool scanRest)
            {
                var placed = new List<(ItemInstance it, int c, int r)>();
                // 先放 anchor
                if (!NightBagCellOk(anchor, ac, ar, ignore, placed, cols, rows)) return null;
                placed.Add((anchor, ac, ar));
                var rest = new List<ItemInstance>();
                for (var i = 0; i < members.Count; i++) if (i != anchorIndex) rest.Add(members[i]);
                if (allFromBag)
                {
                    rest.Sort((a, b) => Mathf.Abs(a.W * a.H).CompareTo(Mathf.Abs(b.W * b.H)));
                    foreach (var m in rest)
                    {
                        var off = _nightDragOffset.TryGetValue(m.Id, out var o) ? o : Vector2Int.zero;
                        var tc = ac + (off.x - (_nightDragOffset.TryGetValue(anchor.Id, out var ao) ? ao.x : 0));
                        var tr = ar + (off.y - (_nightDragOffset.TryGetValue(anchor.Id, out var ao2) ? ao2.y : 0));
                        if (!NightBagCellOk(m, tc, tr, ignore, placed, cols, rows)) return null;
                        placed.Add((m, tc, tr));
                    }
                }
                else
                {
                    foreach (var m in rest)
                    {
                        if (!NightFindBagSpot(m, ac, ar, ignore, placed, cols, rows, out var tc, out var tr)) return null;
                        placed.Add((m, tc, tr));
                    }
                }
                var dict = new Dictionary<ItemInstance, Vector2Int>();
                foreach (var p in placed) dict[p.it] = new Vector2Int(p.c, p.r);
                return dict;
            }

            // 先试落点本身；不行就按离落点距离扫全部锚点
            var direct = TryAt(wantC, wantR, false);
            if (direct != null) return direct;
            Dictionary<ItemInstance, Vector2Int> best = null; var bestD = int.MaxValue;
            for (var r = 0; r + anchor.H <= rows; r++)
                for (var cc = 0; cc + anchor.W <= cols; cc++)
                {
                    var d = (cc - wantC) * (cc - wantC) + (r - wantR) * (r - wantR);
                    if (d >= bestD) continue;
                    var p = TryAt(cc, r, true);
                    if (p == null) continue;
                    best = p; bestD = d;
                }
            if (best != null) return best;

            // 失败原因：单件本身在空包里都放不下 → 形状放不下；否则没有连片空格
            var shapeFail = false;
            foreach (var m in members)
                if (m.W > cols || m.H > rows) shapeFail = true;
            reason = shapeFail ? Tables.T("night_toast_shape_fail", "形状放不下")
                               : (NightBagOverflowCount(cols, rows) > 0 ? Tables.T("night_toast_bag_shrink", "小队背包容量不足")
                                                                         : Tables.T("night_toast_no_space", "没有连片空格"));
            return null;
        }

        bool NightBagCellOk(ItemInstance m, int c, int r, List<int> ignore, List<(ItemInstance it, int c, int r)> placed, int cols, int rows)
        {
            if (c < 0 || r < 0 || c + m.W > cols || r + m.H > rows) return false;
            if (_map == null) return false;
            if (!_map.CanPlaceIgnoring(Zone.SquadBag, c, r, m, ignore, 0)) return false;
            foreach (var p in placed)
                if (m.Shape.Hits(p.it.Shape, p.c - c, p.r - r)) return false;
            return true;
        }

        bool NightFindBagSpot(ItemInstance m, int ac, int ar, List<int> ignore, List<(ItemInstance it, int c, int r)> placed,
                              int cols, int rows, out int bc, out int br)
        {
            bc = br = -1;
            var best = int.MaxValue;
            for (var r = 0; r + m.H <= rows; r++)
                for (var c = 0; c + m.W <= cols; c++)
                {
                    var d = (c - ac) * (c - ac) + (r - ar) * (r - ar);
                    if (d >= best) continue;
                    if (!NightBagCellOk(m, c, r, ignore, placed, cols, rows)) continue;
                    best = d; bc = c; br = r;
                }
            return bc >= 0;
        }

        /// <summary>《小队背包》窗口里的放手：落在格内→整批进包；否则→拖出到店铺合法区域。</summary>
        bool NightDropBagWindow(Vector2 screen, Vector2 c, List<ItemInstance> members, ItemInstance anchor)
        {
            var panelR = NightL("bag_panel", 1320f, 100f, 580f, 840f);
            var gridR = _nightBagViewRect;
            if (gridR.Contains(c) || (panelR.Contains(c) && !_nightTempViewRect.Contains(c) && c.x <= gridR.x + gridR.width + 80f))
            {
                // 从店铺拖入 / 袋内重排
                var shopItem = false;
                foreach (var m in members) if (m.Zone != Zone.SquadBag && m.Zone != Zone.ExpeditionTemp) { shopItem = true; break; }
                if (shopItem)
                {
                    // 店铺物品：只允许拖入小队背包（先检查来源区）
                    foreach (var m in members)
                    {
                        if (m.Zone != Zone.Floor && m.Zone != Zone.Display && m.Zone != Zone.Bag && m.Zone != Zone.Machine)
                        {
                            ShowToast(Tables.T("night_toast_region", "这里放不下这个东西"));
                            return false;
                        }
                    }
                }
                if (NightDropIntoBag(members, anchor, c, true)) return true;
                return false;
            }

            // 落在店铺区域：只能把小队背包里的物品拖出
            foreach (var m in members)
                if (m.Zone != Zone.SquadBag)
                {
                    ShowToast(Tables.T("night_toast_region", "这里放不下这个东西"));
                    return false;
                }
            if (!TargetAt(screen, out var to, out var pid))
            {
                // 拖到空白区域：小队背包物品直接丢弃
                return NightDiscardBagItems(members) > 0;
            }
            if (to != Zone.Floor && to != Zone.Display && to != Zone.Bag)
            {
                ShowToast(Tables.T("night_toast_region", "这里放不下这个东西"));
                return false;
            }
            var ignore = new List<int>();
            foreach (var m in members) ignore.Add(m.Id);
            foreach (var m in members)
            {
                if (!_map.Allowed(m, to, pid))
                {
                    ShowToast(_map.LastReason ?? Tables.T("night_toast_region", "这里放不下这个东西"));
                    return false;
                }
            }
            if (pid != 0 && to == Zone.Bag) EnsureBoxSizeForNight(pid);

            // 目标格
            int col, row;
            var okCell = to == Zone.Bag ? CellAtBox(pid, screen, out col, out row) : CellAt(to, screen, out col, out row);
            if (!okCell)
            {
                var found = to == Zone.Bag
                    ? FindBoxSpotForNight(pid, anchor, ignore, out col, out row)
                    : _map.FindSpot(to, 0, 0, anchor.W, anchor.H, anchor, out col, out row);
                if (!found) col = row = 0;
            }

            // 整组按相对偏移；先试落点，再扫锚点
            var plan = NightPlanZone(to, pid, members, anchor, col, row, ignore);
            if (plan == null)
            {
                var anyCell = false;
                var bestD = int.MaxValue;
                var (gc, gr) = to == Zone.Bag ? _map.BoxSize(pid) : _map.Size(to);
                for (var r = 0; r < gr; r++)
                    for (var cc = 0; cc < gc; cc++)
                    {
                        var d = (cc - col) * (cc - col) + (r - row) * (r - row);
                        if (d >= bestD) continue;
                        var p = NightPlanZone(to, pid, members, anchor, cc, r, ignore);
                        if (p == null) continue;
                        plan = p; bestD = d;
                    }
                if (plan != null) anyCell = true;
                if (!anyCell)
                {
                    var shapeFail = false;
                    foreach (var m in members) if (m.W > gc || m.H > gr) shapeFail = true;
                    ShowToast(shapeFail ? Tables.T("night_toast_shape_fail", "形状放不下")
                                        : to == Zone.Bag ? Tables.T("toast_container_full", "这件容器已经放满了")
                                                         : Tables.T("night_toast_no_space", "没有连片空格"));
                    return false;
                }
            }
            foreach (var kv in plan)
            {
                var m = kv.Key;
                m.Zone = to;
                m.Col = kv.Value.x; m.Row = kv.Value.y;
                m.Parent = to == Zone.Bag ? pid : 0;
                m.Origin = null;
            }
            ShowToast(to == Zone.Floor ? Tables.T("night_toast_to_floor", "放进了主物品栏")
                      : to == Zone.Display ? Tables.T("night_toast_to_display", "放进了展示柜")
                      : Tables.T("night_toast_to_container", "放进了容器"));
            return true;
        }

        Dictionary<ItemInstance, Vector2Int> NightPlanZone(Zone to, int pid, List<ItemInstance> members, ItemInstance anchor,
                                                           int ac, int ar, List<int> ignore)
        {
            var anchorOff = _nightDragOffset.TryGetValue(anchor.Id, out var ao) ? ao : Vector2Int.zero;
            var plan = new Dictionary<ItemInstance, Vector2Int>();
            var placed = new List<(ItemInstance it, int c, int r)>();
            foreach (var m in members)
            {
                var off = _nightDragOffset.TryGetValue(m.Id, out var o) ? o : Vector2Int.zero;
                var tc = ac + (off.x - anchorOff.x);
                var tr = ar + (off.y - anchorOff.y);
                if (!_map.CanPlaceIgnoring(to, tc, tr, m, ignore, pid)) return null;
                foreach (var p in placed)
                    if (m.Shape.Hits(p.it.Shape, p.c - tc, p.r - tr)) return null;
                placed.Add((m, tc, tr));
                plan[m] = new Vector2Int(tc, tr);
            }
            return plan;
        }

        void EnsureBoxSizeForNight(int parentId)
        {
            var box = _state.Items.Find(x => x.Id == parentId);
            if (box == null || box.Def == null) return;
            Tables.ParseSize(box.Def.InnerGrid, out var c, out var r);
            if (c > 0 && r > 0) _map.SetBoxSize(parentId, c, r);
        }

        bool FindBoxSpotForNight(int parentId, ItemInstance it, List<int> ignore, out int col, out int row)
        {
            var (cols, rows) = _map.BoxSize(parentId);
            col = row = -1;
            if (cols <= 0 || rows <= 0) return false;
            for (var r = 0; r + it.H <= rows; r++)
                for (var c = 0; c + it.W <= cols; c++)
                {
                    if (!_map.CanPlaceIgnoring(Zone.Bag, c, r, it, ignore, parentId)) continue;
                    col = c; row = r; return true;
                }
            return false;
        }
    }
}
