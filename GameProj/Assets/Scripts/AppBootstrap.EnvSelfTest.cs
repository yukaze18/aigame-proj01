using System;
using System.Collections.Generic;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    /// <summary>17 篇《环境状态》引擎自测：表、固定/随机排期、互斥与上限、冷却、价格④、权重、日历、存档。</summary>
    static void SelfTestEnv(CounterScreen scr, DemoState st, Action<bool, string> Check)
    {
        var oldMax = Tables.GInt("env_active_max", 3);
        var oldRpd = Tables.GInt("env_random_per_day", 1);
        try
        {
            Tables.Globals["env_active_max"] = "3";
            Tables.Globals["env_random_per_day"] = "0";

            // 表：18 状态 / 18 价格效果 / global 两键 / 8 本 document + book 标签
            var allHavePrice = true;
            foreach (var id in Tables.EnvStates.Keys)
            {
                var has = false;
                foreach (var e in Tables.EnvEffectsOf(id))
                    if (e.EffectKind == "price") { has = true; break; }
                if (!has) allHavePrice = false;
            }
            Check(Tables.EnvStates.Count == 18 && Tables.EnvEffectsOf(64001).Count == 1 && allHavePrice,
                  "17 篇表：env_state 18 条、env_effect 18 条、每个状态至少一条 price 效果");
            Check(oldMax == 3 && oldRpd == 1 && Tables.GInt("env_active_max", 0) == 3,
                  "17 篇表：global.env_active_max=3、env_random_per_day=1");
            var booksOk = true;
            for (var id = 30051; id <= 30058; id++)
            {
                var def = Tables.Item(id);
                if (def == null || def.Kind != "document" || !ItemRules.HasTag(def, "book")) booksOk = false;
            }
            Check(booksOk && Tables.Item(30044) != null && ItemRules.HasTag(Tables.Item(30044), "book")
                  && ItemRules.HasTag(Tables.Item(30019), "book"),
                  "17 篇表：30051–30058 八本 document 书＋30044／配方书带 book 标签");

            // 固定排期 + 同组互斥 + 未来展开（固定优先、随机按剩余天数）
            var s = DemoState.CreateDemo();
            s.Day = 10; s.EnvDayStamped = 10;
            s.EnvActiveRemaining.Clear(); s.EnvCooldownUntil.Clear();
            s.EnvActiveRemaining[64008] = 3;
            var a10 = EnvEngine.ProjectedActive(s, 10);
            Check(a10.Exists(x => x.Id == 64002) && a10.Exists(x => x.Id == 64008) && !a10.Exists(x => x.Id == 64003),
                  "环境排期：第 10 天教皇出巡生效、同组贵族施舍被挡、随机魔物潮余 3 天同时生效");
            var a12 = EnvEngine.ProjectedActive(s, 12);
            Check(a12.Exists(x => x.Id == 64002) && a12.Exists(x => x.Id == 64008),
                  "环境排期：第 12 天教皇出巡仍在、魔物潮按剩余天数展开仍生效");
            var a13 = EnvEngine.ProjectedActive(s, 13);
            Check(a13.Exists(x => x.Id == 64003) && a13.Exists(x => x.Id == 64011) && !a13.Exists(x => x.Id == 64002)
                  && !a13.Exists(x => x.Id == 64008),
                  "环境排期：第 13 天教皇出巡与魔物潮结束，贵族施舍、商路中断生效");

            // 固定优先：与当天固定同组的随机状态当天立即结束，并进入冷却
            var s2 = DemoState.CreateDemo();
            s2.EnvActiveRemaining.Clear(); s2.EnvCooldownUntil.Clear();
            s2.Day = 9; s2.EnvDayStamped = 9; s2.EnvActiveRemaining[64001] = 5;
            s2.Day = 10; EnvEngine.OnNewDay(s2);
            Check(!s2.EnvActiveRemaining.ContainsKey(64001) && s2.EnvCooldownUntil.TryGetValue(64001, out var cd2) && cd2 == 16,
                  "固定优先：第 10 天教皇出巡把同组丰饶季结束，冷却到第 16 天");
            Check(EnvEngine.ActiveToday(s2).Exists(x => x.Id == 64002),
                  "固定优先：结束随机后当天固定状态进入生效集合");

            // 同日上限：按 priority 从大到小、同优先级 id 升序截到 env_active_max
            var s3 = DemoState.CreateDemo();
            s3.EnvActiveRemaining.Clear(); s3.EnvCooldownUntil.Clear();
            s3.Day = 10; s3.EnvDayStamped = 10;
            s3.EnvActiveRemaining[64008] = 3; s3.EnvActiveRemaining[64004] = 3; s3.EnvActiveRemaining[64012] = 3;
            s3.Day = 11; EnvEngine.OnNewDay(s3);
            var act3 = EnvEngine.ActiveToday(s3);
            Check(act3.Count == 3 && act3.Exists(x => x.Id == 64002) && act3.Exists(x => x.Id == 64008)
                  && act3.Exists(x => x.Id == 64004) && !act3.Exists(x => x.Id == 64012),
                  "同日上限：第 11 天固定教皇出巡＋魔物潮＋商会药品特卖生效，旧货大拍卖被截掉");
            Check(!s3.EnvActiveRemaining.ContainsKey(64012) && s3.EnvCooldownUntil.TryGetValue(64012, out var cd3) && cd3 == 19,
                  "同日上限：被截掉的随机状态结束并进入冷却（第 19 天可再抽）");

            // 随机抽取与冷却
            Tables.Globals["env_random_per_day"] = "1";
            var s4 = DemoState.CreateDemo();
            s4.EnvActiveRemaining.Clear(); s4.EnvCooldownUntil.Clear();
            s4.Day = 3; s4.EnvDayStamped = 0;
            EnvEngine.EnsureDay(s4);
            Check(s4.EnvActiveRemaining.ContainsKey(64001) && s4.EnvActiveRemaining[64001] == 2,
                  "随机抽取：第 3 天只有丰饶季可抽，抽中后持续 2 天");
            s4.Day = 4; EnvEngine.OnNewDay(s4);
            Check(s4.EnvActiveRemaining.TryGetValue(64001, out var r4) && r4 == 1,
                  "随机持续：第 4 天丰饶季剩余 1 天");
            s4.Day = 5; EnvEngine.OnNewDay(s4);
            Check(!s4.EnvActiveRemaining.ContainsKey(64001) && s4.EnvCooldownUntil.TryGetValue(64001, out var cd4) && cd4 == 11,
                  "随机冷却：丰饶季第 5 天结束，冷却到第 11 天可再抽");
            Tables.Globals["env_random_per_day"] = "0";
            s4.Day = 11; EnvEngine.OnNewDay(s4);
            Check(!s4.EnvCooldownUntil.ContainsKey(64001),
                  "随机冷却：到可再抽日（第 11 天）冷却记录清除");
            s4.Day = 16; s4.EnvDayStamped = 15;
            foreach (var es in Tables.EnvStates.Values)
                if (es.TriggerKind == "random" && es.Id != 64001) s4.EnvCooldownUntil[es.Id] = 999;
            s4.EnvActiveRemaining.Clear(); s4.EnvDayStamped = 0;
            Tables.Globals["env_random_per_day"] = "1";
            EnvEngine.EnsureDay(s4);
            Check(s4.EnvActiveRemaining.ContainsKey(64001),
                  "随机冷却：第 11 天冷却结束后丰饶季可再次被抽中");
            Tables.Globals["env_random_per_day"] = "0";

            // 价格层 ④：sell/buy 方向、同物品多条相加、下限 0
            var s5 = DemoState.CreateDemo();
            s5.Day = 13; s5.EnvDayStamped = 0; s5.EnvActiveRemaining.Clear(); s5.EnvCooldownUntil.Clear();
            EnvEngine.EnsureDay(s5);
            var food = Tables.Item(30050);
            Check(Math.Abs(EnvEngine.PriceRate(s5, food, true) + 0.25f) < 0.0001f
                  && Math.Abs(EnvEngine.PriceRate(s5, food, false) + 0.25f) < 0.0001f,
                  "价格④：第 13 天贵族施舍对 food 买卖两个方向都是 −25%");
            var it = new ItemInstance { Def = food, Quality = 1 };
            var baseSell = UnityEngine.Mathf.RoundToInt(s5.DirectionBasePrice(it, true) * s5.ShopMarkup);
            var expectSell = UnityEngine.Mathf.RoundToInt(baseSell * 0.75f);
            Check(s5.Price(it, true) == expectSell,
                  "价格④：卖出报价＝①×②×(1+Σ④)，−25% 后为 " + expectSell);
            var extra = new EnvEffect
            {
                Id = 99999, EnvId = 64003, EffectKind = "price",
                Target = "item.kind=food", Direction = "both", Value = 0.10f,
            };
            var eList = Tables.EnvEffectsOf(64003);
            eList.Add(extra);
            Check(Math.Abs(EnvEngine.PriceRate(s5, food, true) + 0.15f) < 0.0001f,
                  "价格④：同一物品同一方向的多条 price 效果先相加（−25% + 10% = −15%）");
            eList.Remove(extra);
            Check(Math.Abs(EnvEngine.PriceFactor(-2f)) < 0.0001f,
                  "价格④：1+Σ④ 低于 0 时按 0 计");

            // 来客权重（可选附加）：只作用于命中事件，多条相乘，0 表示不进池
            var s6 = DemoState.CreateDemo();
            s6.Day = 10; s6.EnvDayStamped = 10;
            s6.EnvActiveRemaining.Clear(); s6.EnvCooldownUntil.Clear();
            s6.EnvActiveRemaining[64002] = 1;
            var wList = Tables.EnvEffectsOf(64002);
            var wBuy = new EnvEffect { Id = 99990, EnvId = 64002, EffectKind = "weight", Target = "trade_kind=buy", Direction = "", Value = 0.5f };
            var wFood = new EnvEffect { Id = 99991, EnvId = 64002, EffectKind = "weight", Target = "want_kind=medicine", Direction = "", Value = 2.0f };
            wList.Add(wBuy); wList.Add(wFood);
            Event buyFood = null, buyOther = null, sellOther = null;
            foreach (var ev in Tables.Events.Values)
            {
                if (buyFood == null && ev.TradeKind == "buy" && ev.WantKind == "medicine") buyFood = ev;
                if (buyOther == null && ev.TradeKind == "buy" && !string.IsNullOrEmpty(ev.WantKind) && ev.WantKind != "medicine") buyOther = ev;
                if (sellOther == null && ev.TradeKind == "sell" && ev.WantKind != "medicine") sellOther = ev;
            }
            if (buyFood != null && buyOther != null && sellOther != null)
            {
                Check(Math.Abs(EnvEngine.WeightMultiplier(s6, buyFood) - 1.0f) < 0.001f,
                      "权重效果：buy 且 want_kind=medicine 的事件命中两条 → ×0.5×2.0=×1.0");
                Check(Math.Abs(EnvEngine.WeightMultiplier(s6, buyOther) - 0.5f) < 0.001f,
                      "权重效果：buy 且非 medicine 的事件只命中 trade_kind=buy → ×0.5");
                Check(Math.Abs(EnvEngine.WeightMultiplier(s6, sellOther) - 1.0f) < 0.001f,
                      "权重效果：sell 事件不命中 buy/medicine → 原值 ×1.0");
                wBuy.Value = 0f;
                Check(Math.Abs(EnvEngine.WeightMultiplier(s6, buyOther)) < 0.0001f,
                      "权重效果：value=0 表示该事件当天不进池");
            }
            else Check(false, "权重效果测试：event 表缺少 buy/sell 测试事件");
            wList.Remove(wBuy); wList.Remove(wFood);

            // 存档往返：随机生效集合与冷却恢复；旧档缺省不损坏并补算
            var s7 = DemoState.CreateDemo();
            s7.Day = 11; s7.EnvActiveRemaining.Clear(); s7.EnvCooldownUntil.Clear();
            s7.EnvActiveRemaining[64001] = 2; s7.EnvCooldownUntil[64004] = 20; s7.EnvDayStamped = 11;
            var dto = SaveSystem.BuildDto(s7, null);
            var s8 = DemoState.CreateDemo();
            SaveSystem.ApplyState(s8, dto);
            Check(s8.EnvActiveRemaining.TryGetValue(64001, out var sr) && sr == 2
                  && s8.EnvCooldownUntil.TryGetValue(64004, out var sc) && sc == 20
                  && s8.EnvDayStamped == 11,
                  "存档：随机环境状态生效集合（id、剩余天数）与冷却（id、可再抽起始日）往返");
            EnvEngine.EnsureDay(s8);
            Check(s8.EnvActiveRemaining.TryGetValue(64001, out var sr2) && sr2 == 2,
                  "存档：读档按存档恢复，不重抽");
            dto.EnvActiveRemaining = null; dto.EnvCooldownUntil = null;
            var s9 = DemoState.CreateDemo();
            SaveSystem.ApplyState(s9, dto);
            Check(s9.EnvDayStamped == 0, "存档：旧档没有环境状态字段时按空恢复、可补算当天");
            EnvEngine.EnsureDay(s9);
            Check(s9.EnvDayStamped == 11, "存档：旧档补算当天环境状态");

            // 日历格展示：只读文字、按 priority/id 顺序、不超过上限
            Tables.Globals["env_random_per_day"] = "0";
            scr.JumpToDay(13);
            scr.OpenDayDialog();
            var cellIdx = 13 - (((13 - 1) / 7) * 7 + 1);
            var shown = scr.DayEnvNamesNow(cellIdx);
            Check(shown.Contains("商路中断") && shown.Contains("贵族施舍") && shown.Count <= EnvEngine.ActiveMax,
                  "日历格：第 13 天显示商路中断、贵族施舍（按 priority 降序），不超过 env_active_max 行");
            scr.CloseDayDialog();
            // 交易详情：环境修正紧跟在商店默认加价下面，并写出状态名
            var foodInst = new ItemInstance { Def = Tables.Item(30050), Quality = 1 };
            var mods = scr.PriceModsNow(foodInst, true);
            var markIdx = mods.FindIndex(x => x.Contains("商店默认加价"));
            var envIdx = mods.FindIndex(x => x.Contains("环境事件·贵族施舍"));
            Check(markIdx >= 0 && envIdx == markIdx + 1 && mods[envIdx].Contains("-25%"),
                  "交易详情：环境事件·贵族施舍 (-25%) 紧跟在商店默认加价下面");
            scr.JumpToDay(1);
        }
        finally
        {
            Tables.Globals["env_active_max"] = oldMax.ToString();
            Tables.Globals["env_random_per_day"] = oldRpd.ToString();
        }
    }
}
