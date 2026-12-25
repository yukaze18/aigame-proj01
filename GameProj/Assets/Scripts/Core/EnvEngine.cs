using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>
    /// 17 篇《环境状态》（SY-02 的当天状态）：
    /// - 两种触发：`fixed` 按 `start_day`／`duration_days` 派生；`random` 自 `start_day` 起进入可抽池，
    ///   按 `weight` 抽、持续 `duration_days`、结束后 `cooldown_days` 冷却。
    /// - 固定优先、同组互斥（`priority` 大在先、同优先级 `id` 升序）、同日上限 `global.env_active_max`。
    /// - 价格层 ④：同物品同方向命中全部 `price` 效果先相加，再乘 `1 + Σ④`（低于 0 按 0）。
    /// - 来客权重：只作用于 03 篇 ②③④ 段候选，`event.weight × 命中 weight 效果 value 的乘积`。
    /// - 随机生效集合与冷却写存档（18 篇）；读档按存档恢复，不重抽。
    /// - 日历用 `ProjectedActive`：固定按日期段代入，随机按当前生效集合与剩余天数向后展开。
    /// </summary>
    public static class EnvEngine
    {
        public static int ActiveMax
            => UnityEngine.Mathf.Clamp(Tables.GInt("env_active_max", 3), 1, 4);

        public static int RandomPerDay
            => UnityEngine.Mathf.Max(0, Tables.GInt("env_random_per_day", 1));

        static bool IsFixed(EnvState s) => s != null && s.TriggerKind == "fixed";
        static bool IsRandom(EnvState s) => s != null && s.TriggerKind == "random";

        static void SortByPriority(List<EnvState> list)
        {
            list.Sort((a, b) =>
            {
                var c = b.Priority.CompareTo(a.Priority);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
        }

        /// <summary>当天落位的固定状态：同组只留 priority 最大（同优先级 id 最小）的那一条。</summary>
        static List<EnvState> PlacedFixed(int day)
        {
            var cand = new List<EnvState>();
            foreach (var s in Tables.EnvStates.Values)
                if (IsFixed(s) && s.StartDay <= day && day < s.StartDay + s.DurationDays) cand.Add(s);
            SortByPriority(cand);
            var picked = new List<EnvState>();
            var groups = new HashSet<string>();
            foreach (var s in cand)
            {
                var g = s.ExclusiveGroup ?? "";
                if (g.Length > 0 && !groups.Add(g)) continue;
                picked.Add(s);
            }
            return picked;
        }

        static void EndRandom(DemoState st, int id)
        {
            var def = Tables.EnvState(id);
            st.EnvActiveRemaining.Remove(id);
            if (def != null && (def.TriggerKind ?? "") == "random")
                st.EnvCooldownUntil[id] = st.Day + UnityEngine.Mathf.Max(0, def.CooldownDays);
        }

        /// <summary>进入新的一天（`Day++` 之后调用）：先让已生效的随机状态过一夜，再重算当天集合。</summary>
        public static void OnNewDay(DemoState st)
        {
            if (st == null) return;
            var ended = new List<int>();
            foreach (var id in new List<int>(st.EnvActiveRemaining.Keys))
            {
                var rem = st.EnvActiveRemaining[id] - 1;
                if (rem <= 0) ended.Add(id);
                else st.EnvActiveRemaining[id] = rem;
            }
            foreach (var id in ended) EndRandom(st, id);
            Resolve(st);
        }

        /// <summary>保证当天已结算：没算过（新游戏／旧档）就算一次；已算过不重抽。</summary>
        public static void EnsureDay(DemoState st)
        {
            if (st == null) return;
            if (st.EnvDayStamped == st.Day) return;
            Resolve(st);
        }

        /// <summary>清空随机状态与冷却（GM 跳日／重新开局用）后重算当天。</summary>
        public static void ResetForDay(DemoState st)
        {
            if (st == null) return;
            st.EnvActiveRemaining.Clear();
            st.EnvCooldownUntil.Clear();
            st.EnvDayStamped = 0;
            Resolve(st);
        }

        static void Resolve(DemoState st)
        {
            st.EnvDayStamped = st.Day;
            var fixedPlaced = PlacedFixed(st.Day);

            // 固定优先：与今天落位固定状态同组的仍在生效随机状态，当天立即结束
            foreach (var id in new List<int>(st.EnvActiveRemaining.Keys))
            {
                var r = Tables.EnvState(id);
                if (r == null || !IsRandom(r)) { st.EnvActiveRemaining.Remove(id); continue; }
                var g = r.ExclusiveGroup ?? "";
                if (g.Length == 0) continue;
                foreach (var f in fixedPlaced)
                    if ((f.ExclusiveGroup ?? "") == g) { EndRandom(st, id); break; }
            }

            // 同日生效上限：固定 + 仍生效的随机，按 priority／id 取前 N 个
            var entries = new List<EnvState>();
            foreach (var f in fixedPlaced) entries.Add(f);
            foreach (var id in new List<int>(st.EnvActiveRemaining.Keys))
            {
                var r = Tables.EnvState(id);
                if (r != null && IsRandom(r)) entries.Add(r);
                else st.EnvActiveRemaining.Remove(id);
            }
            SortByPriority(entries);
            var effective = new List<EnvState>();
            var kept = new HashSet<int>();
            for (var i = 0; i < entries.Count && i < ActiveMax; i++)
            {
                effective.Add(entries[i]);
                if (IsRandom(entries[i])) kept.Add(entries[i].Id);
            }
            foreach (var id in new List<int>(st.EnvActiveRemaining.Keys))
                if (!kept.Contains(id)) EndRandom(st, id);

            // 随机抽取：当天生效集合未到上限才抽；抽不到的次数不补
            var activeGroups = new HashSet<string>();
            foreach (var s in effective)
            {
                var g = s.ExclusiveGroup ?? "";
                if (g.Length > 0) activeGroups.Add(g);
            }
            var rng = new System.Random(2000 + st.Day);
            for (var k = 0; k < RandomPerDay && effective.Count < ActiveMax; k++)
            {
                var cand = new List<EnvState>();
                foreach (var s in Tables.EnvStates.Values)
                {
                    if (!IsRandom(s) || s.Weight <= 0 || st.Day < s.StartDay) continue;
                    if (st.EnvActiveRemaining.ContainsKey(s.Id)) continue;
                    if (st.EnvCooldownUntil.TryGetValue(s.Id, out var until) && st.Day < until) continue;
                    var g = s.ExclusiveGroup ?? "";
                    if (g.Length > 0 && activeGroups.Contains(g)) continue;
                    cand.Add(s);
                }
                if (cand.Count == 0) break;
                var pick = PickWeighted(cand, rng);
                if (pick == null) break;
                st.EnvActiveRemaining[pick.Id] = UnityEngine.Mathf.Max(1, pick.DurationDays);
                effective.Add(pick);
                var pg = pick.ExclusiveGroup ?? "";
                if (pg.Length > 0) activeGroups.Add(pg);
            }

            // 冷却清理：已经到可再抽日期的记录删掉（集合保持小）
            foreach (var id in new List<int>(st.EnvCooldownUntil.Keys))
                if (st.Day >= st.EnvCooldownUntil[id]) st.EnvCooldownUntil.Remove(id);
        }

        static EnvState PickWeighted(List<EnvState> cand, System.Random rng)
        {
            var total = 0f;
            foreach (var s in cand) total += UnityEngine.Mathf.Max(0, s.Weight);
            if (total <= 0f) return null;
            var roll = (float)rng.NextDouble() * total;
            foreach (var s in cand)
            {
                roll -= UnityEngine.Mathf.Max(0, s.Weight);
                if (roll <= 0f) return s;
            }
            return cand[cand.Count - 1];
        }

        /// <summary>今天真正生效的环境状态（固定 + 随机，跨组按 priority／id 截到上限）。</summary>
        public static List<EnvState> ActiveToday(DemoState st)
        {
            EnsureDay(st);
            var entries = new List<EnvState>();
            foreach (var f in PlacedFixed(st.Day)) entries.Add(f);
            foreach (var id in st.EnvActiveRemaining.Keys)
            {
                var r = Tables.EnvState(id);
                if (r != null && IsRandom(r)) entries.Add(r);
            }
            SortByPriority(entries);
            var result = new List<EnvState>();
            for (var i = 0; i < entries.Count && i < ActiveMax; i++) result.Add(entries[i]);
            return result;
        }

        /// <summary>
        /// 日历用：第 <paramref name="day"/> 天显示哪些环境状态。
        /// 今天＝已结算集合；未来＝固定按日期段＋当前生效随机状态按剩余天数向后展开（尚未抽中的随机不显示）；
        /// 过去＝只按固定日期段（随机抽录未存档，不显示）。
        /// </summary>
        public static List<EnvState> ProjectedActive(DemoState st, int day)
        {
            EnsureDay(st);
            if (day == st.Day) return ActiveToday(st);

            var fixedForDay = PlacedFixed(day);
            var randomForDay = new List<EnvState>();
            if (day > st.Day)
            {
                foreach (var kv in st.EnvActiveRemaining)
                {
                    var r = Tables.EnvState(kv.Key);
                    if (r == null || !IsRandom(r)) continue;
                    var endDay = st.Day + kv.Value - 1;
                    if (day > endDay) continue;
                    var g = r.ExclusiveGroup ?? "";
                    var killed = false;
                    if (g.Length > 0)
                    {
                        for (var d = st.Day + 1; d <= day && !killed; d++)
                            foreach (var f in PlacedFixed(d))
                                if ((f.ExclusiveGroup ?? "") == g) { killed = true; break; }
                    }
                    if (!killed) randomForDay.Add(r);
                }
            }

            var entries = new List<EnvState>();
            entries.AddRange(fixedForDay);
            entries.AddRange(randomForDay);
            SortByPriority(entries);
            var result = new List<EnvState>();
            for (var i = 0; i < entries.Count && i < ActiveMax; i++) result.Add(entries[i]);
            return result;
        }

        /// <summary>日历格内的状态名（按 priority 大→小、id 升序；最多 env_active_max 个）。</summary>
        public static List<string> NamesForDay(DemoState st, int day)
        {
            var names = new List<string>();
            foreach (var s in ProjectedActive(st, day))
                if (s != null && !string.IsNullOrEmpty(s.Name)) names.Add(s.Name);
            return names;
        }

        // ---------- 价格层 ④ ----------

        static bool DirectionMatches(string direction, bool sell)
        {
            if (direction == "both") return true;
            return sell ? direction == "sell" : direction == "buy";
        }

        static bool TargetMatches(string target, Item def)
        {
            if (string.IsNullOrEmpty(target) || def == null) return false;
            var i = target.IndexOf('=');
            if (i <= 0) return false;
            var field = target.Substring(0, i).Trim();
            var val = target.Substring(i + 1).Trim();
            if (field == "item.kind") return def.Kind == val;
            if (field == "item.tags") return ItemRules.HasTag(def, val);
            if (field == "item.id") return int.TryParse(val, out var id) && def.Id == id;
            return false;
        }

        /// <summary>
        /// 今天生效的 price 效果对这件物品、这个方向（sell＝玩家卖出）的 ④ 层增减率之和。
        /// 调用方按 `1 + Σ④` 参与报价；同一物品同一方向多条命中先相加。
        /// </summary>
        public static float PriceFactor(float sum)
            => UnityEngine.Mathf.Max(0f, 1f + sum);

        public static List<(EnvState env, float sum)> PriceModifiers(DemoState st, Item def, bool sell)
        {
            var list = new List<(EnvState, float)>();
            if (st == null || def == null) return list;
            foreach (var env in ActiveToday(st))
            {
                if (env == null) continue;
                var sum = 0f;
                foreach (var e in Tables.EnvEffectsOf(env.Id))
                {
                    if (e == null || e.EffectKind != "price") continue;
                    if (!DirectionMatches(e.Direction ?? "", sell)) continue;
                    if (!TargetMatches(e.Target, def)) continue;
                    sum += e.Value;
                }
                if (UnityEngine.Mathf.Abs(sum) > 0.00001f) list.Add((env, sum));
            }
            return list;
        }

        public static float PriceRate(DemoState st, Item def, bool sell)
        {
            if (st == null || def == null) return 0f;
            var sum = 0f;
            foreach (var m in PriceModifiers(st, def, sell)) sum += m.sum;
            return sum;
        }

        // ---------- 来客权重（②③④ 段） ----------

        /// <summary>
        /// 今天所有命中该事件的 weight 效果的乘积（没命中＝1）。只作用于 03 篇 ②③④ 段候选的 event.weight；
        /// `trade_kind=buy` 命中 buy/both、`sell` 命中 sell/both、`both` 只命中 both；
        /// `want_kind=值` 等于事件的 want_kind。`value=0` 表示当天不参与抽取。
        /// </summary>
        public static float WeightMultiplier(DemoState st, Game.Data.Event ev)
        {
            if (st == null || ev == null) return 1f;
            var mult = 1f;
            foreach (var env in ActiveToday(st))
            {
                if (env == null) continue;
                foreach (var e in Tables.EnvEffectsOf(env.Id))
                {
                    if (e == null || e.EffectKind != "weight") continue;
                    var target = e.Target ?? "";
                    var i = target.IndexOf('=');
                    if (i <= 0) continue;
                    var field = target.Substring(0, i).Trim();
                    var val = target.Substring(i + 1).Trim();
                    var hit = false;
                    if (field == "trade_kind")
                    {
                        var tk = ev.TradeKind ?? "";
                        hit = tk == val || tk == "both";
                    }
                    else if (field == "want_kind")
                    {
                        hit = (ev.WantKind ?? "") == val;
                    }
                    if (hit) mult *= e.Value;
                }
            }
            return mult;
        }
    }
}
