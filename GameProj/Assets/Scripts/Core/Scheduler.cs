using System.Collections.Generic;
using Game.Data;
using TEvent = Game.Data.Event;

namespace Game.Core
{
    /// <summary>
    /// 05 篇《招牌与展示》＋ 03 篇《今日事件抽取规则》《演出顺序规则》。
    /// **事件是"一次到访"的单位，NPC 只是演员**：先抽事件，事件由 `npc_id` 带出它的那一位。
    /// **四个池分开算、互不占名额**（05 篇《两池抽取规则》）：
    ///   ① **必出**：`fixed_days` 命中（＋日历到访）；
    ///   ② **卖家客池**：`source=feature` 且 `trade_kind` 含 `sell`——判据＝事件 `item_ids` 里**任一件**物品的
    ///      `kind`／`tags` 命中挂牌招牌的 `attract_seller` 参数；**每块招牌按 `count`（默认 1）各招几位**，总数受 `level.seller_max` 截断；
    ///   ③ **买家客池**：`source=feature` 且 `trade_kind` 含 `buy`——**每类只出 1 位**，类内**只取能覆盖的最高一档**
    ///      （`display_threshold` ≤ 该类展示值里阈值最大的那条，同档按 `event.weight` 抽）；
    ///      件数上限＝min（能出事件的类型数，`global.display_count_cap` 按总展示值查到的件数，`level.buyer_max`）；
    ///   ④ **随机散客池**：`source=random`，`level.guests_min/max`——**不读招牌、不读展示值、不读阈值**。
    /// **权重只用 `event.weight` × 今天的 weight 环境效果乘积**（只作用于②③④段；候选筛选与阈值换档后、抽取前乘）；
    /// **统计与抽取只在【开业】读一次**（`DemoState.BeginDay`）。
    /// 排序：`priority` **从大到小**，同优先级**必出在前**、再按 `id` 升序；**同一人一天只演一场**；
    /// **抽不满就少演几件，不补不凑数**。
    /// </summary>
    public static class Scheduler
    {
        /// <summary>一块招牌的收法：`effect_params` 的 `kind=…;tags=…;count=…`（命中任一即算收）。</summary>
        sealed class Attract
        {
            public string Kinds = "";
            public string Tags = "";
            public int Count = 1;
        }

        /// <summary>抽今天的事件（有序）。**只在【开业】那一刻调用一次。**</summary>
        public static List<TEvent> DrawToday(DemoState st)
        {
            var lv = Tables.LevelFor(st.Day);
            var must = new List<TEvent>();
            var taken = new HashSet<int>();
            var npcTaken = new HashSet<int>();

            void Take(TEvent e)
            {
                taken.Add(e.Id);
                if (e.NpcId > 0) npcTaken.Add(e.NpcId);
            }

            // ① 必出 · 固定天数出现（**原先的 `day.force_event_ids` 已退休**：某天必须发生的事写在事件自己的 `fixed_days` 上）
            foreach (var e in Tables.Events.Values)
            {
                if (e.FixedDays == null || e.FixedDays.Count == 0) continue;
                if (!e.FixedDays.Contains(st.Day) || !Eligible(e, st, taken, npcTaken)) continue;
                must.Add(e); Take(e);
            }

            // ①·b **日历到访**（04 篇《缴费日历规则》）：`source = calendar` 且 **`fixed_days` 为空**的那一行
            //      ＝本周商会管理费，由引擎**按 fee_period_days 算出的缴费日**插进名单（不穷举 fixed_days）
            if (st.IsFeeDay)
            {
                foreach (var e in Tables.Events.Values)
                {
                    if (e.Source != "calendar") continue;
                    if (e.FixedDays != null && e.FixedDays.Count > 0) continue;
                    if (!Eligible(e, st, taken, npcTaken)) continue;
                    must.Add(e); Take(e);
                }
            }

            // ②③④ 三个池：**分开抽、分开算上限**（05 篇）。同一份种子：截图与自测都可复现。
            var drawn = new List<TEvent>();
            // ⑥ 势力声望节点池（16 篇）：当前生效的 faction_tier.event 事件额外进名单，不占②③④⑤名额
            var nodeEvents = new List<TEvent>();
            foreach (var t in Tables.FactionTiers)
            {
                if (t.EffectKind != "event" || !FactionEngine.TierActive(st, t)) continue;
                var ps = ItemRules.ParseParams(t.EffectParams);
                int eid;
                if (!ps.TryGetValue("event_id", out var eidText) || !int.TryParse(eidText, out eid)) continue;
                if (!Tables.Events.TryGetValue(eid, out var ne)) continue;
                if (!Eligible(ne, st, taken, npcTaken)) continue;
                nodeEvents.Add(ne); Take(ne);
            }
            if (lv != null)
            {
                var rng = new System.Random(1000 + st.Day);
                // ⑤ 常客回访池（11 篇，2026-12-22）：**不占招牌／展示／散客的名额**；
                //     candidates＝source=story、npc.is_regular=1、fixed_days 为空、Eligible（回访旗等条件已满足）。
                //     抽不到就**不消费旗子**，第二天还在池里 ——「他今天没来」是自然发生的。
                drawn.AddRange(DrawRegularPool(st, rng, taken, npcTaken));
                drawn.AddRange(DrawSellerPool(st, lv, rng, taken, npcTaken));   // ② 招牌招卖家客
                drawn.AddRange(DrawBuyerPool(st, lv, rng, taken, npcTaken));    // ③ 展示柜招买家客
                drawn.AddRange(DrawRandomPool(st, lv, rng, taken, npcTaken));   // ④ 随机散客
            }

            // 《演出顺序规则》：priority 从大到小；同优先级必出在前；仍相同按 id 升序
            var all = new List<TEvent>(must);
            all.AddRange(nodeEvents);
            all.AddRange(drawn);
            all.Sort((a, b) =>
            {
                var c = b.Priority.CompareTo(a.Priority);
                if (c != 0) return c;
                c = (must.Contains(a) ? 0 : 1).CompareTo(must.Contains(b) ? 0 : 1);
                if (c != 0) return c;
                return a.Id.CompareTo(b.Id);
            });

            // 同一人一天只演一场（列表已按优先级排好，取第一个人即可）
            var onePer = new List<TEvent>();
            var seenNpc = new HashSet<int>();
            foreach (var e in all)
                if (e.NpcId > 0 && seenNpc.Add(e.NpcId)) onePer.Add(e);
            return onePer;
        }

        // ---------- ⑤ 常客回访池（11 篇） ----------

        /// <summary>
        /// 常客回访：只认 `source=story` ＋ `npc.is_regular=1` ＋ **没有 fixed_days** 的事件；
        /// 上回对话结束时置的回访旗（写在事件 `cond_flag` 上，如 `next:21005:2`）已经满足才进池。
        /// 每天最多 `global.regular_max_per_day` 位（默认 1；0＝关掉回访池）；按 `event.weight` 抽。
        /// **抽不到不消费旗子**——第二天还在池里（这就是「今天没来、明天来了」）。
        /// 不占招牌／展示／散客的名额；当天已由必出演过的人不重复上场。
        /// </summary>
        static List<TEvent> DrawRegularPool(DemoState st, System.Random rng,
                                             HashSet<int> taken, HashSet<int> npcTaken)
        {
            var picked = new List<TEvent>();
            var quota = Tables.GInt("regular_max_per_day", 1);
            if (quota <= 0) return picked;
            while (picked.Count < quota)
            {
                var cand = new List<TEvent>();
                foreach (var e in Tables.Events.Values)
                {
                    if (e.Source != "story") continue;
                    if (e.FixedDays != null && e.FixedDays.Count > 0) continue;   // 固定日事件走必出
                    if (e.NpcId <= 0 || !Tables.Npcs.TryGetValue(e.NpcId, out var npc) || npc.IsRegular != 1) continue;
                    if (!Eligible(e, st, taken, npcTaken)) continue;
                    if (!RegularLimitOk(e, st)) continue;
                    cand.Add(e);
                }
                if (cand.Count == 0) break;
                var pick = PickWeighted(cand, rng);
                picked.Add(pick); taken.Add(pick.Id);
                if (pick.NpcId > 0) npcTaken.Add(pick.NpcId);
            }
            return picked;
        }

        // ---------- ② 卖家客池（招牌） ----------

        /// <summary>招牌招卖家客：**每块招牌按 `count`（默认 1）各招几位**，总数受 `level.seller_max` 截断。</summary>
        static List<TEvent> DrawSellerPool(DemoState st, Level lv, System.Random rng,
                                          HashSet<int> taken, HashSet<int> npcTaken)
        {
            var picked = new List<TEvent>();
            if (lv.SellerMax <= 0) return picked;

            foreach (var board in st.Signboards())          // 按位序（位 0 在左）一块一块招
            {
                if (picked.Count >= lv.SellerMax) break;
                if (board.Def.Kind != "signboard") continue;        // 招牌位只认招牌
                var a = AttractOf(board.Def);
                if (a == null) continue;                            // 没有 `attract_seller` 效果行 ＝ 这一位不收任何类型

                for (var k = 0; k < a.Count && picked.Count < lv.SellerMax; k++)
                {
                    var cand = new List<TEvent>();
                    foreach (var e in Tables.Events.Values)
                    {
                        if (e.Source != "feature" || !HasTrade(e, "sell")) continue;
                        if (e.ItemIds == null || e.ItemIds.Count == 0) continue;   // 空货的卖家事件不读招牌（走必出／随机）
                        if (!Eligible(e, st, taken, npcTaken)) continue;
                        if (!MatchesBoard(e, a)) continue;                        // 他带来的货没有一类对得上 → 不进池
                        cand.Add(e);
                    }
                    if (cand.Count == 0) break;
                    var pick = PickWeightedEnv(cand, rng, st);
                    if (pick == null) break;
                    picked.Add(pick); taken.Add(pick.Id);
                    if (pick.NpcId > 0) npcTaken.Add(pick.NpcId);
                }
            }
            return picked;
        }

        /// <summary>读这块招牌的收法（`item_effect.effect_type = attract_seller`）。没有就返回 null。</summary>
        static Attract AttractOf(Item def)
        {
            if (def == null) return null;
            foreach (var e in Tables.EffectsOf(def.Id))
            {
                if (e.EffectType != "attract_seller") continue;
                var a = new Attract();
                foreach (var kv in (e.EffectParams ?? "").Split(';'))
                {
                    var i = kv.IndexOf('=');
                    if (i <= 0) continue;
                    var key = kv.Substring(0, i).Trim();
                    var val = kv.Substring(i + 1).Trim();
                    if (key == "kind") a.Kinds = val;
                    else if (key == "tags") a.Tags = val;
                    else if (key == "count") { if (int.TryParse(val, out var n)) a.Count = n < 0 ? 0 : n; }
                }
                return a;
            }
            return null;
        }

        /// <summary>这件事件带来的货里，有没有一件能对上招牌的收法（`kind` 或 `tags`，命中任一即算收）。</summary>
        static bool MatchesBoard(TEvent e, Attract a)
            => HasItemOverlap(e.ItemIds, a.Kinds, false) || HasItemOverlap(e.ItemIds, a.Tags, true);

        static bool HasItemOverlap(List<int> itemIds, string list, bool byTag)
        {
            if (itemIds == null || itemIds.Count == 0 || string.IsNullOrEmpty(list)) return false;
            foreach (var raw in list.Split(new[] { ',', '，' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var want = raw.Trim();
                if (want.Length == 0) continue;
                foreach (var id in itemIds)
                {
                    var def = Tables.Item(id);
                    if (def == null) continue;
                    if (byTag)
                    {
                        if (ItemRules.HasTag(def, want)) return true;
                    }
                    else if (def.Kind == want) return true;
                }
            }
            return false;
        }

        // ---------- ③ 买家客池（展示柜） ----------

        /// <summary>
        /// 展示柜招买家客：**每类只出 1 位**、**类内只取能覆盖的最高一档**；
        /// 件数＝min（能出事件的类型数，总展示值档位件数，`level.buyer_max`）；超标类型按**分类展示值从大到小**取。
        /// </summary>
        static List<TEvent> DrawBuyerPool(DemoState st, Level lv, System.Random rng,
                                         HashSet<int> taken, HashSet<int> npcTaken)
        {
            var picked = new List<TEvent>();
            if (lv.BuyerMax <= 0) return picked;

            var byKind = st.DisplayValueByKind();          // 只算**直接摆在柜里**的物品
            if (byKind.Count == 0) return picked;          // 空柜 → 买家客 0 位
            var capByTotal = DisplayCountCap(st.DisplayTotalValue());

            // 能出事件的类型：有一档阈值被它自己的展示值覆盖
            var order = new List<KeyValuePair<string, int>>();
            foreach (var kv in byKind)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0) continue;
                if (TierOf(kv.Key, kv.Value, st, taken, npcTaken) <= 0) continue;
                order.Add(kv);
            }
            // 超标类型按分类展示值从大到小（同值按品类名，保证可复现）
            order.Sort((x, y) => x.Value != y.Value
                ? y.Value.CompareTo(x.Value)
                : string.CompareOrdinal(x.Key, y.Key));

            var n = System.Math.Min(order.Count, System.Math.Min(capByTotal, lv.BuyerMax));
            for (var i = 0; i < n; i++)
            {
                var kind = order[i].Key;
                var tier = TierOf(kind, order[i].Value, st, taken, npcTaken);
                if (tier <= 0) continue;
                var cand = new List<TEvent>();
                foreach (var e in Tables.Events.Values)
                {
                    if (e.Source != "feature" || !HasTrade(e, "buy")) continue;
                    if (e.WantKind != kind || e.DisplayThreshold != tier) continue;   // 同类只取最高一档
                    if (!Eligible(e, st, taken, npcTaken)) continue;
                    cand.Add(e);
                }
                if (cand.Count == 0) continue;          // 抽不满不补
                var pick = PickWeightedEnv(cand, rng, st);     // 同档多条按 `event.weight` × 环境权重 抽
                if (pick == null) continue;
                picked.Add(pick); taken.Add(pick.Id);
                if (pick.NpcId > 0) npcTaken.Add(pick.NpcId);
            }

            // **`display_threshold = 0` 的买家吸引客**（05 篇：不看展示值，柜里有期望命中就进池；
            // 空柜仍由"总展示值档位＝0"拦住，见上面的 early return 与 `capByTotal`）。
            var maxBuyers = System.Math.Min(capByTotal, lv.BuyerMax);
            if (picked.Count < maxBuyers)
            {
                var cand0 = new List<TEvent>();
                foreach (var e in Tables.Events.Values)
                {
                    if (e.Source != "feature" || !HasTrade(e, "buy")) continue;
                    if (e.DisplayThreshold != 0) continue;              // 只收阈值 0 的那一类
                    if (!Eligible(e, st, taken, npcTaken)) continue;
                    if (!CabinetMatches(e, st)) continue;               // 柜里没有它想要的 → 不进池
                    cand0.Add(e);
                }
                while (picked.Count < maxBuyers && cand0.Count > 0)
                {
                    var pick = PickWeightedEnv(cand0, rng, st);
                    if (pick == null) break;
                    picked.Add(pick); taken.Add(pick.Id);
                    if (pick.NpcId > 0) npcTaken.Add(pick.NpcId);
                    cand0.RemoveAll(x => x.Id == pick.Id || (pick.NpcId > 0 && x.NpcId == pick.NpcId));   // 一人一天一场
                }
            }
            return picked;
        }

        /// <summary>柜里（`Zone.Display`）有没有这件事件想要的货：`want_kind` 或任一 `want_tags` 命中（阈值 0 用）。</summary>
        static bool CabinetMatches(TEvent e, DemoState st)
        {
            foreach (var it in st.Items)
            {
                if (it.Zone != Zone.Display || it.Def == null) continue;
                if (!string.IsNullOrEmpty(e.WantKind) && it.Def.Kind == e.WantKind) return true;
                if (e.WantTags != null)
                    foreach (var t in e.WantTags)
                        if (ItemRules.HasTag(it.Def, t)) return true;
            }
            return false;
        }

        /// <summary>某一类**能覆盖的最高一档阈值**；0 ＝ 这一类今天出不了事件。</summary>
        static int TierOf(string kind, int value, DemoState st, HashSet<int> taken, HashSet<int> npcTaken)
        {
            var best = 0;
            foreach (var e in Tables.Events.Values)
            {
                if (e.Source != "feature" || !HasTrade(e, "buy")) continue;
                if (e.WantKind != kind) continue;
                if (e.DisplayThreshold <= 0 || e.DisplayThreshold > value) continue;
                if (!Eligible(e, st, taken, npcTaken)) continue;
                if (e.DisplayThreshold > best) best = e.DisplayThreshold;
            }
            return best;
        }

        /// <summary>
        /// **总展示值档位 → 买家客件数上限**（`global.display_count_cap`，写法 `阈值:件数` 分号分隔）。
        /// 取**能覆盖的最高一档**；没有一档被覆盖就是 0 位（空柜不来买家）。
        /// </summary>
        public static int DisplayCountCap(int totalValue)
        {
            var raw = Tables.Globals.TryGetValue("display_count_cap", out var s) ? s : "";
            var bestThr = -1;
            var bestCount = 0;
            foreach (var part in raw.Split(new[] { ';', '；' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split(':');
                if (kv.Length != 2) continue;
                if (!int.TryParse(kv[0].Trim(), out var thr)) continue;
                if (!int.TryParse(kv[1].Trim(), out var n)) continue;
                if (totalValue < thr || thr <= bestThr) continue;
                bestThr = thr; bestCount = n;
            }
            return bestThr < 0 ? 0 : bestCount;
        }

        // ---------- ④ 随机散客池 ----------

        /// <summary>随机散客：`source = random`，`level.guests_min/max`。**不读招牌、不读展示值、不读阈值。**</summary>
        static List<TEvent> DrawRandomPool(DemoState st, Level lv, System.Random rng,
                                          HashSet<int> taken, HashSet<int> npcTaken)
        {
            var picked = new List<TEvent>();
            if (lv.GuestsMax <= 0) return picked;

            var cand = new List<TEvent>();
            foreach (var e in Tables.Events.Values)
                if (e.Source == "random" && Eligible(e, st, taken, npcTaken)) cand.Add(e);
            if (cand.Count == 0) return picked;

            var want = lv.GuestsMin + (lv.GuestsMax > lv.GuestsMin ? rng.Next(0, lv.GuestsMax - lv.GuestsMin + 1) : 0);
            while (picked.Count < want && cand.Count > 0)
            {
                var pick = PickWeightedEnv(cand, rng, st);
                if (pick == null) break;
                picked.Add(pick); taken.Add(pick.Id);
                if (pick.NpcId > 0) npcTaken.Add(pick.NpcId);
                // **选中一个就把他其它候选一起剔掉**：否则同一演员会被抽两次，最后"一天一场"去重又丢掉一件，
                // 结果人数比区间少（2026-12-10 实测：该 4 位却只来了 3 位）
                cand.RemoveAll(e => e.Id == pick.Id || (pick.NpcId > 0 && e.NpcId == pick.NpcId));
            }
            return picked;
        }

        // ---------- 共用 ----------

        /// <summary>
        /// 12 篇《常客频率》三项约束（只作用于常客回访池）：
        /// `week_cap` 自然周上限／`max_streak_days` 最多连来几天／`no_repeat_kind` 相邻两次来意不得相同。
        /// </summary>
        static bool RegularLimitOk(TEvent e, DemoState st)
        {
            if (e.NpcId <= 0) return true;
            if (e.WeekCap > 0 && st.RegularWeekCountOf(e.NpcId) >= e.WeekCap) return false;
            if (e.MaxStreakDays > 0 && st.RegularLastDayOf(e.NpcId) == st.Day - 1
                && st.RegularStreakOf(e.NpcId) >= e.MaxStreakDays) return false;
            if (e.NoRepeatKind != 0 && st.RegularLastKindOf(e.NpcId) == (e.TradeKind ?? "")) return false;
            return true;
        }

        /// <summary>进池的四条普通判据（03 篇）：天数区间、状态旗、次数上限、没被别人抽走。</summary>
        static bool Eligible(TEvent e, DemoState st, HashSet<int> taken, HashSet<int> npcTaken)
        {
            if (taken.Contains(e.Id)) return false;
            if (e.NpcId > 0 && npcTaken.Contains(e.NpcId)) return false;
            if (st.Day < e.CondDayMin) return false;
            if (e.CondDayMax > 0 && st.Day > e.CondDayMax) return false;
            if (!string.IsNullOrEmpty(e.CondFlag) && !StoryCond.Eval(st, e.CondFlag)) return false;
            if (!FactionEngine.EventAllowed(st, e.Id)) return false;
            if (e.Cap > 0 && st.EventPlays.TryGetValue(e.Id, out var n) && n >= e.Cap) return false;
            return true;
        }

        /// <summary>`trade_kind` 里有没有这个方向（`both` 两边都有）。</summary>
        static bool HasTrade(TEvent e, string side)
        {
            var tk = e.TradeKind ?? "";
            if (tk == "both") return true;
            return tk == side;
        }

        /// <summary>池内按 `event.weight` 取（常客回访池不读环境状态）。</summary>
        static TEvent PickWeighted(List<TEvent> cand, System.Random rng)
        {
            var total = 0f;
            foreach (var e in cand) total += UnityEngine.Mathf.Max(0, e.Weight);
            if (total <= 0f) return cand[0];
            var roll = (float)rng.NextDouble() * total;
            foreach (var e in cand)
            {
                roll -= UnityEngine.Mathf.Max(0, e.Weight);
                if (roll <= 0f) return e;
            }
            return cand[cand.Count - 1];
        }

        /// <summary>
        /// ②③④ 段池内抽取：`生效权重 = event.weight × 今天所有命中 weight 效果的乘积`（17 篇）。
        /// 环境倍率不参与阈值比较、不改变换档结果；全部权重为 0 时返回 null（当天抽不到，不补）。
        /// </summary>
        static TEvent PickWeightedEnv(List<TEvent> cand, System.Random rng, DemoState st)
        {
            var total = 0f;
            foreach (var e in cand)
                total += UnityEngine.Mathf.Max(0f, e.Weight * EnvEngine.WeightMultiplier(st, e));
            if (total <= 0f) return null;
            var roll = (float)rng.NextDouble() * total;
            foreach (var e in cand)
            {
                roll -= UnityEngine.Mathf.Max(0f, e.Weight * EnvEngine.WeightMultiplier(st, e));
                if (roll <= 0f) return e;
            }
            return null;
        }
    }
}
