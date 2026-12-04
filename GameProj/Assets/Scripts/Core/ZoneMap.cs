using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    public static class Zones
    {
        public static readonly Zone[] All = { Zone.Display, Zone.Npc, Zone.Counter, Zone.Floor, Zone.Bag };

        public static string Key(Zone z)
        {
            switch (z)
            {
                case Zone.Npc: return "npc";
                case Zone.Counter: return "counter";
                case Zone.Floor: return "floor";
                case Zone.Bag: return "bag";
                default: return "display";
            }
        }

        public static Zone FromKey(string key)
        {
            switch (key)
            {
                case "npc": return Zone.Npc;
                case "counter": return Zone.Counter;
                case "floor": return Zone.Floor;
                case "bag": return Zone.Bag;
                default: return Zone.Display;
            }
        }
    }

    /// <summary>
    /// 格子区的占位数学：能不能放、放哪儿、能不能从 A 搬到 B。
    /// **规则照 01 篇**（`allowed()` 与"连片空格"两条都是文档里写死的）。
    /// </summary>
    public class ZoneMap
    {
        readonly DemoState _s;
        readonly Dictionary<Zone, (int cols, int rows)> _size = new Dictionary<Zone, (int, int)>();

        public ZoneMap(DemoState s, Dictionary<Zone, (int, int)> sizes)
        {
            _s = s;
            _size = sizes;
        }

        public (int cols, int rows) Size(Zone z) => _size.TryGetValue(z, out var v) ? v : (0, 0);
        public void SetSize(Zone z, int cols, int rows) => _size[z] = (cols, rows);

        bool Occupied(Zone z, int col, int row, int w, int h, ItemInstance ignore)
        {
            foreach (var it in _s.Items)
            {
                if (it == ignore || it.Zone != z) continue;
                if (col < it.Col + it.W && it.Col < col + w && row < it.Row + it.H && it.Row < row + h)
                    return true;
            }
            return false;
        }

        public bool InBounds(Zone z, int col, int row, int w, int h)
        {
            var (cols, rows) = Size(z);
            return col >= 0 && row >= 0 && col + w <= cols && row + h <= rows;
        }

        public bool CanPlace(Zone z, int col, int row, int w, int h, ItemInstance ignore = null)
            => InBounds(z, col, row, w, h) && !Occupied(z, col, row, w, h, ignore);

        /// <summary>落格判定，但**一次性忽略一组货**（整组拖动时，同组伙伴的旧位置不算占用）。</summary>
        public bool CanPlaceIgnoring(Zone z, int col, int row, int w, int h, System.Collections.Generic.ICollection<int> ignoreIds)
        {
            if (!InBounds(z, col, row, w, h)) return false;
            foreach (var it in _s.Items)
            {
                if (it.Zone != z) continue;
                if (ignoreIds != null && ignoreIds.Contains(it.Id)) continue;
                if (col < it.Col + it.W && it.Col < col + w && row < it.Row + it.H && it.Row < row + h) return false;
            }
            return true;
        }

        /// <summary>从离 (col,row) 最近的地方开始，找一块能放下 w×h 的连片空格。</summary>
        public bool FindSpot(Zone z, int wantCol, int wantRow, int w, int h, ItemInstance ignore,
                             out int col, out int row)
        {
            var (cols, rows) = Size(z);
            var best = int.MaxValue;
            col = row = -1;
            for (var r = 0; r + h <= rows; r++)
            {
                for (var c = 0; c + w <= cols; c++)
                {
                    if (Occupied(z, c, r, w, h, ignore)) continue;
                    var d = (c - wantCol) * (c - wantCol) + (r - wantRow) * (r - wantRow);
                    if (d >= best) continue;
                    best = d;
                    col = c;
                    row = r;
                }
            }
            return col >= 0;
        }

        /// <summary>
        /// 能不能从它现在的地方搬到 <paramref name="key"/>。**照 01 篇的 `allowed()` 写死**：
        /// 台面只收"本次要交易的货"；展示柜与主物品栏/台面/背包互通；背包与主物品栏互通；
        /// **他刚买走的货（买走）不能反手上台面**。
        /// </summary>
        bool IsContainer(ItemInstance it) => it?.Def != null && !string.IsNullOrEmpty(it.Def.InnerGrid);
        bool HasBagContent()
        {
            foreach (var i in _s.Items) if (i.Zone == Zone.Bag) return true;
            return false;
        }

        public bool Allowed(ItemInstance it, Zone to)
        {
            if (it == null) return false;
            if (it.Zone == to) return true;
            if (to == Zone.Bag) return it.Zone == Zone.Floor && !IsContainer(it);
            if (it.Zone == Zone.Bag) return to == Zone.Floor;
            if (to == Zone.Display) return it.Zone == Zone.Floor || it.Zone == Zone.Counter ||
                                         (it.Def != null && !string.IsNullOrEmpty(it.Def.InnerGrid));
            if (it.Zone == Zone.Display) return to == Zone.Floor || to == Zone.Counter ||
                                               (it.Def != null && !string.IsNullOrEmpty(it.Def.InnerGrid));
            if (it.Zone == Zone.Counter) return to == it.Origin;
            if (to == Zone.Counter)
                return it.Tag != "买走" && !(IsContainer(it) && HasBagContent());
            // 只剩"主物品栏 ↔ 背包"这一对互通（照 HTML 原型的 allowed()）
            return (it.Zone == Zone.Floor && to == Zone.Bag && !IsContainer(it))
                || (it.Zone == Zone.Bag && to == Zone.Floor);
        }
    }
}
