using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Data;

namespace Game.UI
{
    /// <summary>
    /// **18 篇（第五版）存档系统的界面与流程**：标题画面、存档槽列表、系统菜单、确认弹窗、
    /// 本局结束画面的【读档】【退出】，以及固定 F5／自动保存／新游戏／载入。
    /// 状态读写与校验在 <see cref="SaveSystem"/>；截图只取主界面（不含系统级覆盖层）。
    /// </summary>
    public partial class CounterScreen
    {
        public enum SlotsMode { None, New, Load, Save }
        public enum SlotsOrigin { None, Title, Menu, GameOver }
        public enum ConfirmKind { None, NewOverwrite, SaveOverwrite, Load, BackTitle, Quit }

        class SlotRowView
        {
            public int Slot;
            public RectTransform Rt;
            public CanvasGroup Group;
            public Image Bg;
            public Button Btn;
            public Image Shot;
            public RectTransform ShotRt;
            public Text NoShot;
            public Text Label, Current, Day, Cash, Time;
        }

        bool _atTitle = true;
        int _currentSlot;
        RectTransform _titleRoot, _sysMenuRt, _slotsRt, _confirmRt, _slotsPanelRt, _professionRt;
        Text _titleNameText, _sysMenuTitleText, _menuSlotText, _slotsTitleText, _confirmText;
        Text _confirmOkLabel, _confirmCancelLabel;
        Button _titleContinueBtn, _titleNewBtn, _titleLoadBtn, _titleQuitBtn;
        Button _menuRetBtn, _menuSaveBtn, _menuLoadBtn, _menuBackBtn, _menuQuitBtn;
        Button _confirmOkBtn, _confirmCancelBtn;
        readonly List<SlotRowView> _slotRowViews = new List<SlotRowView>();
        SaveSlotInfo[] _slotInfos = new SaveSlotInfo[SaveSystem.SlotCount + 1];
        readonly List<UnityEngine.Object> _slotSprites = new List<UnityEngine.Object>();
        bool _slotsOpen;
        SlotsMode _slotsMode = SlotsMode.None;
        SlotsOrigin _slotsOrigin = SlotsOrigin.None;
        bool _sysMenuOpen;
        bool _confirmOpen;
        ConfirmKind _confirmKind = ConfirmKind.None;
        int _confirmSlot;
        bool _professionOpen;
        int _pendingNewSlot;

        // ------------------------------------------------------------------ 建界面

        void BuildSaveUi()
        {
            var stage = UiSkin.Stage;
            var mr = LayoutOr("hud_menu_btn", 1798f, 24f, 100f, 46f);
            if (mr.w > 0f && mr.h > 0f)
                UiKit.Btn(_root, "hud-menu", Tables.T("hud_menu", "菜单"), 20,
                          new Vector2(mr.x, mr.y), new Vector2(mr.w, mr.h), OnHudMenuClick,
                          "btn_bg", new Color(0.42f, 0.28f, 0.20f));
            BuildTitleScreen(stage);
            BuildSysMenuScreen(stage);
            BuildSlotsScreen(stage);
            BuildConfirmScreen(stage);
            BuildProfessionScreen(stage);
            BuildSettleButtons();
            if (_toastRt != null) _toastRt.SetAsLastSibling();
            RefreshTitleButtons();
            RefreshSaveUi();
        }

        void BuildTitleScreen(Vector2 stage)
        {
            _titleRoot = UiKit.Rect(_root, "title-screen", Vector2.zero, stage, new Vector2(0f, 1f));
            // 2027-01-02：开始游戏＝整幅商业街像素背景（AI 绘制），左侧压一块木框纸板菜单板
            var bg = UiKit.Panel(_titleRoot, "title-wall", Vector2.zero, stage, "menu_bg", new Color(0.13f, 0.11f, 0.10f, 1f), "title_bg_sprite");
            if (bg.sprite != null) { bg.type = Image.Type.Simple; bg.preserveAspect = false; bg.color = Color.white; }
            bg.raycastTarget = true;

            var pr = LayoutOr("title_panel", 620f, 140f, 680f, 800f);
            var panel = UiKit.Panel(_titleRoot, "title-panel", new Vector2(pr.x, pr.y), new Vector2(pr.w, pr.h),
                                    "card_bg", new Color(0.91f, 0.86f, 0.76f, 1f), "ui_panel_light_sprite");
            var nr = LayoutOr("title_name", 620f, 212f, 680f, 72f);
            _titleNameText = null;
            // 2027-01-02：GPT-image 游戏 LOGO（透明底）优先；缺图时退回文字标题
            var logo = UiKit.Panel(_titleRoot, "title-logo", new Vector2(nr.x, nr.y), new Vector2(nr.w, nr.h),
                                   "card_bg", Color.clear, "title_logo_sprite");
            if (logo.sprite != null)
            {
                logo.type = Image.Type.Simple;
                logo.preserveAspect = true;
                logo.color = Color.white;
                logo.raycastTarget = false;
            }
            else
            {
                logo.gameObject.SetActive(false);
                _titleNameText = UiKit.Label(_titleRoot, "title-name", Tables.T("title_name", "新月巷魔法屋"),
                                             UiSkin.ThemePx("font_size_title", 15) + 34,
                                             UiSkin.ThemeColor("ui_ink", new Color(0.18f, 0.13f, 0.09f)),
                                             new Vector2(nr.x, nr.y), new Vector2(nr.w, nr.h), TextAnchor.MiddleCenter);
                _titleNameText.fontStyle = FontStyle.Bold;
            }
            var er = LayoutOr("title_name_en", 180f, 382f, 500f, 24f);
            var titleEn = UiKit.Label(_titleRoot, "title-name-en", Tables.T("title_name_en", "CRESCENT LANE MAGIC SHOP"),
                                      14, UiSkin.ThemeColor("ui_ink_soft", new Color(0.36f, 0.25f, 0.16f)),
                                      new Vector2(er.x, er.y), new Vector2(er.w, er.h), TextAnchor.MiddleCenter);
            titleEn.fontStyle = FontStyle.Bold;

            _titleContinueBtn = MakeTitleButton("title-continue", "title_btn_continue", "title_continue", "继续游戏", OnTitleContinue);
            _titleNewBtn = MakeTitleButton("title-new", "title_btn_new", "title_new", "新游戏", OnTitleNew);
            _titleLoadBtn = MakeTitleButton("title-load", "title_btn_load", "title_load", "载入游戏", OnTitleLoad);
            _titleQuitBtn = MakeTitleButton("title-quit", "title_btn_quit", "title_quit", "退出游戏", OnTitleQuit);
            _titleRoot.gameObject.SetActive(_atTitle);
        }

        Button MakeTitleButton(string name, string layoutKey, string textKey, string fallback, Action onClick)
        {
            var row = LayoutOr(layoutKey, 750f, 390f, 420f, 64f);
            return UiKit.Btn(_titleRoot, name, Tables.T(textKey, fallback), 26,
                             new Vector2(row.x, row.y), new Vector2(row.w, row.h), onClick,
                             "btn_bg", new Color(0.42f, 0.28f, 0.20f));
        }

        void BuildSysMenuScreen(Vector2 stage)
        {
            _sysMenuRt = UiKit.Rect(_root, "sys-menu", Vector2.zero, stage, new Vector2(0f, 1f));
            var dim = UiKit.Panel(_sysMenuRt, "dim", Vector2.zero, stage, "save_dim", new Color(0f, 0f, 0f, 0.58f));
            dim.raycastTarget = true;
            var pr = LayoutOr("sys_menu_panel", 680f, 200f, 560f, 660f);
            var panel = UiKit.Panel(_sysMenuRt, "sys-menu-panel", new Vector2(pr.x, pr.y), new Vector2(pr.w, pr.h),
                                    "card_bg", new Color(0.91f, 0.86f, 0.76f, 1f), "ui_panel_light_sprite").transform;
            _sysMenuTitleText = UiKit.Label(panel, "heading", Tables.T("menu_title", "菜单"), 30,
                                            UiSkin.ThemeColor("ui_ink", new Color(0.18f, 0.13f, 0.09f)), new Vector2(0f, 24f),
                                            new Vector2(pr.w, 40f), TextAnchor.MiddleCenter);
            _sysMenuTitleText.fontStyle = FontStyle.Bold;
            var sr = LayoutOr("sys_menu_slot", pr.x, pr.y + 78f, pr.w, 32f);
            _menuSlotText = UiKit.Label(panel, "menu-slot", "", 19, UiSkin.ThemeColor("ui_ink_soft", new Color(0.36f, 0.25f, 0.16f)),
                                        new Vector2(sr.x - pr.x, sr.y - pr.y), new Vector2(sr.w, sr.h), TextAnchor.MiddleCenter);

            _menuRetBtn = MakeMenuButton(panel, pr, "menu-return", "sys_menu_btn_return", "menu_return", "返回游戏", CloseSystemMenu);
            _menuSaveBtn = MakeMenuButton(panel, pr, "menu-save", "sys_menu_btn_save", "menu_save", "保存游戏", OnMenuSave);
            _menuLoadBtn = MakeMenuButton(panel, pr, "menu-load", "sys_menu_btn_load", "menu_load", "载入游戏", OnMenuLoad);
            _menuBackBtn = MakeMenuButton(panel, pr, "menu-back-title", "sys_menu_btn_title", "menu_back_title", "返回标题", OnMenuBackTitle);
            _menuQuitBtn = MakeMenuButton(panel, pr, "menu-quit", "sys_menu_btn_quit", "menu_quit", "退出游戏", OnMenuQuit);
            UiKit.Btn(panel, "menu-close", Tables.T("panel_close", "✕"), 20,
                      new Vector2(pr.w - 54f, 10f), new Vector2(40f, 36f), CloseSystemMenu,
                      "mode_bar_bg", new Color(0.35f, 0.30f, 0.26f));
            _sysMenuRt.gameObject.SetActive(false);
        }

        Button MakeMenuButton(Transform panel, (float x, float y, float w, float h) pr, string name,
                              string layoutKey, string textKey, string fallback, Action onClick)
        {
            var row = LayoutOr(layoutKey, 760f, 332f, 400f, 56f);
            return UiKit.Btn(panel, name, Tables.T(textKey, fallback), 22,
                             new Vector2(row.x - pr.x, row.y - pr.y), new Vector2(row.w, row.h), onClick,
                             "btn_bg", new Color(0.42f, 0.28f, 0.20f));
        }

        void BuildSlotsScreen(Vector2 stage)
        {
            _slotsRt = UiKit.Rect(_root, "slots", Vector2.zero, stage, new Vector2(0f, 1f));
            var dim = UiKit.Panel(_slotsRt, "dim", Vector2.zero, stage, "save_dim", new Color(0f, 0f, 0f, 0.58f));
            dim.raycastTarget = true;
            var pr = LayoutOr("slots_panel", 370f, 58f, 1180f, 964f);
            var panelImg = UiKit.Panel(_slotsRt, "slots-panel", new Vector2(pr.x, pr.y), new Vector2(pr.w, pr.h),
                                       "menu_bg", new Color(0.20f, 0.17f, 0.14f, 1f), "ui_panel_dark_sprite");
            _slotsPanelRt = panelImg.rectTransform;
            var panel = panelImg.transform;

            var tr = LayoutOr("slots_title", 370f, 82f, 1180f, 40f);
            _slotsTitleText = UiKit.Label(panel, "slots-title", "", 30, new Color(0.96f, 0.92f, 0.84f),
                                          new Vector2(tr.x - pr.x, tr.y - pr.y), new Vector2(tr.w, tr.h), TextAnchor.MiddleCenter);
            _slotsTitleText.fontStyle = FontStyle.Bold;

            UiKit.Btn(panel, "slots-close", Tables.T("panel_close", "✕"), 20,
                      new Vector2(pr.w - 54f, 12f), new Vector2(40f, 36f), OnSlotsClose,
                      "mode_bar_bg", new Color(0.55f, 0.23f, 0.18f));

            var rr = LayoutOr("slots_row", 400f, 146f, 552f, 152f);
            var sr = LayoutOr("slots_shot", 408f, 150f, 256f, 144f);
            var rowW = rr.w;
            var rowH = rr.h;
            var shotW = sr.w;
            var shotH = sr.h;
            var left0 = 30f;
            var top0 = 88f;
            var colGap = 16f;
            var rowGap = 10f;
            for (var n = 1; n <= SaveSystem.SlotCount; n++)
            {
                var col = n <= 5 ? 0 : 1;
                var idx = (n - 1) % 5;
                var lx = left0 + col * (rowW + colGap);
                var ly = top0 + idx * (rowH + rowGap);
                var rowRt = UiKit.Rect(panel, "slot-row-" + n, new Vector2(lx, ly), new Vector2(rowW, rowH), new Vector2(0f, 1f));
                var group = rowRt.gameObject.AddComponent<CanvasGroup>();
                var bg = UiKit.Panel(rowRt, "bg", Vector2.zero, new Vector2(rowW, rowH), "slot_bg", new Color(0.95f, 0.89f, 0.72f, 0.08f));
                bg.raycastTarget = true;
                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var slotNo = n;
                btn.onClick.AddListener(() => OnSlotClicked(slotNo));

                var shot = UiKit.Panel(rowRt, "shot", new Vector2(8f, (rowH - shotH) * 0.5f), new Vector2(shotW, shotH),
                                       "mode_bar_bg", new Color(1f, 1f, 1f, 0.06f));
                shot.raycastTarget = false;
                var noShot = UiKit.Label(rowRt, "no-shot", "", 17, new Color(0.78f, 0.74f, 0.66f),
                                         new Vector2(8f, (rowH - shotH) * 0.5f), new Vector2(shotW, shotH), TextAnchor.MiddleCenter);

                var infoX = 8f + shotW + 12f;
                var infoW = rowW - infoX - 8f;
                var label = UiKit.Label(rowRt, "label", "", 18, new Color(0.85f, 0.73f, 0.55f),
                                        new Vector2(infoX, 6f), new Vector2(infoW - 60f, 26f));
                label.fontStyle = FontStyle.Bold;
                var current = UiKit.Label(rowRt, "current", "", 15, new Color(1f, 0.89f, 0.69f),
                                          new Vector2(infoX + infoW - 58f, 7f), new Vector2(56f, 24f), TextAnchor.MiddleRight);
                var day = UiKit.Label(rowRt, "day", "", 25, new Color(1f, 0.95f, 0.85f),
                                      new Vector2(infoX, 34f), new Vector2(infoW, 32f));
                day.fontStyle = FontStyle.Bold;
                var cash = UiKit.Label(rowRt, "cash", "", 17, new Color(0.91f, 0.84f, 0.67f),
                                       new Vector2(infoX, 68f), new Vector2(infoW, 24f));
                var time = UiKit.Label(rowRt, "time", "", 15, new Color(0.85f, 0.79f, 0.68f),
                                       new Vector2(infoX, 96f), new Vector2(infoW, 22f));

                _slotRowViews.Add(new SlotRowView
                {
                    Slot = n, Rt = rowRt, Group = group, Bg = bg, Btn = btn,
                    Shot = shot, ShotRt = shot.rectTransform, NoShot = noShot,
                    Label = label, Current = current, Day = day, Cash = cash, Time = time,
                });
            }
            _slotsRt.gameObject.SetActive(false);
        }

        void BuildConfirmScreen(Vector2 stage)
        {
            _confirmRt = UiKit.Rect(_root, "confirm", Vector2.zero, stage, new Vector2(0f, 1f));
            var dim = UiKit.Panel(_confirmRt, "dim", Vector2.zero, stage, "save_dim", new Color(0f, 0f, 0f, 0.58f));
            dim.raycastTarget = true;
            var pr = LayoutOr("confirm_panel", 660f, 410f, 600f, 260f);
            var panel = UiKit.Panel(_confirmRt, "confirm-panel", new Vector2(pr.x, pr.y), new Vector2(pr.w, pr.h),
                                    "card_bg", new Color(0.91f, 0.86f, 0.76f, 1f), "ui_panel_light_sprite").transform;
            _confirmText = UiKit.Label(panel, "confirm-text", "", 22, UiSkin.ThemeColor("ui_ink", new Color(0.18f, 0.13f, 0.09f)),
                                       new Vector2(40f, 50f), new Vector2(pr.w - 80f, 96f), TextAnchor.MiddleCenter);
            var okr = LayoutOr("confirm_btn_ok", 760f, 580f, 180f, 54f);
            var car = LayoutOr("confirm_btn_cancel", 980f, 580f, 180f, 54f);
            _confirmOkBtn = UiKit.Btn(panel, "confirm-ok", "", 20,
                                      new Vector2(okr.x - pr.x, okr.y - pr.y), new Vector2(okr.w, okr.h), OnConfirmOk,
                                      "btn_bg", new Color(0.42f, 0.28f, 0.20f));
            _confirmCancelBtn = UiKit.Btn(panel, "confirm-cancel", "", 20,
                                          new Vector2(car.x - pr.x, car.y - pr.y), new Vector2(car.w, car.h), OnConfirmCancel,
                                          "mode_bar_bg", new Color(0.30f, 0.27f, 0.23f));
            _confirmOkLabel = _confirmOkBtn.GetComponentInChildren<Text>();
            _confirmCancelLabel = _confirmCancelBtn.GetComponentInChildren<Text>();
            _confirmRt.gameObject.SetActive(false);
        }

        void BuildProfessionScreen(Vector2 stage)
        {
            _professionRt = UiKit.Rect(_root, "profession", Vector2.zero, stage, new Vector2(0f, 1f));
            var dim = UiKit.Panel(_professionRt, "dim", Vector2.zero, stage, "save_dim", new Color(0f, 0f, 0f, 0.58f));
            dim.raycastTarget = true;
            var pr = LayoutOr("profession_panel", 360f, 140f, 1200f, 800f);
            var panel = UiKit.Panel(_professionRt, "profession-panel", new Vector2(pr.x, pr.y), new Vector2(pr.w, pr.h),
                                    "card_bg", new Color(0.91f, 0.86f, 0.76f, 1f), "ui_panel_light_sprite").transform;
            var tr = LayoutOr("profession_title", 360f, 172f, 1200f, 50f);
            var title = UiKit.Label(panel, "profession-title", Tables.T("profession_title", "选择职业"), 32,
                                    UiSkin.ThemeColor("ui_ink", new Color(0.18f, 0.13f, 0.09f)), new Vector2(tr.x - pr.x, tr.y - pr.y),
                                    new Vector2(tr.w, tr.h), TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            var sr = LayoutOr("profession_sub", 360f, 224f, 1200f, 40f);
            UiKit.Label(panel, "profession-sub", Tables.T("profession_sub", "职业只决定开局物品；选择后立即开始新游戏"), 19,
                        UiSkin.ThemeColor("ui_ink_soft", new Color(0.36f, 0.25f, 0.16f)), new Vector2(sr.x - pr.x, sr.y - pr.y),
                        new Vector2(sr.w, sr.h), TextAnchor.MiddleCenter);
            var profs = Tables.SortedProfessions();
            for (var i = 0; i < profs.Count && i < 3; i++)
            {
                var prof = profs[i];
                var kr = LayoutOr("profession_card_" + (i + 1), 420f + i * 370f, 300f, 340f, 420f);
                var btn = UiKit.Btn(panel, "profession-card-" + prof.Id, ProfessionCardText(prof), 18,
                                    new Vector2(kr.x - pr.x, kr.y - pr.y), new Vector2(kr.w, kr.h),
                                    () => OnProfessionPicked(prof.Id), "btn_bg", new Color(0.42f, 0.28f, 0.20f));
                var cardText = btn.GetComponentInChildren<Text>();
                if (cardText != null)
                {
                    cardText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    cardText.verticalOverflow = VerticalWrapMode.Truncate;
                    cardText.color = new Color(0.96f, 0.92f, 0.84f);
                }
            }
            var br = LayoutOr("profession_back", 420f, 790f, 200f, 54f);
            UiKit.Btn(panel, "profession-back", Tables.T("profession_back", "返回"), 20,
                      new Vector2(br.x - pr.x, br.y - pr.y), new Vector2(br.w, br.h), OnProfessionBack,
                      "mode_bar_bg", new Color(0.30f, 0.27f, 0.23f));
            _professionRt.gameObject.SetActive(false);
        }

        string ProfessionCardText(Profession prof)
        {
            var craft = Tables.Craft(prof.CraftId);
            var machine = Tables.Item(prof.StartMachineId);
            var book = Tables.Item(prof.StartBookId);
            var recipeName = FirstRecipeName(prof);
            var parts = new List<string>();
            foreach (var (itemId, count) in DemoState.ParseItemCounts(prof.StartItems))
            {
                var def = Tables.Item(itemId);
                parts.Add((def != null ? def.Name : itemId.ToString()) + (count > 1 ? "×" + count : ""));
            }
            return prof.Name + "\n" + (craft != null ? craft.Name : "生产线") + "\n"
                   + (machine != null ? machine.Name : "机械") + " · " + (book != null ? book.Name : "配方书") + "\n"
                   + "可制作：" + recipeName + "\n材料：" + string.Join("、", parts);
        }

        string FirstRecipeName(Profession prof)
        {
            var craft = Tables.Craft(prof.CraftId);
            var rule = craft != null ? craft.RuleTable : "";
            int outputId = 0;
            if (rule == "cook") { var r = Tables.Cook(prof.FirstRecipeId); if (r != null) outputId = r.OutputItemId; }
            else if (rule == "alchemy") { var r = Tables.Alchemy(prof.FirstRecipeId); if (r != null) outputId = r.OutputItemId; }
            else if (rule == "forge") { var r = Tables.Forge(prof.FirstRecipeId); if (r != null) outputId = r.OutputItemId; }
            var outDef = Tables.Item(outputId);
            return outDef != null ? outDef.Name : "—";
        }

        void BuildSettleButtons()
        {
            if (_settle == null) return;
            const float panelX = 360f, panelY = 330f;
            var lr = LayoutOr("settle_btn_load", 1128f, 670f, 190f, 52f);
            var qr = LayoutOr("settle_btn_quit", 1338f, 670f, 190f, 52f);
            UiKit.Btn(_settle, "settle-load", Tables.T("settle_load", "读档"), 20,
                      new Vector2(lr.x - panelX, lr.y - panelY), new Vector2(lr.w, lr.h), OnSettleLoad,
                      "btn_bg", new Color(0.30f, 0.25f, 0.20f))
                .gameObject.name = "settle-load";
            UiKit.Btn(_settle, "settle-quit", Tables.T("settle_quit", "退出"), 20,
                      new Vector2(qr.x - panelX, qr.y - panelY), new Vector2(qr.w, qr.h), OnSettleQuit,
                      "mode_bar_bg", new Color(0.30f, 0.27f, 0.23f));
        }

        void RefreshSaveUi()
        {
            if (_menuSlotText != null)
                _menuSlotText.text = F("menu_current_slot", "当前槽位：{0}", _currentSlot > 0 ? _currentSlot.ToString() : "—");
        }

        void PositionToastForScreen()
        {
            if (_toastRt == null) return;
            var row = _atTitle ? LayoutOr("title_toast", 660f, 1000f, 600f, 48f) : LayoutOr("toast", 660f, 880f, 600f, 36f);
            _toastRt.sizeDelta = new Vector2(row.w, row.h);
            _toastRt.anchoredPosition = new Vector2(row.x, -row.y);
            if (_toastText != null) _toastText.rectTransform.sizeDelta = new Vector2(row.w, row.h);
        }

        static void SetButtonEnabled(Button b, bool on)
        {
            if (b == null) return;
            b.interactable = on;
            var cg = b.GetComponent<CanvasGroup>();
            if (cg == null) cg = b.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = on ? 1f : 0.52f;              // 木质按钮禁用时保留轮廓与文字可读性（2027-01-02）
        }

        void RefreshTitleButtons()
        {
            var canContinue = SaveSystem.LatestReadableSlot() != 0;
            var canLoad = SaveSystem.HasAnyJsonFile();
            SetButtonEnabled(_titleContinueBtn, canContinue);
            SetButtonEnabled(_titleLoadBtn, canLoad);
            SetButtonEnabled(_titleNewBtn, true);
            SetButtonEnabled(_titleQuitBtn, true);
            SetButtonEnabled(_menuLoadBtn, canLoad);
        }

        // ------------------------------------------------------------------ 标题画面

        void OnTitleContinue()
        {
            if (!_atTitle) return;
            var slot = SaveSystem.LatestReadableSlot();
            if (slot < 1) return;
            DoLoadSlot(slot);
        }

        void OnTitleNew()
        {
            if (!_atTitle) return;
            OpenSlots(SlotsMode.New, SlotsOrigin.Title);
        }

        void OnTitleLoad()
        {
            if (!_atTitle) return;
            if (!SaveSystem.HasAnyJsonFile()) return;
            OpenSlots(SlotsMode.Load, SlotsOrigin.Title);
        }

        void OnTitleQuit()
        {
            if (!_atTitle) return;
            QuitGame();
        }

        // ------------------------------------------------------------------ 系统菜单

        void OnHudMenuClick()
        {
            if (_atTitle || _state.GameOver) return;
            if (_slotsOpen || _confirmOpen) return;
            OpenSystemMenu();
        }

        public void OpenSystemMenu()
        {
            if (_atTitle || _state.GameOver || _sysMenuRt == null) return;
            if (NightBlocksMenu) return;                 // SY-19：《探险进行中》／夜间确认弹窗不允许打开系统菜单
            HideMenu();
            HideTip();
            _sysMenuOpen = true;
            RefreshTitleButtons();
            RefreshSaveUi();
            _sysMenuRt.SetAsLastSibling();
            _sysMenuRt.gameObject.SetActive(true);
            if (_toastRt != null && _toastRt.gameObject.activeSelf) _toastRt.SetAsLastSibling();
        }

        public void CloseSystemMenu()
        {
            _sysMenuOpen = false;
            if (_sysMenuRt != null) _sysMenuRt.gameObject.SetActive(false);
        }

        void OnMenuSave()
        {
            if (!_sysMenuOpen) return;
            OpenSlots(SlotsMode.Save, SlotsOrigin.Menu);
        }

        void OnMenuLoad()
        {
            if (!_sysMenuOpen) return;
            if (!SaveSystem.HasAnyJsonFile()) return;
            OpenSlots(SlotsMode.Load, SlotsOrigin.Menu);
        }

        void OnMenuBackTitle()
        {
            if (!_sysMenuOpen) return;
            ShowConfirm(ConfirmKind.BackTitle, 0);
        }

        void OnMenuQuit()
        {
            if (!_sysMenuOpen) return;
            ShowConfirm(ConfirmKind.Quit, 0);
        }

        // ------------------------------------------------------------------ 存档槽列表

        public void OpenSlots(SlotsMode mode, SlotsOrigin origin)
        {
            if (_slotsRt == null) return;
            if (mode == SlotsMode.Load && origin != SlotsOrigin.GameOver && !SaveSystem.HasAnyJsonFile()) return;
            if (mode == SlotsMode.Save && !_sysMenuOpen) return;
            if (mode == SlotsMode.New && !_atTitle) return;
            _slotsMode = mode;
            _slotsOrigin = origin;
            _slotsOpen = true;
            CloseConfirm();
            RefreshSlotList();
            _slotsRt.SetAsLastSibling();
            _slotsRt.gameObject.SetActive(true);
            if (_toastRt != null && _toastRt.gameObject.activeSelf) _toastRt.SetAsLastSibling();
        }

        public void CloseSlots()
        {
            if (!_slotsOpen) return;
            if (_confirmOpen) return;
            _slotsOpen = false;
            _slotsMode = SlotsMode.None;
            _slotsOrigin = SlotsOrigin.None;
            ClearSlotSprites();
            if (_slotsRt != null) _slotsRt.gameObject.SetActive(false);
        }

        void ForceCloseSlots()
        {
            _slotsOpen = false;
            _slotsMode = SlotsMode.None;
            _slotsOrigin = SlotsOrigin.None;
            CloseConfirm();
            ClearSlotSprites();
            if (_slotsRt != null) _slotsRt.gameObject.SetActive(false);
        }

        void OnSlotsClose()
        {
            if (_confirmOpen) return;
            CloseSlots();
        }

        void ClearSlotSprites()
        {
            foreach (var o in _slotSprites)
                if (o != null) UnityEngine.Object.Destroy(o);
            _slotSprites.Clear();
        }

        void RefreshSlotList()
        {
            if (_slotsRt == null) return;
            _slotsTitleText.text = _slotsMode == SlotsMode.New
                ? Tables.T("slots_title_new", "选择新游戏的存档槽")
                : _slotsMode == SlotsMode.Load
                    ? Tables.T("slots_title_load", "选择要载入的存档")
                    : Tables.T("slots_title_save", "选择要保存的槽位");
            ClearSlotSprites();
            _slotInfos = SaveSystem.InspectAll();
            foreach (var row in _slotRowViews)
            {
                var info = _slotInfos[row.Slot];
                var showCurrent = !_atTitle && _currentSlot == row.Slot && _currentSlot > 0;
                row.Label.text = F("slot_label", "槽位 {0}", row.Slot);
                row.Current.text = showCurrent ? Tables.T("slot_current", "当前") : "";
                row.Current.gameObject.SetActive(showCurrent);
                row.Day.text = "";
                row.Cash.text = "";
                row.Time.text = "";
                row.Shot.sprite = null;
                row.Shot.enabled = true;
                row.Shot.color = new Color(1f, 1f, 1f, 0.06f);
                row.NoShot.gameObject.SetActive(false);
                var clickable = true;
                if (info.Status == SaveSlotStatus.Empty)
                {
                    row.Day.text = Tables.T("slot_empty", "空");
                    clickable = _slotsMode != SlotsMode.Load;
                }
                else if (info.Status == SaveSlotStatus.Corrupt)
                {
                    row.Day.text = Tables.T("slot_corrupt", "存档损坏");
                    clickable = true;
                }
                else if (info.Status == SaveSlotStatus.Incompatible)
                {
                    row.Day.text = Tables.T("slot_incompatible", "版本不兼容");
                    clickable = true;
                }
                else
                {
                    var lines = SummaryLines(info.Day, info.Cash, info.SavedAtText);
                    row.Day.text = lines[0];
                    row.Cash.text = lines[1];
                    row.Time.text = lines[2];
                    clickable = true;
                    if (TryLoadShotSprite(row.Slot, out var sp))
                    {
                        row.Shot.sprite = sp;
                        row.Shot.color = Color.white;
                    }
                    else
                    {
                        row.NoShot.text = Tables.T("slot_no_shot", "无截图");
                        row.NoShot.gameObject.SetActive(true);
                    }
                }
                row.Btn.interactable = clickable;
                row.Group.alpha = clickable ? 1f : 0.36f;
            }
        }

        string[] SummaryLines(int day, int cash, string savedAtText)
        {
            var full = F("slot_summary", "第 {0} 天 · 现金 {1} μ · 保存于 {2}", day, cash, savedAtText);
            var parts = full.Split(new[] { " · " }, StringSplitOptions.None);
            if (parts.Length >= 3)
                return new[] { parts[0].Trim(), parts[1].Trim(), parts[2].Trim() };
            return new[] { "第 " + day + " 天", "现金 " + cash + " μ", "保存于 " + savedAtText };
        }

        bool TryLoadShotSprite(int slot, out Sprite sprite)
        {
            sprite = null;
            var path = SaveSystem.PngPath(slot);
            if (!File.Exists(path)) return false;
            try
            {
                var bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes, false)) { UnityEngine.Object.Destroy(tex); return false; }
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                _slotSprites.Add(tex);
                _slotSprites.Add(sp);
                sprite = sp;
                return true;
            }
            catch { return false; }
        }

        void OnSlotClicked(int slot)
        {
            if (!_slotsOpen || _confirmOpen) return;
            var info = SaveSystem.Inspect(slot);
            _slotInfos[slot] = info;
            switch (_slotsMode)
            {
                case SlotsMode.New:
                    if (info.Status == SaveSlotStatus.Empty) OpenProfessionPicker(slot);
                    else ShowConfirm(ConfirmKind.NewOverwrite, slot);
                    break;
                case SlotsMode.Save:
                    if (info.Status == SaveSlotStatus.Empty || slot == _currentSlot) DoSaveToSlot(slot);
                    else ShowConfirm(ConfirmKind.SaveOverwrite, slot);
                    break;
                case SlotsMode.Load:
                    if (info.Status == SaveSlotStatus.Empty) return;
                    if (info.Status == SaveSlotStatus.Corrupt)
                    {
                        ShowToast(Tables.T("load_corrupt", "存档损坏，无法载入"));
                        return;
                    }
                    if (info.Status == SaveSlotStatus.Incompatible)
                    {
                        ShowToast(Tables.T("load_incompatible", "存档版本不兼容，无法载入"));
                        return;
                    }
                    if (_slotsOrigin == SlotsOrigin.Menu) ShowConfirm(ConfirmKind.Load, slot);
                    else DoLoadSlot(slot);
                    break;
            }
        }

        // ------------------------------------------------------------------ 确认弹窗

        public void ShowConfirm(ConfirmKind kind, int slot)
        {
            _confirmKind = kind;
            _confirmSlot = slot;
            _confirmOpen = true;
            string text, ok;
            switch (kind)
            {
                case ConfirmKind.NewOverwrite:
                    text = F("confirm_new_overwrite", "槽位 {0} 已有存档文件。开始新游戏会覆盖它，且无法恢复。", slot);
                    ok = Tables.T("confirm_new_yes", "开始新游戏");
                    break;
                case ConfirmKind.SaveOverwrite:
                    text = F("confirm_save_overwrite", "覆盖槽位 {0} 的存档？", slot);
                    ok = Tables.T("confirm_save_yes", "覆盖");
                    break;
                case ConfirmKind.Load:
                    text = F("confirm_load", "载入槽位 {0}？当前未保存的进度会丢失。", slot);
                    ok = Tables.T("confirm_load_yes", "载入");
                    break;
                case ConfirmKind.BackTitle:
                    text = Tables.T("confirm_back_title", "返回标题？当前未保存的进度将丢失。");
                    ok = Tables.T("confirm_back_title_yes", "返回标题");
                    break;
                default:
                    text = Tables.T("confirm_quit", "退出游戏？当前未保存的进度将丢失。");
                    ok = Tables.T("confirm_quit_yes", "退出游戏");
                    break;
            }
            if (_confirmText != null) _confirmText.text = text;
            if (_confirmOkLabel != null) _confirmOkLabel.text = ok;
            if (_confirmCancelLabel != null) _confirmCancelLabel.text = Tables.T("confirm_cancel", "取消");
            if (_confirmRt != null)
            {
                _confirmRt.SetAsLastSibling();
                _confirmRt.gameObject.SetActive(true);
            }
            if (_toastRt != null && _toastRt.gameObject.activeSelf) _toastRt.SetAsLastSibling();
        }

        void CloseConfirm()
        {
            _confirmOpen = false;
            _confirmKind = ConfirmKind.None;
            _confirmSlot = 0;
            if (_confirmRt != null) _confirmRt.gameObject.SetActive(false);
        }

        void OnConfirmOk()
        {
            if (!_confirmOpen) return;
            var kind = _confirmKind;
            var slot = _confirmSlot;
            CloseConfirm();
            switch (kind)
            {
                case ConfirmKind.NewOverwrite: OpenProfessionPicker(slot); break;
                case ConfirmKind.SaveOverwrite: DoSaveToSlot(slot); break;
                case ConfirmKind.Load: DoLoadSlot(slot); break;
                case ConfirmKind.BackTitle: ReturnToTitle(); break;
                case ConfirmKind.Quit: QuitGame(); break;
            }
        }

        void OnConfirmCancel()
        {
            if (!_confirmOpen) return;
            CloseConfirm();
        }

        public void CancelConfirm() => OnConfirmCancel();

        // ------------------------------------------------------------------ 核心动作：保存／载入／新游戏

        List<SaveWindowPosition> CaptureWindowPositions()
        {
            var map = new Dictionary<int, Vector2>();
            foreach (var kv in _winPos) map[kv.Key] = kv.Value;
            foreach (var w in _wins)
                if (w != null && w.Container != null && w.Rt != null) map[w.Container.Id] = TopLeftOf(w.Rt);
            var list = new List<SaveWindowPosition>();
            foreach (var kv in map)
                list.Add(new SaveWindowPosition { ItemId = kv.Key, X = kv.Value.x, Y = kv.Value.y });
            return list;
        }

        void ApplySavedWindowPositions(SaveStateDto state)
        {
            _winPos.Clear();
            _winSeq = 0;
            if (state?.ContainerWindows == null) return;
            foreach (var w in state.ContainerWindows)
                if (w != null) _winPos[w.ItemId] = new Vector2(w.X, w.Y);
        }

        bool WriteSlotToDisk(int slot, out string error)
        {
            error = "";
            var png = CaptureMainShotPng();
            if (png == null || png.Length == 0) { error = "截图失败"; return false; }
            return SaveSystem.TryWrite(slot, _state, png, DateTime.Now, CaptureWindowPositions(), out error);
        }

        void DoSaveToSlot(int slot)
        {
            var ok = WriteSlotToDisk(slot, out var err);
            if (ok) _currentSlot = slot;
            else Debug.LogWarning("[存档] 保存失败：" + err);
            ForceCloseSlots();
            CloseSystemMenu();
            if (ok) ShowToast(F("save_ok", "已保存到槽位 {0}", slot));
            else ShowToast(Tables.T("save_fail", "保存失败"));
        }

        public bool DoQuickSave()
        {
            if (!CanQuickSaveNow) return false;
            var ok = WriteSlotToDisk(_currentSlot, out var err);
            if (ok) ShowToast(F("save_ok", "已保存到槽位 {0}", _currentSlot));
            else
            {
                Debug.LogWarning("[存档] 快捷保存失败：" + err);
                ShowToast(Tables.T("save_fail", "保存失败"));
            }
            return ok;
        }

        /// <summary>F5 生效条件（拖动窗口的临时状态由输入层另外判断）。</summary>
        public bool CanQuickSaveNow
        {
            get
            {
                if (_atTitle || _state == null || _state.GameOver) return false;
                if (_currentSlot < 1 || _currentSlot > SaveSystem.SlotCount) return false;
                if (_slotsOpen || _confirmOpen || _sysMenuOpen || GmOpen) return false;
                if (LiquidDialogOpen) return false;
                if (Dragging != null) return false;
                if (DialogueInProgress) return false;
                if (NightBlocksSave) return false;       // SY-19：探险进行中/夜间拖拽/夜间确认弹窗不保存
                return true;
            }
        }

        /// <summary>对话进行中（多句到来对话还没翻到最后一句；11 篇：运行器还有台词/选项也算）。</summary>
        public bool DialogueInProgress
            => (_bubbleLines != null && _bubbleLines.Count > 0 && _bubbleIdx < _bubbleLines.Count - 1)
               || (_dlg != null && _dlg.Active);

        void DoLoadSlot(int slot)
        {
            var info = SaveSystem.Inspect(slot);
            if (info.Status == SaveSlotStatus.Corrupt)
            {
                ShowToast(Tables.T("load_corrupt", "存档损坏，无法载入"));
                return;
            }
            if (info.Status == SaveSlotStatus.Incompatible)
            {
                ShowToast(Tables.T("load_incompatible", "存档版本不兼容，无法载入"));
                return;
            }
            if (info.Status != SaveSlotStatus.Readable) return;

            ResetGameRuntime();
            if (!SaveSystem.TryRestore(slot, _state, out var info2, out var err))
            {
                Debug.LogWarning("[存档] 载入失败：" + err);
                ShowToast(Tables.T("load_corrupt", "存档损坏，无法载入"));
                Refresh();
                return;
            }
            _currentSlot = slot;
            _atTitle = false;
            if (_titleRoot != null) _titleRoot.gameObject.SetActive(false);
            ApplySavedWindowPositions(info2.State);
            NightPrepareAfterLoad();                     // SY-19：清瞬时探险状态、同步小队背包、按 NightStage 回夜间
            ForceCloseSlots();
            CloseSystemMenu();
            if (_toastRt != null) _toastRt.gameObject.SetActive(false);
            Refresh();
        }

        void OpenProfessionPicker(int slot)
        {
            if (_professionRt == null) { StartNewGame(slot, 0); return; }
            _pendingNewSlot = slot;
            CloseSlots();
            _professionOpen = true;
            _professionRt.SetAsLastSibling();
            _professionRt.gameObject.SetActive(true);
            if (_toastRt != null && _toastRt.gameObject.activeSelf) _toastRt.SetAsLastSibling();
        }

        void CloseProfessionPicker()
        {
            _professionOpen = false;
            _pendingNewSlot = 0;
            if (_professionRt != null) _professionRt.gameObject.SetActive(false);
        }

        void OnProfessionPicked(int professionId)
        {
            if (!_professionOpen) return;
            var slot = _pendingNewSlot;
            CloseProfessionPicker();
            StartNewGame(slot, professionId);
        }

        void OnProfessionBack()
        {
            CloseProfessionPicker();
            OpenSlots(SlotsMode.New, SlotsOrigin.Title);
        }

        void StartNewGame(int slot, int professionId)
        {
            ResetGameRuntime();
            _state.ResetToNewGame(professionId);
            _currentSlot = 0;
            Refresh();
            var ok = WriteSlotToDisk(slot, out var err);
            if (!ok)
            {
                Debug.LogWarning("[存档] 新游戏初始写入失败：" + err);
                ShowToast(Tables.T("save_fail", "保存失败"));
                if (_atTitle) OpenSlots(SlotsMode.New, SlotsOrigin.Title);
                RefreshTitleButtons();
                return;
            }
            _currentSlot = slot;
            _atTitle = false;
            if (_titleRoot != null) _titleRoot.gameObject.SetActive(false);
            ForceCloseSlots();
            if (_toastRt != null) _toastRt.gameObject.SetActive(false);
            NightPrepareAfterNewGame();                  // SY-19：新游戏：同步小队背包、关夜间窗口
            Refresh();
        }

        public void AutoSaveOnNewDay()
        {
            if (_atTitle || _state == null || _state.GameOver) return;
            if (_currentSlot < 1 || _currentSlot > SaveSystem.SlotCount) return;
            if (WriteSlotToDisk(_currentSlot, out var err))
            {
                Debug.Log("[存档] 自动保存：槽位 " + _currentSlot + "（第 " + _state.Day + " 天）");
                return;
            }
            Debug.LogWarning("[存档] 自动保存失败：" + err);
            ShowToast(Tables.T("autosave_fail", "自动保存失败"));
        }

        void OnSettleLoad()
        {
            if (!_state.GameOver) return;
            OpenSlots(SlotsMode.Load, SlotsOrigin.GameOver);
        }

        void OnSettleQuit()
        {
            if (!_state.GameOver) return;
            QuitGame();
        }

        void QuitGame()
        {
            Debug.Log("[存档] 退出游戏（不写存档）");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ReturnToTitle()
        {
            ResetGameRuntime();
            ForceCloseSlots();
            CloseSystemMenu();
            _atTitle = true;
            _currentSlot = 0;
            if (_titleRoot != null)
            {
                _titleRoot.gameObject.SetActive(true);
                _titleRoot.SetAsLastSibling();
            }
            if (_toastRt != null)
            {
                _toastRt.gameObject.SetActive(false);
                _toastRt.SetAsLastSibling();
            }
            RefreshTitleButtons();
            Refresh();
        }

        /// <summary>关掉叠在柜台画面上的窗口／弹窗／菜单（载入／新游戏／返回标题共用）。</summary>
        void ResetGameRuntime()
        {
            CloseConfirm();
            CloseProfessionPicker();
            HideMenu();
            HideTip();
            CloseLiquidDialog();
            CloseRecipePicker();
            CloseBookWindow();
            CloseMachineForTest();
            CloseAllContainer();
            CancelSelection();
            Selected.Clear();
            Dragging = null;
            _source = null;
            ResetToggleHistory();
            _bubbleLines.Clear();
            _bubbleIdx = 0;
            if (_dlg != null) _dlg.Reset();
            SetOptionButtons(null);
            if (_settle != null) _settle.gameObject.SetActive(false);
            HideGm();
            _winPos.Clear();
            _winSeq = 0;
            ResetCtrlStack();
            PanelOpen = false;
            _prevStaged = 0;
            NightResetRuntime();                         // SY-19：关夜间窗口、清 Run / 临时战利品（瞬时状态）
        }

        // ------------------------------------------------------------------ F5／Esc 的引擎侧入口

        /// <summary>按 F5：满足条件就存当前槽；不满足时什么都不做（不弹提示）。</summary>
        public bool PressF5()
        {
            if (!CanQuickSaveNow) return false;
            return DoQuickSave();
        }

        /// <summary>Esc（游戏内、无系统级弹窗时）：逐层关闭；都没有时打开系统菜单。返回 true＝已处理。</summary>
        public bool EscapeInGame()
        {
            if (_atTitle || _state.GameOver) return false;
            if (Dragging != null) return true;
            if (NightEscape()) return true;              // SY-19：夜间窗口先吃 Esc（结果=继续／探险=不响应／其余关闭）
            if (MenuOpen) { HideMenu(); return true; }
            if (TooltipOn) { HideTip(); return true; }
            if (LiquidDialogOpen) { CloseLiquidDialogOnEscape(); return true; }
            if (RecipePickerOpen) { CloseRecipePicker(); return true; }
            if (BookWindowOpen) { CloseBookForTest(); return true; }
            if (MachineWindowOpen) { CloseMachineForTest(); return true; }
            if (TrashOpen || _wins.Count > 0) { CloseContainer(); return true; }
            OpenSystemMenu();
            return true;
        }

        // ------------------------------------------------------------------ 截图（480×270，只含主界面）

        /// <summary>
        /// 截取写入那一刻的柜台主界面：**不含**标题画面、系统菜单、存档槽列表、确认弹窗、提示条、GM 面板、
        /// 右键菜单、悬停详情卡；**包含**已打开的容器窗口与机械窗。返回 PNG 字节；失败返回 null。
        /// </summary>
        public byte[] CaptureMainShotPng()
        {
            var hidden = new List<GameObject>();
            void HideOne(GameObject go)
            {
                if (go != null && go.activeSelf) { go.SetActive(false); hidden.Add(go); }
            }
            HideOne(_titleRoot != null ? _titleRoot.gameObject : null);
            HideOne(_sysMenuRt != null ? _sysMenuRt.gameObject : null);
            HideOne(_slotsRt != null ? _slotsRt.gameObject : null);
            HideOne(_confirmRt != null ? _confirmRt.gameObject : null);
            HideOne(_gm != null ? _gm.gameObject : null);
            HideOne(_toastRt != null ? _toastRt.gameObject : null);
            HideOne(_menuRt != null ? _menuRt.gameObject : null);
            HideOne(_tipRt != null ? _tipRt.gameObject : null);
            HideOne(_liquidDialog != null ? _liquidDialog.gameObject : null);
            HideOne(_console != null ? _console.gameObject : null);      // 开发控制台不算柜台主界面
            HideOne(_nightLayer != null ? _nightLayer.gameObject : null); // SY-19：夜间页不算店铺主界面截图

            var canvas = _root.GetComponent<Canvas>();
            if (canvas == null) canvas = _root.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                foreach (var go in hidden) if (go != null) go.SetActive(true);
                return null;
            }
            RenderTexture rt = null;
            Camera cam = null;
            Texture2D tex = null;
            var prevMode = canvas.renderMode;
            var prevCam = canvas.worldCamera;
            var prevPlane = canvas.planeDistance;
            try
            {
                rt = new RenderTexture(SaveSystem.ShotWidth, SaveSystem.ShotHeight, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 1;
                if (!rt.Create()) { Debug.LogWarning("[存档] 创建截图目标失败"); return null; }
                var camGo = new GameObject("SaveShotCamera");
                cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.13f, 0.15f, 0.14f, 1f);
                cam.orthographic = true;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                cam.targetTexture = rt;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;
                Canvas.ForceUpdateCanvases();
                cam.Render();

                var prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(SaveSystem.ShotWidth, SaveSystem.ShotHeight, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, SaveSystem.ShotWidth, SaveSystem.ShotHeight), 0, 0, false);
                tex.Apply(false, false);
                RenderTexture.active = prevActive;
                return tex.EncodeToPNG();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[存档] 截图失败：" + e.Message);
                return null;
            }
            finally
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                Canvas.ForceUpdateCanvases();
                if (cam != null) UnityEngine.Object.Destroy(cam.gameObject);
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
                if (tex != null) UnityEngine.Object.Destroy(tex);
                foreach (var go in hidden) if (go != null) go.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ 给自测／调试用的只读面

        public bool AtTitleNow => _atTitle;
        public int CurrentSlotNow => _currentSlot;
        public bool TitleVisible => _titleRoot != null && _titleRoot.gameObject.activeSelf;
        public bool SysMenuOpen => _sysMenuOpen;
        public string SysMenuSlotText => _menuSlotText != null ? _menuSlotText.text : "";
        public bool SlotsOpenNow => _slotsOpen;
        public string SlotsModeNow => _slotsMode.ToString();
        public string SlotsTitleNow => _slotsTitleText != null ? _slotsTitleText.text : "";
        public int SlotRowCount => _slotRowViews.Count;
        public bool ConfirmOpenNow => _confirmOpen;
        public bool ProfessionOpenNow => _professionOpen;
        public string ConfirmTextNow => _confirmText != null ? _confirmText.text : "";
        public string ConfirmOkNow => _confirmOkLabel != null ? _confirmOkLabel.text : "";
        public bool TitleContinueEnabled => _titleContinueBtn != null && _titleContinueBtn.interactable;
        public bool TitleLoadEnabled => _titleLoadBtn != null && _titleLoadBtn.interactable;

        public string ButtonLabelOf(string name)
        {
            foreach (var b in _root.GetComponentsInChildren<Button>(true))
                if (b.name == name)
                {
                    var t = b.GetComponentInChildren<Text>();
                    return t != null ? t.text : "";
                }
            return "";
        }

        public string TitleButtonsText => string.Join("|",
            ButtonLabelOf("title-continue"), ButtonLabelOf("title-new"),
            ButtonLabelOf("title-load"), ButtonLabelOf("title-quit"));

        public string SysMenuButtonsText => string.Join("|",
            ButtonLabelOf("menu-return"), ButtonLabelOf("menu-save"),
            ButtonLabelOf("menu-load"), ButtonLabelOf("menu-back-title"), ButtonLabelOf("menu-quit"));

        public string SlotRowDayText(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null ? r.Day.text : "";
        }
        public string SlotRowCashText(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null ? r.Cash.text : "";
        }
        public string SlotRowTimeText(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null ? r.Time.text : "";
        }
        public string SlotRowLabelText(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null ? r.Label.text : "";
        }
        public bool SlotRowCurrentMark(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null && r.Current.gameObject.activeSelf;
        }
        public bool SlotRowDisabled(int slot)
        {
            var r = SlotRowOf(slot);
            return r == null || !r.Btn.interactable;
        }
        public bool SlotRowHasShot(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null && r.Shot.sprite != null;
        }
        public bool SlotRowNoShotVisible(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null && r.NoShot.gameObject.activeSelf;
        }
        public string SlotRowNoShotText(int slot)
        {
            var r = SlotRowOf(slot);
            return r != null ? r.NoShot.text : "";
        }
        SlotRowView SlotRowOf(int slot)
        {
            foreach (var r in _slotRowViews) if (r.Slot == slot) return r;
            return null;
        }

        /// <summary>基准确认矩形（左上原点、y 向下，1920×1080 单位）。</summary>
        public Vector4 StageRectOf(RectTransform rt)
        {
            if (rt == null || _rootRt == null) return Vector4.zero;
            // 本项目界面全部是 UiKit 生成：anchor/pivot 都在左上、坐标 y 向下。逐级累加 anchoredPosition 即可，
            // 不依赖 Canvas 是否已完成本帧布局（自测在首帧同步跑）。
            float x = 0f, y = 0f;
            var t = rt;
            var guard = 0;
            while (t != null && t != _rootRt && guard++ < 64)
            {
                x += t.anchoredPosition.x;
                y += -t.anchoredPosition.y;
                t = t.parent as RectTransform;
            }
            return new Vector4(x, y, rt.sizeDelta.x, rt.sizeDelta.y);
        }

        public Vector4 SlotRowRect(int slot)
        {
            var r = SlotRowOf(slot);
            return StageRectOf(r != null ? r.Rt : null);
        }
        public Vector4 SlotShotRect(int slot)
        {
            var r = SlotRowOf(slot);
            return StageRectOf(r != null ? r.ShotRt : null);
        }
        public Vector4 SlotsPanelRect()
        {
            if (_slotsPanelRt == null) return Vector4.zero;
            return StageRectOf(_slotsPanelRt);
        }
        public Vector4 NamedRect(string objectName)
        {
            foreach (var t in _root.GetComponentsInChildren<RectTransform>(true))
                if (t.name == objectName) return StageRectOf(t);
            return Vector4.zero;
        }
        public bool HasNamedActive(string objectName)
        {
            foreach (var t in _root.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName) return t.gameObject.activeInHierarchy;
            return false;
        }
        public bool HasButtonWithName(string name)
        {
            foreach (var b in _root.GetComponentsInChildren<Button>(true))
                if (b.name == name) return true;
            return false;
        }

        // ---- 自测／截图入口 ----

        /// <summary>自测用：从标题进入游戏画面（不写存档），保证旧断言仍在柜台主界面跑。</summary>
        public void EnterGameForTest()
        {
            _atTitle = false;
            _currentSlot = 1;
            ForceCloseSlots();
            CloseSystemMenu();
            if (_titleRoot != null) _titleRoot.gameObject.SetActive(false);
            if (_toastRt != null) _toastRt.gameObject.SetActive(false);
            Refresh();
        }

        public void SeedSaveDemoForStage()
        {
            // 只给截图阶段造演示槽位：槽位 1 第 12 天、槽位 3 第 5 天、槽位 6 第 28 天、槽位 8 损坏、槽位 10 版本不兼容
            var now = DateTime.Now;
            var defs = new[]
            {
                (slot: 1, day: 12, cash: 1480, at: now.AddMinutes(-30)),
                (slot: 3, day: 5, cash: 860, at: now.AddHours(-6)),
                (slot: 6, day: 28, cash: 3120, at: now.AddMinutes(-5)),
            };
            foreach (var d in defs)
            {
                _state.Day = d.day;
                _state.Cash = d.cash;
                Refresh();
                var png = CaptureMainShotPng();
                SaveSystem.TryWrite(d.slot, _state, png, d.at, CaptureWindowPositions(), out _);
            }
            _state.Day = 1;
            _state.Cash = 1000;
            var path = SaveSystem.JsonPath(8);
            Directory.CreateDirectory(SaveSystem.SaveDir);
            File.WriteAllText(path, "{ this is not json", new System.Text.UTF8Encoding(false));
            var root = new Newtonsoft.Json.Linq.JObject
            {
                ["format_version"] = 2,
                ["saved_at"] = now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
                ["state"] = new Newtonsoft.Json.Linq.JObject(),
            };
            File.WriteAllText(SaveSystem.JsonPath(10), root.ToString(), new System.Text.UTF8Encoding(false));
            RefreshTitleButtons();
            Refresh();
        }

        public void EndRunForTest(string text = "商会干事把门锁了：这一期没能付清，欠费还挂在账上。")
            => EndRun(text);

        public void ClearSaveSlotsForTest()
        {
            SaveSystem.DeleteAllForTest();
            RefreshTitleButtons();
        }

        /// <summary>GM：把全部烹饪测试物品放进巨大的特殊 GM 储存区（40×20）。</summary>
        public string GmAddCookKit()
        {
            var added = _state.FillGmCookKit(out var box, out var failed);
            return ShowGmKitResult(added, box, failed);
        }

        public string GmAddAlchemyKit()
        {
            var added = _state.FillGmAlchemyKit(out var box, out var failed);
            return ShowGmKitResult(added, box, failed);
        }

        string ShowGmKitResult(int added, ItemInstance box, int failed)
        {
            if (box == null) return "主物品栏放不下 GM 储存区（需要 2×2 空位）";
            Tables.ParseSize(box.Def.InnerGrid, out var cols, out var rows);
            _map.SetBoxSize(box.Id, cols, rows);
            if (!_winPos.ContainsKey(box.Id))
                _winPos[box.Id] = box.Def != null && box.Def.Id == DemoState.GmAlchemyStoreItemId
                    ? new Vector2(430f, 210f) : new Vector2(380f, 180f);
            OpenContainer(box);
            Refresh();
            var msg = "已放入 " + added + " 件" + (failed > 0 ? "（" + failed + " 件放不下）" : "")
                      + " → GM 储存区 " + cols + "×" + rows;
            Debug.Log("[GM] " + msg);
            return msg;
        }

        public void BeginDialogueForTest(params string[] lines)
        {
            if (_dlg != null) _dlg.Reset();
            SetOptionButtons(null);
            _bubbleLines.Clear();
            if (lines != null)
                foreach (var s in lines) _bubbleLines.Add(new DialogueViewLine(s, ""));
            _bubbleIdx = 0;
        }

        public void EndDialogueForTest()
        {
            _bubbleLines.Clear();
            _bubbleIdx = 0;
        }
    }
}
