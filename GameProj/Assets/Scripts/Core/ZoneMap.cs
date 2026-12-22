using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    public static class Zones
    {
        public static readonly Zone[] All = { Zone.Display, Zone.Signboard, Zone.Npc, Zone.Counter, Zone.Floor, Zone.Trash };
        /// <summary>容器内网格不在 `Zones.All` 里：它由"哪件容器开着"决定（02 篇：**按容器分开**）。</summary>
        public static readonly Zone[] AllWithBag = { Zone.Display, Zone.Npc, Zone.Counter, Zone.Floor, Zone.Trash, Zone.Bag };

        public static string Key(Zone z)
        {
            switch (z)
            {
                case Zone.Npc: return "npc";
                case Zone.Counter: return "counter";
                case Zone.Floor: return "floor";
                case Zone.Bag: return "bag";
                case Zone.Trash: return "trash";
                case Zone.Signboard: return "signboard";      // 05 篇：左墙招牌位（`ui_layout.signboard`）
                case Zone.SquadBag: return "squad_bag";       // 15 篇：小队背包（全队共用，6×R 派生尺寸）
                case Zone.ExpeditionTemp: return "expedition_temp";  // 15 篇：临时战利品区（不参与格子放置）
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
                case "signboard": return Zone.Signboard;
                case "squad_bag": return Zone.SquadBag;
                case "expedition_temp": return Zone.ExpeditionTemp;
                default: return Zone.Display;
            }
        }
    }

    /// <summary>
    /// 格子区的占位数学：能不能放、放哪儿、能不能从 A 搬到 B。
    /// **规则照 01 篇《能放在哪》与 02 篇《入格》《搬动与旋转》**：
    /// ① 占位按**挖空后的真实形状**逐格判（`shape_holes` 生效）；
    /// ② 容器收容按容器类型判（含"魔法物品只能进魔法口袋"）；
    /// ③ **容器内网格按"哪件容器"分开**（同一件容器一个网格，02 篇《单击与双击规则》）。
    /// </summary>
    public class ZoneMap
    {
        readonly DemoState _s;
        readonly Dictionary<Zone, (int cols, int rows)> _size = new Dictionary<Zone, (int, int)>();
        /// <summary>容器物品 id → 它的内网格规格（开窗时登记）。</summary>
        readonly Dictionary<int, (int cols, int rows)> _box = new Dictionary<int, (int, int)>();

        /// <summary>落点被拒的原因（给界面飘字用；空 = 上一次是过的）。</summary>
        public string LastReason;

        public ZoneMap(DemoState s, Dictionary<Zone, (int, int)> sizes)
        {
            _s = s;
            _size = sizes;
        }

        /// <summary>区域尺寸。小队背包（动态）优先用登记值（`ExpeditionEngine.SyncSquadBagSize`），没登记就按当前小队实时算。</summary>
        public (int cols, int rows) Size(Zone z)
            => z == Zone.SquadBag ? SquadBagSize() : (_size.TryGetValue(z, out var v) ? v : (0, 0));
        public (int cols, int rows) SquadBagSize()
        {
            if (_size.TryGetValue(Zone.SquadBag, out var v)) return v;
            if (_s == null) return (0, 0);
            var t = ExpeditionEngine.Team(_s);
            return (t.BagCols, t.BagRows);
        }
        public void SetSize(Zone z, int cols, int rows) => _size[z] = (cols, rows);
        public void SetBoxSize(int parentId, int cols, int rows) => _box[parentId] = (cols, rows);
        public (int cols, int rows) BoxSize(int parentId) => _box.TryGetValue(parentId, out var v) ? v : (0, 0);

        // ---------- 形状级占位 ----------

        static bool Hits(ItemInstance a, int col, int row, ItemInstance b)
            => a.Shape.Hits(b.Shape, b.Col - col, b.Row - row);

        /// <summary>顶层区域（不含容器内部）的占用。</summary>
        bool Occupied(Zone z, int col, int row, ItemInstance ignore)
        {
            foreach (var it in _s.Items)
            {
                if (it == ignore || it.Zone != z) continue;
                if (z == Zone.Bag) continue;                    // Bag 的内部占用走 BoxOccupied
                if (Hits(ignore, col, row, it)) return true;
            }
            return false;
        }

        /// <summary>某件容器的内部占用。</summary>
        bool BoxOccupied(int parentId, int col, int row, ItemInstance ignore)
        {
            foreach (var it in _s.Items)
            {
                if (it == ignore || it.Zone != Zone.Bag || it.Parent != parentId) continue;
                if (Hits(ignore, col, row, it)) return true;
            }
            return false;
        }

        public bool InBounds(Zone z, int col, int row, int w, int h)
        {
            var (cols, rows) = Size(z);
            return col >= 0 && row >= 0 && col + w <= cols && row + h <= rows;
        }

        /// <summary>`item.slot_kinds`：区域落点白名单（垃圾桶全收；容器内部看接收方的 accept/reject，不看这里）。</summary>
        static bool SlotAllows(Item def, Zone zone)
        {
            if (def == null) return false;
            if (def.SlotKinds == null || def.SlotKinds.Count == 0) return true;
            return def.SlotKinds.Contains(Zones.Key(zone));
        }

        /// <summary>
        /// 落点判定（**含容器内部**）：`parentId != 0` 表示要落在"那件容器"里面。
        /// </summary>
        public bool CanPlace(Zone z, int col, int row, ItemInstance it, ItemInstance ignore = null, int parentId = 0)
        {
            if (it == null) return false;
            if (z == Zone.ExpeditionTemp) return false;                   // 临时战利品区不参与格子放置
            if (z == Zone.SquadBag)
            {
                if (!ExpeditionEngine.SquadBagAccepts(it)) return false;  // 全收物品、仅拒收 storage；不受 slot_kinds 白名单限制
                var (sc, sr) = SquadBagSize();
                if (col < 0 || row < 0 || col + it.Shape.W > sc || row + it.Shape.H > sr) return false;
                return !Occupied(Zone.SquadBag, col, row, ignore ?? it);
            }
            if (z != Zone.Bag && z != Zone.Trash && !SlotAllows(it.Def, z)) return false;
            var ig = ignore ?? it;
            if (z == Zone.Bag)
            {
                var (bc, br) = BoxSize(parentId);
                if (parentId == 0 || bg(bc, br) == false) return false;
                return col >= 0 && row >= 0 && col + it.Shape.W <= bc && row + it.Shape.H <= br
                       && !BoxOccupied(parentId, col, row, ig);
            }
            return InBounds(z, col, row, it.Shape.W, it.Shape.H) && !Occupied(z, col, row, ig);
        }

        static bool bg(int c, int r) => c > 0 && r > 0;

        public bool CanPlaceIgnoring(Zone z, int col, int row, ItemInstance it, ICollection<int> ignoreIds, int parentId = 0)
        {
            if (it == null) return false;
            if (z == Zone.ExpeditionTemp) return false;
            if (z == Zone.SquadBag)
            {
                if (!ExpeditionEngine.SquadBagAccepts(it)) return false;
                var (sc, sr) = SquadBagSize();
                if (col < 0 || row < 0 || col + it.Shape.W > sc || row + it.Shape.H > sr) return false;
                foreach (var other in _s.Items)
                {
                    if (other == null || other.Zone != Zone.SquadBag) continue;
                    if (ignoreIds != null && ignoreIds.Contains(other.Id)) continue;
                    if (Hits(it, col, row, other)) return false;
                }
                return true;
            }
            if (z != Zone.Bag && z != Zone.Trash && !SlotAllows(it.Def, z)) return false;
            if (z == Zone.Bag)
            {
                var (bc, br) = BoxSize(parentId);
                if (!bg(bc, br)) return false;
                if (col < 0 || row < 0 || col + it.Shape.W > bc || row + it.Shape.H > br) return false;
                foreach (var other in _s.Items)
                {
                    if (other.Zone != Zone.Bag || other.Parent != parentId) continue;
                    if (ignoreIds != null && ignoreIds.Contains(other.Id)) continue;
                    if (Hits(it, col, row, other)) return false;
                }
                return true;
            }
            if (!InBounds(z, col, row, it.Shape.W, it.Shape.H)) return false;
            foreach (var other in _s.Items)
            {
                if (other.Zone != z) continue;
                if (ignoreIds != null && ignoreIds.Contains(other.Id)) continue;
                if (Hits(it, col, row, other)) return false;
            }
            return true;
        }

        /// <summary>从离 (col,row) 最近的地方找连片空格（顶层区域）。</summary>
        public bool FindSpot(Zone z, int wantCol, int wantRow, int w, int h, ItemInstance ignore, out int col, out int row)
        {
            var (cols, rows) = Size(z);
            var best = int.MaxValue;
            col = row = -1;
            for (var r = 0; r + h <= rows; r++)
                for (var c = 0; c + w <= cols; c++)
                {
                    if (Occupied(z, c, r, ignore)) continue;
                    var d = (c - wantCol) * (c - wantCol) + (r - wantRow) * (r - wantRow);
                    if (d >= best) continue;
                    best = d; col = c; row = r;
                }
            return col >= 0;
        }

        /// <summary>在某件容器里找连片空格。</summary>
        public bool FindSpotInBox(int parentId, ItemInstance it, out int col, out int row)
        {
            var (cols, rows) = BoxSize(parentId);
            col = row = -1;
            if (it == null || !bg(cols, rows)) return false;
            var best = int.MaxValue;
            for (var r = 0; r + it.Shape.H <= rows; r++)
                for (var c = 0; c + it.Shape.W <= cols; c++)
                {
                    if (BoxOccupied(parentId, c, r, it)) continue;
                    var d = (c - it.Col) * (c - it.Col) + (r - it.Row) * (r - it.Row);
                    if (d >= best) continue;
                    best = d; col = c; row = r;
                }
            return col >= 0;
        }

        /// <summary>整理：面积从大到小、从左上角逐格找连片空位（02 篇《右键菜单规则》）。</summary>
        public int TidyInto(Zone z, int parentId = 0)
        {
            var order = new List<ItemInstance>();
            foreach (var it in _s.Items)
                if (z == Zone.Bag ? (it.Zone == Zone.Bag && it.Parent == parentId) : it.Zone == z) order.Add(it);
            if (order.Count == 0) return 0;

            order = ItemRules.TidyOrder(order);
            var (cols, rows) = z == Zone.Bag ? BoxSize(parentId) : Size(z);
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

        static bool IsSignboard(Item def) => def != null && def.Kind == "signboard";

        bool HasBoxContent(int parentId)
        {
            foreach (var i in _s.Items) if (i.Zone == Zone.Bag && i.Parent == parentId) return true;
            return false;
        }

        /// <summary>
        /// 能不能从它现在的地方搬到 <paramref name="to"/>。**照 01 篇的 `allowed()` ＋ 02 篇的容器规则**。
        /// `parentId != 0`＝搬进"那件容器"里面。不行时把原因写进 <see cref="LastReason"/>。
        /// </summary>
        public bool Allowed(ItemInstance it, Zone to, int parentId = 0)
        {
            LastReason = null;
            if (it == null) { LastReason = "这里放不下这个东西"; return false; }
            // 15 篇：临时战利品区只能拖进小队背包；其它区域不能往临时区拖（临时区不参与格子放置）
            if (it.Zone == Zone.ExpeditionTemp && to != Zone.SquadBag)
            {
                LastReason = Tables.T("night_temp_only_bag", "临时战利品只能放进小队背包");
                return false;
            }
            if (to == Zone.ExpeditionTemp)
            {
                LastReason = Tables.T("night_temp_not_target", "这里放不下这个东西");
                return false;
            }
            if (it.Zone == to && (to != Zone.Bag || it.Parent == parentId)) return true;

            // 15 篇：小队背包全收物品、拒收 storage；可从 Floor/Display/Bag/Trash/Machine/Temp 拖入（白名单不拦）
            if (to == Zone.SquadBag)
            {
                if (!ExpeditionEngine.SquadBagAccepts(it))
                {
                    LastReason = Tables.T("night_squad_bag_reject", "小队背包不收储藏类容器");
                    return false;
                }
                if (it.Zone == Zone.Floor || it.Zone == Zone.Display || it.Zone == Zone.Bag || it.Zone == Zone.Trash
                    || it.Zone == Zone.Machine || it.Zone == Zone.SquadBag || it.Zone == Zone.ExpeditionTemp)
                    return true;
                LastReason = Tables.T("toast_region_not_allowed", "这里放不下这个东西");
                return false;
            }
            if (to == Zone.Trash) return true;                       // 任意区域 → 垃圾桶：丢弃（单向）
            // 区域对不对由 slot_kinds 决定（02 篇《入格规则》）；容器内部另走 accept_kind / reject_kind。
            // 客人的货本来就不配 npc 白名单：从台面放回 Origin=Npc 是他的退货路径，只走归属规则。
            var returningNpcGoods = to == Zone.Npc && it.Origin == Zone.Npc
                                    && (it.Zone == Zone.Counter || it.Zone == Zone.Npc || it.Zone == Zone.Trash);
            if (to != Zone.Bag && to != Zone.Trash && !returningNpcGoods && !SlotAllows(it.Def, to))
            {
                LastReason = Tables.T("toast_region_not_allowed", "这里放不下这个东西");
                return false;
            }
            // **招牌位 ↔ 店铺主物品栏**（05 篇《招牌摆放规则》）：招牌位现在是 4×2 的普通格子区，占位走通用逻辑；
            // 这里只管"谁能上墙、下了墙去哪"这两条边。
            if (it.Zone == Zone.Signboard && to != Zone.Bag)
            {
                // 从招牌位取下：能去哪由物品自己的 `slot_kinds` 决定（当前招牌＝主物品栏）。
                return to == Zone.Floor || SlotAllows(it.Def, to);
            }
            if (to == Zone.Signboard)
            {
                if (!IsSignboard(it.Def)) { LastReason = Tables.T("toast_sign_only", "招牌位只挂收购招牌"); return false; }
                if (it.Zone == Zone.Floor || it.Zone == Zone.Counter || it.Zone == Zone.Npc ||
                    it.Zone == Zone.Display || it.Zone == Zone.Signboard || it.Zone == Zone.Trash) return true;
                LastReason = "招牌只能从能放物品的区域挂上来";
                return false;
            }
            if (it.Zone == Zone.Trash)                               // 垃圾桶 → 取回（02 篇：拖到任意合法区域）
            {
                if (to == Zone.Counter)
                    return it.Tag != "买走" && !(IsContainer(it) && HasBoxContent(it.Id));
                if (to == Zone.Floor || to == Zone.Display || to == Zone.Npc) return true;
                // to == Bag / Signboard：继续走下面的容器收容、招牌类型判定
            }

            if (to == Zone.Bag)
            {
                if (it.Zone != Zone.Floor && it.Zone != Zone.Display && it.Zone != Zone.Bag && it.Zone != Zone.Trash
                    && it.Zone != Zone.Machine && it.Zone != Zone.SquadBag)
                { LastReason = "这里放不下这个东西"; return false; }
                var ci = _s.Items.Find(x => x.Id == parentId);          // parentId 是"容器实例"的 id
                if (!ItemRules.TryEnter(ci?.Def, it.Def, out var why)) { LastReason = why; return false; }
                return true;
            }
            if (it.Zone == Zone.Bag) return to == Zone.Floor || to == Zone.Display;
            // 小队背包可拖出到店铺合法区域（主物品栏／展示柜／容器走上面的 to == Bag 规则）
            if (it.Zone == Zone.SquadBag)
            {
                if (to == Zone.Floor || to == Zone.Display) return true;
                LastReason = Tables.T("toast_region_not_allowed", "这里放不下这个东西");
                return false;
            }
            if (it.Zone == Zone.Machine) return to == Zone.Floor || to == Zone.Display;
            if (to == Zone.Display)
            {
                // NPC 的货只能通过结算买下，不能直接搬进展示柜（01 篇《归属矩阵》）。
                if (it.Origin == Zone.Npc || it.Tag == "买走")
                {
                    LastReason = "客人的货只能买下后才能放进展示柜";
                    return false;
                }
                return it.Zone == Zone.Floor || it.Zone == Zone.Counter || it.Zone == Zone.Signboard;
            }
            if (it.Zone == Zone.Display)
                return to == Zone.Floor || to == Zone.Counter || to == Zone.Signboard;
            if (it.Zone == Zone.Counter) return to == it.Origin;
            if (to == Zone.Counter)
                return it.Tag != "买走" && !(IsContainer(it) && HasBoxContent(it.Id));   // 装了东西的容器不上台面
            return it.Zone == Zone.Floor && to == Zone.Bag && !IsContainer(it);
        }
    }
}
