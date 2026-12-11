using System.Collections.Generic;
using Game.Data;
using TEvent = Game.Data.Event;

namespace Game.Core
{
    /// <summary>
    /// 03 篇《今日事件抽取规则》＋《演出顺序规则》。
    /// **事件是"一次到访"的单位，NPC 只是演员**：先抽事件，事件由 `npc_id` 带出它的那一位。
    /// 两段收：①必出（点名 ＋ 固定天数出现）②按池抽（吸引池／随机池，条数读 `day` 那一行）；
    /// 排序：`priority` **从大到小**（默认 0、可为负），同优先级**必出在前**、再按 `id` 升序；
    /// **同一人一天只演一场**（留优先级最高的一件）；**抽不满就少演几件，不补不凑数**。
    /// 抽取只在【开业】那一刻发生一次（《开业抽取规则》）。
    /// </summary>
    public static class Scheduler
    {
        /// <summary>抽今天的事件（有序）。</summary>
        public static List<TEvent> DrawToday(DemoState st)
        {
            var lv = Tables.LevelFor(st.Day);
            var must = new List<TEvent>();
            var taken = new HashSet<int>();
            var npcTaken = new HashSet<int>();

            bool FlagOk(TEvent e) => string.IsNullOrEmpty(e.CondFlag) || st.Flags.Contains(e.CondFlag);
            bool CapOk(TEvent e) => e.Cap <= 0 || !st.EventPlays.TryGetValue(e.Id, out var n) || n < e.Cap;

            void Take(TEvent e)
            {
                taken.Add(e.Id);
                if (e.NpcId > 0) npcTaken.Add(e.NpcId);
            }

            // ① 必出 · 固定天数出现（**原先的 `day.force_event_ids` 已退休**：某天必须发生的事写在事件自己的 `fixed_days` 上）
            foreach (var e in Tables.Events.Values)
            {
                if (e.FixedDays == null || e.FixedDays.Count == 0) continue;
                if (!e.FixedDays.Contains(st.Day) || !FlagOk(e) || !CapOk(e) || taken.Contains(e.Id)) continue;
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
                    if (taken.Contains(e.Id) || !FlagOk(e) || !CapOk(e)) continue;
                    must.Add(e); Take(e);
                }
            }

            // ② 按池抽：先筛出可进池的（剧情事件只走①段）
            var inPool = new List<TEvent>();
            foreach (var e in Tables.Events.Values)
            {
                if (taken.Contains(e.Id) || e.Source == "story") continue;
                if (st.Day < e.CondDayMin) continue;
                if (e.CondDayMax > 0 && st.Day > e.CondDayMax) continue;
                if (!FlagOk(e) || !CapOk(e)) continue;
                inPool.Add(e);
            }

            var drawn = new List<TEvent>();
            if (lv != null)
            {
                var rng = new System.Random(1000 + st.Day);   // 同一天同一份种子：截图与自测都可复现
                // **人数由店铺等级给区间**：吸引客（source=feature）＋ 随机散客（source=random）
                drawn.AddRange(DrawPool(inPool, "feature", lv.AttractMin, lv.AttractMax, rng, taken, npcTaken));
                drawn.AddRange(DrawPool(inPool, "random", lv.GuestsMin, lv.GuestsMax, rng, taken, npcTaken));
            }

            // 《演出顺序规则》：priority 从大到小；同优先级必出在前；仍相同按 id 升序
            var all = new List<TEvent>(must);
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

        /// <summary>从一个池子里按 `weight` 抽 min～max 件；同一人物一天只演一场。</summary>
        static List<TEvent> DrawPool(List<TEvent> pool, string source, int min, int max,
                                     System.Random rng, HashSet<int> taken, HashSet<int> npcTaken)
        {
            var picked = new List<TEvent>();
            if (max <= 0) return picked;

            var cand = new List<TEvent>();
            foreach (var e in pool)
                if (e.Source == source && !taken.Contains(e.Id) && !npcTaken.Contains(e.NpcId)) cand.Add(e);
            if (cand.Count == 0) return picked;

            var want = min + (max > min ? rng.Next(0, max - min + 1) : 0);
            while (picked.Count < want && cand.Count > 0)
            {
                var total = 0f;
                foreach (var e in cand) total += UnityEngine.Mathf.Max(0, e.Weight);

                TEvent pick;
                if (total <= 0f)
                {
                    pick = cand[0];
                }
                else
                {
                    var roll = (float)rng.NextDouble() * total;
                    pick = cand[cand.Count - 1];
                    foreach (var e in cand)
                    {
                        roll -= UnityEngine.Mathf.Max(0, e.Weight);
                        if (roll <= 0f) { pick = e; break; }
                    }
                }
                picked.Add(pick);
                taken.Add(pick.Id);
                if (pick.NpcId > 0) npcTaken.Add(pick.NpcId);
                // **选中一个就把他其它候选一起剔掉**：否则同一演员会被抽两次，最后"一天一场"去重又丢掉一件，
                // 结果人数比区间少（2026-12-10 实测：该 4 位却只来了 3 位）
                cand.RemoveAll(e => e.Id == pick.Id || (pick.NpcId > 0 && e.NpcId == pick.NpcId));
            }
            return picked;
        }
    }
}
