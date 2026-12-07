using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    public static class Zones
    {
        public static readonly Zone[] All = { Zone.Display, Zone.Npc, Zone.Counter, Zone.Floor, Zone.Bag, Zone.Trash };

        public static string Key(Zone z)
        {
            switch (z)
            {
                case Zone.Npc: return "npc";
                case Zone.Counter: return "counter";
                case Zone.Floor: return "floor";
                case Zone.Bag: return "bag";
                case Zone.Trash: return "trash";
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
                case "trash": return Zone.Trash;
                default: return Zone.Display;
            }
        }
    }

    /// <summary>
    /// 格子区的占位数学：能不能放、放哪儿、能不能从 A 搬到 B。
    /// **规则照 01 篇《能放在哪》与 02 篇《搬动与旋转》《入格》**——两条都写死了：
    /// ① 占位按**挖空后的真实形状**逐格判（shape_holes 生效）；② 容器收容按容器类型判（含"魔法物品只能进魔法口袋"）。
    /// </summary>
    public class ZoneMap
    {
        readonly DemoState _s;
        readonly Dictionary<Zone, (int cols, int rows)> _size = new Dictionary<Zone, (int, int)>();

        /// <summary>落点被拒的原因（给界面飘字用；空 = 上一次是过的）。</summary>
        public string LastReason;

        /// <summary>当前打开着的容器定义（`zone == Bag` 时用它判收容）；没开就 null。</summary>
        public Item OpenContainer;

        public ZoneMap(DemoState s, Dictionary<Zone, (int, int)> sizes)
        {
            _s = s;
            _size = sizes;
        }

        public (int cols, int rows) Size(Zone z) => _size.TryGetValue(z, out var v) ? v : (0, 0);
        public void SetSize(Zone z, int cols, int rows) => _size[z] = (cols, rows);

        /// <summary>两件货的实心格有没有相撞（挖空处可以互相咬合）。</summary>
        static bool Hits(ItemInstance a, int col, int row, ItemInstance b)
            => a.Shape.Hits(b.Shape, b.Col - col, b.Row - row);

        bool Occupied(Zone z, int col, int row, ItemInstance ignore)
        {
            foreach (var it in _s.Items)
            {
                if (it == ignore || it.Zone != z) continue;
                if (Hits(ignore, col, row, it)) return true;
            }
            return false;
        }

        public bool InBounds(Zone z, int col, int row, int w, int h)
        {
            var (cols, rows) = Size(z);
            return col >= 0 && row >= 0 && col + w <= cols && row + h <= rows;
        }

        public bool CanPlace(Zone z, int col, int row, ItemInstance it, ItemInstance ignore = null)
            => it != null && InBounds(z, col, row, it.Shape.W, it.Shape.H) && !Occupied(z, col, row, ignore ?? it);

        /// <summary>落格判定，但**一次性忽略一组货**（整组拖动时，同组伙伴的旧位置不算占用）。</summary>
        public bool CanPlaceIgnoring(Zone z, int col, int row, ItemInstance it, ICollection<int> ignoreIds)
        {
            if (it == null || !InBounds(z, col, row, it.Shape.W, it.Shape.H)) return false;
            foreach (var other in _s.Items)
            {
                if (other.Zone != z) continue;
                if (ignoreIds != null && ignoreIds.Contains(other.Id)) continue;
                if (Hits(it, col, row, other)) return false;
            }
            return true;
        }

        /// <summary>从离 (col,row) 最近的地方开始，找一块能放下它的连片空格。</summary>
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
                    if (Occupied(z, c, r, ignore)) continue;
                    var d = (c - wantCol) * (c - wantCol) + (r - wantRow) * (r - wantRow);
                    if (d >= best) continue;
                    best = d;
                    col = c;
                    row = r;
                }
            }
            return col >= 0;
        }

        /// <summary>整理物品（区域右键菜单）：**面积从大到小、从左上角逐格找连片空位**（02 篇《右键菜单规则》）。</summary>
        public int TidyInto(Zone z)
        {
            var order = new List<ItemInstance>();
            foreach (var it in _s.Items) if (it.Zone == z) order.Add(it);
            if (order.Count == 0) return 0;

            order = ItemRules.TidyOrder(order);
            var (cols, rows) = Size(z);
            var placed = new List<ItemInstance>();
            var moved = 0;
            foreach (var it in order)
            {
                var done = false;
                for (var r = 0; r + it.Shape.H <= rows && !done; r++)
                {
                    for (var c = 0; c + it.Shape.W <= cols && !done; c++)
                    {
                        var clash = false;
                        foreach (var p in placed)
                            if (it.Shape.Hits(p.Shape, p.Col - c, p.Row - r)) { clash = true; break; }
                        if (clash) continue;
                        if (it.Col != c || it.Row != r) moved++;
                        it.Col = c; it.Row = r;
                        placed.Add(it);
                        done = true;
                    }
                }
                if (!done) placed.Add(it);      // 排不下的留在原处（不丢件）
            }
            return moved;
        }

        bool IsContainer(ItemInstance it) => ItemRules.IsContainer(it?.Def);

        bool HasBagContent()
        {
            foreach (var i in _s.Items) if (i.Zone == Zone.Bag) return true;
            return false;
        }

        /// <summary>
        /// 能不能从它现在的地方搬到 <paramref name="to"/>。**照 01 篇的 `allowed()` ＋ 02 篇的容器规则**：
        /// 台面只收"本次要交易的货"；展示柜与主物品栏/台面/容器互通；容器与主物品栏互通；
        /// **他刚买走的货（买走）不能反手上台面**；**进容器要过容器类型（含魔法物品只能进魔法口袋）**。
        /// 不行时把原因写进 <see cref="LastReason"/>。
        /// </summary>
        public bool Allowed(ItemInstance it, Zone to)
        {
            LastReason = null;
            if (it == null) { LastReason = "这里放不下这个东西"; return false; }
            if (it.Zone == to) return true;

            if (to == Zone.Trash) return true;                       // 任意区域 → 垃圾桶：丢弃（单向）
            if (it.Zone == Zone.Trash)                               // 垃圾桶 → 取回
                return to == Zone.Floor || to == Zone.Display;

            if (to == Zone.Bag)
            {
                if (it.Zone != Zone.Floor && it.Zone != Zone.Display) { LastReason = "这里放不下这个东西"; return false; }
                if (!ItemRules.TryEnter(OpenContainer, it.Def, out var why)) { LastReason = why; return false; }
                return true;
            }
            if (it.Zone == Zone.Bag) return to == Zone.Floor || to == Zone.Display;
            if (to == Zone.Display) return it.Zone == Zone.Floor || it.Zone == Zone.Counter || IsContainer(it);
            if (it.Zone == Zone.Display) return to == Zone.Floor || to == Zone.Counter || IsContainer(it);
            if (it.Zone == Zone.Counter) return to == it.Origin;
            if (to == Zone.Counter)
                return it.Tag != "买走" && !(IsContainer(it) && HasBagContent());
            return it.Zone == Zone.Floor && to == Zone.Bag && !IsContainer(it);
        }
    }
}
