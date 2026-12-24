using System;
using System.Collections.Generic;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    /// <summary>16 篇第二版《派系与声望》引擎自测：小数声望、节点表、放过/举报、价格、存档字段。</summary>
    static void SelfTestFaction(CounterScreen scr, DemoState st, Action<bool, string> Check)
    {
        Check(Tables.Factions.ContainsKey(20004) && Tables.Factions.ContainsKey(20005) && Tables.FactionTiers.Count == 85,
              "16 篇表：faction 含 20004 街头与 20005 卫兵／市政；faction_tier 85 行（五势力各 16 节点）");
        var s = DemoState.CreateDemo();
        FactionEngine.AddFaction(s, 20001, 250f);
        Check(Math.Abs(s.FactionOf(20001) - 200f) < 0.001f, "势力声望：小数、上限夹在 200");
        FactionEngine.AddFaction(s, 20001, -500f);
        Check(Math.Abs(s.FactionOf(20001) + 200f) < 0.001f, "势力声望：下限夹在 −200");
        FactionEngine.AddFaction(s, 20001, 0.5f);
        Check(Math.Abs(s.FactionOf(20001) + 199.5f) < 0.001f, "势力声望：0.5 这种小数增减保留");

        var ev = Tables.FactionTiers.Find(t => t.FactionId == 20001 && t.Threshold == 50 && t.EffectKind == "event");
        var evId = ev != null ? ItemRules.ParamInt(ev.EffectParams, "event_id", 0) : 0;
        s.Faction[20001] = 50f;
        Check(evId > 0 && FactionEngine.EventAllowed(s, evId), "节点：+50 事件在声望 ≥50 时生效");
        s.Faction[20001] = 49.9f;
        Check(!FactionEngine.EventAllowed(s, evId), "节点：声望回落到 49.9 时 +50 事件失效");

        var opt = Tables.FactionTiers.Find(t => t.FactionId == 20001 && t.Threshold == 25 && t.EffectKind == "option");
        var optId = opt != null ? ItemRules.ParamInt(opt.EffectParams, "option_id", 0) : 0;
        s.Faction[20001] = 25f;
        Check(optId > 0 && FactionEngine.OptionAllowed(s, optId), "节点：+25 选项在声望 ≥25 时可用");
        s.Faction[20001] = 24.9f;
        Check(!FactionEngine.OptionAllowed(s, optId), "节点：声望回落到 24.9 时 +25 选项失效");

        var dia = Tables.FactionTiers.Find(t => t.FactionId == 20001 && t.Threshold == 125 && t.EffectKind == "dialogue");
        var diaId = dia != null ? ItemRules.ParamInt(dia.EffectParams, "dialogue_id", 0) : 0;
        s.Faction[20001] = 125f;
        Check(diaId > 0 && FactionEngine.DialogueAllowed(s, diaId), "节点：+125 闲聊在声望 ≥125 时可用");

        s.Faction[20001] = 75f;
        Check(FactionEngine.PriceRate(s, 21007, true) >= 0.05f - 0.0001f, "节点价格：教廷 +75 对卖出方向 +5%");
        s.Faction[20002] = 75f;
        Check(FactionEngine.PriceRate(s, 21006, true) >= 0.05f - 0.0001f
              && FactionEngine.PriceRate(s, 21006, false) <= -0.05f + 0.0001f,
              "节点价格：商会 +75 卖出 +5%、买入 −5%");

        var e = DemoState.CreateDemo();
        StoryEffects.Apply(e, "spare:21015;report:21015;fac:20002+1.5");
        Check(e.SparedNpcs.Contains(21015) && e.ReportedNpcs.Contains(21015)
              && Math.Abs(e.FactionOf(20002) - 1.5f) < 0.001f,
              "效果串：spare/report 记名单，fac 支持 +1.5 小数");
        Check(StoryCond.Eval(e, "spare:21015;report:21015;!spare:21005") && !StoryCond.Eval(e, "report:21005"),
              "条件串：spare/report 名单判定与取反");
        e.Faction[20001] = 12.5f;
        Check(StoryCond.Eval(e, "fac:20001>=12.5") && !StoryCond.Eval(e, "fac:20001>12.5"),
              "条件串：fac 比较支持小数");

        var eff = Tables.EffectsOf(30505);
        Check(eff.Count == 1 && eff[0].EffectType == "reputation" && eff[0].CondKind == "faction_min",
              "item_effect：30505 的 reputation 与 faction_min 最小配置在表");
        e.Faction[20001] = -1f;
        Check(!FactionEngine.ItemConditionOk(e, eff[0]), "item_effect：faction_min 不满足时条件拦下");
        e.Faction[20001] = 0f;
        Check(FactionEngine.ItemConditionOk(e, eff[0]), "item_effect：faction_min 满足时通过");
        FactionEngine.AddFaction(e, 20001, 5f);
        Check(Math.Abs(e.FactionOf(20001) - 5f) < 0.001f, "item_effect：使用后教廷势力声望 +5");

        var npc = Tables.Npc(21007);
        Check(FactionEngine.OverBudgetFame(e, npc, 100f) > 0f, "超预算：教廷客人有正向派系时按 excess_to_fame 折算");

        var pool = DemoState.CreateDemo();
        pool.Day = 1;
        pool.Faction[20001] = 50f;
        pool.BeginDay();
        Check(pool.Today.Exists(x => x.Id == evId), "节点事件池：+50 事件在开业抽取时进入今日名单");
    }
}
