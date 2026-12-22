using System;
using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>已雇佣兵（SY-19，15 篇第五版）：`ExplorerId` 对应 explorer.id；`ExpireDay`＝到期日（当天雇佣当天算第 1 天，+7）。</summary>
    public class HiredExplorer
    {
        public int ExplorerId { get; set; }
        public int ExpireDay { get; set; }
    }

    /// <summary>小队派生值（玩家＋当前出战佣兵；待命不计入）。全部实时计算，不存档。</summary>
    public class TeamInfo
    {
        public int Power;
        public int Atk;
        public int Def;
        public int Vit;
        public int BonusCook;
        public int BonusAlchemy;
        public int BonusForge;
        public int BonusAll;
        public int MercCount;
        public int ActionPointsMax;   // 本次小队出发时的行动值上限（玩家基础 + 出战佣兵 ×4，上限 20）
        public bool HasCookTalent, HasAlchemyTalent, HasForgeTalent;   // 队伍里是否有对应生产线天赋的佣兵
        public int BagCols;
        public int BagRows;
        public int BagCells;
    }

    /// <summary>
    /// 一次探险的瞬时状态（**不进存档**）：地点、事件序号、当前事件、临时战利品与统计。
    /// `NextEvent` 推进；最后一个事件后 `IsFinished=true`，`NewUnlockedSpotIds` 已算好。
    /// </summary>
    public class ExpeditionRun
    {
        public int SpotId;
        public int EventIndex;          // 0 起
        public int EventCount;
        public ExpeditionEvent CurrentEvent;
        public bool IsFinished;
        public int LeftInFieldCount;    // 已在【继续】时留在野外的件数累计
        public int CountBefore;         // 出发前的累计探险次数 A（出发后为 A+1）
        public List<int> NewUnlockedSpotIds = new List<int>();

        // ---------- SY-19 v2：行动值与事件过程 ----------
        public int ActionPoints;        // 当前剩余行动值
        public int MaxActionPoints;     // 本次探险行动值上限
        public bool PendingStrategy;    // 当前事件尚未选应对策略
        public bool EventResolved;      // 已选策略、战利品已出
        public int ChosenStrategyId;
        public string ChosenStrategyName = "";
        public string ChosenFeedback = "";
        public int LastHighTierBonus;

        internal readonly List<ExpeditionEvent> Events = new List<ExpeditionEvent>();
        internal readonly HashSet<int> RunItemIds = new HashSet<int>();
        internal TeamInfo TeamSnapshot;
        internal DemoState Owner;

        /// <summary>是否最后一个事件（0 起：EventIndex == EventCount − 1）。</summary>
        public bool IsLastEvent => EventIndex >= EventCount - 1;

        /// <summary>临时战利品区格子区列数（读 global.expedition_temp_cols，默认 10）。</summary>
        public int TempCols => ExpeditionEngine.TempCols;

        /// <summary>临时战利品区行数（按真实格子落位算，≥1；空区默认 6）。</summary>
        public int TempRows(DemoState s) => ExpeditionEngine.TempRows(s, this);

        /// <summary>本次探险生成、当前仍在临时战利品区（Zone.ExpeditionTemp）的物品实例 id。已拖进小队背包的不在列。</summary>
        public List<int> TempItemIds
        {
            get
            {
                var ids = new List<int>();
                if (Owner == null || Owner.Items == null) return ids;
                foreach (var it in Owner.Items)
                    if (it != null && it.Zone == Zone.ExpeditionTemp && RunItemIds.Contains(it.Id)) ids.Add(it.Id);
                return ids;
            }
        }

        /// <summary>本次探险新放入小队背包的件数（只算本次生成、且当前在小队背包里的物品；不含此前已在包里的）。</summary>
        public int NewAddedCount
        {
            get
            {
                if (Owner == null || Owner.Items == null) return 0;
                var n = 0;
                foreach (var it in Owner.Items)
                    if (it != null && it.Zone == Zone.SquadBag && RunItemIds.Contains(it.Id)) n++;
                return n;
            }
        }

        /// <summary>预抽好的第 index 个事件（0 起）；越界返回 null。</summary>
        public ExpeditionEvent EventAt(int index)
            => index >= 0 && index < Events.Count ? Events[index] : null;
    }

    /// <summary>
    /// SY-19 夜晚行动引擎（15 篇第五版）：小队编制、周雇佣与每日候选、到期/解雇、地点门槛、出发校验、
    /// 事件与产出池抽取、材料产出加成、临时战利品、小队背包容量/收容、读档清洗。
    /// 权重随机与区间随机都可注入 `System.Random`；默认 RNG 用固定 seed（`DefaultSeed`），
    /// 需要完全复现时调用 `ResetDefaultRng()` 或显式传 `new Random(seed)`。
    /// 规格唯一源：策划/功能文档/15-夜晚行动.md；契约：_logs/night15_contract.md。
    /// </summary>
    public static class ExpeditionEngine
    {
        public const int DefaultSeed = 20261221;
        public const int HireDays = 7;

        // ---------- 2026-12-21 第二轮：行动值 / 雇佣上限 / 候选窗口上限（读 global，每次实时派生） ----------
        /// <summary>玩家本人的基础行动值（global.expedition_action_points，初值 4）。</summary>
        public static int ActionBase => Math.Max(0, Tables.GInt("expedition_action_points", 4));
        /// <summary>每名出战佣兵增加的行动值（global.expedition_action_per_mercenary，初值 4；待命不计）。</summary>
        public static int ActionPerMercenary => Math.Max(0, Tables.GInt("expedition_action_per_mercenary", 4));
        /// <summary>行动值上限（global.expedition_action_max，初值 20）。</summary>
        public static int ActionCap => Math.Max(1, Tables.GInt("expedition_action_max", 20));
        /// <summary>每个事件触发时必定扣除的基础行动值（global.expedition_event_base_cost，初值 1）。</summary>
        public static int EventBaseCost => Math.Max(1, Tables.GInt("expedition_event_base_cost", 1));

        static Random _defaultRng = new Random(DefaultSeed);

        /// <summary>把默认 RNG 重置到固定 seed（不传＝DefaultSeed）——用于默认路径下的可复现。</summary>
        public static void ResetDefaultRng(int seed = DefaultSeed)
        {
            _defaultRng = new Random(seed);
        }

        static Random Rng(Random rng) => rng ?? _defaultRng;

        // ------------------------------------------------------------------ 新游戏／小队／派生值

        /// <summary>新游戏初始：清空已雇/出战/候选/次数/当晚状态/瞬时状态，并生成第 1 天的候选窗口（默认 RNG）。</summary>
        public static void InitNewGame(DemoState s)
        {
            if (s == null) return;
            s.HiredExplorers = new List<HiredExplorer>();
            s.SquadExplorerIds = new List<int>();
            s.HireWindowIds = new List<int>();
            s.ExpeditionCount = 0;
            s.ExploredTonight = 0;
            s.NightStage = 0;
            s.Run = null;
            if (s.Items != null) s.Items.RemoveAll(it => it != null && it.Zone == Zone.ExpeditionTemp);
            RefreshHireWindow(s);
        }

        /// <summary>个人战力 = 攻击 + 防御 + 体魄（派生值）。</summary>
        public static int PersonalPower(Explorer e) => e == null ? 0 : e.Atk + e.Def + e.Vit;

        static bool IsMerc(Explorer e) => e != null && e.IsPlayer == 0;

        /// <summary>小队派生值：玩家本人始终在队；佣兵来自已雇佣兵（空位上限随已解锁地点成长，无待命）。</summary>
        public static TeamInfo Team(DemoState s)
        {
            var t = new TeamInfo();
            void Add(Explorer e)
            {
                if (e == null) return;
                t.Power += PersonalPower(e);
                t.Atk += e.Atk;
                t.Def += e.Def;
                t.Vit += e.Vit;
                t.BonusCook += e.BonusCook;
                t.BonusAlchemy += e.BonusAlchemy;
                t.BonusForge += e.BonusForge;
                t.BonusAll += e.BonusAll;
                t.BagCols += e.BagCols;         // 2026-12-21：背包尺寸按每个成员独立累加（玩家基础 8×4 + 各佣兵加成）
                t.BagRows += e.BagRows;
                var tal = (e.Talent ?? "").Trim().ToLowerInvariant();
                if (tal == "cook") t.HasCookTalent = true;
                else if (tal == "alchemy") t.HasAlchemyTalent = true;
                else if (tal == "forge") t.HasForgeTalent = true;
            }

            Add(Tables.PlayerExplorer);
            if (s != null && s.SquadExplorerIds != null)
            {
                var seen = new HashSet<int>();
                foreach (var id in s.SquadExplorerIds)
                {
                    if (!seen.Add(id)) continue;
                    if (!Tables.Explorers.TryGetValue(id, out var e) || !IsMerc(e)) continue;
                    Add(e);
                    t.MercCount++;
                }
            }

            if (t.BagCols < 1) t.BagCols = 1;
            if (t.BagRows < 1) t.BagRows = 1;
            t.BagCells = t.BagCols * t.BagRows;
            // 行动值上限 = min(上限, 玩家基础 + 出战佣兵数 × 每名 +4)；待命佣兵不计
            t.ActionPointsMax = Math.Min(ActionCap, ActionBase + t.MercCount * ActionPerMercenary);
            return t;
        }

        /// <summary>已解锁地点数（`unlock_expeditions ≤ 累计探险次数`，至少 1）——佣兵空位与候选窗口上限都按它成长。</summary>
        public static int UnlockedSpotCount(DemoState s)
        {
            var n = 0;
            if (s != null)
                foreach (var sp in Tables.ExpeditionSpots)
                    if (sp != null && sp.UnlockExpeditions <= s.ExpeditionCount) n++;
            return n < 1 ? 1 : n;
        }

        /// <summary>佣兵空位上限（＝可雇佣人数上限，不再单独设数据）：每解锁 1 个地点多 1 个空位，初始 1，随探索成长；空位满即不能继续雇佣。</summary>
        public static int SquadMercSlots(DemoState s)
        {
            var mercs = 0;
            foreach (var e in Tables.Explorers.Values) if (IsMerc(e)) mercs++;
            var cap = UnlockedSpotCount(s);
            return Math.Max(1, mercs > 0 ? Math.Min(mercs, cap) : cap);
        }

        /// <summary>当前空位数（＝佣兵空位上限 − 已雇佣兵数，最小 0）——直接用空位限制雇佣。</summary>
        public static int EmptyMercSlots(DemoState s)
        {
            var hired = s != null && s.HiredExplorers != null ? s.HiredExplorers.Count : 0;
            return Math.Max(0, SquadMercSlots(s) - hired);
        }

        /// <summary>队伍是否有指定生产线天赋（cook / alchemy / forge）；空/非法返回 false。</summary>
        public static bool TeamHasTalent(TeamInfo t, string talent)
        {
            if (t == null) return false;
            switch ((talent ?? "").Trim().ToLowerInvariant())
            {
                case "cook": return t.HasCookTalent;
                case "alchemy": return t.HasAlchemyTalent;
                case "forge": return t.HasForgeTalent;
                default: return false;
            }
        }

        /// <summary>每日候选窗口上限 = 基础 3 + (已解锁地点数 − 1) × 每图 +1；随探索解锁地点成长。</summary>
        public static int HireWindowCap(DemoState s)
        {
            var mercs = 0;
            foreach (var e in Tables.Explorers.Values) if (IsMerc(e)) mercs++;
            var baseCap = Math.Max(1, Tables.GInt("expedition_candidate_base", 3));
            var perMap = Math.Max(0, Tables.GInt("expedition_candidate_per_map", 1));
            var cap = baseCap + (UnlockedSpotCount(s) - 1) * perMap;
            return Math.Max(1, mercs > 0 ? Math.Min(mercs, cap) : cap);
        }

        /// <summary>剩余天数 = expire_day − 当前天数（含当天）；已到期返回 0。</summary>
        public static int RemainingDays(DemoState s, HiredExplorer h)
        {
            if (s == null || h == null) return 0;
            var d = h.ExpireDay - s.Day;
            return d > 0 ? d : 0;
        }

        /// <summary>是否在已雇列表中。</summary>
        public static bool IsHired(DemoState s, int explorerId)
        {
            if (s == null || s.HiredExplorers == null) return false;
            foreach (var h in s.HiredExplorers)
                if (h != null && h.ExplorerId == explorerId) return true;
            return false;
        }

        /// <summary>小队背包行数 R（公式见 15 篇《战利品分配与小队背包规则》）。</summary>
        public static int SquadBagRows(DemoState s) => Team(s).BagRows;

        /// <summary>小队背包列数（固定 6，读 global.squad_bag_cols）。</summary>
        public static int SquadBagCols(DemoState s) => Team(s).BagCols;

        /// <summary>把小队背包当前尺寸登记到 ZoneMap（只 SetSize，不移动任何已有物品）。</summary>
        public static void SyncSquadBagSize(DemoState s, ZoneMap map)
        {
            if (s == null || map == null) return;
            var t = Team(s);
            map.SetSize(Zone.SquadBag, t.BagCols, t.BagRows);
        }

        /// <summary>小队背包收容：全收物品，仅拒收 storage（`Def.Kind == "storage"` 或 `Def.ContainerKind == "storage"`）。</summary>
        public static bool SquadBagAccepts(ItemInstance it) => ItemRules.SquadBagAccepts(it);

        // ------------------------------------------------------------------ 候选窗口／雇佣／解雇

        /// <summary>
        /// 刷新当日候选窗口：可抽池＝`is_player=0`、`open_day ≤ 当天`、当前不在已雇列表的佣兵；
        /// 等概率不放回抽最多 `HireWindowCap(s)` 名（初始 3，随已解锁地点 +1；不足全取），结果按 id 升序存入 `HireWindowIds`。
        /// </summary>
        public static void RefreshHireWindow(DemoState s, Random rng = null)
        {
            if (s == null) return;
            if (s.HireWindowIds == null) s.HireWindowIds = new List<int>();
            s.HireWindowIds.Clear();
            var r = Rng(rng);
            var hired = new HashSet<int>();
            if (s.HiredExplorers != null)
                foreach (var h in s.HiredExplorers)
                    if (h != null) hired.Add(h.ExplorerId);

            var pool = new List<int>();
            foreach (var e in Tables.Explorers.Values)
                if (IsMerc(e) && e.OpenDay <= s.Day && !hired.Contains(e.Id)) pool.Add(e.Id);
            pool.Sort();

            var take = Math.Min(HireWindowCap(s), pool.Count);
            for (var i = 0; i < take; i++)            // 部分 Fisher–Yates：前 take 个即等概率无放回样本
            {
                var j = r.Next(i, pool.Count);
                var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
            }
            var picked = pool.GetRange(0, take);
            picked.Sort();
            s.HireWindowIds.AddRange(picked);
        }

        /// <summary>
        /// 进入新的一天（在 `Day++` 之后调用）：① 到期（expire_day ≤ Day）成员从已雇/出战移除并回可抽池；
        /// ② `ExploredTonight = 0`；③ 先到期后刷新候选；④ `NightStage = 0`；清瞬时 Run/Temp。
        /// 小队背包内物品不清理、不移动。
        /// </summary>
        public static void OnNewDay(DemoState s, Random rng = null)
        {
            if (s == null) return;
            s.Run = null;
            ClearTemp(s, false);
            NormalizeLists(s);

            var expired = new HashSet<int>();
            for (var i = s.HiredExplorers.Count - 1; i >= 0; i--)
            {
                var h = s.HiredExplorers[i];
                if (h == null) { s.HiredExplorers.RemoveAt(i); continue; }
                if (h.ExpireDay <= s.Day)
                {
                    expired.Add(h.ExplorerId);
                    s.HiredExplorers.RemoveAt(i);
                }
            }
            s.SquadExplorerIds.RemoveAll(id => expired.Contains(id));

            s.ExploredTonight = 0;
            RefreshHireWindow(s, rng);
            s.NightStage = 0;
        }

        /// <summary>
        /// 周雇佣：返回 0 成功 / −1 不可雇 / −2 钱不够 / −3 空位已满（佣兵空位上限＝已解锁地点数）。
        /// 仅当 explorerId 在当天候选窗口、`open_day ≤ 当天`、未雇佣、当晚尚未出发（ExploredTonight=0）时可雇；
        /// 扣一周 `hire_price`，记 `ExpireDay = Day + 7`，出战未满 4 自动出战，从候选窗口移除。
        /// </summary>
        public static int Hire(DemoState s, int explorerId, Random rng = null)
        {
            if (s == null) return -1;
            if (s.ExploredTonight != 0) return -1;
            if (s.HireWindowIds == null || !s.HireWindowIds.Contains(explorerId)) return -1;
            if (!Tables.Explorers.TryGetValue(explorerId, out var e) || !IsMerc(e)) return -1;
            if (e.OpenDay > s.Day) return -1;
            if (IsHired(s, explorerId)) return -1;
            if (s.HiredExplorers != null && s.HiredExplorers.Count >= SquadMercSlots(s)) return -3;
            if (s.Cash < e.HirePrice) return -2;

            s.Cash -= e.HirePrice;
            if (s.HiredExplorers == null) s.HiredExplorers = new List<HiredExplorer>();
            s.HiredExplorers.Add(new HiredExplorer { ExplorerId = explorerId, ExpireDay = s.Day + HireDays });
            if (s.SquadExplorerIds == null) s.SquadExplorerIds = new List<int>();
            if (!s.SquadExplorerIds.Contains(explorerId)) s.SquadExplorerIds.Add(explorerId);   // 雇佣即入队，无待命
            s.HireWindowIds.Remove(explorerId);
            return 0;
        }

        /// <summary>解雇（也只移除已雇/出战）：不退费、不动小队背包；当天候选窗口不补抽。</summary>
        public static void Fire(DemoState s, int explorerId)
        {
            if (s == null) return;
            if (s.HiredExplorers != null) s.HiredExplorers.RemoveAll(h => h == null || h.ExplorerId == explorerId);
            if (s.SquadExplorerIds != null) s.SquadExplorerIds.RemoveAll(id => id == explorerId);
        }

        // ------------------------------------------------------------------ 地点／出发校验

        /// <summary>已解锁地点（`unlock_expeditions ≤ 累计探险次数`），按 id 升序。</summary>
        public static List<ExpeditionSpot> ListedSpots(DemoState s)
        {
            var list = new List<ExpeditionSpot>();
            if (s == null) return list;
            foreach (var sp in Tables.ExpeditionSpots)
                if (sp != null && sp.UnlockExpeditions <= s.ExpeditionCount) list.Add(sp);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>地点三态：0 可出发 / 1 战力不足（总战力 &lt; need_power）/ 2 属性不足（总战力够但三维有未达项）。</summary>
        public static int SpotState(DemoState s, ExpeditionSpot spot)
        {
            if (spot == null) return 1;
            var t = Team(s);
            if (t.Power < spot.NeedPower) return 1;
            if (t.Atk < spot.NeedAtk || t.Def < spot.NeedDef || t.Vit < spot.NeedVit) return 2;
            return 0;
        }

        /// <summary>不可出发原因（飘字／状态行）：可出发返回 ""；战力不足／属性不足返回对应文案。</summary>
        public static string SpotBlockReason(DemoState s, ExpeditionSpot spot)
        {
            var st = SpotState(s, spot);
            if (st == 1) return Tables.T("night_no_power", "战力不足，去不了这里");
            if (st == 2) return Tables.T("night_no_attr", "属性不足，去不了这里");
            return "";
        }

        /// <summary>地点卡未达项的明细文案（只列未达项）；可出发返回 ""。</summary>
        public static string SpotBlockDetail(DemoState s, ExpeditionSpot spot)
        {
            if (spot == null) return "";
            var t = Team(s);
            if (t.Power < spot.NeedPower)
                return "战力不足：需要总战力 " + spot.NeedPower + "（当前 " + t.Power + "）";
            if (t.Atk < spot.NeedAtk || t.Def < spot.NeedDef || t.Vit < spot.NeedVit)
            {
                var need = new List<string>();
                var cur = new List<string>();
                if (t.Atk < spot.NeedAtk) { need.Add("攻击 " + spot.NeedAtk); cur.Add(t.Atk.ToString()); }
                if (t.Def < spot.NeedDef) { need.Add("防御 " + spot.NeedDef); cur.Add(t.Def.ToString()); }
                if (t.Vit < spot.NeedVit) { need.Add("体魄 " + spot.NeedVit); cur.Add(t.Vit.ToString()); }
                return "属性不足：需要" + string.Join("／", need) + "（当前 " + string.Join("／", cur) + "）";
            }
            return "";
        }

        /// <summary>
        /// 出发校验（固定顺序，第一项不过就停）：0 过 / 1 今晚已探险 / 2 未选或未解锁 / 3 战力不足 / 4 属性不足。
        /// 不检查小队背包容量、不检查玩家容器。
        /// </summary>
        public static int ValidateDepart(DemoState s, int spotId)
        {
            if (s == null) return 2;
            if (s.ExploredTonight != 0) return 1;
            var spot = Tables.Spot(spotId);
            if (spot == null || spot.UnlockExpeditions > s.ExpeditionCount) return 2;
            var t = Team(s);
            if (t.Power < spot.NeedPower) return 3;
            if (t.Atk < spot.NeedAtk || t.Def < spot.NeedDef || t.Vit < spot.NeedVit) return 4;
            return 0;
        }

        // ------------------------------------------------------------------ 加成公式

        /// <summary>
        /// 某产出池行适用的总加成 B（百分点）：对应类别小队合计（none 时取 0）＋ 全部材料加成合计。
        /// 类别：cook / alchemy / forge / none。
        /// </summary>
        public static int BonusPercent(TeamInfo t, string bonusKind)
        {
            if (t == null) return 0;
            switch ((bonusKind ?? "").Trim().ToLowerInvariant())
            {
                case "cook": return t.BonusCook + t.BonusAll;
                case "alchemy": return t.BonusAlchemy + t.BonusAll;
                case "forge": return t.BonusForge + t.BonusAll;
                case "none": return t.BonusAll;
                default: return t.BonusAll;
            }
        }

        /// <summary>最终件数 ＝ 基础件数 + floor(基础件数 × B ÷ 100)。</summary>
        public static int FinalQty(int baseQty, int bonus)
        {
            if (baseQty <= 0) return 0;
            var add = (int)Math.Floor(baseQty * (double)bonus / 100.0);
            var q = baseQty + add;
            return q < 0 ? 0 : q;
        }

        // ------------------------------------------------------------------ 探险：出发／事件／战利品／继续

        /// <summary>
        /// 出发（先过 ValidateDepart；不过返回 null，不改任何状态）：
        /// 清残留瞬时状态；置 `ExploredTonight=1`、`ExpeditionCount+1`；按地点 event_count 预抽事件（按权重、有放回）；
        /// 置行动值（`global.expedition_action_points`）与 `PendingStrategy=true`，**不**预生成第 1 个事件战利品
        /// （等玩家调用 `ChooseStrategy`）；返回本次 Run（同时挂到 `s.Run`）。
        /// </summary>
        public static ExpeditionRun StartRun(DemoState s, int spotId, Random rng = null)
        {
            if (s == null) return null;
            if (ValidateDepart(s, spotId) != 0) return null;
            var spot = Tables.Spot(spotId);
            if (spot == null) return null;

            var r = Rng(rng);
            s.Run = null;
            ClearTemp(s, false);                       // 上一次残留（不计数）

            var maxAp = Team(s).ActionPointsMax;
            var baseCost = EventBaseCost;
            if (maxAp < baseCost) maxAp = baseCost;      // 至少能触发第 1 个事件
            var run = new ExpeditionRun
            {
                SpotId = spotId,
                EventIndex = 0,
                EventCount = spot.EventCount > 0 ? spot.EventCount : 1,
                CountBefore = s.ExpeditionCount,
                Owner = s,
                TeamSnapshot = Team(s),                // 本次探险的加成快照：出发后的编队切换不影响本次掉落
                ActionPoints = Math.Max(0, maxAp - baseCost), // 第 1 个事件触发时立刻扣基础行动值
                MaxActionPoints = maxAp,
                PendingStrategy = true,
                EventResolved = false,
            };
            for (var i = 0; i < run.EventCount; i++) run.Events.Add(DrawEvent(spot, r));
            run.CurrentEvent = run.Events.Count > 0 ? run.Events[0] : null;

            s.ExpeditionCount = run.CountBefore + 1;
            s.ExploredTonight = 1;
            s.Run = run;
            return run;
        }

        /// <summary>
        /// 推进到下一事件：【继续】时调用。`PendingStrategy=true`（尚未选策略）时直接 return，不推进；否则
        /// 未分配临时物品从 Items 移除并累计 `LeftInFieldCount`（已放入小队背包的不动）；
        /// 最后事件则 `IsFinished=true` 并算 `NewUnlockedSpotIds`（`unlock_expeditions == CountBefore + 1`，按 id 升序）；
        /// 还有下一事件时，若剩余行动值 &lt; 基础消耗（1）则**提前结束**（同样结算解锁）；否则扣基础消耗 1、
        /// `EventIndex++`、清 ChosenStrategyId/Name/Feedback、`PendingStrategy=true`、`EventResolved=false`（不预生成战利品）。
        /// </summary>
        public static void NextEvent(DemoState s, ExpeditionRun run, Random rng = null)
        {
            if (s == null || run == null) return;
            if (run.IsFinished) return;
            if (run.PendingStrategy) return;

            for (var i = s.Items.Count - 1; i >= 0; i--)
            {
                var it = s.Items[i];
                if (it == null || it.Zone != Zone.ExpeditionTemp) continue;
                if (!run.RunItemIds.Contains(it.Id)) continue;
                s.Items.RemoveAt(i);
                run.LeftInFieldCount++;
            }

            if (run.IsLastEvent)
            {
                FinishRun(run);
                return;
            }
            if (run.ActionPoints < EventBaseCost)
            {
                // 行动值不够触发下一个事件 → 提前返回（已处理的事件与战利品保留，已放入背包的不受影响）
                FinishRun(run);
                return;
            }
            run.ActionPoints -= EventBaseCost;

            run.EventIndex++;
            run.CurrentEvent = run.EventIndex >= 0 && run.EventIndex < run.Events.Count
                ? run.Events[run.EventIndex] : null;
            run.ChosenStrategyId = 0;
            run.ChosenStrategyName = "";
            run.ChosenFeedback = "";
            run.LastHighTierBonus = 0;
            run.PendingStrategy = true;
            run.EventResolved = false;
            // 不在此预生成下一事件战利品：等 ChooseStrategy 选完策略再按 loot_draws 抽。
        }

        /// <summary>结束本次探险（正常打完或行动值不足提前返回）：置 IsFinished 并算本次新解锁地点。</summary>
        static void FinishRun(ExpeditionRun run)
        {
            if (run == null) return;
            run.IsFinished = true;
            run.NewUnlockedSpotIds.Clear();
            var after = run.CountBefore + 1;
            foreach (var sp in Tables.ExpeditionSpots)
                if (sp != null && sp.UnlockExpeditions == after) run.NewUnlockedSpotIds.Add(sp.Id);
            run.NewUnlockedSpotIds.Sort();
        }

        /// <summary>已完成的实际事件数（结果窗用）：结束时＝EventIndex+1，未结束时＝EventIndex。</summary>
        public static int CompletedEvents(ExpeditionRun run)
            => run == null ? 0 : Math.Max(0, Math.Min(run.EventCount, run.IsFinished ? run.EventIndex + 1 : run.EventIndex));

        /// <summary>此刻点【继续】是否会结束本次探险：最后一个事件或剩余行动值不够触发下一个事件。</summary>
        public static bool ContinueEndsRun(ExpeditionRun run)
            => run != null && (run.IsLastEvent || run.ActionPoints < EventBaseCost);

        /// <summary>
        /// 为当前事件选择应对策略：校验 run 未结束、`PendingStrategy=true`、策略存在、`Kind` 匹配当前事件、
        /// 行动值够扣**额外**消耗（事件基础 1 点已在触发该事件时扣过）；不合法返回 false 且不改任何状态。
        /// 合法则扣额外行动值、记策略名/反馈/高阶权重加成，按 `loot_draws`
        /// 抽奖（高阶材料 `price_sell >= expedition_high_tier_price` 的行权重 ×（100+bonus）/100），用真实形状
        /// first-fit 落临时格，置 `PendingStrategy=false`、`EventResolved=true`，返回 true。
        /// </summary>
        public static bool ChooseStrategy(DemoState s, ExpeditionRun run, int strategyId, Random rng = null)
        {
            if (s == null || run == null) return false;
            if (run.IsFinished || !run.PendingStrategy) return false;
            var ev = run.CurrentEvent;
            if (ev == null) return false;
            ExpeditionStrategy strategy = null;
            foreach (var st in Tables.ExpeditionStrategies)
                if (st != null && st.Id == strategyId) { strategy = st; break; }
            if (strategy == null) return false;
            if (!string.Equals((strategy.Kind ?? "").Trim(), (ev.Kind ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return false;
            var teamSnap = run.TeamSnapshot ?? Team(s);
            var reqTalent = (strategy.RequiredTalent ?? "").Trim().ToLowerInvariant();
            if (reqTalent != "" && !TeamHasTalent(teamSnap, reqTalent)) return false;   // 天赋策略：队伍里必须有对应天赋佣兵
            var cost = strategy.ActionCost > 0 ? strategy.ActionCost : 0;   // 额外消耗；基础 1 已由 StartRun／NextEvent 扣除
            if (run.ActionPoints < cost) return false;

            run.ActionPoints -= cost;
            run.ChosenStrategyId = strategy.Id;
            run.ChosenStrategyName = strategy.Name ?? "";
            run.ChosenFeedback = strategy.Feedback ?? "";
            run.LastHighTierBonus = strategy.HighTierBonus;
            GenerateEventLoot(s, run, Rng(rng), strategy.HighTierBonus);
            if (reqTalent != "" && strategy.GrantDraws > 0)
            {
                var grantText = GenerateTalentGrant(s, run, Rng(rng), strategy);
                if (!string.IsNullOrEmpty(grantText)) run.ChosenFeedback = (strategy.Feedback ?? "") + grantText;
            }
            run.PendingStrategy = false;
            run.EventResolved = true;
            return true;
        }

        /// <summary>是否可进入下一事件：当前事件已选策略、战利品已出，且本次探险尚未结束。</summary>
        public static bool CanContinue(DemoState s, ExpeditionRun run)
            => s != null && run != null && run.EventResolved && !run.IsFinished;

        /// <summary>清掉本次 Run 仍留在临时区的物品（计入 `LeftInFieldCount`）；已放入小队背包的不动。返回清掉件数。</summary>
        public static void AbandonTemp(DemoState s, ExpeditionRun run)
        {
            if (s == null || s.Items == null) return;
            for (var i = s.Items.Count - 1; i >= 0; i--)
            {
                var it = s.Items[i];
                if (it == null) continue;
                if (it.Zone != Zone.ExpeditionTemp) continue;
                if (run != null && !run.RunItemIds.Contains(it.Id)) continue;
                if (run != null) run.LeftInFieldCount++;
                s.Items.RemoveAt(i);
            }
        }

        /// <summary>当前临时战利品区里本次 Run 的件数（未分配、仍可拖进小队背包的件数）。</summary>
        public static int TempCount(DemoState s, ExpeditionRun run)
        {
            if (s == null || s.Items == null) return 0;
            var n = 0;
            foreach (var it in s.Items)
                if (it != null && it.Zone == Zone.ExpeditionTemp && (run == null || run.RunItemIds.Contains(it.Id))) n++;
            return n;
        }

        /// <summary>若此刻返回，留在野外的预测总件数 ＝ 已累计留在野外 + 当前临时区未分配件数。</summary>
        public static int LeftInFieldUnallocated(DemoState s, ExpeditionRun run)
        {
            if (run == null) return TempCount(s, null);
            return run.LeftInFieldCount + TempCount(s, run);
        }

        // ------------------------------------------------------------------ 临时战利品格子区（SY-19 v2）

        /// <summary>临时战利品区列数（读 global.expedition_temp_cols，默认 10，至少 1）。</summary>
        public static int TempCols
        {
            get { var c = Tables.GInt("expedition_temp_cols", 10); return c > 0 ? c : 10; }
        }

        /// <summary>高阶材料判定阈值（`item.price_sell >= expedition_high_tier_price`，默认 25）。</summary>
        public static int HighTierPrice => Tables.GInt("expedition_high_tier_price", 25);

        /// <summary>
        /// 临时战利品区行数（≥1）：取当前 Run 仍留在临时区的物品 `Row + H` 最大值；没有临时物品时默认 6。
        /// UI 用 `max(最小可见行, TempRows)` 决定滚动区高度。
        /// </summary>
        public static int TempRows(DemoState s, ExpeditionRun run)
        {
            var maxRow = 0;
            if (s != null && s.Items != null)
                foreach (var it in s.Items)
                {
                    if (it == null || it.Zone != Zone.ExpeditionTemp) continue;
                    if (run != null && !run.RunItemIds.Contains(it.Id)) continue;
                    var h = it.Shape.H > 0 ? it.Shape.H : (it.H > 0 ? it.H : 1);
                    var bottom = it.Row + h;
                    if (bottom > maxRow) maxRow = bottom;
                }
            return maxRow >= 1 ? maxRow : 6;
        }

        // ------------------------------------------------------------------ 夜间阶段切换（给 UI 调用）

        /// <summary>关闭营业后进入 ③ 夜间行动（NightStage=1）。</summary>
        public static void EnterNightAction(DemoState s)
        {
            if (s == null) return;
            s.NightStage = 1;
        }

        /// <summary>进入 ④ 夜间生产（NightStage=2）：清掉残留的瞬时 Run/Temp（已放进小队背包的不动）。</summary>
        public static void EnterNightProduction(DemoState s)
        {
            if (s == null) return;
            if (s.Run != null) { AbandonTemp(s, s.Run); s.Run = null; }
            ClearTemp(s, false);
            s.NightStage = 2;
        }

        /// <summary>
        /// 离开夜晚回到白天：清瞬时 Run/Temp，`ExploredTonight=0`、`NightStage=0`。
        /// **不**自增 Day、不处理到期与候选刷新——`Day++` 后请调用 `OnNewDay(s, rng)`。
        /// </summary>
        public static void ExitNightToNewDay(DemoState s, Random rng = null)
        {
            if (s == null) return;
            if (s.Run != null) { AbandonTemp(s, s.Run); s.Run = null; }
            ClearTemp(s, false);
            s.ExploredTonight = 0;
            s.NightStage = 0;
        }

        // ------------------------------------------------------------------ 读档清洗

        /// <summary>
        /// 读档后清洗（ApplyState 末尾调用；也可独立调用）：
        /// ① 已雇列表只留表里存在的非玩家佣兵、未到期、不重复（缺失 id 的损坏由 SaveSystem.ValidateState 判 Corrupt）；
        /// ② 出战名单只留属于已雇的、去重、最多 4 个，保持原顺序；③ 候选窗口只留 open_day ≤ 当天、未雇佣、非玩家、去重、最多 4 个，不补抽；
        /// ④ 清瞬时 `Run` 与临时战利品区物品（小队背包物品不动）；⑤ 规范化计数与 NightStage；到期成员移出已雇/出战。
        /// </summary>
        public static void SanitizeState(DemoState s)
        {
            if (s == null) return;
            if (s.Items == null) s.Items = new List<ItemInstance>();
            NormalizeLists(s);
            if (s.ExpeditionCount < 0) s.ExpeditionCount = 0;

            var hiredIds = new HashSet<int>();
            var cleanedHired = new List<HiredExplorer>();
            foreach (var h in s.HiredExplorers)
            {
                if (h == null) continue;
                if (!Tables.Explorers.TryGetValue(h.ExplorerId, out var e) || !IsMerc(e)) continue;
                if (h.ExpireDay <= s.Day) continue;
                if (!hiredIds.Add(h.ExplorerId)) continue;
                cleanedHired.Add(new HiredExplorer { ExplorerId = h.ExplorerId, ExpireDay = h.ExpireDay });
            }
            s.HiredExplorers = cleanedHired;

            var cleanedSquad = new List<int>();
            foreach (var id in s.SquadExplorerIds)
            {
                if (!hiredIds.Contains(id)) continue;
                if (cleanedSquad.Contains(id)) continue;
                cleanedSquad.Add(id);
            }
            s.SquadExplorerIds = cleanedSquad;

            var cleanedWindow = new List<int>();
            foreach (var id in s.HireWindowIds)
            {
                if (cleanedWindow.Count >= HireWindowCap(s)) break;
                if (!Tables.Explorers.TryGetValue(id, out var e) || !IsMerc(e)) continue;
                if (e.OpenDay > s.Day) continue;
                if (hiredIds.Contains(id)) continue;
                if (cleanedWindow.Contains(id)) continue;
                cleanedWindow.Add(id);
            }
            s.HireWindowIds = cleanedWindow;

            s.ExploredTonight = s.ExploredTonight != 0 ? 1 : 0;
            if (s.NightStage < 0 || s.NightStage > 2) s.NightStage = 0;

            s.Run = null;
            s.Items.RemoveAll(it => it != null && it.Zone == Zone.ExpeditionTemp);
        }

        // ------------------------------------------------------------------ 内部

        static void NormalizeLists(DemoState s)
        {
            if (s.HiredExplorers == null) s.HiredExplorers = new List<HiredExplorer>();
            if (s.SquadExplorerIds == null) s.SquadExplorerIds = new List<int>();
            if (s.HireWindowIds == null) s.HireWindowIds = new List<int>();
            if (s.Items == null) s.Items = new List<ItemInstance>();
        }

        /// <summary>清临时区物品；countIntoRun=true 时把属于当前 Run 的计入 LeftInFieldCount。</summary>
        static void ClearTemp(DemoState s, bool countIntoRun)
        {
            if (s == null || s.Items == null) return;
            for (var i = s.Items.Count - 1; i >= 0; i--)
            {
                var it = s.Items[i];
                if (it == null) continue;
                if (it.Zone != Zone.ExpeditionTemp) continue;
                if (countIntoRun && s.Run != null && s.Run.RunItemIds.Contains(it.Id)) s.Run.LeftInFieldCount++;
                s.Items.RemoveAt(i);
            }
        }

        /// <summary>地点事件池按 weight 抽一个事件（每次独立、有放回）。</summary>
        static ExpeditionEvent DrawEvent(ExpeditionSpot spot, Random rng)
        {
            if (spot == null) return null;
            var rows = new List<ExpeditionEvent>();
            foreach (var e in Tables.ExpeditionEvents)
                if (e != null && e.SpotId == spot.Id && e.Weight > 0) rows.Add(e);
            if (rows.Count == 0) return null;
            rows.Sort((a, b) => a.Id.CompareTo(b.Id));
            return WeightedPick(rows, e => e.Weight, rng);
        }

        static T WeightedPick<T>(List<T> rows, Func<T, int> weightOf, Random rng) where T : class
        {
            if (rows == null || rows.Count == 0) return null;
            long total = 0;
            foreach (var r in rows)
            {
                var w = weightOf(r);
                if (w > 0) total += w;
            }
            if (total <= 0) return rows[0];
            if (total > int.MaxValue) total = int.MaxValue;
            var roll = (long)rng.Next((int)total);
            foreach (var r in rows)
            {
                var w = weightOf(r);
                if (w <= 0) continue;
                roll -= w;
                if (roll < 0) return r;
            }
            return rows[rows.Count - 1];
        }

        /// <summary>
        /// 当前事件产出：按 loot_draws 逐次抽池行（权重；高阶材料行权重 ×（100+highTierBonus）/100）→
        /// 区间 [qty_min, qty_max] 等概率取整数 → 加成放大 → 生成本次 Run 的独立实例，用真实 ItemShape
        /// first-fit 落到临时战利品格子区（列 0..TempCols-1、行无限增长、不重叠）。
        /// </summary>
        static void GenerateEventLoot(DemoState s, ExpeditionRun run, Random rng, int highTierBonus)
        {
            var ev = run?.CurrentEvent;
            if (ev == null || s == null) return;
            var pools = Tables.PoolsOfEvent(ev.Id);
            if (pools == null || pools.Count == 0) return;
            var sorted = new List<ExpeditionPool>(pools);
            sorted.Sort((a, b) => a.Id.CompareTo(b.Id));
            var team = run.TeamSnapshot ?? Team(s);
            var draws = ev.LootDraws > 0 ? ev.LootDraws : 1;
            for (var d = 0; d < draws; d++)
            {
                var row = WeightedPickD(sorted, p => HighTierAdjustedWeight(p, highTierBonus), rng);
                if (row == null) continue;
                SpawnLootRow(s, run, team, row, rng);
            }
        }

        /// <summary>按一行产出池掷数量并按真实形状落到临时区（材料加成照常生效）；返回生成件数。</summary>
        static int SpawnLootRow(DemoState s, ExpeditionRun run, TeamInfo team, ExpeditionPool row, Random rng)
        {
            if (s == null || run == null || row == null) return 0;
            var def = Tables.Item(row.ItemId);
            if (def == null) return 0;
            if (s.Items == null) s.Items = new List<ItemInstance>();
            var qMin = row.QtyMin >= 1 ? row.QtyMin : 1;
            var qMax = row.QtyMax >= qMin ? row.QtyMax : qMin;
            var baseQty = rng.Next(qMin, qMax + 1);                    // 含两端、等概率整数
            var bonus = BonusPercent(team, row.BonusKind);
            var qty = FinalQty(baseQty, bonus);
            var n = 0;
            for (var k = 0; k < qty; k++)
            {
                var shape = ItemShape.Of(def);
                FindTempSpot(s, run, shape, out var tc, out var tr);
                var it = s.Place(Zone.ExpeditionTemp, tc, tr, row.ItemId); // 品质/液体走物品默认；真实格坐标
                if (it == null) continue;
                run.RunItemIds.Add(it.Id);
                n++;
            }
            return n;
        }

        /// <summary>
        /// 天赋策略必得材料：从当前事件产出池中按 `grant_kind`（cook/alchemy/forge）抽 `GrantDraws` 次，
        /// 权重同样受策略高阶加成影响；事件池缺该类别时用 global 的兜底材料。返回「 天赋额外带回：A×2、B×1」摘要。
        /// </summary>
        static string GenerateTalentGrant(DemoState s, ExpeditionRun run, Random rng, ExpeditionStrategy st)
        {
            if (s == null || run == null || st == null) return "";
            var kind = (st.GrantKind ?? "").Trim().ToLowerInvariant();
            var draws = st.GrantDraws > 0 ? st.GrantDraws : 0;
            if (draws <= 0 || (kind != "cook" && kind != "alchemy" && kind != "forge")) return "";
            var team = run.TeamSnapshot ?? Team(s);
            var ev = run.CurrentEvent;
            var pools = ev != null ? Tables.PoolsOfEvent(ev.Id) : null;
            var matched = new List<ExpeditionPool>();
            if (pools != null)
                foreach (var p in pools)
                    if (p != null && p.Weight > 0
                        && string.Equals((p.BonusKind ?? "").Trim(), kind, StringComparison.OrdinalIgnoreCase))
                        matched.Add(p);
            matched.Sort((a, b) => a.Id.CompareTo(b.Id));
            var fallbackId = Tables.GInt("talent_" + kind + "_fallback_item", 0);
            var counts = new Dictionary<int, int>();
            for (var d = 0; d < draws; d++)
            {
                ExpeditionPool row = matched.Count > 0
                    ? WeightedPickD(matched, p => HighTierAdjustedWeight(p, st.HighTierBonus), rng)
                    : null;
                if (row != null)
                {
                    var def0 = Tables.Item(row.ItemId);
                    var made = def0 != null ? SpawnLootRow(s, run, team, row, rng) : 0;
                    if (made > 0)
                    {
                        counts[row.ItemId] = (counts.TryGetValue(row.ItemId, out var c0) ? c0 : 0) + made;
                        continue;
                    }
                }
                if (fallbackId > 0)
                {
                    var fd = Tables.Item(fallbackId);
                    if (fd != null)
                    {
                        var fake = new ExpeditionPool
                        {
                            Id = -1, EventId = ev != null ? ev.Id : 0, ItemId = fallbackId, BonusKind = kind,
                            Weight = 1, QtyMin = 1, QtyMax = 1, Desc = "talent fallback",
                        };
                        var made = SpawnLootRow(s, run, team, fake, rng);
                        if (made > 0)
                        {
                            counts[fallbackId] = (counts.TryGetValue(fallbackId, out var c1) ? c1 : 0) + made;
                        }
                    }
                }
            }
            if (counts.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in counts)
            {
                var def = Tables.Item(kv.Key);
                parts.Add((def != null ? def.Name : ("#" + kv.Key)) + "×" + kv.Value);
            }
            return " 天赋额外带回：" + string.Join("、", parts) + "。";
        }

        /// <summary>临时区一行权重：高阶材料（`price_sell >= expedition_high_tier_price`）乘（100+bonus）/100，其余不变。</summary>
        static double HighTierAdjustedWeight(ExpeditionPool row, int highTierBonus)
        {
            if (row == null || row.Weight <= 0) return 0;
            double w = row.Weight;
            if (highTierBonus <= 0) return w;
            var def = Tables.Item(row.ItemId);
            if (def == null || def.PriceSell < HighTierPrice) return w;
            return w * (100 + highTierBonus) / 100.0;
        }

        static T WeightedPickD<T>(List<T> rows, Func<T, double> weightOf, Random rng) where T : class
        {
            if (rows == null || rows.Count == 0) return null;
            double total = 0;
            foreach (var r in rows)
            {
                var w = weightOf(r);
                if (w > 0) total += w;
            }
            if (total <= 0) return rows[0];
            var roll = rng.NextDouble() * total;
            foreach (var r in rows)
            {
                var w = weightOf(r);
                if (w <= 0) continue;
                roll -= w;
                if (roll < 0) return r;
            }
            return rows[rows.Count - 1];
        }

        /// <summary>
        /// 临时区 first-fit 落位：列 0..TempCols-1、行从上往下无限增长；用真实 ItemShape 判重叠（挖空可咬合）。
        /// 形状宽超过列数时兜底放到所有现有临时物品最底行下方（不重叠）。
        /// </summary>
        static bool FindTempSpot(DemoState s, ExpeditionRun run, ItemShape shape, out int col, out int row)
        {
            col = 0; row = 0;
            var cols = TempCols;
            var existing = new List<ItemInstance>();
            var bottom = 0;
            if (s != null && s.Items != null)
                foreach (var it in s.Items)
                {
                    if (it == null || it.Zone != Zone.ExpeditionTemp || it.Shape.W <= 0) continue;
                    if (run != null && !run.RunItemIds.Contains(it.Id)) continue;
                    existing.Add(it);
                    var b = it.Row + it.Shape.H;
                    if (b > bottom) bottom = b;
                }
            if (shape.W > cols) { col = 0; row = bottom; return false; }
            for (var r = 0; ; r++)
            {
                var maxC = cols - shape.W;
                for (var c = 0; c <= maxC; c++)
                {
                    var clash = false;
                    foreach (var e in existing)
                        if (shape.Hits(e.Shape, e.Col - c, e.Row - r)) { clash = true; break; }
                    if (!clash) { col = c; row = r; return true; }
                }
                if (r > 1000000) { col = 0; row = bottom; return false; }
            }
        }
    }
}
