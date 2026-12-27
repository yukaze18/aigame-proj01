using System;
using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>格子区。`Signboard`＝05 篇的左墙招牌位（2 个位，每块招牌占 1 位）。
    /// `SquadBag`＝15 篇的小队背包（6×R 派生动态尺寸）；`ExpeditionTemp`＝临时战利品区（不参与格子放置）。</summary>
    public enum Zone { Npc, Counter, Floor, Display, Bag, Trash, Signboard, Machine, SquadBag, ExpeditionTemp }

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
        /// <summary>液体物品实例的剩余 ml（1 份＝10 ml；非液体为 0）。跨瓶扣减后记在实例上，进存档。</summary>
        public int RemainingMl;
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
        /// <summary>19 篇：开局选择的职业 id；0＝未选（旧档或测试用）。只用于展示与存档，不锁生产线。</summary>
        public int ProfessionId;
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
            var g = Tables.GFloat("fee_growth", 0.05f);
            return UnityEngine.Mathf.FloorToInt(b * UnityEngine.Mathf.Pow(1f + g, n - 1));
        }
        /// <summary>本期账单 ＝ 本期金额 ＋ 未清欠费。</summary>
        public int FeeBill { get { return FeeAt(FeeNo) + Owed; } }
        /// <summary>今天是不是缴费日。</summary>
        public bool IsFeeDay { get { return Day % FeePeriod == 0; } }
        /// <summary>04 篇：未清欠费从哪天挂账起（日历欠费横条用）；0＝没有欠费。</summary>
        public int OwedSinceDay;
        // ---------- 04 篇《日程结算规则》：夜间报告只记四项（昨天）＋ 当天累计 ----------
        public int DayDeals;
        public int DayIncome;
        public int DaySpend;
        public int LastNightDeals;
        public int LastNightIncome;
        public int LastNightSpend;
        public int LastNightGuests;
        public void RecordDeal(int spend, int income)
        {
            DayDeals++;
            if (spend > 0) DaySpend += spend;
            if (income > 0) DayIncome += income;
        }
        /// <summary>过夜时把当天记成「昨天」一条（只有四项）；新的一天从 0 重新累计。</summary>
        public void RollNightReport()
        {
            LastNightDeals = DayDeals;
            LastNightIncome = DayIncome;
            LastNightSpend = DaySpend;
            LastNightGuests = CustomersDone;
            DayDeals = 0;
            DayIncome = 0;
            DaySpend = 0;
        }
        /// <summary>店铺等级（03 篇 level：今天 ≤ day_from 的最大那一行）。</summary>
        public int ShopLevel()
        {
            int lv = 1;
            foreach (var row in Tables.Levels)
                if (row != null && row.DayFrom <= Day && row.LevelNo > lv) lv = row.LevelNo;
            return lv;
        }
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
        // ---------- 17 篇 环境状态（SY-02 的当天状态）：随机生效集合与冷却进存档 ----------
        /// <summary>当前生效的随机环境状态：env_state.id → 剩余天数（含今天）。</summary>
        public Dictionary<int, int> EnvActiveRemaining = new Dictionary<int, int>();
        /// <summary>随机环境状态冷却：env_state.id → 可再被抽中的起始日。</summary>
        public Dictionary<int, int> EnvCooldownUntil = new Dictionary<int, int>();
        /// <summary>环境状态已结算到哪一天（0＝还没算过）；同一天不重抽。</summary>
        public int EnvDayStamped;
        // ---------- 12 篇 常客频率（2026-12-22）：跨天保留，进存档 ----------
        /// <summary>常客本周记录的自然周戳（(Day−1)/7）；周变了清空周计数。</summary>
        public int RegularWeekStamp = -1;
        /// <summary>同一 NPC 本自然周已上演次数（`event.week_cap` 按它判）</summary>
        public readonly Dictionary<int, int> RegularWeekCount = new Dictionary<int, int>();
        /// <summary>同一 NPC 最近一次到访的 Day（连续天数／相邻来意用）</summary>
        public readonly Dictionary<int, int> RegularLastDay = new Dictionary<int, int>();
        /// <summary>同一 NPC 连续到访天数（`event.max_streak_days` 按它判）</summary>
        public readonly Dictionary<int, int> RegularStreak = new Dictionary<int, int>();
        /// <summary>同一 NPC 最近一次到访的 trade_kind（`event.no_repeat_kind` 按它判）</summary>
        public readonly Dictionary<int, string> RegularLastKind = new Dictionary<int, string>();
        public int RegularWeekOf(int day) => (day - 1) / 7;
        public int RegularWeekCountOf(int npcId)
            => RegularWeekStamp == RegularWeekOf(Day) && RegularWeekCount.TryGetValue(npcId, out var v) ? v : 0;
        public int RegularLastDayOf(int npcId) => RegularLastDay.TryGetValue(npcId, out var v) ? v : 0;
        public int RegularStreakOf(int npcId) => RegularStreak.TryGetValue(npcId, out var v) ? v : 0;
        public string RegularLastKindOf(int npcId) => RegularLastKind.TryGetValue(npcId, out var v) ? (v ?? "") : "";
        public void RecordRegularVisit(Event e)
        {
            if (e == null || e.NpcId <= 0) return;
            var week = RegularWeekOf(Day);
            if (RegularWeekStamp != week)
            {
                RegularWeekStamp = week;
                RegularWeekCount.Clear();
            }
            var npcId = e.NpcId;
            var lastDay = RegularLastDayOf(npcId);
            if (lastDay == Day) return;
            var streak = lastDay == Day - 1 ? RegularStreakOf(npcId) + 1 : 1;
            RegularLastDay[npcId] = Day;
            RegularStreak[npcId] = streak;
            RegularLastKind[npcId] = e.TradeKind ?? "";
            var count = RegularWeekCount.TryGetValue(npcId, out var c) ? c : 0;
            RegularWeekCount[npcId] = count + 1;
        }
        // ---------- 11 篇 人物与好感度（2026-12-22 第 0 阶段）：跨天保留，进存档 ----------
        /// <summary>熟识度：`npc.id → 值`（不显示给玩家；只在内部判条件与播到档台词）</summary>
        public readonly Dictionary<int, int> Affection = new Dictionary<int, int>();
        /// <summary>势力声望：`faction.id → 值`（16 篇；小数，夹在 −200..200）</summary>
        public readonly Dictionary<int, float> Faction = new Dictionary<int, float>();
        /// <summary>16 篇：放过名单（`npc.id` 集合，每人每类记 1 次）</summary>
        public readonly HashSet<int> SparedNpcs = new HashSet<int>();
        /// <summary>16 篇：举报名单（`npc.id` 集合，每人每类记 1 次）</summary>
        public readonly HashSet<int> ReportedNpcs = new HashSet<int>();
        /// <summary>已经说过／选过的对话与选项 id（号段 17／18 不重叠，所以放同一份）</summary>
        public readonly HashSet<int> SeenDialogues = new HashSet<int>();
        public int AffectionOf(int npcId) => Affection.TryGetValue(npcId, out var v) ? v : 0;
        public float FactionOf(int factionId) => Faction.TryGetValue(factionId, out var v) ? v : 0f;
        // ---------- v6 主界面：固定场景容器（卷轴收纳箱，8×6=48，只收 document） ----------
        /// <summary>卷轴收纳箱的物品 id（`item.xlsx` 30499）。它不是可搬容器：Zone=Bag、Parent=0，不在任何格区里显示。</summary>
        public const int ScrollboxItemId = 30499;
        /// <summary>局里已有的卷轴收纳箱实例（没点过就没有）。</summary>
        public ItemInstance Scrollbox => Items.Find(i => i != null && i.Def != null && i.Def.Id == ScrollboxItemId && i.Zone == Zone.Bag && i.Parent == 0);
        /// <summary>按需创建卷轴收纳箱实例（懒创建：不点就不占存档物品数；旧存档也能直接接上）。</summary>
        public ItemInstance EnsureScrollbox()
        {
            var b = Scrollbox;
            if (b != null) return b;
            b = Place(Zone.Bag, 0, 0, ScrollboxItemId);
            b.Parent = 0;
            return b;
        }
        // ---------- 06/07 生产：机械运行态、已读配方、玩法熟练度 ----------
        public readonly Dictionary<int, MachineState> Machines = new Dictionary<int, MachineState>();
        public readonly HashSet<int> ReadRecipes = new HashSet<int>();
        // ---------- 13 篇第三版：成长线状态按 skill_line.id（line_id）记，不再按 craft_id ----------
        public readonly Dictionary<int, int> SkillLevels = new Dictionary<int, int>();
        public readonly Dictionary<int, int> SkillExps = new Dictionary<int, int>();
        public readonly List<string> CraftLog = new List<string>();
        public string LastCraftNightLog = "";

        // ---------- SY-19 夜晚行动（15 篇第五版）----------
        /// <summary>已雇列表（不设人数上限；玩家不列入）：每名 `ExplorerId` ＋ `ExpireDay`（到期日）。</summary>
        public List<HiredExplorer> HiredExplorers = new List<HiredExplorer>();
        /// <summary>出战名单：从已雇里选出的最多 4 名佣兵（玩家始终在队、不占名额）。</summary>
        public List<int> SquadExplorerIds = new List<int>();
        /// <summary>每日候选窗口（最多 4 名，每天刷新；已雇不出现）。</summary>
        public List<int> HireWindowIds = new List<int>();
        /// <summary>累计探险次数（每次出发 +1；跨天保留）。</summary>
        public int ExpeditionCount;
        /// <summary>当晚是否已完成探险（出发置 1；进入新的一天复位 0）。</summary>
        public int ExploredTonight;
        /// <summary>夜间阶段：0＝白天/未入夜，1＝③夜间行动，2＝④夜间生产（进存档）。</summary>
        public int NightStage;
        /// <summary>当前探险的瞬时状态（不进存档；重启/读档/新游戏/新一天清空）。</summary>
        public ExpeditionRun Run;

        /// <summary>生产玩法 → 它接入的成长线（craft.skill_ids 的第一个）。</summary>
        public static int LineIdForCraft(int craftId)
        {
            var c = Tables.Craft(craftId);
            return c != null && c.SkillIds != null && c.SkillIds.Count > 0 ? c.SkillIds[0] : 0;
        }
        /// <summary>成长线默认全部启用（只按配置存在与否判断）；前端显示另由 IsSkillLineVisible 决定。</summary>
        public static bool IsSkillLineEnabled(DemoState st, int lineId)
        {
            return Tables.SkillLine(lineId) != null;
        }
        /// <summary>前端显示：玩家还没拿过这条线的任何经验时隐藏；拿过任意经验后一直显示（等级 &gt; 1 也算拿过）。</summary>
        public static bool IsSkillLineVisible(DemoState st, int lineId)
        {
            if (st == null || Tables.SkillLine(lineId) == null) return false;
            return st.SkillExpOf(lineId) > 0 || st.SkillLevelOf(lineId) > 1;
        }
        public int SkillLevelOf(int lineId)
            => SkillLevels.TryGetValue(lineId, out var lv) && lv > 0 ? lv : 1;
        public int SkillExpOf(int lineId)
            => SkillExps.TryGetValue(lineId, out var e) ? e : 0;
        public void SetSkillLevel(int lineId, int level)
        {
            var line = Tables.SkillLine(lineId);
            var max = line != null && line.MaxLevel > 0 ? line.MaxLevel : 4;
            SkillLevels[lineId] = UnityEngine.Mathf.Clamp(level, 1, max);
        }
        /// <summary>直接累加（不封顶）；一般走 GrowthEngine.AddExp。保留给旧调用点。</summary>
        public void AddSkillExpRaw(int lineId, int n) => SkillExps[lineId] = SkillExpOf(lineId) + n;

        // ---- 旧调用点（按 craft 的兼容壳）：内部映射到 skill_line.id，状态只按 line_id 记 ----
        public int CraftLevelOf(int craftId) => SkillLevelOf(LineIdForCraft(craftId));
        public int CraftExpOf(int craftId) => SkillExpOf(LineIdForCraft(craftId));
        public void SetCraftLevel(int craftId, int level) => SetSkillLevel(LineIdForCraft(craftId), level);
        public void AddCraftExp(int craftId, int n)
        {
            var lineId = LineIdForCraft(craftId);
            if (lineId > 0) GrowthEngine.AddExp(this, lineId, n);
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
        public const int GmStoreItemId = 30199;              // GM 烹饪储存区（3×3 占格、内部 40×20）
        public const int GmAlchemyStoreItemId = 30198;       // GM 炼金储存区（与烹饪分开的两个储藏区）

        public static DemoState CreateDemo(int professionId = 0)
        {
            Tables.LoadAll();
            var s = new DemoState();
            s.Cash = Tables.GInt("init_money", 1000);   // 04 / 18 篇：开局现金读表

            // 开局初始物品读 `global.init_items`（item_id:数量;…），全部自动找空位，不写固定坐标。
            // 烹饪相关物品不在初始状态里：由 GM「添加全部烹饪测试物品」放进 GM 储存区。
            Tables.Globals.TryGetValue("init_items", out var rawInit);
            foreach (var (itemId, count) in ParseItemCounts(rawInit))
                for (var i = 0; i < count; i++) s.PlaceFree(Zone.Floor, itemId);
            s.ApplyProfessionStart(professionId);    // 19 篇：职业只决定开局物品
            ExpeditionEngine.InitNewGame(s);       // SY-19：新游戏初始状态（已雇/出战空、次数 0、第 1 天候选窗口）
            EnvEngine.EnsureDay(s);                // 17 篇：到第 1 天就先定好当天环境状态（不必等开业）
            return s;
        }

        /// <summary>19 篇《职业起始包规则》：机械、配方书、工具与消耗材料全部自动落进主物品栏。</summary>
        void ApplyProfessionStart(int professionId)
        {
            ProfessionId = professionId;
            var prof = professionId > 0 ? Tables.Profession(professionId) : null;
            if (prof == null) return;
            if (prof.StartMachineId > 0) PlaceFree(Zone.Floor, prof.StartMachineId);
            if (prof.StartBookId > 0) PlaceFree(Zone.Floor, prof.StartBookId);
            if (prof.StartToolIds != null)
                foreach (var toolId in prof.StartToolIds)
                    if (toolId > 0) PlaceFree(Zone.Floor, toolId);
            foreach (var (itemId, count) in ParseItemCounts(prof.StartItems))
                for (var i = 0; i < count; i++) PlaceFree(Zone.Floor, itemId);
        }

        /// <summary>解析 `id:数量;…` 形式的物品清单（global 表用）。</summary>
        public static List<(int Id, int Count)> ParseItemCounts(string raw)
        {
            var list = new List<(int, int)>();
            if (string.IsNullOrWhiteSpace(raw)) return list;
            foreach (var token in raw.Split(new[] { ';', '；', ',', '，', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var t = token.Trim();
                if (t.Length == 0) continue;
                var parts = t.Split(new[] { ':', '：', 'x', '×' }, StringSplitOptions.None);
                if (parts.Length == 0 || !int.TryParse(parts[0].Trim(), out var id) || id <= 0) continue;
                var count = 1;
                if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out var c) && c > 0) count = c;
                list.Add((id, count));
            }
            return list;
        }

        /// <summary>找已有的某类 GM 储存区；没有就在主物品栏自动找空位放一个。</summary>
        public ItemInstance EnsureGmStore(int itemId = GmStoreItemId)
        {
            var box = Items.Find(i => i.Def != null && i.Def.Id == itemId);
            if (box != null) return box;
            return PlaceFree(Zone.Floor, itemId);
        }

        /// <summary>在某件容器内自动找空位放一件（GM 储存区用）。</summary>
        public ItemInstance PlaceFreeInBox(ItemInstance box, int itemId)
        {
            if (box?.Def == null || string.IsNullOrEmpty(box.Def.InnerGrid)) return null;
            var def = Tables.Item(itemId);
            if (def == null) return null;
            Tables.ParseSize(box.Def.InnerGrid, out var cols, out var rows);
            var shape = ItemShape.Of(def);
            for (var r = 0; r + shape.H <= rows; r++)
                for (var c = 0; c + shape.W <= cols; c++)
                {
                    var clash = false;
                    foreach (var it in Items)
                    {
                        if (it.Zone != Zone.Bag || it.Parent != box.Id) continue;
                        if (shape.Hits(it.Shape, it.Col - c, it.Row - r)) { clash = true; break; }
                    }
                    if (clash) continue;
                    var placed = Place(Zone.Bag, c, r, itemId);
                    placed.Parent = box.Id;
                    return placed;
                }
            return null;
        }

        /// <summary>清空并重填 GM 烹饪储存区（清单读 global.gm_cook_items）。返回放入件数，failed 放不下的件数。</summary>
        public int FillGmCookKit(out ItemInstance box, out int failed)
            => FillGmKit("gm_cook_items", GmStoreItemId, out box, out failed);

        /// <summary>清空并重填 GM 炼金储存区（与烹饪分开，清单读 global.gm_alchemy_items）。</summary>
        public int FillGmAlchemyKit(out ItemInstance box, out int failed)
            => FillGmKit("gm_alchemy_items", GmAlchemyStoreItemId, out box, out failed);

        public int FillGmKit(string globalKey, int storeItemId, out ItemInstance box, out int failed)
        {
            failed = 0;
            box = EnsureGmStore(storeItemId);
            if (box == null) return 0;
            var boxId = box.Id;
            Items.RemoveAll(i => i.Zone == Zone.Bag && i.Parent == boxId);
            Tables.Globals.TryGetValue(globalKey, out var raw);
            var added = 0;
            foreach (var (itemId, count) in ParseItemCounts(raw))
                for (var i = 0; i < count; i++)
                {
                    if (PlaceFreeInBox(box, itemId) != null) added++;
                    else failed++;
                }
            return added;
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
                RemainingMl = def != null ? def.LiquidMl : 0,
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
            var third = WantRateApplies(it) ? CurrentEvent.WantRate : 1f;
            var factionRate = CurrentNpc != null ? FactionEngine.PriceRate(this, CurrentNpc.Id, sell) : 0f;
            third += factionRate;
            // 17 篇：④ 环境事件倍率——同一物品同一方向命中的 price 效果先相加，
            // 再按 `1 + Σ④` 乘进报价；低于 0 时按 0 计。
            var envRate = EnvEngine.PriceRate(this, it.Def, sell);
            if (UnityEngine.Mathf.Abs(third - 1f) < 0.00001f && UnityEngine.Mathf.Abs(envRate) < 0.00001f)
                return basePrice;
            var envFactor = EnvEngine.PriceFactor(envRate);
            return UnityEngine.Mathf.RoundToInt(basePrice * third * envFactor);
        }

        /// <summary>
        /// **开业那一刻抽今天的事件**（03 篇《开业抽取规则》）：抽完按优先级排序，
        /// **今天要接待几位 ＝ 事件数**。返回事件数。**抽取只发生这一次**，营业期间不再新抽。
        /// </summary>
        public int BeginDay()
        {
            EnvEngine.EnsureDay(this);             // 17 篇：当天环境状态一开始就定好（日历/价格/抽取共用）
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
            RecordRegularVisit(e);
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
            // SY-19：新的一天清掉夜晚阶段与瞬时探险状态（到期与候选刷新由 ExpeditionEngine.OnNewDay 负责）
            ExploredTonight = 0;
            NightStage = 0;
            Run = null;
            if (Items != null) Items.RemoveAll(i => i != null && i.Zone == Zone.ExpeditionTemp);
        }

        /// <summary>
        /// **新游戏的初始状态**（18 篇《新游戏规则》）：清空上一局状态，重建第 1 天初始状态。
        /// 界面引用的是同一个 DemoState 对象，所以这里原地覆盖字段。
        /// </summary>
        public void ResetToNewGame(int professionId = 0)
        {
            var f = CreateDemo(professionId);
            ProfessionId = f.ProfessionId;
            Cash = f.Cash;
            Budget = f.Budget;
            Day = f.Day;
            CustomersToday = f.CustomersToday;
            CustomersDone = f.CustomersDone;
            Opened = f.Opened;
            GameOver = f.GameOver;
            Owed = f.Owed;
            OweCount = f.OweCount;
            OwedSinceDay = f.OwedSinceDay;
            DayDeals = f.DayDeals;
            DayIncome = f.DayIncome;
            DaySpend = f.DaySpend;
            LastNightDeals = f.LastNightDeals;
            LastNightIncome = f.LastNightIncome;
            LastNightSpend = f.LastNightSpend;
            LastNightGuests = f.LastNightGuests;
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
            // 17 篇：新游戏清空随机环境状态与冷却，再按第 1 天重算
            EnvActiveRemaining.Clear();
            EnvCooldownUntil.Clear();
            foreach (var kv in f.EnvActiveRemaining) EnvActiveRemaining[kv.Key] = kv.Value;
            foreach (var kv in f.EnvCooldownUntil) EnvCooldownUntil[kv.Key] = kv.Value;
            EnvDayStamped = f.EnvDayStamped;
            RegularWeekStamp = -1;
            RegularWeekCount.Clear();
            RegularLastDay.Clear();
            RegularStreak.Clear();
            RegularLastKind.Clear();
            // 11 篇：新游戏清空熟识度／势力／已说过的对话
            Affection.Clear();
            Faction.Clear();
            SparedNpcs.Clear();
            ReportedNpcs.Clear();
            SeenDialogues.Clear();
            Machines.Clear();
            foreach (var kv in f.Machines) Machines[kv.Key] = kv.Value;
            ReadRecipes.Clear();
            foreach (var id in f.ReadRecipes) ReadRecipes.Add(id);
            SkillLevels.Clear();
            foreach (var kv in f.SkillLevels) SkillLevels[kv.Key] = kv.Value;
            SkillExps.Clear();
            foreach (var kv in f.SkillExps) SkillExps[kv.Key] = kv.Value;
            CraftLog.Clear();
            LastCraftNightLog = "";
            HiredExplorers = new List<HiredExplorer>(f.HiredExplorers);
            SquadExplorerIds = new List<int>(f.SquadExplorerIds);
            HireWindowIds = new List<int>(f.HireWindowIds);
            ExpeditionCount = f.ExpeditionCount;
            ExploredTonight = f.ExploredTonight;
            NightStage = f.NightStage;
            Run = null;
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
