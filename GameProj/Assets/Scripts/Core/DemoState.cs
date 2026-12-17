using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>格子区。`Signboard`＝05 篇的左墙招牌位（2 个位，每块招牌占 1 位）。</summary>
    public enum Zone { Npc, Counter, Floor, Display, Bag, Trash, Signboard, Machine }

    /// <summary>摆在某个格子区里的一件货。</summary>
    public class ItemInstance
    {
        public int Id;
        public Item Def;              // 表里的定义（名称／形状／价格／图标都在这）
        public Zone Zone;
        public int Col, Row;
        public int W, H;              // 当前朝向下的外接矩形（Q/E 换向）
        public bool Rotated;
        public Zone? Origin;          // 从哪个区上的台面（拿回时回原处）
        public string Tag;            // 他刚买走的记 "买走"（不能再反手上台面）
        /// <summary>在哪件容器里面（`Zone == Bag` 时用它分容器；0 = 不在容器里）。</summary>
        public int Parent;
        /// <summary>当前朝向下的真实形状（外接矩形挖掉 shape_holes）——占位判定与绘制都按它。</summary>
        public ItemShape Shape;
        /// <summary>运行时剩余容量（有 charge_max 的道具；扣到 0 = 空壳，物品不消失）。</summary>
        public int Charge;
        /// <summary>**装备态**（双击装备／附魔源长期选中；右键取消）。</summary>
        public bool Equipped;
        /// <summary>附魔等施加后的属性加成（属性名 → 数值）。</summary>
        public Dictionary<string, int> Attrs = new Dictionary<string, int>();
        /// <summary>**已附魔**：附过一次就置真，**不可再附**（本人 2026-12-07）。</summary>
        public bool Enchanted;
        /// <summary>**待交付的赠品**（03 篇《赠送事件规则》）：先摆在他的柜台上，交付那一刻移到交易柜台；
        /// **台面放不下就先挂着**，玩家腾出连片空格后立刻挪。</summary>
        public bool GiftPending;
        /// <summary>品质档位（1–4；06 篇：品质是物品实例上的一个值）。</summary>
        public int Quality = 1;
        /// <summary>在机械里时：哪台机械（machine 实例 Id）＋ 哪个区（energy/rune/input/output/container）。</summary>
        public int MachineId;
        public string MachineArea = "";

        public string Name => Def != null ? Def.Name : ("#" + Id);

        /// <summary>属性加成的可读串（详情卡与自测用）。</summary>
        public string AttrsText()
        {
            if (Attrs == null || Attrs.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in Attrs) parts.Add(kv.Key + "+" + kv.Value);
            return string.Join(" ", parts);
        }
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
        /// <summary>本局结束（04 篇：第二次付不出管理费）——结束后不再响应操作。</summary>
        public bool GameOver;

        // ---------- 商会管理费（04 篇《管理费金额规则》《欠费规则》，本人 2026-12-11 落地）----------
        /// <summary>未清欠费（只允许欠 1 次，清零后也不能再欠）。</summary>
        public int Owed;
        /// <summary>已经欠过几次（0＝还允许欠；>0＝下期必须付清，再付不出就结束）。</summary>
        public int OweCount;
        /// <summary>收费周期（读 `global.fee_period_days`）。</summary>
        public int FeePeriod { get { var p = Tables.GInt("fee_period_days", 7); return p > 0 ? p : 7; } }
        /// <summary>今天是第几期管理费（第 1 天起算，第 7 天＝第 1 期）。</summary>
        public int FeeNo { get { return (Day - 1) / FeePeriod + 1; } }
        /// <summary>第 n 期管理费的金额 ＝ ⌊base × (1+growth)^(n−1)⌋。</summary>
        public int FeeAt(int n)
        {
            if (n < 1) n = 1;
            var b = Tables.GInt("fee_base", 200);
            var g = Tables.GFloat("fee_growth", 0.25f);
            return UnityEngine.Mathf.FloorToInt(b * UnityEngine.Mathf.Pow(1f + g, n - 1));
        }
        /// <summary>本期账单 ＝ 本期金额 ＋ 未清欠费。</summary>
        public int FeeBill { get { return FeeAt(FeeNo) + Owed; } }
        /// <summary>今天是不是缴费日。</summary>
        public bool IsFeeDay { get { return Day % FeePeriod == 0; } }
        public bool CustomerPresent;
        public List<ItemInstance> Items = new List<ItemInstance>();
        public int Seq;

        public Npc CurrentNpc;
        /// <summary>**今天抽到的事件**（开业那一刻定；顺序＝上场顺序）——03 篇《演出顺序规则》</summary>
        public List<Event> Today = new List<Event>();
        /// <summary>今天演到第几件（＝【下一位】要取的下标）</summary>
        public int TodayIndex;
        /// <summary>**台上这件事**：谁演、形态、起步预算、期望都在它身上（NPC 只是演员）</summary>
        public Event CurrentEvent;
        /// <summary>状态字典的旗子（`event.cond_flag` 按它判；谁置旗以后接）</summary>
        public readonly HashSet<string> Flags = new HashSet<string>();
        /// <summary>每件事整局演了几次（`event.cap` 按它判）</summary>
        public readonly Dictionary<int, int> EventPlays = new Dictionary<int, int>();
        // ---------- 06/07 生产：机械运行态、已读配方、玩法熟练度 ----------
        public readonly Dictionary<int, MachineState> Machines = new Dictionary<int, MachineState>();
        public readonly HashSet<int> ReadRecipes = new HashSet<int>();
        public readonly Dictionary<int, int> CraftLevels = new Dictionary<int, int>();
        public readonly Dictionary<int, int> CraftExps = new Dictionary<int, int>();
        public readonly List<string> CraftLog = new List<string>();
        public string LastCraftNightLog = "";

        public int CraftLevelOf(int craftId) => CraftLevels.TryGetValue(craftId, out var lv) && lv > 0 ? lv : 1;
        public void SetCraftLevel(int craftId, int level) => CraftLevels[craftId] = UnityEngine.Mathf.Clamp(level, 1, 4);
        public void AddCraftExp(int craftId, int n)
        {
            CraftExps[craftId] = (CraftExps.TryGetValue(craftId, out var e) ? e : 0) + n;
        }
        /// <summary>这次到访的期望：**大类**（`event.want_kind`，如 treasure；留空＝不限）——本人 2026-12-10</summary>
        public string WantKind = "";
        /// <summary>这次到访**拒收**的东西（与期望同一套写法；命中即"不要"）——本人 2026-12-10</summary>
        public List<string> RejectTags = new List<string>();
        public List<int> RejectItemIds = new List<int>();
        public string RejectKind = "";
        /// <summary>这次到访的偏好：标签 ＋ 点名物品（可多项，命中任一即算）——真实来源是 `event` 表</summary>
        public List<string> WantTags = new List<string>();
        public List<int> WantItemIds = new List<int>();

        public const string WantTagMedicine = "medicine";   // 标签列里的值（本人 2026-12-07：偏好按标签判）

        public static DemoState CreateDemo()
        {
            Tables.LoadAll();
            var s = new DemoState();
            s.Cash = Tables.GInt("init_money", 1000);   // 04 / 18 篇：开局现金读表

            // 谁上场、他要什么、他带多少钱 **都在事件上**（03 篇）——**开业那一刻抽、上场那一刻才定**
            // 见 BeginDay() / TakeNext()；这里只铺玩家的初始货

            // 他带来的货 **由 `event.item_ids` 决定**（可多件）——**上场那一刻才摆上去**，见 StockUp()
            s.Place(Zone.Floor, 1, 1, 30001);
            s.Place(Zone.Floor, 3, 1, 30001);
            s.Place(Zone.Floor, 6, 0, 30002);
            s.Place(Zone.Floor, 9, 2, 30005);
            s.Place(Zone.Floor, 13, 1, 30004);
            s.Place(Zone.Floor, 17, 4, 30007);

            // 02 篇的测试件（本人 2026-12-07：配一组能在界面上直接试的样板）
            s.Place(Zone.Floor, 1, 4, 30008);    // 长剑 1×4（附魔对象：weapon）
            s.Place(Zone.Floor, 3, 3, 30009);    // 附魔石 1×1（容量 5，附一次扣 2）
            s.Place(Zone.Floor, 21, 1, 30010);   // 魔法口袋 2×2（只收 magic）
            s.Place(Zone.Floor, 21, 5, 30011);   // 储藏区 3×3（slot_kinds 不含 container → 进不了容器）
            s.Place(Zone.Floor, 5, 5, 30012);    // 鱼形护符 3×2 挖空 2 格（占格样板）
            s.Place(Zone.Floor, 9, 5, 30013);    // 魔法水晶 1×2（magic → 只能进魔法口袋）
            s.Place(Zone.Floor, 3, 5, 30014);    // 空瓶 1×1
            s.Place(Zone.Floor, 12, 5, 30015);   // 皮甲 2×2（附魔对象：armor）
            // **首日就能验收招牌**（本人 2026-12-12）：两块收购招牌直接放在店铺主物品栏（2×2，第 8–9 行最空）
            s.Place(Zone.Floor, 0, 8, 30016);    // 收购招牌·材料（kind=material）
            s.Place(Zone.Floor, 3, 8, 30017);    // 收购招牌·魔法宝物（tags=magic）
            // ★ 2026-12-15 魔法烹饪演示套件（首日教学菜与 1–4 级各至少一条可直接跑）
            s.SeedCookingKit();
            return s;
        }

        /// <summary>魔法烹饪演示用货：魔锅、两本配方书、食材、辅料、调味、液体、火源、符文、镇魔后食材。</summary>
        void SeedCookingKit()
        {
            PlaceFree(Zone.Floor, 30018);                  // 魔锅 3×2
            PlaceFree(Zone.Floor, 30019);                  // 家常菜谱
            PlaceFree(Zone.Floor, 30020);                  // 魔物采食图鉴
            foreach (var id in new[] { 30021, 30022, 30023, 30024, 30025, 30026 }) PlaceFree(Zone.Floor, id);
            foreach (var id in new[] { 30027, 30027, 30027, 30027, 30027, 30027, 30028, 30028, 30028, 30028 }) PlaceFree(Zone.Floor, id);
            foreach (var id in new[] { 30029, 30029, 30030, 30030, 30031, 30031 }) PlaceFree(Zone.Floor, id);
            foreach (var id in new[] { 30033, 30033, 30034, 30034, 30035, 30035, 30036, 30036, 30037, 30037 }) PlaceFree(Zone.Floor, id);
            foreach (var id in new[] { 30038, 30038, 30039, 30039 }) PlaceFree(Zone.Floor, id);
            foreach (var id in new[] { 30040, 30041, 30042, 30043 }) PlaceFree(Zone.Floor, id);
            // 13 种生料各 1 份（可演示处理流程）
            foreach (var id in new[] { 30101, 30103, 30105, 30107, 30109, 30111, 30113, 30115, 30117, 30119, 30121, 30123, 30125 })
                PlaceFree(Zone.Floor, id);
            // 镇魔后食材各 2 份（4 级液体另多给，足够 4 级菜与处理产物演示）
            foreach (var id in new[] { 30102, 30104, 30106, 30108, 30110, 30112, 30114, 30116, 30118, 30120, 30122 })
                for (var i = 0; i < 2; i++) PlaceFree(Zone.Floor, id);
            for (var i = 0; i < 4; i++) { PlaceFree(Zone.Floor, 30124); PlaceFree(Zone.Floor, 30126); }
        }

        /// <summary>在主物品栏里按行扫描找一个连片空格放一件（用于演示套件）。</summary>
        public ItemInstance PlaceFree(Zone zone, int itemId, int cols = 24, int rows = 10)
        {
            var def = Tables.Item(itemId);
            if (def == null) return null;
            var shape = ItemShape.Of(def);
            for (var r = 0; r + shape.H <= rows; r++)
                for (var c = 0; c + shape.W <= cols; c++)
                {
                    var clash = false;
                    foreach (var it in Items)
                    {
                        if (it.Zone != zone) continue;
                        if (shape.Hits(it.Shape, it.Col - c, it.Row - r)) { clash = true; break; }
                    }
                    if (!clash) return Place(zone, c, r, itemId);
                }
            return null;
        }

        /// <summary>过夜：**垃圾桶清空**（02 篇《丢弃规则》——进新的一天那一刻永久移除，不可取回）。返回清掉几件。</summary>
        public int ClearTrash()
        {
            // 容器被丢进桶时，里面的东西仍是 Zone.Bag / Parent=容器id，并不在 Trash 区。
            // 清空必须把桶内容器以及它们的全部后代一起移除，不能留下不可见的孤儿。
            var doomed = new HashSet<int>();
            foreach (var it in Items) if (it.Zone == Zone.Trash) doomed.Add(it.Id);
            if (doomed.Count == 0) return 0;
            var changed = true;
            while (changed)
            {
                changed = false;
                foreach (var it in Items)
                    if (it.Zone == Zone.Bag && doomed.Contains(it.Parent) && doomed.Add(it.Id)) changed = true;
            }
            var n = 0;
            foreach (var it in Items) if (doomed.Contains(it.Id)) n++;
            Items.RemoveAll(i => doomed.Contains(i.Id));
            return n;
        }

        public ItemInstance Place(Zone zone, int col, int row, int itemId)
        {
            var def = Tables.Item(itemId);
            var shape = ItemShape.Of(def);
            var qlv = def?.QualityId > 0 ? (Tables.Quality(def.QualityId)?.Level ?? 1) : 1;
            var it = new ItemInstance
            {
                Id = ++Seq, Def = def, Zone = zone, Col = col, Row = row,
                W = shape.W, H = shape.H, Shape = shape,
                Charge = def != null ? def.ChargeMax : 0,
                Quality = qlv > 0 ? qlv : 1,
            };
            Items.Add(it);
            return it;
        }

        // ---------- 05 篇《展示值统计规则》：都只算**直接摆在展示柜格子里的物品** ----------

        /// <summary>**总展示值**：展示柜里所有物品 `price_base` 之和（容器内部的物品不计；容器本身按自己的 `price_base` 计）。</summary>
        public int DisplayTotalValue()
        {
            var sum = 0;
            foreach (var it in Items)
                if (it.Zone == Zone.Display && it.Def != null) sum += it.Def.PriceBase;
            return sum;
        }

        /// <summary>**分类展示值**：按 `item.kind` 分组求和（`tags` 不单独分组）。</summary>
        public Dictionary<string, int> DisplayValueByKind()
        {
            var d = new Dictionary<string, int>();
            foreach (var it in Items)
            {
                if (it.Zone != Zone.Display || it.Def == null) continue;
                var k = it.Def.Kind ?? "";
                d[k] = (d.TryGetValue(k, out var v) ? v : 0) + it.Def.PriceBase;
            }
            return d;
        }

        /// <summary>招牌位上的招牌（按位序 `Col` 从左到右）——05 篇《招牌摆放规则》。</summary>
        public List<ItemInstance> Signboards()
        {
            var list = Items.FindAll(i => i.Zone == Zone.Signboard && i.Def != null);
            list.Sort((a, b) => a.Col != b.Col ? a.Col.CompareTo(b.Col) : a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>
        /// 把招牌挂到第 `slot` 位（0／1）：同一位先取下旧的。**招牌位是 4×2 的普通格子区**（本人 2026-12-12 定），
        /// 一块招牌 2×2，所以位 0 落在 0–1 列、位 1 落在 2–3 列。**同款只挂一块**由界面挡，这里只落状态。
        /// </summary>
        public ItemInstance PlaceSignboard(int slot, int itemId)
        {
            Items.RemoveAll(i => i.Zone == Zone.Signboard && i.Col == slot * 2);
            return Place(Zone.Signboard, slot * 2, 0, itemId);
        }

        /// <summary>这次到访**明确拒收**的东西（`reject_*` 命中任一即拒）——**拒收优先于期望**（本人 2026-12-10）</summary>
        public bool IsRejected(ItemInstance it)
        {
            if (it?.Def == null) return false;
            if (RejectItemIds.Contains(it.Def.Id)) return true;
            if (!string.IsNullOrEmpty(RejectKind) && it.Def.Kind == RejectKind) return true;
            foreach (var t in RejectTags)
                if (ItemRules.HasTag(it.Def, t)) return true;
            return false;
        }

        public bool IsWanted(ItemInstance it)
        {
            if (it?.Def == null) return false;
            if (IsRejected(it)) return false;
            if (WantItemIds.Contains(it.Def.Id)) return true;
            // **期望可以配大类、也可以只配细类**（本人 2026-12-10）：命中任一即算他要的
            if (!string.IsNullOrEmpty(WantKind) && it.Def.Kind == WantKind) return true;
            // 标签命中（`item.tags` 可重叠多类）——本人 2026-12-07：偏好按标签判，不再按 kind 粗对
            foreach (var tag in WantTags)
                if (ItemRules.HasTag(it.Def, tag)) return true;
            return false;
        }

        /// <summary>品质倍率（`quality.multiplier`）；没配品质的按 1 计。</summary>
        public float QualityMultiplierOf(ItemInstance it)
        {
            if (it?.Def == null) return 1f;
            var lv = it.Quality > 0 ? it.Quality : (Tables.Quality(it.Def.QualityId)?.Level ?? 1);
            var q = Tables.QualityByLevel(lv);
            return q != null && q.Multiplier > 0f ? q.Multiplier : 1f;
        }

        /// <summary>① 方向基准价：方向价 × 品质倍率（不含商店加价、不含需求倍率）。</summary>
        public int DirectionBasePrice(ItemInstance it, bool sell)
        {
            if (it?.Def == null) return 0;
            var raw = (sell ? it.Def.PriceSell : it.Def.PriceBuy) * QualityMultiplierOf(it);
            return UnityEngine.Mathf.RoundToInt(raw);
        }

        /// <summary>② 商店默认加价（读 `global.shop_markup`，只对卖出有效）。</summary>
        public float ShopMarkup => Tables.GFloat("shop_markup", 1.15f);

        /// <summary>这次到访的 ③ 层需求倍率是否作用于这件货。</summary>
        public bool WantRateApplies(ItemInstance it)
        {
            var e = CurrentEvent;
            return e != null && UnityEngine.Mathf.Abs(e.WantRate - 1f) > 0.0001f
                   && UnityEngine.Mathf.Abs(e.WantRate) > 0.0001f
                   && it != null && IsWanted(it);
        }

        /// <summary>卖出报价：① 方向基准价 × ② 商店默认加价。</summary>
        public int PriceSellOf(ItemInstance it)
            => it?.Def == null ? 0 : UnityEngine.Mathf.RoundToInt(DirectionBasePrice(it, true) * ShopMarkup);

        /// <summary>买入报价：① 方向基准价——**② 不参与**（01 篇《价格规则》方向）。</summary>
        public int PriceBuyOf(ItemInstance it)
            => DirectionBasePrice(it, false);

        /// <summary>按当前面板方向取价：sell=true 表示"卖出方向"。
        /// **③ 层需求倍率来自这次到访的事件**（`event.want_rate`，01 篇《价格规则》）：**命中期望才乘**，
        /// **倍率可以为负——负值就是反向付款**（买入方向为负＝玩家收钱拿货）。</summary>
        public int Price(ItemInstance it, bool sell)
        {
            var basePrice = sell ? PriceSellOf(it) : PriceBuyOf(it);
            if (it == null || it.Def == null) return basePrice;
            if (!WantRateApplies(it)) return basePrice;
            return UnityEngine.Mathf.RoundToInt(basePrice * CurrentEvent.WantRate);
        }

        /// <summary>
        /// **开业那一刻抽今天的事件**（03 篇《开业抽取规则》）：抽完按优先级排序，
        /// **今天要接待几位 ＝ 事件数**。返回事件数。**抽取只发生这一次**，营业期间不再新抽。
        /// </summary>
        public int BeginDay()
        {
            Today = Scheduler.DrawToday(this);
            TodayIndex = 0;
            CurrentEvent = null;
            CurrentNpc = null;
            CustomerPresent = false;
            CustomersDone = 0;
            CustomersToday = Today.Count;
            WantTags.Clear();
            WantItemIds.Clear();
            WantKind = "";
            RejectTags.Clear();
            RejectItemIds.Clear();
            RejectKind = "";
            return Today.Count;
        }

        /// <summary>
        /// **取下一件事上场**（03 篇《演出顺序规则》）：由它的 `npc_id` 带出演员；
        /// 起步预算、期望、带来的货**都从事件读**；演一次记进 `EventPlays`（`cap` 用）。
        /// 返回 null ＝ 今天的事件演完了。
        /// </summary>
        public Event TakeNext()
        {
            if (TodayIndex >= Today.Count) { CurrentEvent = null; CurrentNpc = null; return null; }
            var e = Today[TodayIndex++];
            CurrentEvent = e;
            CurrentNpc = Tables.Npcs.TryGetValue(e.NpcId, out var n) ? n : null;
            Budget = e.Budget;
            WantTags = new List<string>(e.WantTags);
            WantItemIds = new List<int>(e.WantItemIds);
            WantKind = e.WantKind ?? "";
            RejectTags = new List<string>(e.RejectTags);
            RejectItemIds = new List<int>(e.RejectItemIds);
            RejectKind = e.RejectKind ?? "";
            EventPlays[e.Id] = (EventPlays.TryGetValue(e.Id, out var c) ? c : 0) + 1;
            return e;
        }

        /// <summary>
        /// **把他这次带来的货摆上 NPC 物品柜台**——来源＝`event.item_ids`，**可多件**（本人 2026-12-09 定："多人多件、不写死"）。
        /// 用 `map` 找连片空格；**放不下就少摆几件**（03 篇《今日事件抽取规则》：抽不满不补）。**返回实际摆上的那几件**。
        /// </summary>
        public List<ItemInstance> StockUp(ZoneMap map, List<int> itemIds)
        {
            var placed = new List<ItemInstance>();
            if (itemIds == null) return placed;
            foreach (var itemId in itemIds)
            {
                var def = Tables.Item(itemId);
                if (def == null) continue;
                var shape = ItemShape.Of(def);
                // ⚠️ `ignore` 不能传 null：`ZoneMap.Hits` 会读它的 Shape（踩过：NRE）
                var probe = new ItemInstance { Id = 0, Zone = Zone.Npc, Shape = shape, W = shape.W, H = shape.H };
                if (!map.FindSpot(Zone.Npc, 2, 0, shape.W, shape.H, probe, out var c, out var r)) break;
                placed.Add(Place(Zone.Npc, c, r, itemId));
            }
            return placed;
        }

        /// <summary>今天是星期几（**第 1 天 ＝ 周一**：这样第 7／14／21 天正好是**周日＝收租日**，与房租口径自洽）</summary>
        public string WeekdayCn()
        {
            var names = new[] { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            return names[((Day - 1) % 7 + 7) % 7];
        }

        /// <summary>下一次**缴费日**是第几天（周期读 `global.fee_period_days`，默认 7；2026-12-11 由 `rent_*` 改名）。</summary>
        public int NextRentDay()
        {
            var p = Tables.GInt("fee_period_days", 7);
            if (p <= 0) p = 7;
            return ((Day - 1) / p + 1) * p;
        }

        /// <summary>距下一次缴费还有几天（当天＝0）。</summary>
        public int DaysUntilRent() => NextRentDay() - Day;

        /// <summary>过夜：清掉今天的计划（**次日【开业】再抽**）。</summary>
        public void ResetDay()
        {
            Today.Clear();
            TodayIndex = 0;
            CurrentEvent = null;
            CurrentNpc = null;
            CustomerPresent = false;
            CustomersDone = 0;
            CustomersToday = 0;
        }

        /// <summary>
        /// **新游戏的初始状态**（18 篇《新游戏规则》）：清空上一局状态，重建第 1 天初始状态。
        /// 界面引用的是同一个 DemoState 对象，所以这里原地覆盖字段。
        /// </summary>
        public void ResetToNewGame()
        {
            var f = CreateDemo();
            Cash = f.Cash;
            Budget = f.Budget;
            Day = f.Day;
            CustomersToday = f.CustomersToday;
            CustomersDone = f.CustomersDone;
            Opened = f.Opened;
            GameOver = f.GameOver;
            Owed = f.Owed;
            OweCount = f.OweCount;
            CustomerPresent = f.CustomerPresent;
            Seq = f.Seq;
            Items = new List<ItemInstance>(f.Items);
            CurrentNpc = f.CurrentNpc;
            Today = new List<Event>(f.Today);
            TodayIndex = f.TodayIndex;
            CurrentEvent = f.CurrentEvent;
            Flags.Clear();
            foreach (var x in f.Flags) Flags.Add(x);
            EventPlays.Clear();
            foreach (var kv in f.EventPlays) EventPlays[kv.Key] = kv.Value;
            Machines.Clear();
            foreach (var kv in f.Machines) Machines[kv.Key] = kv.Value;
            ReadRecipes.Clear();
            foreach (var id in f.ReadRecipes) ReadRecipes.Add(id);
            CraftLevels.Clear();
            foreach (var kv in f.CraftLevels) CraftLevels[kv.Key] = kv.Value;
            CraftExps.Clear();
            foreach (var kv in f.CraftExps) CraftExps[kv.Key] = kv.Value;
            CraftLog.Clear();
            LastCraftNightLog = "";
            WantKind = f.WantKind;
            RejectKind = f.RejectKind;
            WantTags = new List<string>(f.WantTags);
            WantItemIds = new List<int>(f.WantItemIds);
            RejectTags = new List<string>(f.RejectTags);
            RejectItemIds = new List<int>(f.RejectItemIds);
        }

        /// <summary>按当前事件重建这一场到访的期望／拒收字段（这些字段是事件的派生值，不进存档）。</summary>
        public void ApplyWantFieldsFromEvent()
        {
            var e = CurrentEvent;
            WantTags = e != null && e.WantTags != null ? new List<string>(e.WantTags) : new List<string>();
            WantItemIds = e != null && e.WantItemIds != null ? new List<int>(e.WantItemIds) : new List<int>();
            WantKind = e != null ? (e.WantKind ?? "") : "";
            RejectTags = e != null && e.RejectTags != null ? new List<string>(e.RejectTags) : new List<string>();
            RejectItemIds = e != null && e.RejectItemIds != null ? new List<int>(e.RejectItemIds) : new List<int>();
            RejectKind = e != null ? (e.RejectKind ?? "") : "";
        }
    }
}
