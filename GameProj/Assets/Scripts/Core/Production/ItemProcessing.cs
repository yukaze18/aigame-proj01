using System;
using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>item_effect 里一条 use_kind=process 的转换规则（研磨/萃取）。</summary>
    public class ProcessRule
    {
        public int EffectId;
        public int ToolItemId;
        public int FromItemId;
        public int ToItemId;
        public int Count = 1;
        public bool KeepQuality = true;
        public string EffectType = "";
    }

    public class ProcessOutcome
    {
        public bool Ok;
        public string Message = "";
        public int Processed;
    }

    /// <summary>
    /// 研磨／萃取：手动工具对材料使用（08 篇）。不占机械、不耗工具、不扣维护费、不给熟练度。
    /// 单件/整批都先整批预检，产物的落位是原子操作（任一件放不下则整批不动）。
    /// </summary>
    public static class ItemProcessing
    {
        public static List<ProcessRule> RulesForTool(Item toolDef)
        {
            var list = new List<ProcessRule>();
            if (toolDef == null) return list;
            foreach (var e in Tables.EffectsOf(toolDef.Id))
            {
                if (e == null || e.UseKind != "process") continue;
                var p = ItemRules.ParseParams(e.EffectParams ?? "");
                if (!p.TryGetValue("from", out var fs) || !int.TryParse(fs, out var from)) continue;
                if (!p.TryGetValue("to", out var ts) || !int.TryParse(ts, out var to)) continue;
                if (from <= 0 || to <= 0) continue;
                var rule = new ProcessRule
                {
                    EffectId = e.Id, ToolItemId = toolDef.Id, FromItemId = from, ToItemId = to,
                    EffectType = e.EffectType ?? "",
                    Count = p.TryGetValue("count", out var cs) && int.TryParse(cs, out var c) && c > 0 ? c : 1,
                    KeepQuality = !p.TryGetValue("keep_quality", out var kq) || kq != "0",
                };
                list.Add(rule);
            }
            return list;
        }

        public static ProcessRule RuleFor(Item toolDef, Item targetDef)
        {
            if (toolDef == null || targetDef == null) return null;
            foreach (var r in RulesForTool(toolDef))
                if (r.FromItemId == targetDef.Id) return r;
            return null;
        }

        public static bool CanProcess(Item toolDef, Item targetDef)
            => RuleFor(toolDef, targetDef) != null;

        public static ProcessOutcome ProcessOne(DemoState st, ZoneMap map, ItemInstance tool, ItemInstance target, int parentId = 0)
        {
            return ProcessBatch(st, map, tool, new List<ItemInstance> { target });
        }

        public static ProcessOutcome ProcessBatch(DemoState st, ZoneMap map, ItemInstance tool, List<ItemInstance> targets)
        {
            var res = new ProcessOutcome();
            if (st == null || map == null || tool?.Def == null || targets == null || targets.Count == 0)
            { res.Message = "这件材料不能用来加工"; return res; }
            if (!st.Items.Contains(tool)) { res.Message = "这件物品不能用来加工"; return res; }

            var work = new List<KeyValuePair<ItemInstance, ProcessRule>>();
            var seen = new HashSet<ItemInstance>();
            foreach (var t in targets)
            {
                if (t?.Def == null || t == tool || !st.Items.Contains(t) || !seen.Add(t))
                { res.Message = "这件材料不能用来加工"; return res; }
                var rule = RuleFor(tool.Def, t.Def);
                if (rule == null) { res.Message = "这件材料不能用来加工"; return res; }
                work.Add(new KeyValuePair<ItemInstance, ProcessRule>(t, rule));
            }

            // 先移除全部原料，再在同一区域逐件找落点；任何一件失败就整批还原
            var originals = new List<ItemInstance>();
            foreach (var pair in work)
            {
                originals.Add(pair.Key);
                st.Items.Remove(pair.Key);
            }
            var created = new List<ItemInstance>();
            bool ok = true;
            string failMsg = "这里放不下";
            foreach (var pair in work)
            {
                var src = pair.Key;
                var rule = pair.Value;
                var outDef = Tables.Item(rule.ToItemId);
                if (outDef == null) { ok = false; failMsg = "这件材料不能用来加工"; break; }
                var shape = ItemShape.Of(outDef);
                var zone = src.Zone;
                int parent = zone == Zone.Bag ? src.Parent : 0;
                var probe = new ItemInstance
                {
                    Def = outDef, Shape = shape, W = shape.W, H = shape.H, Zone = zone, Parent = parent,
                };
                int col, row;
                if (!map.CanPlace(zone, src.Col, src.Row, probe, null, parent))
                {
                    if (!FindNearest(map, zone, parent, src.Col, src.Row, probe, out col, out row))
                    { ok = false; failMsg = "这里放不下"; break; }
                }
                else { col = src.Col; row = src.Row; }
                var inst = st.Place(zone, col, row, rule.ToItemId);
                inst.Parent = parent;
                inst.Quality = rule.KeepQuality && src.Quality > 0 ? src.Quality : 1;
                inst.RemainingMl = outDef.LiquidMl;
                created.Add(inst);
            }
            if (!ok)
            {
                foreach (var inst in created) st.Items.Remove(inst);
                foreach (var src in originals) if (!st.Items.Contains(src)) st.Items.Add(src);
                res.Message = failMsg;
                return res;
            }
            res.Ok = true;
            res.Processed = created.Count;
            res.Message = "加工完成 ×" + created.Count;
            return res;
        }

        static bool FindNearest(ZoneMap map, Zone zone, int parentId, int wantCol, int wantRow,
                                ItemInstance probe, out int col, out int row)
        {
            col = row = -1;
            int cols, rows;
            if (zone == Zone.Bag)
            {
                var sz = map.BoxSize(parentId);
                cols = sz.cols; rows = sz.rows;
            }
            else
            {
                var sz = map.Size(zone);
                cols = sz.cols; rows = sz.rows;
            }
            int best = int.MaxValue;
            for (int r = 0; r + probe.Shape.H <= rows; r++)
                for (int c = 0; c + probe.Shape.W <= cols; c++)
                {
                    int d = (c - wantCol) * (c - wantCol) + (r - wantRow) * (r - wantRow);
                    if (d >= best) continue;
                    if (!map.CanPlace(zone, c, r, probe, null, parentId)) continue;
                    best = d; col = c; row = r;
                }
            return col >= 0;
        }
    }
}
