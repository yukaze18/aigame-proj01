using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    public enum Zone { Npc, Counter, Floor, Display, Bag }

    /// <summary>摆在某个格子区里的一件货。</summary>
    public class ItemInstance
    {
        public int Id;
        public Item Def;              // 表里的定义（名称／形状／价格／图标都在这）
        public Zone Zone;
        public int Col, Row;
        public int W, H;              // 当前朝向下的占格（Q/E 换向）
        public bool Rotated;
        public Zone? Origin;          // 从哪个区上的台面（拿回时回原处）
        public string Tag;            // 他刚买走的记 "买走"（不能再反手上台面）

        public string Name => Def != null ? Def.Name : ("#" + Id);
    }

    /// <summary>
    /// Demo 状态（最小可跑）：钱、客人预算、四个格子区里的货。
    /// **规矩数字全部来自表**（`item` / `quality` / `npc` / `global`），代码里不写死。
    /// </summary>
    public class DemoState
    {
        public int Cash = 1240;
        public int Budget;
        public int Day = 1;
        /// <summary>今天的来客名单有几位（开业时锁定；demo 先固定 1）</summary>
        public int CustomersToday = 1;
        /// <summary>今天已经走完（结束交易）的几位</summary>
        public int CustomersDone;
        /// <summary>
        /// 右上角那个数字：**当天名单里还没结束交易的人数**。
        /// **不随"开没开业""人在不在场"变**——早晨没开业也是 1（今天还有一位没走）——本人 2026-12-04。
        /// </summary>
        public int RemainingToday() { var n = CustomersToday - CustomersDone; return n < 0 ? 0 : n; }
        public bool Opened;             // 营业前／营业中（《开业规则》）
        public bool CustomerPresent;
        public List<ItemInstance> Items = new List<ItemInstance>();
        public int Seq;

        public Npc CurrentNpc;
        /// <summary>客人这一趟带来的货（id, 列, 行）——**上场时才摆到 NPC 物品柜台，离场时他全部带走**。</summary>
        public readonly List<(int itemId, int col, int row)> NpcStock = new List<(int, int, int)>();
        /// <summary>这次到访的偏好：标签 ＋ 点名物品（可多项，命中任一即算）——真实来源是 `event` 表</summary>
        public List<string> WantTags = new List<string>();
        public List<int> WantItemIds = new List<int>();

        public const string WantTagMedicine = "药品";

        public static DemoState CreateDemo()
        {
            Tables.LoadAll();
            var s = new DemoState();

            // 客人：今天来的第一位（表里第一行 customer）
            foreach (var n in Tables.Npcs.Values)
            {
                if (n.Kind == "customer") { s.CurrentNpc = n; break; }
            }
            if (s.CurrentNpc != null) s.Budget = s.CurrentNpc.Budget;
            s.WantTags.Add(WantTagMedicine);      // 米拉要「药品」
            s.WantItemIds.Add(30003);             // 并且点名「长明灯」

            // 客人的货先记成"他带来的"，**开业后点【下一位】才摆到台面上**（本人 2026-12-04）
            s.NpcStock.Add((30002, 1, 0));
            s.NpcStock.Add((30003, 4, 0));
            s.NpcStock.Add((30004, 9, 1));
            s.NpcStock.Add((30001, 14, 0));
            s.Place(Zone.Floor, 1, 1, 30001);
            s.Place(Zone.Floor, 3, 1, 30001);
            s.Place(Zone.Floor, 6, 0, 30002);
            s.Place(Zone.Floor, 9, 2, 30005);
            s.Place(Zone.Floor, 13, 1, 30004);
            s.Place(Zone.Floor, 17, 4, 30007);
            return s;
        }

        public ItemInstance Place(Zone zone, int col, int row, int itemId)
        {
            var def = Tables.Item(itemId);
            Tables.ParseSize(def != null ? def.Size : "1x1", out var w, out var h);
            var it = new ItemInstance
            {
                Id = ++Seq, Def = def, Zone = zone, Col = col, Row = row, W = w, H = h,
            };
            Items.Add(it);
            return it;
        }

        public bool IsWanted(ItemInstance it)
        {
            if (it?.Def == null) return false;
            if (WantItemIds.Contains(it.Def.Id)) return true;
            // 标签：demo 里按 kind/sub_kind 粗对（真实实现读 item 的标签列）
            foreach (var tag in WantTags)
            {
                if (tag == WantTagMedicine && it.Def.Kind == "product") return true;
            }
            return false;
        }

        /// <summary>卖出报价：① 基础价格（price_sell）× ② 商店默认加价（**只对卖出有效**）。</summary>
        public int PriceSellOf(ItemInstance it)
            => it?.Def == null ? 0 : UnityEngine.Mathf.RoundToInt(it.Def.PriceSell * 1.15f);

        /// <summary>买入报价：① 基础价格（price_buy）——**② 不参与**（01 篇《价格规则》方向）。</summary>
        public int PriceBuyOf(ItemInstance it)
            => it?.Def == null ? 0 : it.Def.PriceBuy;

        /// <summary>按当前面板方向取价：sell=true 表示"卖出方向"。
        /// **客人本单定价覆盖**（01 篇《价格规则》）：`deal_price_buy`／`deal_price_sell` 配了就直接用，
        /// **可为负 —— 负价就是反向付款**（玩家收钱拿货）；没配（0）才走四层价。</summary>
        public int Price(ItemInstance it, bool sell)
        {
            var npc = CurrentNpc;
            if (npc != null && it != null && it.Def != null)
            {
                var deal = sell ? npc.DealPriceSell : npc.DealPriceBuy;
                if (deal != 0) return deal;
            }
            return sell ? PriceSellOf(it) : PriceBuyOf(it);
        }
    }
}
