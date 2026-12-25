using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    /// <summary>18 篇（第五版）存档系统自测：把原型 67 项断言对应到引擎侧，并补文档规则。</summary>
    static void SelfTestSave(CounterScreen scr, DemoState st, Action<bool, string> Check)
    {
        SaveSystem.SimulateWriteFailure = false;
        SaveSystem.DeleteAllForTest();
        scr.ReturnToTitle();
        scr.EndDialogueForTest();

        byte[] MakePng(Color c, int w = SaveSystem.ShotWidth, int h = SaveSystem.ShotHeight)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (var i = 0; i < px.Length; i++) px[i] = c;
            tex.SetPixels(px); tex.Apply();
            var bytes = tex.EncodeToPNG();
            UnityEngine.Object.Destroy(tex);
            return bytes;
        }
        void WriteSlot(int slot, DemoState s, DateTime at, bool withPng = true)
        {
            var png = MakePng(new Color(0.2f + slot * 0.05f, 0.35f, 0.25f, 1f));
            SaveSystem.TryWrite(slot, s, png, at, null, out _);
            if (!withPng) File.Delete(SaveSystem.PngPath(slot));
        }
        string SnapshotAll()
        {
            var sb = new StringBuilder();
            for (var i = 1; i <= SaveSystem.SlotCount; i++)
            {
                foreach (var p in new[] { SaveSystem.JsonPath(i), SaveSystem.PngPath(i) })
                    if (File.Exists(p)) sb.Append(i).Append('|').Append(p).Append('|').Append(Convert.ToBase64String(File.ReadAllBytes(p))).Append('\n');
            }
            return sb.ToString();
        }
        bool PngIs480x270(int slot)
        {
            var p = SaveSystem.PngPath(slot);
            if (!File.Exists(p)) return false;
            try
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var ok = tex.LoadImage(File.ReadAllBytes(p), false);
                var dims = ok && tex.width == 480 && tex.height == 270;
                UnityEngine.Object.Destroy(tex);
                return dims;
            }
            catch { return false; }
        }

        // ---------- ① 配置表：18 篇新增的文案键与版面行 ----------
        var textKeys = new[]
        {
            "title_name", "title_continue", "title_new", "title_load", "title_quit", "hud_menu",
            "menu_title", "menu_current_slot", "menu_return", "menu_save", "menu_load", "menu_back_title", "menu_quit",
            "slots_title_new", "slots_title_load", "slots_title_save", "slot_label", "slot_empty", "slot_current",
            "slot_summary", "slot_corrupt", "slot_incompatible", "slot_no_shot", "confirm_new_overwrite",
            "confirm_new_yes", "confirm_save_overwrite", "confirm_save_yes", "confirm_load", "confirm_load_yes",
            "confirm_back_title", "confirm_back_title_yes", "confirm_quit", "confirm_quit_yes", "confirm_cancel",
            "save_ok", "save_fail", "autosave_fail", "load_corrupt", "load_incompatible", "settle_load", "settle_quit",
        };
        var missText = new List<string>();
        foreach (var k in textKeys) if (!Tables.Text.ContainsKey(k) || string.IsNullOrEmpty(Tables.Text[k])) missText.Add(k);
        Check(missText.Count == 0, "存档表：ui_text 有 18 篇的 41 个文案键（缺：" + (missText.Count == 0 ? "无" : string.Join(",", missText)) + "）");
        var layoutKeys = new[]
        {
            "title_panel", "title_name", "title_btn_continue", "title_btn_new", "title_btn_load", "title_btn_quit",
            "title_toast", "hud_menu_btn", "sys_menu_panel", "sys_menu_slot", "sys_menu_btn_return",
            "sys_menu_btn_save", "sys_menu_btn_load", "sys_menu_btn_title", "sys_menu_btn_quit", "slots_panel",
            "slots_title", "slots_row", "slots_shot", "confirm_panel", "confirm_btn_ok", "confirm_btn_cancel",
            "settle_btn_load", "settle_btn_quit",
        };
        var missLayout = new List<string>();
        foreach (var k in layoutKeys) if (!Tables.Layout.ContainsKey(k)) missLayout.Add(k);
        Check(missLayout.Count == 0, "存档表：ui_layout 有 18 篇的 24 个版面行（缺：" + (missLayout.Count == 0 ? "无" : string.Join(",", missLayout)) + "）");
        Check(Tables.Layout["slots_row"].W == 552 && Tables.Layout["slots_row"].H == 152
              && Tables.Layout["slots_shot"].W == 256 && Tables.Layout["slots_shot"].H == 144,
              "存档表：槽位格 552×152、缩略图 256×144");
        Check(Tables.Globals.ContainsKey("init_items") && Tables.Globals.ContainsKey("gm_cook_items")
              && DemoState.ParseItemCounts(Tables.Globals["init_items"]).Count > 0
              && DemoState.ParseItemCounts(Tables.Globals["gm_cook_items"]).Count > 0,
              "表：global 定义 init_items／gm_cook_items 两份物品清单");

        // ---------- 初始物品：global 表驱动、自动找空位、不含烹饪物品 ----------
        var initState = DemoState.CreateDemo();
        var initExpected = 0;
        foreach (var (id, count) in DemoState.ParseItemCounts(Tables.Globals["init_items"])) initExpected += count;
        Check(initState.Items.Count == initExpected && initExpected > 0
              && initState.Items.TrueForAll(i => i.Zone == Zone.Floor && i.Parent == 0),
              $"初始物品：按 global.init_items 放进主物品栏（{initState.Items.Count} 件，无固定坐标）");
        var hasCookInit = initState.Items.Exists(i => i.Def != null && i.Def.CraftId == 110001);
        Check(!hasCookInit && !initState.Items.Exists(i => i.Def != null && i.Def.Id == 30018)
              && !initState.Items.Exists(i => i.Def != null && i.Def.Id == 30101),
              "初始物品：不含烹饪相关物品（魔锅／配方书／食材／液体／火源／符文）");
        var overlap = false;
        for (var i = 0; i < initState.Items.Count && !overlap; i++)
            for (var j = i + 1; j < initState.Items.Count; j++)
                if (initState.Items[i].Shape.Hits(initState.Items[j].Shape,
                        initState.Items[j].Col - initState.Items[i].Col,
                        initState.Items[j].Row - initState.Items[i].Row)) { overlap = true; break; }
        Check(!overlap, "初始物品：自动落位互不重叠");

        // ---------- 19 篇：三选一职业，只给起始物品，且足够做出一件最低级物品 ----------
        var profList = Tables.SortedProfessions();
        Check(profList.Count == 3 && profList.TrueForAll(p => p.Id >= 100001 && p.Id <= 100003
                  && Tables.Craft(p.CraftId) != null && Tables.Item(p.StartMachineId) != null
                  && Tables.Item(p.StartBookId) != null && RecipeRegistry.Recipe(p.FirstRecipeId) != null),
              "职业表：3 个职业，各有生产线、机械、配方书与最低级配方");
        foreach (var p in profList)
        {
            var ps = DemoState.CreateDemo(p.Id);
            var recipe = RecipeRegistry.Recipe(p.FirstRecipeId);
            int CountOf(int id) => ps.Items.FindAll(i => i.Def != null && i.Def.Id == id).Count;
            var need = new List<ItemStack>(recipe.AllRequirements());
            need.AddRange(recipe.Seasonings);
            var enough = true;
            foreach (var s in need) if (CountOf(s.ItemId) < s.Count) enough = false;
            var hasStart = CountOf(p.StartMachineId) >= 1 && CountOf(p.StartBookId) >= 1;
            foreach (var t in p.StartToolIds ?? new List<int>()) if (CountOf(t) < 1) hasStart = false;
            Check(enough && hasStart && ps.ProfessionId == p.Id && ps.Items.TrueForAll(i => i.Zone == Zone.Floor),
                  $"职业起始包：{p.Name} 的机械／配方书／工具与材料齐全，足够做 1 件 {recipe.OutputDef?.Name}");
        }
        var noProf = DemoState.CreateDemo(0);
        Check(noProf.ProfessionId == 0 && noProf.Items.Count == initExpected,
              "职业起始包：未选职业（旧档／测试）不追加任何物品");

        // ---------- 烹饪食材占格：普通 4 格 / 高级 6 格 ----------
        var badSize = new List<string>();
        foreach (var def in Tables.Items.Values)
        {
            if (def == null || def.CraftId != 110001 || def.Kind != "material") continue;
            if (def.Tags != null && def.Tags.Contains("fire"))
            {
                if (def.Size != "1x2") badSize.Add(def.Id + "(火源应为1x2:" + def.Size + ")");
                continue;
            }
            Tables.ParseSize(def.Size, out var w, out var h);
            var cells = w * h;
            var want = def.Level <= 2 ? 4 : 6;
            if (cells != want || cells < 2) badSize.Add(def.Id + "(" + def.Size + ",L" + def.Level + ")");
        }
        Check(badSize.Count == 0,
              "表：烹饪食材（craft 110001 material）普通 4 格／高级 6 格（不符：" +
              (badSize.Count == 0 ? "无" : string.Join(",", badSize)) + "）");

        // ---------- GM：全部烹饪测试物品 → 巨大 GM 储存区 ----------
        Check(GmRegistry.Find("add_cook_kit") != null
              && GmRegistry.Find("add_cook_kit").Name.Contains("烹饪")
              && GmRegistry.Find("add_cook_kit").Desc.Contains("GM 烹饪储存区"),
              "GM：登记「添加全部烹饪测试物品」工具");
        var gmState = DemoState.CreateDemo();
        var gmExpected = 0;
        foreach (var (id, count) in DemoState.ParseItemCounts(Tables.Globals["gm_cook_items"])) gmExpected += count;
        var gmAdded = gmState.FillGmCookKit(out var gmBox, out var gmFailed);
        Check(gmBox != null && gmBox.Def != null && gmBox.Def.Id == DemoState.GmStoreItemId
              && gmBox.Def.IsContainer && gmBox.Def.Size == "3x3" && gmBox.Def.InnerGrid == "40x20" && gmBox.Zone == Zone.Floor,
              "GM 烹饪储存区：独立容器（占格 3×3、内网格 40×20）放进主物品栏");
        Check(gmAdded == gmExpected && gmFailed == 0,
              $"GM 储存区：全部 {gmExpected} 件烹饪测试物品都放得下（放入 {gmAdded}，失败 {gmFailed}）");
        Check(gmState.Items.Exists(i => i.Zone == Zone.Bag && i.Parent == gmBox.Id && i.Def != null && i.Def.Id == 30018)
              && gmState.Items.Exists(i => i.Zone == Zone.Bag && i.Parent == gmBox.Id && i.Def != null && i.Def.Id == 30113),
              "GM 储存区：魔锅与食材等都在容器内");
        var cellsUsed = 0;
        foreach (var it in gmState.Items)
            if (it.Zone == Zone.Bag && it.Parent == gmBox.Id) cellsUsed += it.Shape.CellCount;
        Check(cellsUsed <= 40 * 20, $"GM 储存区容量足够（已用 {cellsUsed} / 800 格）");
        // 炼金与烹饪分成两个独立储藏区（2026-12-19 本人要求），各装各的
        var gmAlchState = DemoState.CreateDemo();
        var alchExpected = 0;
        foreach (var (id, count) in DemoState.ParseItemCounts(Tables.Globals["gm_alchemy_items"])) alchExpected += count;
        var alchAdded = gmAlchState.FillGmAlchemyKit(out var alchBox, out var alchFailed);
        Check(alchBox != null && alchBox.Def != null && alchBox.Def.Id == DemoState.GmAlchemyStoreItemId
              && alchBox.Def.IsContainer && alchBox.Def.Size == "3x3" && alchBox.Def.InnerGrid == "40x20",
              "GM 炼金储存区：与烹饪分开的独立容器（占格 3×3、内网格 40×20）");
        Check(alchAdded == alchExpected && alchFailed == 0,
              $"GM 炼金储存区：全部 {alchExpected} 件炼金测试物品都放得下（放入 {alchAdded}，失败 {alchFailed}）");
        var cookAddedToo = gmAlchState.FillGmCookKit(out var cookBox2, out _);
        Check(cookBox2 != null && cookBox2.Id != alchBox.Id && cookAddedToo == gmExpected
              && gmAlchState.Items.Exists(i => i.Zone == Zone.Bag && i.Parent == alchBox.Id)
              && gmAlchState.Items.Exists(i => i.Zone == Zone.Bag && i.Parent == cookBox2.Id),
              "GM 储存区：烹饪与炼金两个储藏区并存、各自装着各自的测试物品（互不覆盖）");

        // ---------- ② 存档系统基础：10 槽、路径、JSON 形状 ----------
        Check(SaveSystem.FormatVersion == 1 && SaveSystem.SlotCount == 10
              && SaveSystem.JsonPath(1).EndsWith("save_01.json") && SaveSystem.PngPath(10).EndsWith("save_10.png"),
              "存档：10 槽，save_01.json～save_10.json 与同编号 PNG");

        // 完整状态往返（只存状态；字段名沿用运行时状态名）
        var s1 = DemoState.CreateDemo();
        s1.FillGmCookKit(out _, out _);
        s1.Day = 9; s1.Cash = 777; s1.Opened = true; s1.Owed = 123; s1.OweCount = 1;
        s1.Flags.Add("test_flag");
        s1.EventPlays[61001] = 2;
        s1.ReadRecipes.Add(120001);
        s1.SkillLevels[230001] = 3;
        s1.SkillExps[230001] = 42;
        s1.Today.Add(Tables.Events[61001]);
        s1.TodayIndex = 1;
        s1.CurrentEvent = Tables.Events[61001];
        s1.CurrentNpc = Tables.Npcs[Tables.Events[61001].NpcId];
        s1.Budget = 4321;
        s1.CustomerPresent = true;
        s1.CustomersToday = 3; s1.CustomersDone = 1;
        s1.ApplyWantFieldsFromEvent();
        var potS1 = s1.Items.Find(i => i.Def != null && i.Def.Id == 30018);
        var ms1 = CraftEngine.MachineOf(s1, potS1);
        ms1.SelectedRecipeId = 120001;
        ms1.Heat = 3;
        ms1.LiquidMl[30027] = 20;
        ms1.LiquidQuality[30027] = new List<int> { 1, 2 };
        ms1.Job = new MachineJob { RecipeId = 120001, Progress = 5, WorkPerNight = 12, Sublimation = 2, Maintenance = 15, NightsWorked = 1, OutputQuality = 3 };
        var someItem = s1.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        someItem.Rotated = true;
        someItem.Rotated = false;
        someItem.Attrs["weapon_power"] = 4;
        someItem.Enchanted = true;
        someItem.Equipped = true;
        someItem.GiftPending = true;
        someItem.Tag = "买走";
        var winList = new List<SaveWindowPosition> { new SaveWindowPosition { ItemId = potS1.Id, X = 111f, Y = 222f } };
        var at1 = new DateTime(2026, 12, 17, 22, 11, 33);
        var png1 = MakePng(new Color(0.3f, 0.4f, 0.5f, 1f));
        Check(SaveSystem.TryWrite(7, s1, png1, at1, winList, out var werr), "存档：完整状态写入槽位 7（" + werr + "）");
        var rawJson = File.ReadAllText(SaveSystem.JsonPath(7));
        JObject ParseRaw(string text)
        {
            using (var sr = new StringReader(text))
            using (var jr = new JsonTextReader(sr) { DateParseHandling = DateParseHandling.None })
                return JObject.Load(jr);
        }
        var root = ParseRaw(rawJson);
        Check(root["format_version"]?.Value<int>() == 1
              && root["saved_at"]?.Value<string>() == "2026-12-17T22:11:33"
              && root["state"] is JObject,
              "存档 JSON：顶层 format_version=1、saved_at 为到秒的 ISO 8601、state 为对象");
        Check(Regex.IsMatch(root["saved_at"].Value<string>(), @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}$"),
              "存档 JSON：saved_at 精确到秒（无毫秒）");
        var stObj = (JObject)root["state"];
        Check(!stObj.ContainsKey("CurrentSlot") && !stObj.ContainsKey("FeeBill") && !stObj.ContainsKey("RemainingToday")
              && !stObj.ContainsKey("DisplayTotalValue"),
              "存档 JSON：只存状态，不存派生值（无 CurrentSlot／FeeBill／RemainingToday 等）");
        Check(stObj["Day"]?.Value<int>() == 9 && stObj["Cash"]?.Value<int>() == 777
              && stObj["Flags"] != null && stObj["Machines"] != null && stObj["Items"] != null,
              "存档 JSON：字段名沿用运行时状态名（Day／Cash／Flags／Machines／Items）");
        Check(PngIs480x270(7), "存档截图：PNG 为 480×270");
        Check(!File.Exists(SaveSystem.JsonPath(7) + ".tmp") && !File.Exists(SaveSystem.PngPath(7) + ".tmp"),
              "存档写入：成功后临时文件清理");

        var target = DemoState.CreateDemo();
        Check(SaveSystem.TryRestore(7, target, out var info7, out var rerr) && info7.Status == SaveSlotStatus.Readable,
              "存档读取：槽位 7 可读（" + info7.Error + rerr + "）");
        Check(target.Day == 9 && target.Cash == 777 && target.Opened && target.Owed == 123 && target.OweCount == 1
              && target.Budget == 4321 && target.CustomerPresent && target.CustomersToday == 3 && target.CustomersDone == 1
              && target.TodayIndex == 1 && target.CurrentEvent?.Id == 61001 && target.CurrentNpc?.Id == Tables.Events[61001].NpcId
              && target.Flags.Contains("test_flag") && target.EventPlays[61001] == 2
              && target.ReadRecipes.Contains(120001) && target.SkillLevels[230001] == 3 && target.SkillExps[230001] == 42,
              "存档读取：时间／现金／欠费／来客与事件／旗子／熟练度／已读配方全部恢复");
        var backPot = target.Items.Find(i => i.Def != null && i.Def.Id == 30018);
        var backMs = backPot != null && target.Machines.TryGetValue(backPot.Id, out var m) ? m : null;
        Check(backMs != null && backMs.SelectedRecipeId == 120001 && backMs.Heat == 3
              && backMs.LiquidMl[30027] == 20 && backMs.LiquidQuality[30027].Count == 2
              && backMs.Job != null && backMs.Job.Progress == 5 && backMs.Job.OutputQuality == 3,
              "存档读取：机械选中配方／火候／锅底液体／在制活件全部恢复");
        var backSword = target.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        Check(backSword != null && backSword.Attrs.TryGetValue("weapon_power", out var wp) && wp == 4
              && backSword.Enchanted && backSword.Equipped && backSword.GiftPending && backSword.Tag == "买走",
              "存档读取：物品实例（附魔／装备／赠品标记／品质与属性）恢复");
        Check(info7.State != null && info7.State.ContainerWindows != null && info7.State.ContainerWindows.Count == 1
              && backPot != null && info7.State.ContainerWindows[0].ItemId == backPot.Id
              && Mathf.Abs(info7.State.ContainerWindows[0].X - 111f) < 0.01f
              && Mathf.Abs(info7.State.ContainerWindows[0].Y - 222f) < 0.01f,
              "存档读取：容器窗口位置随槽位状态保存");

        // ---------- ③ 槽位分类、继续游戏、失败回滚 ----------
        var png7Before = File.ReadAllBytes(SaveSystem.PngPath(7));
        var json7Before = File.ReadAllBytes(SaveSystem.JsonPath(7));
        SaveSystem.SimulateWriteFailure = true;
        var failWrite = SaveSystem.TryWrite(7, s1, png1, at1.AddHours(1), null, out _);
        SaveSystem.SimulateWriteFailure = false;
        Check(!failWrite
              && File.ReadAllBytes(SaveSystem.PngPath(7)).SequenceEqual(png7Before)
              && File.ReadAllBytes(SaveSystem.JsonPath(7)).SequenceEqual(json7Before),
              "存档写入失败：槽位保留写入前的 JSON 与 PNG（成对覆盖失败回滚）");

        SaveSystem.DeleteAllForTest();
        var now = new DateTime(2026, 12, 17, 22, 0, 0);
        var f1 = DemoState.CreateDemo(); f1.Day = 12; f1.Cash = 1480;
        var f3 = DemoState.CreateDemo(); f3.Day = 5; f3.Cash = 860;
        var f6 = DemoState.CreateDemo(); f6.Day = 28; f6.Cash = 3120;
        var f9 = DemoState.CreateDemo(); f9.Day = 2; f9.Cash = 200;
        WriteSlot(1, f1, now.AddHours(-1));
        WriteSlot(3, f3, now.AddHours(-2));
        WriteSlot(6, f6, now.AddMinutes(-10));
        WriteSlot(9, f9, now.AddHours(-3), withPng: false);
        File.WriteAllText(SaveSystem.JsonPath(8), "{ this is not json", new UTF8Encoding(false));
        var root10 = new JObject
        {
            ["format_version"] = 2,
            ["saved_at"] = now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
            ["state"] = new JObject(),
        };
        File.WriteAllText(SaveSystem.JsonPath(10), root10.ToString(), new UTF8Encoding(false));
        Check(SaveSystem.Inspect(2).Status == SaveSlotStatus.Empty, "槽位分类：JSON 不存在＝空");
        Check(SaveSystem.Inspect(8).Status == SaveSlotStatus.Corrupt, "槽位分类：无法解析＝存档损坏");
        Check(SaveSystem.Inspect(10).Status == SaveSlotStatus.Incompatible, "槽位分类：format_version=2＝版本不兼容");
        Check(SaveSystem.Inspect(9).Status == SaveSlotStatus.Readable && !SaveSystem.Inspect(9).HasShotFile,
              "槽位分类：缺截图不影响可读");
        Check(SaveSystem.Inspect(1).SavedAtText == "2026-12-17 21:00:00"
              && SaveSystem.Inspect(1).Day == 12 && SaveSystem.Inspect(1).Cash == 1480,
              "槽位摘要：读 state 的天数／现金与到秒的保存时间");
        Check(SaveSystem.LatestReadableSlot() == 6, "继续游戏：选 saved_at 最晚的可读槽位（槽位 6）");
        // 引用失效 → 存档损坏
        var badRef = DemoState.CreateDemo();
        SaveSystem.TryWrite(5, badRef, png1, now, null, out _);
        var badJson = File.ReadAllText(SaveSystem.JsonPath(5)).Replace("\"ItemId\": 30002", "\"ItemId\": 99999");
        File.WriteAllText(SaveSystem.JsonPath(5), badJson, new UTF8Encoding(false));
        Check(SaveSystem.Inspect(5).Status == SaveSlotStatus.Corrupt, "槽位分类：物品 id 引用失效＝存档损坏");
        File.Delete(SaveSystem.JsonPath(5));
        // 同时间取槽位号较小者
        SaveSystem.DeleteAllForTest();
        var tieA = DemoState.CreateDemo();
        SaveSystem.TryWrite(7, tieA, png1, now, null, out _);
        SaveSystem.TryWrite(3, tieA, png1, now, null, out _);
        Check(SaveSystem.LatestReadableSlot() == 3, "继续游戏：保存时间相同取槽位号较小者");
        SaveSystem.DeleteAllForTest();

        // 恢复上面的演示数据
        WriteSlot(1, f1, now.AddHours(-1));
        WriteSlot(3, f3, now.AddHours(-2));
        WriteSlot(6, f6, now.AddMinutes(-10));
        WriteSlot(9, f9, now.AddHours(-3), withPng: false);
        File.WriteAllText(SaveSystem.JsonPath(8), "{ this is not json", new UTF8Encoding(false));
        File.WriteAllText(SaveSystem.JsonPath(10), root10.ToString(), new UTF8Encoding(false));

        // ---------- ④ 标题画面：按钮、置灰、不设快捷键 ----------
        scr.ReturnToTitle();
        Check(scr.TitleVisible && scr.AtTitleNow, "标题：启动/返回后停在标题画面");
        Check(scr.TitleButtonsText == "继续游戏|新游戏|载入游戏|退出游戏", "标题：四个按钮且【继续游戏】在第一位");
        Check(!scr.HasButtonWithName("hotkey") && !scr.HasButtonWithName("menu-hotkey"), "标题：不提供快捷键修改入口");
        var tbC = scr.NamedRect("title-continue");
        var tbN = scr.NamedRect("title-new");
        var tbL = scr.NamedRect("title-load");
        var tbQ = scr.NamedRect("title-quit");
        Check(tbC.z > 0 && tbN.y >= tbC.y + tbC.w - 0.5f && tbL.y >= tbN.y + tbN.w - 0.5f
              && tbQ.y >= tbL.y + tbL.w - 0.5f && tbQ.y + tbQ.w <= 1080.5f
              && Mathf.Abs(tbC.z - 420f) < 1f && tbC.x >= 0f && tbC.x + tbC.z <= 1920.5f,
              "标题：四个按钮在舞台内、纵向排列且互不重叠");
        Check(scr.TitleContinueEnabled && scr.TitleLoadEnabled, "标题：存在可读存档时【继续游戏】可用；有 JSON 文件时【载入游戏】可用");
        scr.PressButton("title-load");
        Check(scr.SlotsOpenNow && scr.SlotsTitleNow == "选择要载入的存档", "标题：【载入游戏】打开存档槽列表（载入模式）");
        Check(scr.SlotRowCount == 10, "槽位列表：列出 10 个槽位");
        var panelR = scr.SlotsPanelRect();
        var rowsOk = true;
        var rr = new Vector4[11];
        for (var i = 1; i <= 10; i++)
        {
            rr[i] = scr.SlotRowRect(i);
            if (rr[i].x < panelR.x - 1f || rr[i].y < panelR.y - 1f
                || rr[i].x + rr[i].z > panelR.x + panelR.z + 1f || rr[i].y + rr[i].w > panelR.y + panelR.w + 1f) rowsOk = false;
            if (Mathf.Abs(rr[i].z - 552f) > 1f || Mathf.Abs(rr[i].w - 152f) > 1f) rowsOk = false;
            if (i > 1 && i <= 5 && rr[i].y < rr[i - 1].y + rr[i - 1].w - 0.5f) rowsOk = false;
            if (i > 6 && i <= 10 && rr[i].y < rr[i - 1].y + rr[i - 1].w - 0.5f) rowsOk = false;
        }
        Check(rowsOk, "槽位列表：10 格都在面板内、两列各 5 行互不重叠");
        Check(Mathf.Abs(rr[1].x - rr[5].x) < 1f && Mathf.Abs(rr[6].x - rr[10].x) < 1f && rr[6].x > rr[1].x + 400f,
              "槽位列表：左列槽位 1–5、右列槽位 6–10");
        Check(Mathf.Abs(rr[1].y - rr[6].y) < 1f && rr[5].y > rr[1].y + 500f, "槽位列表：左右同排对齐、每列 5 行");
        var shotR = scr.SlotShotRect(1);
        Check(Mathf.Abs(shotR.z - 256f) < 1f && Mathf.Abs(shotR.w - 144f) < 1f, "槽位列表：缩略图 256×144");
        Check(scr.SlotRowLabelText(1) == "槽位 1" && scr.SlotRowDayText(1) == "第 12 天"
              && scr.SlotRowCashText(1) == "现金 1480 μ" && scr.SlotRowTimeText(1) == "保存于 2026-12-17 21:00:00",
              "槽位列表：可读槽显示槽位号／天数／现金／到秒的保存时间");
        Check(scr.SlotRowHasShot(1), "槽位列表：可读槽有截图缩略图");
        Check(scr.SlotRowDayText(9) == "第 2 天" && scr.SlotRowNoShotVisible(9)
              && scr.SlotRowNoShotText(9) == "无截图" && !scr.SlotRowHasShot(9),
              "槽位列表：可读但无截图显示「无截图」占位");
        Check(scr.SlotRowDayText(2) == "空" && scr.SlotRowDisabled(2), "槽位列表：空槽在载入模式下置灰");
        Check(scr.SlotRowDayText(8) == "存档损坏" && !scr.SlotRowDisabled(8), "槽位列表：损坏槽显示「存档损坏」且可单击");
        Check(scr.SlotRowDayText(10) == "版本不兼容", "槽位列表：不兼容槽显示「版本不兼容」");
        for (var i = 1; i <= 10; i++) if (scr.SlotRowCurrentMark(i)) { Check(false, "槽位列表：标题画面的列表不应有「当前」标记"); break; }
        Check(true, "槽位列表：标题画面的列表没有「当前」标记");
        scr.PressButton("slot-row-2");
        Check(scr.SlotsOpenNow, "槽位列表：载入模式下空槽不可单击");
        scr.PressButton("slot-row-8");
        Check(scr.ToastNow.Contains("存档损坏，无法载入") && scr.SlotsOpenNow, "槽位列表：单击损坏槽飘字「存档损坏，无法载入」");
        scr.PressButton("slot-row-10");
        Check(scr.ToastNow.Contains("存档版本不兼容，无法载入"), "槽位列表：单击不兼容槽飘字「存档版本不兼容，无法载入」");
        scr.PressButton("slots-close");
        Check(!scr.SlotsOpenNow, "槽位列表：✕ 关闭");

        // ---------- ⑤ 继续游戏 ----------
        var beforeContinue = SnapshotAll();
        scr.PressButton("title-continue");
        Check(!scr.AtTitleNow && !scr.TitleVisible, "继续游戏：进入柜台画面");
        Check(st.Day == 28 && st.Cash == 3120 && scr.CardDayNow.Contains("第 28 天"),
              "继续游戏：载入 saved_at 最晚的可读槽位（第 28 天、3120 μ）");
        Check(scr.CurrentSlotNow == 6, "继续游戏：把该槽位设为当前槽位");
        Check(SnapshotAll() == beforeContinue, "继续游戏：不修改任何槽位（JSON 与 PNG 都不变）");

        // ---------- ⑥ 系统菜单与保存 ----------
        scr.AddCash(100);
        scr.PressButton("hud-menu");
        Check(scr.SysMenuOpen && scr.SysMenuSlotText == "当前槽位：6", "系统菜单：打开并显示当前槽位");
        Check(scr.SysMenuButtonsText == "返回游戏|保存游戏|载入游戏|返回标题|退出游戏", "系统菜单：五个按钮、无快捷键设置入口");
        Check(!scr.HasButtonWithName("menu-hotkey"), "系统菜单：不提供快捷键设置入口");
        scr.PressButton("menu-save");
        Check(scr.SlotsOpenNow && scr.SlotsTitleNow == "选择要保存的槽位", "保存游戏：打开槽位列表（保存模式）");
        Check(scr.SlotRowCurrentMark(6) && !scr.SlotRowCurrentMark(1), "保存列表：当前槽位行加「当前」标记");
        Check(scr.SlotRowDayText(6) == "第 28 天" && scr.SlotRowCashText(6) == "现金 3120 μ",
              "保存列表：摘要读已写入文件，不显示未保存的 3220");
        var slot2PngBefore = File.Exists(SaveSystem.PngPath(2)) ? File.ReadAllBytes(SaveSystem.PngPath(2)) : null;
        scr.PressButton("slot-row-2");
        Check(!scr.SlotsOpenNow && !scr.SysMenuOpen, "保存到空槽：成功后关闭列表与系统菜单");
        Check(scr.ToastNow == "已保存到槽位 2", "保存成功：飘字带槽位号");
        var info2 = SaveSystem.Inspect(2);
        Check(info2.Status == SaveSlotStatus.Readable && info2.Day == 28 && info2.Cash == 3220
              && Regex.IsMatch(info2.SavedAt, @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}$") && PngIs480x270(2),
              "保存：槽位 2 写入当前状态且保存时间到秒、截图 480×270");
        Check(scr.CurrentSlotNow == 2, "保存到其他槽位：当前槽位改绑到槽位 2");
        scr.PressButton("hud-menu");
        Check(scr.SysMenuSlotText == "当前槽位：2", "系统菜单：当前槽位跟着改绑");
        scr.PressButton("menu-save");
        Check(scr.SlotRowDayText(2) == "第 28 天" && scr.SlotRowCashText(2) == "现金 3220 μ"
              && scr.SlotRowHasShot(2) && scr.SlotRowCurrentMark(2),
              "槽位列表：新保存的槽位摘要与缩略图来自保存时的状态");
        scr.PressButton("slots-close");
        Check(scr.SysMenuOpen && scr.SlotsOpenNow == false, "关闭槽位列表：回到系统菜单");
        scr.PressButton("menu-close");
        Check(!scr.SysMenuOpen, "系统菜单：✕ 关闭");

        // 覆盖确认（保存到其他已有存档的槽位）
        scr.PressButton("hud-menu");
        scr.PressButton("menu-save");
        var slot1PngBefore = File.ReadAllBytes(SaveSystem.PngPath(1));
        scr.PressButton("slot-row-1");
        Check(scr.ConfirmOpenNow && scr.ConfirmTextNow.Contains("覆盖槽位 1 的存档") && scr.ConfirmOkNow == "覆盖",
              "保存覆盖：保存到其他已有存档的槽位先弹确认");
        scr.PressButton("confirm-cancel");
        Check(!scr.ConfirmOpenNow && scr.SlotsOpenNow && SaveSystem.Inspect(1).Day == 12,
              "保存覆盖：取消后槽位 1 不变并回到槽位列表");
        scr.PressButton("slot-row-1");
        scr.PressButton("confirm-ok");
        Check(SaveSystem.Inspect(1).Day == 28 && SaveSystem.Inspect(1).Cash == 3220
              && scr.CurrentSlotNow == 1 && !scr.SlotsOpenNow && !scr.SysMenuOpen,
              "保存覆盖：确认后写入槽位 1 并改绑当前槽位");
        Check(!File.ReadAllBytes(SaveSystem.PngPath(1)).SequenceEqual(slot1PngBefore),
              "保存：截图重新拍摄并覆盖旧 PNG");

        // 当前槽位直接保存（不弹确认）
        scr.PressButton("hud-menu");
        scr.PressButton("menu-save");
        scr.PressButton("slot-row-1");
        Check(!scr.ConfirmOpenNow && !scr.SlotsOpenNow && !scr.SysMenuOpen && scr.ToastNow == "已保存到槽位 1",
              "保存到当前槽位：直接写入、不弹确认");

        // 保存失败（旧文件保留、当前槽位不变、关列表与菜单、飘字）
        var beforeFail = SnapshotAll();
        scr.PressButton("hud-menu");
        scr.PressButton("menu-save");
        scr.PressButton("slot-row-2");
        SaveSystem.SimulateWriteFailure = true;
        scr.PressButton("confirm-ok");
        SaveSystem.SimulateWriteFailure = false;
        Check(!scr.ConfirmOpenNow && !scr.SlotsOpenNow && !scr.SysMenuOpen && scr.ToastNow == "保存失败",
              "保存失败：关闭列表与菜单并飘字「保存失败」");
        Check(scr.CurrentSlotNow == 1 && SnapshotAll() == beforeFail,
              "保存失败：当前槽位不变、槽位旧 JSON 与旧 PNG 都保留");

        // ---------- ⑦ F5 固定快捷键与生效条件 ----------
        scr.AddCash(50);
        Check(scr.CanQuickSaveNow && scr.PressF5(), "F5：直接写入当前槽位");
        Check(SaveSystem.Inspect(1).Cash == 3270 && scr.ToastNow == "已保存到槽位 1",
              "F5：写当前槽位并飘字带槽位号");
        var beforeBlocked = SnapshotAll();
        scr.PressButton("hud-menu");
        Check(!scr.CanQuickSaveNow && !scr.PressF5(), "F5：系统菜单打开时不响应");
        scr.PressButton("menu-return");
        scr.PressButton("hud-menu");
        scr.PressButton("menu-save");
        Check(!scr.CanQuickSaveNow && !scr.PressF5(), "F5：存档槽列表打开时不响应");
        scr.PressButton("slots-close");
        scr.PressButton("menu-close");
        scr.ToggleGm();
        Check(!scr.CanQuickSaveNow && !scr.PressF5(), "F5：GM 面板打开时不响应");
        scr.HideGm();
        var dragItem = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null);
        if (dragItem != null)
        {
            scr.BeginDrag(dragItem);
            Check(!scr.CanQuickSaveNow && !scr.PressF5(), "F5：正在拖动时不响应");
            scr.Dragging = null;
            scr.CancelSelection();
        }
        else Check(false, "F5：找不到可拖动的物品");
        scr.BeginDialogueForTest("第一句", "第二句");
        Check(!scr.CanQuickSaveNow && !scr.PressF5(), "F5：对话进行中不响应");
        scr.EndDialogueForTest();
        Check(SnapshotAll() == beforeBlocked, "F5：被挡住时没有写入任何槽位");
        Check(!scr.HasButtonWithName("hotkey") && !PlayerPrefs.HasKey("save_hotkey"),
              "F5：固定键位、无入口、不写本地键位设置");

        // ---------- ⑧ 截图内容：包含容器与机械窗、不含系统覆盖层 ----------
        if (PotOf(st) == null) st.FillGmCookKit(out _, out _);
        scr.Refresh();
        var baseShot = scr.CaptureMainShotPng();
        var bagItem = st.Items.Find(i => i.Def != null && i.Def.IsContainer);
        if (bagItem == null) bagItem = st.Items.Find(i => i.Def != null && !string.IsNullOrEmpty(i.Def.InnerGrid));
        var potItem = PotOf(st);
        if (bagItem != null && potItem != null)
        {
            scr.OpenContainer(bagItem);
            var withBag = scr.CaptureMainShotPng();
            scr.CloseAllContainer();
            scr.UsePrimary(potItem);
            var withMachine = scr.CaptureMainShotPng();
            Check(baseShot != null && withBag != null && withMachine != null && !withBag.SequenceEqual(baseShot),
                  "截图：包含当时已打开的容器窗口");
            Check(!withMachine.SequenceEqual(baseShot), "截图：包含当时已打开的机械窗");
            scr.OpenContainer(bagItem);
            var bagAndMachine = scr.CaptureMainShotPng();
            scr.PressButton("hud-menu");
            var withMenu = scr.CaptureMainShotPng();
            scr.ShowToast("测试提示条");
            var withToast = scr.CaptureMainShotPng();
            scr.ToggleGm();
            var withGm = scr.CaptureMainShotPng();
            scr.HideGm();
            scr.CloseSystemMenu();
            scr.CloseAllContainer();
            scr.CloseMachineForTest();
            Check(withMenu.SequenceEqual(bagAndMachine), "截图：不含系统菜单");
            Check(withToast.SequenceEqual(withMenu), "截图：不含提示条");
            Check(withGm.SequenceEqual(withMenu), "截图：不含 GM 面板");
            // 存档槽列表/确认弹窗也不在截图里
            var preOverlay = scr.CaptureMainShotPng();
            scr.OpenSystemMenu();
            scr.OpenSlots(CounterScreen.SlotsMode.Save, CounterScreen.SlotsOrigin.Menu);
            var withSlots = scr.CaptureMainShotPng();
            scr.ShowConfirm(CounterScreen.ConfirmKind.SaveOverwrite, 1);
            var withConfirm = scr.CaptureMainShotPng();
            scr.CancelConfirm();
            scr.CloseSlots();
            scr.CloseSystemMenu();
            Check(withSlots.SequenceEqual(preOverlay) && withConfirm.SequenceEqual(preOverlay),
                  "截图：不含存档槽列表与确认弹窗");
        }
        else Check(false, "截图：主场景缺少容器或魔锅演示件");

        // ---------- ⑨ 自动保存（过夜）与失败提示 ----------
        var autoBefore = SaveSystem.Inspect(1);
        var autoBeforeJson = File.ReadAllBytes(SaveSystem.JsonPath(1));
        var dayBefore = st.Day;
        st.Opened = false; st.NightStage = 1;        // SY-19 v2：先进入夜间才能睡（白天禁睡）
        scr.ClickSleep();
        var autoInfo = SaveSystem.Inspect(1);
        Check(st.Day == dayBefore + 1 && autoInfo.Day == dayBefore + 1 && PngIs480x270(1)
              && !File.ReadAllBytes(SaveSystem.JsonPath(1)).SequenceEqual(autoBeforeJson),
              "自动保存：过夜进入下一天时静默写入当前槽位");
        Check(scr.ToastNow != "自动保存失败", "自动保存：成功不飘字");
        var autoFailBefore = SnapshotAll();
        SaveSystem.SimulateWriteFailure = true;
        var dayBeforeFail = st.Day;
        st.Opened = false; st.NightStage = 1;        // SY-19 v2：先进入夜间才能睡
        scr.ClickSleep();
        SaveSystem.SimulateWriteFailure = false;
        Check(st.Day == dayBeforeFail + 1 && scr.ToastNow == "自动保存失败",
              "自动保存失败：飘字「自动保存失败」，游戏继续");
        Check(SnapshotAll() == autoFailBefore, "自动保存失败：当前槽位保留上一次的 JSON 与 PNG");

        // ---------- ⑩ 游戏内载入（确认）、载入不写任何槽位 ----------
        var beforeLoad = SnapshotAll();
        scr.PressButton("hud-menu");
        scr.PressButton("menu-load");
        Check(scr.SlotsOpenNow && scr.SlotsTitleNow == "选择要载入的存档", "系统菜单：【载入游戏】打开槽位列表（载入模式）");
        Check(scr.SlotRowCurrentMark(1), "载入列表（游戏内）：当前槽位行加「当前」标记");
        scr.PressButton("slot-row-3");
        Check(scr.ConfirmOpenNow && scr.ConfirmTextNow.Contains("载入槽位 3") && scr.ConfirmOkNow == "载入",
              "游戏内载入：先弹确认弹窗");
        scr.PressButton("confirm-cancel");
        Check(!scr.ConfirmOpenNow && scr.SlotsOpenNow, "取消载入：回到槽位列表");
        scr.PressButton("slot-row-3");
        scr.PressButton("confirm-ok");
        Check(st.Day == 5 && scr.CurrentSlotNow == 3 && scr.CardDayNow.Contains("第 5 天")
              && !scr.SlotsOpenNow && !scr.SysMenuOpen && !scr.ConfirmOpenNow,
              "确认载入：恢复槽位 3（第 5 天）并关闭所有浮层");
        Check(SnapshotAll() == beforeLoad, "载入：不写任何槽位、不改任何截图");

        // ---------- ⑪ 返回标题（确认）与标题载入（不确认） ----------
        scr.PressButton("hud-menu");
        scr.PressButton("menu-back-title");
        Check(scr.ConfirmOpenNow && scr.ConfirmTextNow == "返回标题？当前未保存的进度将丢失。" && scr.ConfirmOkNow == "返回标题",
              "返回标题：先弹确认弹窗");
        scr.PressButton("confirm-cancel");
        Check(!scr.ConfirmOpenNow && scr.SysMenuOpen, "取消返回标题：留在系统菜单");
        scr.PressButton("menu-back-title");
        scr.PressButton("confirm-ok");
        Check(scr.AtTitleNow && scr.TitleVisible && scr.CurrentSlotNow == 0,
              "确认返回标题：回到标题并清空当前槽位");
        scr.PressButton("title-load");
        Check(!scr.SlotRowCurrentMark(1) && !scr.SlotRowCurrentMark(3), "标题画面的槽位列表没有「当前」标记");
        var beforeTitleLoad = SnapshotAll();
        scr.PressButton("slot-row-1");
        Check(!scr.AtTitleNow && !scr.ConfirmOpenNow && !scr.SlotsOpenNow && scr.CurrentSlotNow == 1
              && st.Day == autoInfo.Day,
              "标题载入：选可读槽位直接载入（不弹确认）");
        Check(SnapshotAll() == beforeTitleLoad, "标题载入：不写任何槽位");

        // ---------- ⑫ 新游戏（选槽） ----------
        scr.ReturnToTitle();
        scr.PressButton("title-new");
        Check(scr.SlotsOpenNow && scr.SlotsTitleNow == "选择新游戏的存档槽", "新游戏：打开槽位列表（新游戏模式）");
        var slot1BeforeNew = SnapshotAll();
        scr.PressButton("slot-row-1");
        Check(scr.ConfirmOpenNow && scr.ConfirmTextNow.Contains("槽位 1 已有存档文件")
              && scr.ConfirmTextNow.Contains("开始新游戏会覆盖它") && scr.ConfirmOkNow == "开始新游戏",
              "新游戏：选已有存档文件的槽位先弹覆盖确认");
        scr.PressButton("confirm-cancel");
        Check(scr.SlotsOpenNow && SaveSystem.Inspect(1).Day == autoInfo.Day && SnapshotAll() == slot1BeforeNew,
              "取消新游戏覆盖：回槽位列表且原存档不变");
        scr.PressButton("slot-row-4");
        Check(scr.ProfessionOpenNow, "新游戏：选空槽后进入职业三选一");
        scr.PressButton("profession-card-100001");
        Check(!scr.AtTitleNow && st.Day == 1 && st.Cash == 1000 && !st.Opened && scr.CurrentSlotNow == 4,
              "新游戏：选空槽 4 写入第 1 天初始状态并进入柜台");
        Check(SaveSystem.Inspect(4).Status == SaveSlotStatus.Readable && SaveSystem.Inspect(4).Day == 1
              && SaveSystem.Inspect(4).Cash == 1000 && PngIs480x270(4),
              "新游戏：槽位 4 已写入第 1 天初始状态与截图");
        // 新游戏覆盖已有槽位（确认后替换）
        scr.ReturnToTitle();
        scr.PressButton("title-new");
        scr.PressButton("slot-row-4");
        Check(scr.ConfirmOpenNow, "新游戏覆盖：选已有槽位先确认");
        scr.PressButton("confirm-ok");
        Check(scr.ProfessionOpenNow, "新游戏覆盖：确认后进入职业三选一");
        scr.PressButton("profession-card-100002");
        Check(!scr.AtTitleNow && scr.CurrentSlotNow == 4 && SaveSystem.Inspect(4).Day == 1,
              "新游戏覆盖：确认后替换该槽位并进入");
        // 新游戏初始写入失败
        scr.ReturnToTitle();
        scr.PressButton("title-new");
        scr.PressButton("slot-row-5");
        SaveSystem.SimulateWriteFailure = true;
        scr.PressButton("profession-card-100003");
        SaveSystem.SimulateWriteFailure = false;
        Check(scr.AtTitleNow && scr.SlotsOpenNow && !File.Exists(SaveSystem.JsonPath(5)) && scr.ToastNow == "保存失败",
              "新游戏初始写入失败：飘字「保存失败」、留在槽位列表、空槽仍为空");
        scr.PressButton("slots-close");
        // 新游戏覆盖已有槽位写入失败：旧内容保留
        scr.PressButton("title-new");
        var beforeCoverFail = SnapshotAll();
        scr.PressButton("slot-row-1");
        scr.PressButton("confirm-ok");
        SaveSystem.SimulateWriteFailure = true;
        scr.PressButton("profession-card-100001");
        SaveSystem.SimulateWriteFailure = false;
        Check(scr.SlotsOpenNow && scr.AtTitleNow && SnapshotAll() == beforeCoverFail && scr.ToastNow == "保存失败",
              "新游戏覆盖失败：旧 JSON 与旧 PNG 保留、留在槽位列表");
        scr.PressButton("slots-close");

        // ---------- ⑬ 本局结束：不写存档，【读档】直接载入 ----------
        scr.PressButton("title-continue");
        Check(!scr.AtTitleNow, "本局结束前：继续游戏进入柜台");
        var beforeGameOver = SnapshotAll();
        scr.EndRunForTest();
        Check(scr.SettleVisible && st.GameOver, "本局结束：显示结算画面");
        Check(SnapshotAll() == beforeGameOver, "本局结束：不写任何槽位");
        Check(scr.HasButtonWithName("settle-load") && scr.HasButtonWithName("settle-quit")
              && scr.ButtonLabelOf("settle-load") == "读档" && scr.ButtonLabelOf("settle-quit") == "退出",
              "本局结束画面：有【读档】【退出】两个按钮");
        scr.PressButton("settle-load");
        Check(scr.SlotsOpenNow && scr.SlotsModeNow == "Load", "本局结束【读档】：打开槽位列表（载入模式）");
        var curSlot = scr.CurrentSlotNow;
        Check(scr.SlotRowCurrentMark(curSlot), "本局结束【读档】：当前槽位行加「当前」标记");
        scr.PressButton("slot-row-8");
        Check(scr.ToastNow.Contains("存档损坏，无法载入") && scr.SlotsOpenNow, "本局结束【读档】：损坏槽只提示、不载入");
        var beforeSettleLoad = SnapshotAll();
        scr.PressButton("slot-row-3");
        Check(!scr.AtTitleNow && !st.GameOver && !scr.SettleVisible && scr.CurrentSlotNow == 3
              && !scr.ConfirmOpenNow && !scr.SlotsOpenNow && st.Day == 5,
              "本局结束【读档】：选可读槽位直接载入（不弹确认），结算画面解除");
        Check(SnapshotAll() == beforeSettleLoad, "本局结束【读档】：不写任何槽位、不改截图");

        // ---------- ⑭ 标题置灰规则 / 仅不可读存档 / 全空 ----------
        SaveSystem.DeleteAllForTest();
        File.WriteAllText(SaveSystem.JsonPath(8), "{bad", new UTF8Encoding(false));
        scr.ReturnToTitle();
        Check(!scr.TitleContinueEnabled && scr.TitleLoadEnabled,
              "标题：只有不可读存档文件时【继续游戏】置灰、【载入游戏】可用");
        scr.PressButton("title-load");
        scr.PressButton("slot-row-8");
        Check(scr.ToastNow.Contains("存档损坏，无法载入"), "损坏槽仍可单击并提示");
        scr.PressButton("slots-close");
        scr.ClearSaveSlotsForTest();
        scr.ReturnToTitle();
        Check(!scr.TitleContinueEnabled && !scr.TitleLoadEnabled,
              "标题：没有可读存档时【继续游戏】置灰，没有 JSON 文件时【载入游戏】置灰");
        // 只有 PNG 没有 JSON 不算存档
        File.WriteAllBytes(SaveSystem.PngPath(2), MakePng(Color.white));
        scr.ReturnToTitle();
        Check(SaveSystem.Inspect(2).Status == SaveSlotStatus.Empty && !scr.TitleLoadEnabled,
              "标题：只有 PNG 没有 JSON 仍算空槽（【载入游戏】保持置灰）");
        File.Delete(SaveSystem.PngPath(2));
        scr.PressButton("title-continue");
        Check(scr.AtTitleNow && scr.TitleVisible, "置灰的【继续游戏】单击无效");
        scr.PressButton("title-load");
        Check(scr.AtTitleNow && !scr.SlotsOpenNow, "置灰的【载入游戏】单击无效");
        // 没有存档时仍可新游戏选空槽 5 开局
        scr.PressButton("title-new");
        scr.PressButton("slot-row-5");
        scr.PressButton("profession-card-100001");
        Check(!scr.AtTitleNow && SaveSystem.Inspect(5).Day == 1 && scr.CurrentSlotNow == 5 && st.Cash == 1000,
              "没有存档时仍可【新游戏】选空槽 5 开局");
        // 本局结束【读档】在全空时仍打开槽位列表（10 格均为空）
        SaveSystem.DeleteAllForTest();
        scr.EndRunForTest();
        scr.PressButton("settle-load");
        var allEmpty = scr.SlotsOpenNow && scr.SlotsTitleNow == "选择要载入的存档";
        for (var i = 1; i <= 10; i++)
            if (scr.SlotRowDayText(i) != "空" || !scr.SlotRowDisabled(i)) allEmpty = false;
        Check(allEmpty, "本局结束【读档】：没有 JSON 文件时仍打开列表，10 个槽位均为「空」且置灰");
        scr.PressButton("slots-close");
        Check(scr.SettleVisible && st.GameOver, "关闭读档列表：回到本局结束画面");

        var gmUiMsg = scr.GmApply("add_cook_kit", "");
        Check(gmUiMsg.Contains("GM 储存区") && gmUiMsg.Contains("已放入")
              && st.Items.Exists(i => i.Def != null && i.Def.Id == DemoState.GmStoreItemId),
              "GM 面板：执行「添加全部烹饪测试物品」把 GM 储存区与物品加进当前局（" + gmUiMsg + "）");

        // 回归（2026-12-19 本人反馈）：GM 炼金储存区（40×20 大窗口）拖一下就飞出屏幕、再也找不回来
        var gmAlchMsg = scr.GmApply("add_alchemy_kit", "");
        Check(gmAlchMsg.Contains("GM 储存区") && gmAlchMsg.Contains("已放入"),
              "GM 面板：执行「添加全部炼金测试物品」创建/复用 GM 储存区（" + gmAlchMsg + "）");
        Check(st.Items.Exists(i => i.Def != null && i.Def.Id == DemoState.GmStoreItemId)
              && st.Items.Exists(i => i.Def != null && i.Def.Id == DemoState.GmAlchemyStoreItemId),
              "GM 面板：烹饪与炼金是两个不同的 GM 储藏区（30199 烹饪／30198 炼金）");
        var gmBoxNow = st.Items.Find(i => i.Def != null && i.Def.Id == DemoState.GmAlchemyStoreItemId);
        if (gmBoxNow != null && scr.IsWindowOpen(gmBoxNow))
        {
            var gmHoverItem = st.Items.Find(i => i.Zone == Zone.Bag && i.Parent == gmBoxNow.Id && i.Def != null);
            if (gmHoverItem != null)
            {
                var hoverPt = scr.ItemViewScreenPoint(gmHoverItem);
                Check(scr.ItemAt(hoverPt) == gmHoverItem, "GM 炼金储存区：物品图标能被悬停命中");
                scr.ShowTipAt(gmHoverItem, hoverPt);
                Check(scr.TooltipOn && scr.TooltipText.Contains(gmHoverItem.Name) && scr.TooltipAboveWindow(gmBoxNow),
                      "GM 炼金储存区：悬停物品图标弹出详情卡（显示在储藏区窗口之上）");
                scr.HideTip();
            }
            else Check(false, "GM 炼金储存区：找不到可悬停的测试物品");
            var gmP0 = scr.WinPosOf(gmBoxNow);
            Check(scr.StartWindowDragAtCanvas(scr.WindowTitleCanvasPoint(gmBoxNow)), "GM 储存区窗口：按住标题栏");
            scr.DragWindowBy(new Vector2(40f, 30f));
            scr.DragWindowBy(new Vector2(80f, 60f));
            var gmP1 = scr.WinPosOf(gmBoxNow);
            Check(Mathf.Abs(gmP1.x - (gmP0.x + 80f)) < 0.5f && Mathf.Abs(gmP1.y - (gmP0.y + 60f)) < 0.5f,
                  $"GM 储存区窗口跟手：累计位移不重复叠加（{gmP0} → {gmP1}）");
            scr.DragWindowBy(new Vector2(99999f, 99999f));
            var gmP2 = scr.WinPosOf(gmBoxNow);
            var gmStage = UiSkin.Stage;
            Check(gmP2.x >= 0f && gmP2.y >= 0f && gmP2.x <= gmStage.x && gmP2.y <= gmStage.y
                  && scr.StartWindowDragAtCanvas(scr.WindowTitleCanvasPoint(gmBoxNow)),
                  $"GM 储存区窗口拖不出屏、标题栏还能抓回来（{gmP2}）");
            scr.EndWindowDrag();
        }
        else Check(false, "GM 储存区：炼金套件创建后自动打开 40×20 窗口");

        // 清理测试现场
        SaveSystem.DeleteAllForTest();
        scr.ReturnToTitle();
    }
}
