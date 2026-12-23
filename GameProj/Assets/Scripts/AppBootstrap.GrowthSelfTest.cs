using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    /// <summary>13 篇第三版《熟练度与升级》自测：表／折算／封顶／升级购买／交付／存档往返／状态页／item_effect.proficiency。</summary>
    static void SelfTestGrowth(CounterScreen scr, DemoState st, Action<bool, string> Check)
    {
        scr.EnterGameForTest();

        // ---------- 表 ----------
        Check(Tables.SkillLines.Count == 3 && Tables.SkillLine(230001)?.Name == "魔法烹饪"
              && Tables.SkillLine(230002)?.Name == "炼金术" && Tables.SkillLine(230003)?.Name == "锻造",
              "表：skill_line 三条生产线（230001 烹饪／230002 炼金／230003 锻造）");
        Check(Tables.Proficiencies.Count == 12 && Tables.Prof(230001, 1)?.ExpToNext == 60
              && Tables.Prof(230001, 2)?.ExpToNext == 150 && Tables.Prof(230001, 3)?.ExpToNext == 300
              && Tables.Prof(230001, 4)?.ExpToNext == 0
              && Tables.Prof(230002, 1) != null && Tables.Prof(230003, 1) != null,
              "表：proficiency 12 档（三条线各 4 级，阈值 60／150／300，最高级 0）");
        Check(Tables.Craft(110001).SkillIds[0] == 230001 && Tables.Craft(110002).SkillIds[0] == 230002
              && Tables.Craft(110003).SkillIds[0] == 230003
              && Tables.SkillLine(230001).ValuePerExp == 10 && Tables.SkillLine(230002).ValuePerExp == 10
              && Tables.SkillLine(230003).ValuePerExp == 10,
              "表：craft.skill_ids 指向 skill_line.id；三条线 value_per_exp=10");

        // ---------- 折算 ----------
        Check(GrowthEngine.ExpFromValue(60, 10) == 6 && GrowthEngine.ExpFromValue(5, 10) == 1
              && GrowthEngine.ExpFromValue(149, 10) == 14,
              "折算：n=max(1,floor(V/value_per_exp))（60→6、5→1、149→14）");

        // ---------- 成长线默认开启；未拿过经验前端隐藏，拿过任意经验后显示 ----------
        var sOpen = DemoState.CreateDemo();
        sOpen.Items.Clear();
        Check(DemoState.IsSkillLineEnabled(sOpen, 230001)
              && DemoState.IsSkillLineEnabled(sOpen, 230002)
              && DemoState.IsSkillLineEnabled(sOpen, 230003),
              "成长线：三条生产线默认全部开启（无需道具、不判断机械）");
        Check(!DemoState.IsSkillLineVisible(sOpen, 230001)
              && !DemoState.IsSkillLineVisible(sOpen, 230002)
              && !DemoState.IsSkillLineVisible(sOpen, 230003),
              "成长线：未拿过任何经验的线前端不显示");
        GrowthEngine.AddExp(sOpen, 230002, 1);
        Check(DemoState.IsSkillLineVisible(sOpen, 230002)
              && !DemoState.IsSkillLineVisible(sOpen, 230001),
              "成长线：拿过任意数值经验后该线才显示（其它未得经验的线仍隐藏）");
        var foodDef = Tables.Item(30201);
        Check(foodDef != null && GrowthEngine.ExpForOutput(230001, foodDef.Id, 1, 2)
              == GrowthEngine.ExpFromValue(foodDef.PriceSell * GrowthEngine.QualityMultiplier(2), 10),
              "折算：V=item.price_sell × quality.multiplier（菜品品质倍率参与经验）");
        var liquidDef = Tables.Item(30027);
        Check(liquidDef != null && liquidDef.LiquidMl > 0
              && Math.Abs(GrowthEngine.OutputValue(liquidDef.Id, 1, 1, liquidDef.LiquidMl * 2)
                          - liquidDef.PriceSell * GrowthEngine.QualityMultiplier(1) * 2) < 0.0001,
              "折算：液体产物按实际 ml ÷ item.liquid_ml 计（2 份 = 2 倍价值）");

        // ---------- 封顶＋自动升级、不进位不结转、满级 ----------
        var sCap = DemoState.CreateDemo();
        sCap.SkillLevels[230001] = 1; sCap.SkillExps[230001] = 50;
        var cashBeforeAuto = sCap.Cash;
        var itemsBeforeAuto = sCap.Items.Count;
        var added = GrowthEngine.AddExp(sCap, 230001, 20);
        Check(added == 10 && sCap.SkillLevelOf(230001) == 2 && sCap.SkillExps[230001] == 0
              && sCap.Cash == cashBeforeAuto && sCap.Items.Count == itemsBeforeAuto,
              "自动升级：50+20 截到 60（实际 +10）→ 等级 2、经验归零、不花钱、不交付物品");
        sCap.SkillLevels[230003] = 4; sCap.SkillExps[230003] = 0;
        Check(GrowthEngine.AddExp(sCap, 230003, 99) == 0 && sCap.SkillExps[230003] == 0,
              "满级：最高级行经验恒 0，不再累积");
        Check(GrowthEngine.AddExp(sCap, 999999, 10) == 0,
              "查无线：不存在的成长线本次请求不产生任何变化");

        // ---------- 等级效果：品质档上限（min(判定, 等级)）与等级门槛 ----------
        var sQ = FreshCooking();
        var potQ = PotOf(sQ);
        var msQ = CraftEngine.MachineOf(sQ, potQ);
        var recipeQ = RecipeRegistry.Recipe(120001);
        sQ.SetCraftLevel(CraftEngine.CookCraftId, 4);
        var q4 = CraftEngine.QualityLevelFor(sQ, msQ, recipeQ, 2, false, 0);
        sQ.SetCraftLevel(CraftEngine.CookCraftId, 1);
        var q1 = CraftEngine.QualityLevelFor(sQ, msQ, recipeQ, 2, false, 0);
        Check(q4 >= q1 && q1 <= 1, $"品质档上限：1 级时成品最终品质档被压到 ≤1（4 级判定 {q4} → 1 级 {q1}）");

        // ---------- 状态页成长线列表（仅显示拿过经验的线；无【升级】按钮） ----------
        st.GameOver = false; st.Day = 1; st.Cash = 5000;
        st.Items.RemoveAll(i => i.Zone == Zone.Floor);
        st.SkillLevels.Clear(); st.SkillExps.Clear();
        var opened = scr.PressButton("day-open");
        var toStatus = scr.PressButton("day-tab-status");
        var lines = scr.DayGrowthLinesNow;
        Check(opened && toStatus && scr.DayOpen && scr.DayTabNow == 2 && lines.Count == 0,
              "状态页：三条线默认开启但都没拿过经验 → 成长线列表为空（给玩家不显示）");
        st.SkillLevels[230001] = 2; st.SkillExps[230001] = 0;
        st.SkillLevels[230002] = 1; st.SkillExps[230002] = 10;
        st.SkillLevels[230003] = 4; st.SkillExps[230003] = 0;
        scr.Refresh();
        lines = scr.DayGrowthLinesNow;
        Check(lines.Count == 3 && lines[0].Contains("魔法烹饪") && lines[0].Contains("第 2 级")
              && lines[0].Contains("经验 0／150")
              && lines[1].Contains("炼金术") && lines[1].Contains("经验 10／60")
              && lines[2].Contains("锻造") && lines[2].Contains("已满级"),
              "状态页：拿过经验的线按 skill_line.id 升序显示（升级后经验 0／新阈值、满级写「已满级」）");
        Check(!scr.HasButton("day-upgrade-230001") && !scr.HasButton("day-upgrade-230002")
              && !scr.HasButton("day-upgrade-230003"),
              "状态页：不再有【升级】按钮（达到即自动升级、不花钱）");
        scr.PressButton("day-close");
        Check(!scr.DayOpen, "日程弹窗 ✕ 关闭");

        // ---------- 04 篇补全：夜间报告四项、日历提示条、欠费横条 ----------
        st.Day = 1; st.Owed = 0; st.OwedSinceDay = 0; st.CustomersToday = 4;
        st.DayDeals = 3; st.DayIncome = 270; st.DaySpend = 49; st.CustomersDone = 2;
        st.RollNightReport();
        Check(st.LastNightDeals == 3 && st.LastNightIncome == 270 && st.LastNightSpend == 49
              && st.LastNightGuests == 2 && st.DayDeals == 0 && st.DayIncome == 0 && st.DaySpend == 0,
              "04 夜间报告：过夜把当天记成「昨天」四项，新的一天累计清零");
        scr.PressButton("day-open");
        scr.PressButton("day-tab-night");
        var nt = scr.DayNightTextNow;
        Check(nt.Contains("成交 3 笔 · 进账 270 μ · 花出 49 μ") && nt.Contains("接待 2 位客人")
              && nt.Contains("预计来客 4 位（店铺等级 1）") && nt.Contains("距缴费还有 6 天"),
              "04 夜间报告页：昨天四项＋今天预计来客/店铺等级/距缴费");
        st.Day = 7; st.Owed = 50; st.OwedSinceDay = 7;
        scr.Refresh();
        Check(scr.DayHintTextNow == "欠 50 μ，下一期必须付清"
              && scr.DayNightTextNow.Contains("今天缴费 ·") && scr.DayNightTextNow.Contains("欠 50 μ 未清")
              && scr.DayOwedBarVisible,
              "04 日历／夜间报告：欠费时底部提示「欠 X μ，下一期必须付清」、今天缴费行、欠费横条出现");
        st.Owed = 0; st.OwedSinceDay = 0;
        scr.Refresh();
        Check(scr.DayHintTextNow.StartsWith("今天缴费 · ") && !scr.DayOwedBarVisible,
              "04 日历：缴费日底部提示「今天缴费 · X μ」，无欠费不显示横条");
        st.Day = 6;
        scr.Refresh();
        Check(scr.DayHintTextNow == "距缴费还有 1 天", "04 日历：平常日子底部提示「距缴费还有 X 天」");
        scr.PressButton("day-close");
        st.Day = 1;

        // ---------- item_effect.proficiency ----------
        st.SkillLevels[230001] = 1; st.SkillExps[230001] = 0;
        var effectDef = Tables.EffectsOf(30500);
        var profEffect = effectDef.Find(e => e.EffectType == "proficiency");
        Check(profEffect != null && ItemRules.ParamInt(profEffect.EffectParams, "line_id", 0) == 230001
              && ItemRules.ParamInt(profEffect.EffectParams, "exp", 0) == 10,
              "item_effect.proficiency：参数 line_id=230001;exp=10 可读");
        var scroll = st.PlaceFree(Zone.Floor, 30500);
        scr.Refresh();
        var used = scr.UsePrimary(scroll);
        Check(used && st.SkillExpOf(230001) == 10 && scr.ToastNow.Contains("熟练度 +10"),
              "item_effect.proficiency：使用物品给指定成长线加 exp 点经验并飘字");
        st.SkillExps[230001] = 55;
        var scroll2 = st.PlaceFree(Zone.Floor, 30500);
        scr.Refresh();
        scr.UsePrimary(scroll2);
        Check(st.SkillLevelOf(230001) == 2 && st.SkillExpOf(230001) == 0
              && scr.ToastNow.Contains("升到第 2 级"),
              "item_effect.proficiency：效果触发的成长到阈值自动升级（55+10→等级 2、经验归零、不结转）");

        // ---------- 存档往返（按 skill_line.id）与旧档兼容 ----------
        var sA = DemoState.CreateDemo();
        sA.SkillLevels[230001] = 3; sA.SkillExps[230001] = 42;
        sA.SkillLevels[230002] = 2; sA.SkillExps[230002] = 7;
        var png = new byte[] { 1, 2, 3 };
        var at = new DateTime(2026, 12, 23, 10, 0, 0);
        var wrote = SaveSystem.TryWrite(8, sA, png, at, null, out var werr);
        var sB = DemoState.CreateDemo();
        var restored = SaveSystem.TryRestore(8, sB, out var info8, out var rerr);
        Check(wrote && restored && info8.Status == SaveSlotStatus.Readable
              && sB.SkillLevels[230001] == 3 && sB.SkillExps[230001] == 42
              && sB.SkillLevels[230002] == 2 && sB.SkillExps[230002] == 7,
              "存档往返：各成长线等级与经验按 skill_line.id 保存并恢复（" + werr + rerr + "）");

        var dtoOld = SaveSystem.BuildDto(sA, null);
        dtoOld.SkillLevels = null;
        dtoOld.SkillExps = null;
        dtoOld.CraftLevels = new Dictionary<int, int> { { 110001, 2 } };
        dtoOld.CraftExps = new Dictionary<int, int> { { 110001, 33 } };
        var oldJson = SaveSystem.BuildJsonFromDto(dtoOld, at);
        File.WriteAllText(SaveSystem.JsonPath(9), oldJson);
        var sOld = DemoState.CreateDemo();
        var oldOk = SaveSystem.TryRestore(9, sOld, out var info9, out var oldErr);
        Check(oldOk && info9.Status == SaveSlotStatus.Readable
              && sOld.SkillLevels[230001] == 2 && sOld.SkillExps[230001] == 33,
              "旧档兼容：只有 CraftLevels/CraftExps(按 craft_id) 的旧档 → 迁到该 craft 接入的 skill_line.id（" + oldErr + "）");
    }
}
