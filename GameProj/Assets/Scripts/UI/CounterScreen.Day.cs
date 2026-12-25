using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Data;

namespace Game.UI
{
    /// <summary>
    /// 04 篇《界面 - 日程弹窗》＋ 13 篇《界面 - 成长线列表》：
    /// 左上角日期行打开；日历／夜间报告／状态三个页签；状态页两列数字下方是通用成长线列表。
    /// </summary>
    public partial class CounterScreen
    {
        RectTransform _day, _dayPageCalendar, _dayPageNight, _dayPageStatus;
        RectTransform _dayGrowthList, _dayCalendarGrid, _dayOwedBar;
        Text _dayCashNum, _dayAssetsNum, _dayNightText, _dayHintText, _dayGrowthTitle;
        Button[] _dayTabBtns;
        readonly List<GameObject> _dayDyn = new List<GameObject>();
        readonly List<string> _dayGrowthLines = new List<string>();
        bool _dayOpen;
        int _dayTab = 0;            // 04 篇：首次打开停在「日历」页签

        public bool DayOpen => _dayOpen;
        public int DayTabNow => _dayTab;
        public IReadOnlyList<string> DayGrowthLinesNow => _dayGrowthLines;
        public string DayNightTextNow => _dayNightText != null ? _dayNightText.text : "";
        public string DayHintTextNow => _dayHintText != null ? _dayHintText.text : "";
        public bool DayOwedBarVisible => _dayOwedBar != null && _dayOwedBar.gameObject.activeSelf;
        /// <summary>自测用：日历第 i 格（0=窗口首格）里读出来的环境状态名（跳过空行）。</summary>
        public List<string> DayEnvNamesNow(int cellIndex)
        {
            var list = new List<string>();
            if (_dayCalendarGrid == null) return list;
            var cell = _dayCalendarGrid.Find("day-cell-" + cellIndex);
            if (cell == null) return list;
            for (var k = 0; k < 4; k++)
            {
                var envLabel = cell.Find("day-env-" + k);
                var t = envLabel != null ? envLabel.GetComponent<Text>() : null;
                if (t != null && !string.IsNullOrEmpty(t.text)) list.Add(t.text);
            }
            return list;
        }

        void BuildDayDialog()
        {
            if (!Tables.Layout.TryGetValue("day_dialog", out var dlg))
            {
                dlg = new UiLayout { Key = "day_dialog", X = 250, Y = 44, W = 1420, H = 966 };
            }
            var panel = UiKit.Panel(_root, "day-dialog", new Vector2(dlg.X, dlg.Y), new Vector2(dlg.W, dlg.H),
                "menu_bg", new Color(0.05f, 0.05f, 0.04f, 0.98f));
            _day = panel.rectTransform;
            var title = UiKit.Label(_day, "day-title", Tables.T("day_entry", "日程"), 24,
                new Color(0.95f, 0.92f, 0.85f), new Vector2(28f, 18f), new Vector2(300f, 34f));
            title.raycastTarget = false;

            // 页签（三页签，文案读 ui_text）
            var tabKeys = new[] { "day_tab_calendar", "day_tab_night", "day_tab_status" };
            var tabDefs = new[] { "日历", "夜间报告", "状态" };
            var tabNames = new[] { "day-tab-calendar", "day-tab-night", "day-tab-status" };
            _dayTabBtns = new Button[3];
            for (var i = 0; i < 3; i++)
            {
                var defX = i == 0 ? 636f : i == 1 ? 860f : 1084f;
                var pos = Tables.Layout.TryGetValue(tabKeys[i], out var tr)
                    ? new Vector2(tr.X - dlg.X, tr.Y - dlg.Y) : new Vector2(defX - 250f, 150f - 44f);
                var idx = i;
                _dayTabBtns[i] = UiKit.Btn(_day, tabNames[i], Tables.T(tabKeys[i], tabDefs[i]),
                    UiSkin.ThemePx("font_size_base", 17), pos, new Vector2(200f, 44f), () => SetDayTab(idx),
                    "list_bg", new Color(0.30f, 0.27f, 0.23f));
            }
            var close = UiKit.Btn(_day, "day-close", "✕", 20, new Vector2(dlg.W - 48f, 10f),
                new Vector2(34f, 30f), CloseDayDialog, "list_bg", new Color(0.30f, 0.27f, 0.23f));

            var contentPos = new Vector2(380f - dlg.X, 236f - dlg.Y);
            RectTransform Page(string name)
            {
                var p = UiKit.Rect(_day, name, contentPos, new Vector2(1160f, 620f), new Vector2(0f, 1f));
                return p;
            }
            _dayPageCalendar = Page("day-page-calendar");
            _dayPageNight = Page("day-page-night");
            _dayPageStatus = Page("day-page-status");
            BuildDayCalendarPage(_dayPageCalendar, dlg);
            BuildDayNightPage(_dayPageNight, dlg);
            BuildDayStatusPage(_dayPageStatus, dlg);
            _day.gameObject.SetActive(false);
            SetDayTab(_dayTab);
        }

        void BuildDayCalendarPage(RectTransform page, UiLayout dlg)
        {
            float gridX = 416f - 380f, gridY = 236f - 236f;
            var grid = UiKit.Rect(page, "day-grid", new Vector2(gridX, gridY), new Vector2(1088f, 480f), new Vector2(0f, 1f));
            _dayCalendarGrid = grid;
            for (var i = 0; i < 14; i++)
            {
                var col = i % 7;
                var row = i / 7;
                var x = col * 156f;
                var y = row * 242f;
                var cell = UiKit.Panel(grid, "day-cell-" + i, new Vector2(x, y + 38f), new Vector2(152f, 200f),
                    "panel_bg", new Color(0.87f, 0.82f, 0.71f));
                cell.raycastTarget = false;
                UiKit.Label(cell.transform, "day-head", "第 N 天", 16, new Color(0.20f, 0.18f, 0.15f),
                    new Vector2(8f, 4f), new Vector2(136f, 22f));
                // 17 篇《界面 - 日历格的环境状态》：标题下方、欠费条上方；每行 136×22、行距 24，最多 4 行
                for (var k = 0; k < 4; k++)
                    UiKit.Label(cell.transform, "day-env-" + k, "", 15, new Color(0.20f, 0.18f, 0.15f),
                        new Vector2(8f, 30f + k * 24f), new Vector2(136f, 22f), TextAnchor.MiddleCenter);
            }
            if (Tables.Layout.TryGetValue("day_hint", out var h))
            {
                _dayHintText = UiKit.Label(page, "day-hint-text", Tables.T("day_hint", "缴费日别忘了留出现金"), 16,
                    new Color(0.85f, 0.70f, 0.42f), new Vector2(h.X - 380f, h.Y - 236f), new Vector2(h.W, h.H),
                    TextAnchor.MiddleCenter);
            }
        }

        void BuildDayNightPage(RectTransform page, UiLayout dlg)
        {
            var pos = Tables.Layout.TryGetValue("day_night", out var n) && n != null
                ? new Vector2(n.X - 380f, n.Y - 236f) : new Vector2(36f, 0f);
            _dayNightText = UiKit.Label(page, "day-night-text", "", 20, new Color(0.93f, 0.90f, 0.82f),
                pos, new Vector2(1088f, 500f), TextAnchor.UpperLeft);
            _dayNightText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void BuildDayStatusPage(RectTransform page, UiLayout dlg)
        {
            Vector2 AbsRel(string key, float fx, float fy, out float w, out float h)
            {
                if (Tables.Layout.TryGetValue(key, out var r))
                {
                    w = r.W; h = r.H;
                    return new Vector2(r.X - 380f, r.Y - 236f);
                }
                w = 420f; h = 120f;
                return new Vector2(fx - 380f, fy - 236f);
            }
            var cashPos = AbsRel("day_status_cash", 480f, 520f, out var cw, out var ch);
            UiKit.Label(page, "day-cash-title", Tables.T("day_status_cash", "你当前的现金"), 17,
                new Color(0.80f, 0.76f, 0.67f), cashPos, new Vector2(cw, 28f));
            _dayCashNum = UiKit.Label(page, "day-cash-num", "0 μ", 36, new Color(0.95f, 0.82f, 0.35f),
                cashPos + new Vector2(0f, 30f), new Vector2(cw, 52f));

            var assetPos = AbsRel("day_status_assets", 1020f, 520f, out var aw, out var ah);
            UiKit.Label(page, "day-assets-title", Tables.T("day_status_assets", "预估总资产"), 17,
                new Color(0.80f, 0.76f, 0.67f), assetPos, new Vector2(aw, 28f));
            _dayAssetsNum = UiKit.Label(page, "day-assets-num", "0 μ", 36, new Color(0.95f, 0.82f, 0.35f),
                assetPos + new Vector2(0f, 30f), new Vector2(aw, 52f));
            UiKit.Label(page, "day-assets-note", Tables.T("day_status_assets_note", "现金 ＋ 全部物品的卖出价"), 14,
                new Color(0.65f, 0.62f, 0.55f), assetPos + new Vector2(0f, 84f), new Vector2(aw, 22f));

            var growthPos = AbsRel("day_growth", 416f, 664f, out var gw, out var gh);
            if (!Tables.Layout.TryGetValue("day_growth", out _)) gh = 200f;
            _dayGrowthTitle = UiKit.Label(page, "day-growth-title", Tables.T("growth_title", "成长线"), 20,
                new Color(0.93f, 0.90f, 0.82f), growthPos, new Vector2(gw, 28f));
            _dayGrowthList = UiKit.Rect(page, "day-growth-list", growthPos + new Vector2(0f, 34f),
                new Vector2(gw, Mathf.Max(40f, gh - 34f)), new Vector2(0f, 1f));
        }

        void SetDayTab(int idx)
        {
            _dayTab = Mathf.Clamp(idx, 0, 2);
            if (_dayPageCalendar != null) _dayPageCalendar.gameObject.SetActive(_dayTab == 0);
            if (_dayPageNight != null) _dayPageNight.gameObject.SetActive(_dayTab == 1);
            if (_dayPageStatus != null) _dayPageStatus.gameObject.SetActive(_dayTab == 2);
            if (_dayTabBtns != null)
                for (var i = 0; i < _dayTabBtns.Length; i++)
                {
                    var img = i < _dayTabBtns.Length && _dayTabBtns[i] != null ? _dayTabBtns[i].GetComponent<Image>() : null;
                    if (img != null)
                        img.color = i == _dayTab ? new Color(0.45f, 0.40f, 0.32f) : new Color(0.24f, 0.22f, 0.19f);
                }
            if (_dayOpen) RefreshDayUi();
        }

        public void OpenDayDialog()
        {
            if (_day == null) return;
            _dayOpen = true;
            _day.SetAsLastSibling();
            _day.gameObject.SetActive(true);
            SetDayTab(_dayTab);
            RefreshDayUi();
        }

        public void CloseDayDialog()
        {
            _dayOpen = false;
            if (_day != null) _day.gameObject.SetActive(false);
        }

        void RefreshDayUi()
        {
            if (_day == null) return;
            try
            {
                var assets = _state.Cash;
                foreach (var it in _state.Items)
                    if (it?.Def != null) assets += it.Def.PriceSell;
                if (_dayCashNum != null) _dayCashNum.text = _state.Cash + " μ";
                if (_dayAssetsNum != null) _dayAssetsNum.text = assets + " μ";
                if (_dayNightText != null)
                {
                    var y = Tables.T("day_night_yesterday", "昨天");
                    var t = Tables.T("day_night_today", "今天");
                    var d = _state.DaysUntilRent();
                    var feeLine = d <= 0
                        ? F("day_night_fee_today", "今天缴费 · {0} μ", _state.FeeBill)
                        : F("day_night_fee_far", "距缴费还有 {0} 天", d);
                    _dayNightText.text =
                        y + "\n" +
                        F("day_night_deals", "成交 {0} 笔 · 进账 {1} μ · 花出 {2} μ",
                            _state.LastNightDeals, _state.LastNightIncome, _state.LastNightSpend) + "\n" +
                        F("day_night_guests", "接待 {0} 位客人", _state.LastNightGuests) + "\n\n" +
                        t + "\n" +
                        F("day_night_expected", "预计来客 {0} 位（店铺等级 {1}）",
                            _state.CustomersToday, _state.ShopLevel()) + "\n" + feeLine +
                        (_state.Owed > 0 ? "\n" + F("day_night_owed", "欠 {0} μ 未清", _state.Owed) : "");
                }
                if (_dayHintText != null)
                {
                    var d = _state.DaysUntilRent();
                    _dayHintText.text = _state.Owed > 0
                        ? F("day_hint_owed", "欠 {0} μ，下一期必须付清", _state.Owed)
                        : d <= 0
                            ? F("day_hint_today", "今天缴费 · {0} μ", _state.FeeBill)
                            : F("day_hint_far", "距缴费还有 {0} 天", d);
                }
                RefreshDayCalendar();
                RefreshDayGrowth();
            }
            catch (Exception e)
            {
                Debug.LogError("[13] RefreshDayUi 异常：" + e);
            }
        }

        void RefreshDayCalendar()
        {
            if (_dayPageCalendar == null) return;
            var grid = _dayCalendarGrid != null ? _dayCalendarGrid : _dayPageCalendar.Find("day-grid");
            if (grid == null) return;
            var weekStart = ((_state.Day - 1) / 7) * 7 + 1;
            for (var i = 0; i < 14; i++)
            {
                var cell = grid.Find("day-cell-" + i);
                if (cell == null) continue;
                var day = weekStart + i;
                var head = cell.Find("day-head");
                if (head != null)
                {
                    var label = head.GetComponent<Text>();
                    if (label != null)
                    {
                        var isFeeDay = day % _state.FeePeriod == 0;
                        var tag = isFeeDay ? " · " + Tables.T("day_fee_tag", "缴费") : "";
                        label.text = "第 " + day + " 天" + tag + (day == _state.Day ? " · 今天" : "");
                        label.color = isFeeDay ? new Color(0.75f, 0.20f, 0.16f) : new Color(0.20f, 0.18f, 0.15f);
                    }
                }
                var img = cell.GetComponent<Image>();
                if (img != null)
                    img.color = day == _state.Day ? new Color(0.95f, 0.86f, 0.63f) : new Color(0.77f, 0.72f, 0.61f);
                var envNames = EnvEngine.NamesForDay(_state, day);
                for (var k = 0; k < 4; k++)
                {
                    var envLabel = cell.Find("day-env-" + k);
                    if (envLabel == null) continue;
                    var t = envLabel.GetComponent<Text>();
                    if (t != null) t.text = k < envNames.Count ? envNames[k] : "";
                }
            }
            if (_dayOwedBar != null) { UnityEngine.Object.Destroy(_dayOwedBar.gameObject); _dayOwedBar = null; }
            if (_state.Owed > 0 && _state.OwedSinceDay > 0)
            {
                var period = Mathf.Max(1, _state.FeePeriod);
                var start = _state.OwedSinceDay;
                var endExclusive = (start / period + 1) * period;   // 下一次缴费日之前
                var visibleEnd = weekStart + 13;
                var from = Mathf.Max(start, weekStart);
                var to = Mathf.Min(endExclusive - 1, visibleEnd);
                if (from <= to)
                {
                    var barRoot = UiKit.Rect(grid, "day-owed-bar", Vector2.zero, new Vector2(1088f, 480f), new Vector2(0f, 1f));
                    _dayOwedBar = barRoot;
                    var d = from;
                    while (d <= to)
                    {
                        var row = (d - weekStart) / 7;
                        var rowEnd = Mathf.Min(to, weekStart + row * 7 + 6);
                        var colStart = (d - weekStart) % 7;
                        var colEnd = (rowEnd - weekStart) % 7;
                        var bar = UiKit.Panel(barRoot, "day-owed-seg-" + d,
                            new Vector2(colStart * 156f + 4f, row * 242f + 38f + 172f),
                            new Vector2((colEnd - colStart + 1) * 156f - 8f, 16f),
                            "fee_tag", new Color(0.78f, 0.22f, 0.18f, 0.85f));
                        bar.raycastTarget = false;
                        d = rowEnd + 1;
                    }
                }
            }
        }

        void RefreshDayGrowth()
        {
            foreach (var go in _dayDyn) if (go != null) UnityEngine.Object.Destroy(go);
            _dayDyn.Clear();
            _dayGrowthLines.Clear();
            if (_dayGrowthList == null) return;
            var y = 0f;
            foreach (var line in Tables.SortedSkillLines())
            {
                if (line == null || !DemoState.IsSkillLineVisible(_state, line.Id)) continue;
                var level = _state.SkillLevelOf(line.Id);
                var max = line.MaxLevel > 0 ? line.MaxLevel : 1;
                var prof = Tables.Prof(line.Id, level);
                var exp = _state.SkillExpOf(line.Id);
                var full = level >= max;
                string txt;
                if (full) txt = Tables.T("growth_line_max", "{0} · 第 {1} 级 · 已满级")
                    .Replace("{0}", line.Name).Replace("{1}", level.ToString());
                else if (prof != null && prof.ExpToNext > 0 && exp >= prof.ExpToNext)
                    txt = Tables.T("growth_line_full", "{0} · 第 {1} 级 · 经验已满")
                        .Replace("{0}", line.Name).Replace("{1}", level.ToString());
                else txt = Tables.T("growth_line_xy", "{0} · 第 {1} 级 · 经验 {2}／{3}")
                    .Replace("{0}", line.Name).Replace("{1}", level.ToString())
                    .Replace("{2}", exp.ToString())
                    .Replace("{3}", (prof != null ? prof.ExpToNext : 0).ToString());
                _dayGrowthLines.Add(txt);
                var label = UiKit.Label(_dayGrowthList, "growth-line-" + line.Id, txt, 18,
                    new Color(0.93f, 0.90f, 0.82f), new Vector2(0f, y), new Vector2(880f, 28f));
                _dayDyn.Add(label.gameObject);
                y += 32f;
            }
        }
    }
}
