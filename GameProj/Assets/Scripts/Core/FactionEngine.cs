using System.Collections.Generic;
using System.Globalization;
using Game.Data;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    /// <summary>
    /// 16 篇《派系与声望》第二版：势力声望（小数 −200..200）、势力归属、节点效果（faction_tier）、
    /// 成交声望 / 超预算折声望 / 物品声望效果与 faction_min 条件。
    /// </summary>
    public static class FactionEngine
    {
        public const float Min = -200f;
        public const float Max = 200f;

        public static float Clamp(float v)
        {
            if (v < Min) return Min;
            if (v > Max) return Max;
            return v;
        }

        public static float ParseFloat(string s, float fallback = 0f)
            => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

        public static void AddFaction(DemoState st, int factionId, float delta)
        {
            if (st == null || factionId <= 0 || delta == 0f) return;
            st.Faction[factionId] = Clamp(st.FactionOf(factionId) + delta);
        }

        /// <summary>`npc.faction_effects` → (派系 id, 增量) 列表；空或格式不对时返回空。</summary>
        public static List<(int factionId, float delta)> EffectsOf(Npc npc)
        {
            var list = new List<(int, float)>();
            if (npc?.FactionEffects == null) return list;
            if (npc.FactionEffects is JArray arr)
            {
                foreach (var t in arr)
                {
                    if (!(t is JObject o)) continue;
                    var fid = o["faction_id"] != null ? o.Value<int?>("faction_id") ?? 0 : 0;
                    var delta = o["delta"] != null ? o.Value<float?>("delta") ?? 0f : 0f;
                    if (fid > 0 && delta != 0f) list.Add((fid, delta));
                }
            }
            return list;
        }

        /// <summary>该客人的“所属派系”：`faction_effects` 中 `delta > 0` 的派系。</summary>
        public static List<int> PositiveFactionsOf(Npc npc)
        {
            var list = new List<int>();
            foreach (var (fid, delta) in EffectsOf(npc))
                if (delta > 0f && !list.Contains(fid)) list.Add(fid);
            return list;
        }

        public static bool TierActive(DemoState st, FactionTier t)
        {
            if (st == null || t == null || t.Threshold == 0) return false;
            var rep = st.FactionOf(t.FactionId);
            return t.Threshold > 0 ? rep >= t.Threshold : rep <= t.Threshold;
        }

        static string Param(FactionTier t, string key)
        {
            if (t == null) return "";
            var d = ItemRules.ParseParams(t.EffectParams);
            return d.TryGetValue(key, out var v) ? v : "";
        }

        public static bool EventAllowed(DemoState st, int eventId)
        {
            bool any = false;
            foreach (var t in Tables.FactionTiers)
            {
                if (t.EffectKind != "event") continue;
                if (ParamInt(t, "event_id") != eventId) continue;
                any = true;
                if (TierActive(st, t)) return true;
            }
            return !any;
        }

        public static bool DialogueAllowed(DemoState st, int dialogueId)
        {
            bool any = false;
            foreach (var t in Tables.FactionTiers)
            {
                if (t.EffectKind != "dialogue") continue;
                if (ParamInt(t, "dialogue_id") != dialogueId) continue;
                any = true;
                if (TierActive(st, t)) return true;
            }
            return !any;
        }

        public static bool OptionAllowed(DemoState st, int optionId)
        {
            bool any = false;
            foreach (var t in Tables.FactionTiers)
            {
                if (t.EffectKind != "option") continue;
                if (ParamInt(t, "option_id") != optionId) continue;
                any = true;
                if (TierActive(st, t)) return true;
            }
            return !any;
        }

        static int ParamInt(FactionTier t, string key)
        {
            var s = Param(t, key);
            return int.TryParse(s, out var v) ? v : 0;
        }

        /// <summary>当前库存里由 `faction_tier.price` 生效的报价修正（增减量，按方向）。</summary>
        public static float PriceRate(DemoState st, int npcId, bool sell)
        {
            var npc = Tables.Npc(npcId);
            if (npc == null) return 0f;
            var factions = PositiveFactionsOf(npc);
            if (factions.Count == 0) return 0f;
            var side = sell ? "sell" : "buy";
            float sum = 0f;
            foreach (var t in Tables.FactionTiers)
            {
                if (t.EffectKind != "price" || !factions.Contains(t.FactionId)) continue;
                if (Param(t, "side") != side || !TierActive(st, t)) continue;
                sum += ParseFloat(Param(t, "rate"));
            }
            return sum;
        }

        /// <summary>成交时按客人配置加减势力声望（每次结算调用一次）。</summary>
        public static void ApplyNpcFactionEffects(DemoState st, Npc npc)
        {
            foreach (var (fid, delta) in EffectsOf(npc)) AddFaction(st, fid, delta);
        }

        /// <summary>超预算折出的声望值（记到客人每个正向派系）；无正向派系时为 0。</summary>
        public static float OverBudgetFame(DemoState st, Npc npc, float excess)
        {
            if (st == null || npc == null || excess <= 0f) return 0f;
            if (PositiveFactionsOf(npc).Count == 0) return 0f;
            return excess * Tables.GFloat("excess_to_fame", 0.1f);
        }

        public static void ApplyOverBudget(DemoState st, Npc npc, float excess)
        {
            var fame = OverBudgetFame(st, npc, excess);
            if (fame <= 0f) return;
            foreach (var fid in PositiveFactionsOf(npc)) AddFaction(st, fid, fame);
        }

        /// <summary>物品效果条件：`faction_min`（cond_subject=派系 id、cond_value=下限）。</summary>
        public static bool ItemConditionOk(DemoState st, ItemEffect e)
        {
            if (e == null || string.IsNullOrEmpty(e.CondKind)) return true;
            if (e.CondKind == "faction_min")
            {
                if (!int.TryParse(e.CondSubject, out var fid)) return true;
                return st != null && st.FactionOf(fid) >= e.CondValue;
            }
            return true;
        }
    }
}
