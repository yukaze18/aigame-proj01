using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    /// <summary>
    /// SY-19 夜晚行动（15 篇第五版）引擎自测：全部用内存 state 与固定 seed，不依赖 UI 窗口。
    /// 覆盖：总战力／三维门槛、每日候选与 open_day、已雇不出现、周到期回池、事件数／权重／产出、
    /// 加成公式、临时区未分配留野外、小队背包容量公式（12／48／54）、全收拒收 storage、
    /// 缩容不丢不自动移动、出发后不能再雇佣、72005 必含 70022、读档恢复与清洗、F5 相关状态。
    /// </summary>
    static void SelfTestNight(Action<bool, string> Check)
    {
        // 存档测试用 -selftest 的临时根（独立调用时自建一个）
        var prevRoot = SaveSystem.SaveRootOverride;
        var saveRoot = string.IsNullOrEmpty(prevRoot) ? SaveSystem.NewTestRoot() : prevRoot;
        SaveSystem.SaveRootOverride = saveRoot;
        SaveSystem.SimulateWriteFailure = false;

        DemoState Make(int day = 1, int cash = 1000)
        {
            var s = DemoState.CreateDemo();
            s.Day = day;
            s.Cash = cash;
            return s;
        }
        // 按给定佣兵列表雇佣（默认第 15 天，全员开放；候选窗口直接给出）
        DemoState WithSquad(int[] ids, int day = 15, int cash = 5000, int expCount = 0, int explored = 0)
        {
            var s = Make(day, cash);
            var keepCount = expCount;
            s.ExpeditionCount = 100;                 // 临时解锁全部地点，绕开可雇上限来构造多人家队
            s.HireWindowIds = new List<int>(ids);
            foreach (var id in ids) ExpeditionEngine.Hire(s, id);
            s.ExpeditionCount = keepCount;
            s.ExploredTonight = explored;
            return s;
        }
        ZoneMap MapOf(DemoState s)
        {
            var sizes = new Dictionary<Zone, (int, int)>
            {
                { Zone.Npc, (18, 4) }, { Zone.Counter, (18, 4) }, { Zone.Display, (10, 6) },
                { Zone.Floor, (24, 10) }, { Zone.Bag, (3, 3) }, { Zone.Trash, (8, 8) }, { Zone.Signboard, (4, 2) },
            };
            var map = new ZoneMap(s, sizes);
            ExpeditionEngine.SyncSquadBagSize(s, map);
            return map;
        }
        bool MoveToBag(ItemInstance it, ZoneMap map)
        {
            var (cols, rows) = map.Size(Zone.SquadBag);
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                    if (map.CanPlace(Zone.SquadBag, c, r, it))
                    {
                        it.Zone = Zone.SquadBag;
                        it.Col = c;
                        it.Row = r;
                        it.Parent = 0;
                        return true;
                    }
            return false;
        }
        int CountTemp(DemoState s)
        {
            var n = 0;
            foreach (var it in s.Items) if (it != null && it.Zone == Zone.ExpeditionTemp) n++;
            return n;
        }
        int FirstStrategyId(ExpeditionRun r)
        {
            if (r == null || r.CurrentEvent == null) return 0;
            var list = Tables.StrategiesForKind(r.CurrentEvent.Kind);
            return list.Count > 0 ? list[0].Id : 0;
        }
        // 临时区真实格子校验：列在 0..TempCols-1、真实形状不越界、两两不重叠；TempRows = max(Row+H)（空区 6）
        bool TempLayoutOk(DemoState s, ExpeditionRun run, out string why)
        {
            why = "";
            var items = s.Items.FindAll(i => i != null && i.Zone == Zone.ExpeditionTemp
                                             && (run == null || run.RunItemIds.Contains(i.Id)));
            var cols = ExpeditionEngine.TempCols;
            foreach (var it in items)
            {
                if (it.Def == null) { why = "无定义"; return false; }
                var shape = ItemShape.Of(it.Def);
                if (it.Col < 0 || it.Row < 0 || it.Col + shape.W > cols) { why = "越界 #" + it.Id + "@" + it.Col + "," + it.Row; return false; }
                if (it.W != shape.W || it.H != shape.H) { why = "W/H 不符 #" + it.Id; return false; }
                foreach (var o in items)
                {
                    if (o == it) continue;
                    if (shape.Hits(ItemShape.Of(o.Def), o.Col - it.Col, o.Row - it.Row))
                    { why = "重叠 #" + it.Id + "×#" + o.Id; return false; }
                }
            }
            var rows = ExpeditionEngine.TempRows(s, run);
            if (items.Count == 0) { if (rows != 6) { why = "空区 TempRows=" + rows; return false; } }
            else
            {
                var expect = Math.Max(1, items.Max(i => i.Row + i.H));
                if (rows != expect) { why = "TempRows=" + rows + " 应为 " + expect; return false; }
            }
            if (run != null && run.TempCols != cols) { why = "Run.TempCols 不符"; return false; }
            return true;
        }
        int[] Ids(IEnumerable<int> src) => src != null ? src.ToArray() : new int[0];
        string WriteJson(int slot, SaveStateDto dto, DateTime at)
        {
            var json = SaveSystem.BuildJsonFromDto(dto, at);
            File.WriteAllText(SaveSystem.JsonPath(slot), json, new UTF8Encoding(false));
            return SaveSystem.JsonPath(slot);
        }

        // ============================================================ ① 表／小队派生值／容量公式
        var player = Tables.PlayerExplorer;
        Check(player != null && player.Id == 70001 && player.IsPlayer == 1
              && Tables.Explorers.Values.Count(e => e.IsPlayer == 0) == 12,
              "夜晚表：玩家 70001（is_player=1）＋固定 12 名佣兵");
        Check(Zones.Key(Zone.SquadBag) == "squad_bag" && Zones.FromKey("squad_bag") == Zone.SquadBag
              && Zones.Key(Zone.ExpeditionTemp) == "expedition_temp" && Zones.FromKey("expedition_temp") == Zone.ExpeditionTemp,
              "Zone 映射：SquadBag↔squad_bag、ExpeditionTemp↔expedition_temp");

        // 格径统一（本人 2026-12-21：全部格子区单格像素尺寸必须一样大）：店铺／容器／机械／夜晚共用同一个常量
        var badGridRows = new List<string>();
        foreach (var r in Tables.Layout.Values)
            if (r != null && (r.Cols > 0 || r.Rows > 0)
                && (r.Cell != (int)CounterScreen.GridCell || r.Gap != (int)CounterScreen.GridGap))
                badGridRows.Add(r.Key + "=" + r.Cell + "/" + r.Gap);
        Check(UnityEngine.Mathf.Approximately(CounterScreen.GridCell, 26f) && UnityEngine.Mathf.Approximately(CounterScreen.GridGap, 2f)
              && CounterScreen.BagCell == CounterScreen.GridCell && CounterScreen.BagGap == CounterScreen.GridGap
              && badGridRows.Count == 0,
              $"格径统一：全游戏格子区单格 {CounterScreen.GridCell}px／间距 {CounterScreen.GridGap}px（客户/台面/主物品栏/展示柜/垃圾桶/招牌位/机械窗/临时区/小队背包共用同一个常量；ui_layout 不一致：" + (badGridRows.Count == 0 ? "无" : string.Join(",", badGridRows)) + "）");

        // 策略表：每个事件 kind 都有 3 条策略（action_cost 0/1/2 升序、high_tier_bonus 0/40/90）＋全局参数
        var stratKinds = new[] { "gather", "battle", "explore", "treasure" };
        var stratOk = Tables.ExpeditionStrategies.Count == 24;   // 12 条通用（4 kind × 3）＋12 条天赋（4 kind × 3 天赋）
        var expectBonus = new[] { 0, 40, 90 };
        foreach (var k in stratKinds)
        {
            var list = Tables.StrategiesForKind(k);
            var generic = list.FindAll(s => string.IsNullOrEmpty((s.RequiredTalent ?? "").Trim()));
            generic.Sort((a, b) => a.Id.CompareTo(b.Id));
            if (generic.Count != 3) { stratOk = false; continue; }
            for (var i = 0; i < 3 && stratOk; i++)
                if (generic[i].Kind != k || generic[i].ActionCost != i || generic[i].HighTierBonus != expectBonus[i]
                    || string.IsNullOrEmpty(generic[i].Name)) stratOk = false;
        }
        if (Tables.ExpeditionEvents.Any(e => Tables.StrategiesForKind(e.Kind).Count == 0)) stratOk = false;
        Check(stratOk && ExpeditionEngine.TempCols == 10 && ExpeditionEngine.HighTierPrice == 25
              && Tables.GInt("expedition_action_points", -1) == 4,
              "策略表：gather/battle/explore/treasure 每 kind 3 条策略（action_cost 0/1/2 升序、high_tier_bonus 0/40/90），所有事件 kind 都有策略；全局参数 AP=4／高价阈值=25／临时列数=10");
        var rarCounts = new Dictionary<string, int> { { "blue", 0 }, { "purple", 0 }, { "gold", 0 } };
        var rarOk = Tables.ExpeditionEvents.Count > 0;
        foreach (var ev in Tables.ExpeditionEvents)
        {
            var rk = ev == null ? "" : (ev.Rarity ?? "").Trim().ToLowerInvariant();
            if (!rarCounts.ContainsKey(rk)) { rarOk = false; continue; }
            rarCounts[rk]++;
        }
        Check(rarOk && rarCounts["blue"] > 0 && rarCounts["purple"] > 0 && rarCounts["gold"] > 0,
              "事件稀有度：全部事件都有 blue/purple/gold（蓝 " + rarCounts["blue"] + "／紫 " + rarCounts["purple"] + "／金 " + rarCounts["gold"] + "）");
        var talentStratOk = true;
        foreach (var k in new[] { "gather", "battle", "explore", "treasure" })
        {
            var list = Tables.StrategiesForKind(k);
            var genericN = list.Count(x => string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()));
            var reqs = new HashSet<string>(list.Where(x => !string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim())).Select(x => x.RequiredTalent));
            if (genericN != 3 || !reqs.SetEquals(new[] { "cook", "alchemy", "forge" })) talentStratOk = false;
            foreach (var x in list)
                if (!string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()) && (x.GrantKind != x.RequiredTalent || x.GrantDraws < 1)) talentStratOk = false;
        }
        Check(talentStratOk, "策略表：每类事件 3 条通用策略＋烹饪/炼金/锻造 3 条天赋策略（天赋策略必得对应类别材料，grant_draws>=1）");

        var pOnly = Make(1);
        var tPlayer = ExpeditionEngine.Team(pOnly);
        Check(tPlayer.Power == 45 && tPlayer.Atk == 15 && tPlayer.Def == 15 && tPlayer.Vit == 15
              && tPlayer.BonusCook == 5 && tPlayer.BonusAlchemy == 5 && tPlayer.BonusForge == 5 && tPlayer.BonusAll == 0
              && tPlayer.MercCount == 0 && tPlayer.BagCols == 8 && tPlayer.BagRows == 4 && tPlayer.BagCells == 32
              && ExpeditionEngine.SquadBagRows(pOnly) == 4,
              "玩家单人：总战力 45、三维 15/15/15、加成 5/5/5/0、小队背包 8×4＝32 格");

        var teamA = WithSquad(new[] { 70011, 70012, 70013, 70014 }, 15, 5000, 0);
        var tA = ExpeditionEngine.Team(teamA);
        Check(tA.Power == 217 && tA.Atk == 65 && tA.Def == 79 && tA.Vit == 73 && tA.MercCount == 4
              && tA.BagCols == 9 && tA.BagRows == 7 && tA.BagCells == 63,
              "4 人 70011–70014：总战力 217、三维 65/79/73、小队背包（8×4 + 各佣兵独立累加）9×7＝63 格");
        Check(tA.BonusCook == 25 && tA.BonusAlchemy == 25 && tA.BonusForge == 45 && tA.BonusAll == 15,
              "4 人 70011–70014：四项加成为小队合计 25/25/45/15");
        var mapA = MapOf(teamA);
        Check(mapA.Size(Zone.SquadBag) == (9, 7), "SyncSquadBagSize：4 人队登记 9×7 到 ZoneMap");

        var balanced = WithSquad(new[] { 70019, 70020, 70021, 70022 }, 15, 5000, 0);
        var tBal = ExpeditionEngine.Team(balanced);
        Check(tBal.Power == 317 && tBal.Atk == 109 && tBal.Def == 97 && tBal.Vit == 111
              && tBal.BagCols == 10 && tBal.BagRows == 8 && tBal.BagCells == 80,
              "均衡队 70019–70022：总战力 317、三维 109/97/111、小队背包 10×8＝80 格");
        var mapBal = MapOf(balanced);
        Check(mapBal.Size(Zone.SquadBag) == (10, 8), "SyncSquadBagSize：均衡队登记 10×8 到 ZoneMap");
        // 未登记（不调用 Sync）时按当前小队实时兜底
        var rawMap = new ZoneMap(teamA, new Dictionary<Zone, (int, int)>());
        Check(rawMap.Size(Zone.SquadBag) == (9, 7), "小队背包未登记到 ZoneMap 时按当前小队实时兜底（9×7）");

        // 5 名佣兵（5 张图解锁 5 个空位）：全部入队，背包按各成员独立累加：8×4 + (0,1)+(0,1)+(1,0)+(0,1)+(0,1) = 9×8
        var fiveTeam = WithSquad(new[] { 70011, 70012, 70013, 70014, 70015 }, 15, 5000, 18);
        var tFive = ExpeditionEngine.Team(fiveTeam);
        Check(tFive.MercCount == 5 && tFive.Power == 263 && tFive.BagCols == 9 && tFive.BagRows == 8
              && tFive.BagCells == 72,
              "5 名佣兵全部入队（无待命）：总战力 263、小队背包独立累加为 9×8＝72 格");

        // 加成公式（doc 例：cook 30 + all 20 → B=50；基础 2 → 2+floor(2×50÷100)=3）
        var docTeam = new TeamInfo { BonusCook = 30, BonusAlchemy = 10, BonusForge = 20, BonusAll = 20 };
        Check(ExpeditionEngine.BonusPercent(docTeam, "cook") == 50
              && ExpeditionEngine.BonusPercent(docTeam, "alchemy") == 30
              && ExpeditionEngine.BonusPercent(docTeam, "forge") == 40
              && ExpeditionEngine.BonusPercent(docTeam, "none") == 20
              && ExpeditionEngine.FinalQty(2, 50) == 3 && ExpeditionEngine.FinalQty(1, 50) == 1
              && ExpeditionEngine.FinalQty(3, 50) == 4 && ExpeditionEngine.FinalQty(1, 99) == 1
              && ExpeditionEngine.FinalQty(4, 100) == 8 && ExpeditionEngine.FinalQty(2, 0) == 2,
              "加成公式：B＝类别合计＋全部合计（none 取 0＋全部）；最终件数＝基础＋floor(基础×B÷100)");
        Check(ExpeditionEngine.BonusPercent(tA, "forge") == 60 && ExpeditionEngine.BonusPercent(tA, "none") == 15,
              "小队加成套用到公式：4 人队 forge B=45+15=60、none B=15");

        // ============================================================ ② 地点门槛／三维门槛／出发校验
        var spots = Tables.ExpeditionSpots;
        Check(spots.Count == 5 && spots[0].Id == 72001 && spots[4].Id == 72005 && spots[4].UnlockExpeditions == 18,
              "地点表：5 个地点，按 id 升序，72005 解锁次数 18");
        var sList = Make(1);
        Check(Ids(ExpeditionEngine.ListedSpots(sList).Select(x => x.Id)).SequenceEqual(new[] { 72001 }),
              "累计次数 0：只列出 72001");
        sList.ExpeditionCount = 3;
        Check(Ids(ExpeditionEngine.ListedSpots(sList).Select(x => x.Id)).SequenceEqual(new[] { 72001, 72002 }),
              "累计次数 3：解锁 72002");
        sList.ExpeditionCount = 7;
        Check(ExpeditionEngine.ListedSpots(sList).Count == 3, "累计次数 7：解锁 72003（共 3 个）");
        sList.ExpeditionCount = 12;
        Check(ExpeditionEngine.ListedSpots(sList).Count == 4, "累计次数 12：解锁 72004（共 4 个）");
        sList.ExpeditionCount = 18;
        Check(ExpeditionEngine.ListedSpots(sList).Count == 5, "累计次数 18：解锁 72005（共 5 个）");

        var sp72002 = Tables.Spot(72002);
        var sp72003 = Tables.Spot(72003);
        var sp72004 = Tables.Spot(72004);
        var sp72005 = Tables.Spot(72005);
        // 玩家单人：72001 可出发；72002 战力不足（45 < 80）
        Check(ExpeditionEngine.SpotState(pOnly, Tables.Spot(72001)) == 0
              && ExpeditionEngine.ValidateDepart(pOnly, 72001) == 0
              && ExpeditionEngine.ValidateDepart(pOnly, 72002) == 2
              && ExpeditionEngine.ValidateDepart(pOnly, 0) == 2
              && ExpeditionEngine.ValidateDepart(pOnly, 99999) == 2
              && ExpeditionEngine.SpotState(pOnly, sp72002) == 1,
              "出发校验：72001 可出发；未解锁的 72002 报 2（未选/未知地点也报 2）；SpotState=1 战力不足");
        pOnly.ExpeditionCount = 3;
        Check(ExpeditionEngine.SpotState(pOnly, sp72002) == 1
              && ExpeditionEngine.ValidateDepart(pOnly, 72002) == 3
              && ExpeditionEngine.SpotBlockReason(pOnly, sp72002) == "战力不足，去不了这里"
              && ExpeditionEngine.SpotBlockDetail(pOnly, sp72002).Contains("战力不足")
              && ExpeditionEngine.ValidateDepart(pOnly, 0) == 2,
              "出发校验：72002 解锁后玩家单人（战力 45<80）＝战力不足(3)");
        // 4 人 70011–70014（217／65／79／73）：72003 可出发；72004 战力够但攻/体不足＝属性不足(4 / SpotState 2)
        teamA.ExpeditionCount = 12;
        Check(ExpeditionEngine.SpotState(teamA, sp72003) == 0 && ExpeditionEngine.ValidateDepart(teamA, 72003) == 0
              && ExpeditionEngine.SpotBlockReason(teamA, sp72003) == "",
              "4 人 217/65/79/73 对 72003（140、50/55/40）：可出发");
        Check(ExpeditionEngine.SpotState(teamA, sp72004) == 2 && ExpeditionEngine.ValidateDepart(teamA, 72004) == 4
              && ExpeditionEngine.SpotBlockReason(teamA, sp72004) == "属性不足，去不了这里",
              "4 人队对 72004（200、70/65/80）：战力够、攻 65<70 / 体 73<80 → 属性不足（SpotState 2 / 校验 4）");
        var detail72004 = ExpeditionEngine.SpotBlockDetail(teamA, sp72004);
        Check(detail72004.Contains("属性不足") && detail72004.Contains("攻击 70") && detail72004.Contains("体魄 80")
              && !detail72004.Contains("防御"),
              "72004 未达项明细只列攻击与体魄（防御 79 已达标不列）");
        Check(ExpeditionEngine.ValidateDepart(teamA, 72005) == 2,
              "出发校验固定顺序：72005 未解锁(18>12)先于战力不足报 2");
        teamA.ExpeditionCount = 18;
        Check(ExpeditionEngine.ValidateDepart(teamA, 72005) == 3 && ExpeditionEngine.SpotState(teamA, sp72005) == 1,
              "4 人队对 72005（280）：战力 217<280 → 3 / SpotState 1");

        // 均衡队满足 72005
        balanced.ExpeditionCount = 18;
        Check(ExpeditionEngine.SpotState(balanced, sp72005) == 0 && ExpeditionEngine.ValidateDepart(balanced, 72005) == 0,
              "均衡队 317、109/97/111 满足 72005（280、105/95/100）");

        // 72005 必含 70022：枚举 12 名佣兵的全部 4 人组合
        var mercIds = Tables.Explorers.Values.Where(e => e.IsPlayer == 0).Select(e => e.Id).OrderBy(x => x).ToList();
        var probe5 = Make(15, 5000);
        probe5.ExpeditionCount = 18;
        var okCombos = 0;
        var badNoKahn = 0;
        var sampleCombo = "";
        for (var i = 0; i < mercIds.Count; i++)
            for (var j = i + 1; j < mercIds.Count; j++)
                for (var k = j + 1; k < mercIds.Count; k++)
                    for (var l = k + 1; l < mercIds.Count; l++)
                    {
                        var combo = new[] { mercIds[i], mercIds[j], mercIds[k], mercIds[l] };
                        probe5.SquadExplorerIds = new List<int>(combo);
                        if (ExpeditionEngine.ValidateDepart(probe5, 72005) != 0) continue;
                        okCombos++;
                        if (combo.Contains(70022)) { if (sampleCombo == "") sampleCombo = string.Join(",", combo); }
                        else badNoKahn++;
                    }
        Check(okCombos > 0 && badNoKahn == 0,
              "72005 后期限定：枚举全部 4 人组合，满足门槛的 " + okCombos + " 组全部包含 70022（例：" + sampleCombo + "）");

        // ============================================================ ③ 每日候选／open_day／已雇不出现
        var sWin = Make(1, 1000);
        Check(Ids(sWin.HireWindowIds).SequenceEqual(new[] { 70012, 70013, 70014 })
              && Tables.Explorers[70012].Talent == "cook" && Tables.Explorers[70013].Talent == "forge" && Tables.Explorers[70014].Talent == "alchemy"
              && Tables.Explorers[70011].OpenDay == 2,
              "首日候选恰好 3 名：70012 林语·艾莉（烹饪）／70013 矿工·多姆（锻造）／70014 草药师·米娅（炼金）");
        Check(sWin.HireWindowIds.All(id => Tables.Explorers[id].IsPlayer == 0 && Tables.Explorers[id].OpenDay <= sWin.Day),
              "候选窗口只含 open_day≤当天 的非玩家佣兵");
        var sDay2 = Make(2, 1000);
        ExpeditionEngine.RefreshHireWindow(sDay2, new Random(7));
        Check(sDay2.HireWindowIds.Count == 3 && sDay2.HireWindowIds.Distinct().Count() == 3
              && sDay2.HireWindowIds.All(id => id >= 70011 && id <= 70015 && Tables.Explorers[id].OpenDay <= 2),
              "第 2 天刷新候选：从 70011–70015 中抽 3 名不重复、均 open_day≤2（未解锁新地点仍是 3）");
        var windowOk = true;
        for (var day = 1; day <= 15; day++)
        {
            var st = Make(day, 1000);
            ExpeditionEngine.RefreshHireWindow(st, new Random(100 + day));
            var poolSize = Tables.Explorers.Values.Count(e => e.IsPlayer == 0 && e.OpenDay <= day);
            if (st.HireWindowIds.Count != Math.Min(ExpeditionEngine.HireWindowCap(st), poolSize) || st.HireWindowIds.Distinct().Count() != st.HireWindowIds.Count
                || st.HireWindowIds.Any(id => Tables.Explorers[id].IsPlayer != 0 || Tables.Explorers[id].OpenDay > day))
                windowOk = false;
        }
        Check(windowOk, "第 1–15 天：候选窗口每天最多 HireWindowCap 名（开局 3）、不重复、全部 open_day≤当天（可抽不足时全取）");
        // 第 15 天 12 名全开放：固定 seed 下 3 名不重复（未解锁新地点）
        var s15 = Make(15, 1000);
        ExpeditionEngine.RefreshHireWindow(s15, new Random(99));
        Check(s15.HireWindowIds.Count == 3 && s15.HireWindowIds.Distinct().Count() == 3,
              "第 15 天 12 名佣兵全部开放：未解锁新地点时候选窗口仍只抽 3 名");

        // 雇佣：扣一周钱、记 ExpireDay=Day+7、自动出战、从候选移除
        var sHire = Make(1, 1000);
        sHire.HireWindowIds = new List<int> { 70012, 70013, 70014 };
        var r1 = ExpeditionEngine.Hire(sHire, 70012);
        var hired11 = sHire.HiredExplorers.Find(h => h.ExplorerId == 70012);
        Check(r1 == 0 && sHire.Cash == 1000 - Tables.Explorers[70012].HirePrice
              && hired11 != null && hired11.ExpireDay == 8 && sHire.SquadExplorerIds.Contains(70012)
              && !sHire.HireWindowIds.Contains(70012) && sHire.HireWindowIds.Count == 2
              && Ids(sHire.HireWindowIds).SequenceEqual(new[] { 70013, 70014 }),
              "雇佣 70012：返回 0、扣一周钱、ExpireDay=1+7=8、雇佣即入队、候选移除且其余候选不变");
        Check(ExpeditionEngine.RemainingDays(sHire, hired11) == 7, "剩余天数：雇佣当天 8−1＝7 天（含当天）");
        // 空位＝可雇佣：开局 1 个空位 → 再雇返回 −3；解锁第 2 张图后多 1 个空位
        sHire.HireWindowIds.Add(70014);
        Check(ExpeditionEngine.Hire(sHire, 70013) == -3 && sHire.HiredExplorers.Count == 1
              && ExpeditionEngine.SquadMercSlots(sHire) == 1 && ExpeditionEngine.EmptyMercSlots(sHire) == 0,
              "空位＝可雇佣：开局 1 个空位，占满后再雇返回 −3（不扣钱不加人）");
        sHire.ExpeditionCount = 3;                 // 解锁 72002 → 2 张图
        Check(ExpeditionEngine.UnlockedSpotCount(sHire) == 2 && ExpeditionEngine.SquadMercSlots(sHire) == 2
              && ExpeditionEngine.EmptyMercSlots(sHire) == 1
              && ExpeditionEngine.HireWindowCap(sHire) == 4 && ExpeditionEngine.Hire(sHire, 70013) == 0
              && sHire.HiredExplorers.Count == 2 && sHire.SquadExplorerIds.Contains(70013),
              "解锁第 2 张图（累计 3 次）：空位 1→2、候选上限 3→4，可再雇 1 名且雇佣即入队");
        sHire.ExpeditionCount = 7;
        Check(ExpeditionEngine.UnlockedSpotCount(sHire) == 3 && ExpeditionEngine.SquadMercSlots(sHire) == 3
              && ExpeditionEngine.HireWindowCap(sHire) == 5,
              "解锁第 3 张图（累计 7 次）：佣兵空位 3、候选上限 5（以此类推）");
        // 已雇不出现
        ExpeditionEngine.RefreshHireWindow(sHire, new Random(5));
        Check(!sHire.HireWindowIds.Contains(70012) && !sHire.HireWindowIds.Contains(70013)
              && sHire.HireWindowIds.Count == 1 && sHire.HireWindowIds[0] == 70014,
              "已雇不出现：刷新候选后 70012／70013（已雇）不在窗口（第 1 天可抽池只剩 70014）");
        // 钱不够 → −2，不成交
        var sPoor = Make(1, 100);
        sPoor.HireWindowIds = new List<int> { 70012, 70013, 70014 };
        var rr = ExpeditionEngine.Hire(sPoor, 70012);
        Check(rr == -2 && sPoor.Cash == 100 && sPoor.HiredExplorers.Count == 0 && sPoor.HireWindowIds.Count == 3,
              "钱不够：Hire 返回 −2，现金／已雇／候选都不变（不成交）");
        // 不可雇 → −1
        Check(ExpeditionEngine.Hire(sPoor, 70001) == -1 && ExpeditionEngine.Hire(sPoor, 70099) == -1
              && ExpeditionEngine.Hire(sPoor, 70015) == -1,
              "不可雇：玩家 id／表里不存在的 id／不在当天候选的 id 均返回 −1");
        // 空位随地图成长到 5：5 名佣兵全部入队（无待命）；把次数拉到 18 → 5 张图 → 5 个空位
        var sFive = Make(5, 5000);
        sFive.ExpeditionCount = 18;
        sFive.HireWindowIds = new List<int> { 70011, 70012, 70013, 70014, 70015 };
        var hireAllOk = true;
        foreach (var id in new[] { 70011, 70012, 70013, 70014, 70015 })
            if (ExpeditionEngine.Hire(sFive, id) != 0) hireAllOk = false;
        Check(hireAllOk && sFive.HiredExplorers.Count == 5 && sFive.SquadExplorerIds.Count == 5
              && sFive.SquadExplorerIds.Contains(70015) && ExpeditionEngine.EmptyMercSlots(sFive) == 0
              && ExpeditionEngine.Team(sFive).MercCount == 5,
              "空位随地图解锁到 5：5 名佣兵全部入队（无待命），再雇无空位");

        // 解雇：移出已雇/出战、不退费、不动小队背包
        sFive.HireWindowIds = new List<int>();
        var mapFive = MapOf(sFive);
        var bagKeep = sFive.Place(Zone.SquadBag, 0, 0, 30014);
        var cashBeforeFire = sFive.Cash;
        ExpeditionEngine.Fire(sFive, 70013);
        Check(!ExpeditionEngine.IsHired(sFive, 70013) && !sFive.SquadExplorerIds.Contains(70013)
              && sFive.HiredExplorers.Count == 4 && sFive.Cash == cashBeforeFire
              && sFive.Items.Contains(bagKeep) && bagKeep.Zone == Zone.SquadBag && bagKeep.Col == 0 && bagKeep.Row == 0,
              "解雇 70013：移出已雇/出战、不退费、小队背包物品不清理不移动");
        Check(!sFive.HireWindowIds.Contains(70013), "解雇当天不补抽候选窗口");

        // 出发后不能再雇佣
        var sNoHire = Make(1, 2000);
        var runNoHire = ExpeditionEngine.StartRun(sNoHire, 72001, new Random(1));
        var cashNoHire = sNoHire.Cash;
        var hiredNoHire = sNoHire.HiredExplorers.Count;
        Check(runNoHire != null && sNoHire.ExploredTonight == 1
              && ExpeditionEngine.Hire(sNoHire, 70012) == -1 && sNoHire.Cash == cashNoHire
              && sNoHire.HiredExplorers.Count == hiredNoHire
              && sNoHire.HireWindowIds.Contains(70012),
              "出发后不能再雇佣：返回 −1、不扣钱不加人（候选数据仍在，由 UI 隐藏候选区）");
        Check(ExpeditionEngine.StartRun(sNoHire, 72001, new Random(1)) == null
              && sNoHire.ExpeditionCount == 1 && sNoHire.ExploredTonight == 1,
              "同一晚再次出发：ValidateDepart=1 → StartRun 返回 null，次数不再 +1");

        // ============================================================ ④ 周到期回池／OnNewDay
        var sExp = Make(1, 1000);
        sExp.HireWindowIds = new List<int> { 70012, 70013, 70014 };
        ExpeditionEngine.Hire(sExp, 70012);
        var mapExp = MapOf(sExp);
        var bagExp = sExp.Place(Zone.SquadBag, 2, 1, 30014);
        sExp.Day = 7;
        sExp.ExploredTonight = 1;
        sExp.NightStage = 2;
        ExpeditionEngine.OnNewDay(sExp, new Random(11));
        Check(sExp.HiredExplorers.Count == 1 && sExp.HiredExplorers[0].ExplorerId == 70012
              && sExp.SquadExplorerIds.Contains(70012) && sExp.ExploredTonight == 0 && sExp.NightStage == 0
              && sExp.HireWindowIds.Count == 3 && !sExp.HireWindowIds.Contains(70012)
              && sExp.Items.Contains(bagExp) && bagExp.Zone == Zone.SquadBag && bagExp.Col == 2 && bagExp.Row == 1,
              "第 7 天：70012 未到期（ExpireDay=8）仍在已雇/入队；OnNewDay 复位当晚状态、刷新候选且排除已雇、背包不动");
        var remDay7 = ExpeditionEngine.RemainingDays(sExp, sExp.HiredExplorers[0]);
        Check(remDay7 == 1, "剩余天数：第 7 天剩 1 天");
        sExp.Day = 8;
        sExp.ExploredTonight = 1;
        ExpeditionEngine.OnNewDay(sExp, new Random(12));
        Check(sExp.HiredExplorers.Count == 0 && sExp.SquadExplorerIds.Count == 0
              && sExp.Items.Contains(bagExp) && bagExp.Zone == Zone.SquadBag && bagExp.Col == 2 && bagExp.Row == 1
              && sExp.HireWindowIds.Count == 3 && sExp.ExploredTonight == 0 && sExp.NightStage == 0,
              "第 8 天：70012 到期（ExpireDay≤Day）移出已雇/入队、回可抽池；小队背包物品保留原位；候选刷新 3 名");
        var backInPool = false;
        for (var seed = 0; seed < 40 && !backInPool; seed++)
        {
            ExpeditionEngine.RefreshHireWindow(sExp, new Random(seed));
            if (sExp.HireWindowIds.Contains(70012)) backInPool = true;
        }
        Check(backInPool, "到期成员回到可抽池：第 8 天换多种子刷新候选时 70012 能被重新抽到");
        // 第 8 天仍有未到期已雇时，候选窗口不含已雇
        var sExp2 = Make(8, 5000);
        sExp2.HireWindowIds = new List<int> { 70011, 70012, 70013 };
        ExpeditionEngine.Hire(sExp2, 70012);
        ExpeditionEngine.OnNewDay(sExp2, new Random(21));
        Check(ExpeditionEngine.IsHired(sExp2, 70012) && sExp2.HiredExplorers.Count == 1
              && !sExp2.HireWindowIds.Contains(70012),
              "第 8 天 OnNewDay：未到期的 70012 留在已雇并排除在候选窗口外");

        // ============================================================ ⑤ 事件数／权重／产出／加成／临时区
        var sRun = Make(1, 1000);
        ExpeditionEngine.EnterNightAction(sRun);
        Check(sRun.NightStage == 1, "EnterNightAction：NightStage=1（③ 夜间行动）");
        var rngRun = new Random(20261221);
        var run = ExpeditionEngine.StartRun(sRun, 72001, rngRun);
        Check(run != null && sRun.NightStage == 1 && sRun.ExploredTonight == 1 && sRun.ExpeditionCount == 1
              && sRun.Run == run && run.SpotId == 72001 && run.CountBefore == 0 && run.EventIndex == 0
              && run.EventCount == Tables.Spot(72001).EventCount && run.EventCount == 3
              && run.CurrentEvent != null && run.CurrentEvent.SpotId == 72001
              && !run.IsLastEvent && !run.IsFinished && run.LeftInFieldCount == 0 && run.NewAddedCount == 0
              && run.NewUnlockedSpotIds.Count == 0,
              "StartRun 72001：置 ExploredTonight=1、次数 0→1、事件数 3（读地点 event_count）、第 1 个事件已生成");
        // 未选策略：不出战利品、NextEvent 不推进、非法策略不扣 AP
        Check(CountTemp(sRun) == 0 && run.TempItemIds.Count == 0 && ExpeditionEngine.TempCount(sRun, run) == 0
              && ExpeditionEngine.TempRows(sRun, run) == 6 && run.TempCols == 10 && run.TempRows(sRun) == 6,
              "StartRun 不再直接出第 1 事件战利品：临时区为空（0 件）、TempRows 空区默认 6、TempCols=10、Run.TempRows=6");
        ExpeditionEngine.NextEvent(sRun, run, new Random(777));
        Check(run.EventIndex == 0 && run.CurrentEvent == run.EventAt(0) && run.PendingStrategy && !run.EventResolved
              && CountTemp(sRun) == 0 && run.LeftInFieldCount == 0 && !run.IsFinished,
              "未选策略调 NextEvent：直接 return，不推进、不计野外、不出战利品");
        var curKindStrats = Tables.StrategiesForKind(run.CurrentEvent.Kind);
        var curGeneric = curKindStrats.FindAll(s => string.IsNullOrEmpty((s.RequiredTalent ?? "").Trim()));
        var curGeneric2 = curGeneric.Find(s => s.ActionCost == 2);
        var curGeneric0 = curGeneric.Find(s => s.ActionCost == 0);
        var otherKindStrat = Tables.ExpeditionStrategies.Find(st => st.Kind != run.CurrentEvent.Kind);
        var apBefore = run.ActionPoints;
        var badKindOk = otherKindStrat != null && !ExpeditionEngine.ChooseStrategy(sRun, run, otherKindStrat.Id);
        var badIdOk = !ExpeditionEngine.ChooseStrategy(sRun, run, 0) && !ExpeditionEngine.ChooseStrategy(sRun, run, 99999)
                      && !ExpeditionEngine.ChooseStrategy(sRun, null, curKindStrats[0].Id);
        run.ActionPoints = 1;
        var apShortOk = curGeneric2 != null && !ExpeditionEngine.ChooseStrategy(sRun, run, curGeneric2.Id)
                        && run.ActionPoints == 1 && run.PendingStrategy && !run.EventResolved && CountTemp(sRun) == 0;
        run.ActionPoints = apBefore;
        Check(badKindOk && badIdOk && apShortOk && curGeneric.Count == 3 && curGeneric2 != null && curGeneric2.ActionCost == 2,
              "ChooseStrategy 校验：事件 kind 不符／策略不存在／run 为空／行动值不足（AP=1 选 2 费）均返回 false 且不扣 AP、不出战利品");

        var chosen0 = curGeneric0 != null && ExpeditionEngine.ChooseStrategy(sRun, run, curGeneric0.Id, rngRun);
        var temp0 = CountTemp(sRun);
        var draws0 = run.CurrentEvent.LootDraws;
        var poolItemIds = new HashSet<int>(Tables.PoolsOfEvent(run.CurrentEvent.Id).Select(p => p.ItemId));
        var tempItems0 = sRun.Items.FindAll(i => i != null && i.Zone == Zone.ExpeditionTemp);
        var defaultOk = tempItems0.Count > 0;
        var tempIds = new HashSet<int>();
        foreach (var it in tempItems0)
        {
            var def = it.Def;
            var expectQ = def != null && def.QualityId > 0 ? (Tables.Quality(def.QualityId)?.Level ?? 1) : 1;
            if (def == null || def.Kind != "material" || it.Parent != 0
                || it.Quality != expectQ || it.RemainingMl != def.LiquidMl || !poolItemIds.Contains(def.Id)
                || !tempIds.Add(it.Id))
                defaultOk = false;
        }
        var layout0 = TempLayoutOk(sRun, run, out var why0);
        Check(chosen0 && run.ActionPoints == apBefore - curGeneric0.ActionCost
              && run.ChosenStrategyId == curGeneric0.Id && run.ChosenStrategyName == curGeneric0.Name
              && run.ChosenFeedback == curGeneric0.Feedback && run.LastHighTierBonus == curGeneric0.HighTierBonus
              && !run.PendingStrategy && run.EventResolved && ExpeditionEngine.CanContinue(sRun, run)
              && defaultOk && temp0 == run.TempItemIds.Count && temp0 >= draws0 && temp0 <= draws0 * 2
              && layout0 && ExpeditionEngine.TempCount(sRun, run) == temp0
              && ExpeditionEngine.LeftInFieldUnallocated(sRun, run) == temp0,
              "ChooseStrategy 后第 1 个事件产出：" + draws0 + " 次抽取生成 " + temp0 + " 件临时战利品（均 material、默认品质/液体、独立实例、属于该事件产出池、AP 扣减=" + (apBefore - run.ActionPoints) + "、真实形状落临时格不重叠）" + (layout0 ? "" : "[" + why0 + "]"));
        var apAfterFirst = run.ActionPoints;
        Check(!ExpeditionEngine.ChooseStrategy(sRun, run, curGeneric0.Id) && run.ActionPoints == apAfterFirst
              && CountTemp(sRun) == temp0,
              "同一事件重复 ChooseStrategy：PendingStrategy=false → 返回 false，不重复扣 AP、不重复出战利品");

        // 临时区 → 小队背包（ZoneMap 允许，放入后物品实例仍在 Items，Zone=SquadBag）
        var mapRun = MapOf(sRun);
        var move1 = tempItems0[0];
        var allowedIn = mapRun.Allowed(move1, Zone.SquadBag);
        var moved1 = MoveToBag(move1, mapRun);
        Check(allowedIn && moved1 && move1.Zone == Zone.SquadBag && sRun.Items.Contains(move1)
              && run.NewAddedCount == 1 && CountTemp(sRun) == temp0 - 1
              && run.TempItemIds.Count == temp0 - 1 && ExpeditionEngine.TempCount(sRun, run) == temp0 - 1,
              "分配：临时区物品拖入小队背包成功（Zone=SquadBag、实例仍在 Items）；NewAddedCount=1、临时区 −1");
        // 继续 → 第 2 个事件：未分配的留在野外（从 Items 移除并计数），已放入背包的不动；下一事件回 pending、不预生成
        ExpeditionEngine.NextEvent(sRun, run, new Random(777));
        Check(run.EventIndex == 1 && run.CurrentEvent == run.EventAt(1) && run.CurrentEvent != null
              && run.CurrentEvent.SpotId == 72001 && run.LeftInFieldCount == temp0 - 1
              && run.NewAddedCount == 1 && sRun.Items.Contains(move1)
              && CountTemp(sRun) == 0 && run.TempItemIds.Count == 0
              && run.PendingStrategy && !run.EventResolved
              && run.ChosenStrategyId == 0 && run.ChosenFeedback == "" && run.LastHighTierBonus == 0
              && !ExpeditionEngine.CanContinue(sRun, run)
              && !sRun.Items.Exists(i => i != null && tempIds.Contains(i.Id) && i.Id != move1.Id),
              "NextEvent：未分配临时物品从 Items 移除并累计 LeftInFieldCount=" + (temp0 - 1) + "；已进背包的不动；第 2 个事件回 pending、不预生成战利品");
        Check(run.IsLastEvent == false, "第 2 个事件（index 1／3）不是最后事件");
        // 第 2 个事件选策略 → 出战利品；不分配，继续 → 第 3 个事件（最后，pending）
        var chosen1 = ExpeditionEngine.ChooseStrategy(sRun, run, FirstStrategyId(run), new Random(778));
        var temp1 = CountTemp(sRun);
        var layout1 = TempLayoutOk(sRun, run, out var why1);
        Check(chosen1 && run.EventResolved && !run.PendingStrategy && temp1 > 0
              && run.TempItemIds.Count == temp1 && ExpeditionEngine.TempCount(sRun, run) == temp1
              && ExpeditionEngine.LeftInFieldUnallocated(sRun, run) == run.LeftInFieldCount + temp1 && layout1,
              "第 2 个事件选策略后生成 " + temp1 + " 件战利品，真实形状落临时格不重叠" + (layout1 ? "" : "[" + why1 + "]"));
        ExpeditionEngine.NextEvent(sRun, run, new Random(778));
        Check(run.EventIndex == 2 && run.IsLastEvent && !run.IsFinished
              && run.LeftInFieldCount == (temp0 - 1) + temp1 && CountTemp(sRun) == 0
              && run.PendingStrategy && !run.EventResolved,
              "NextEvent：再次推进，上一事件临时区全部留野外累计=" + ((temp0 - 1) + temp1) + "；第 3 个事件为最后事件（未结束、pending、无战利品）");
        var chosen2 = ExpeditionEngine.ChooseStrategy(sRun, run, FirstStrategyId(run), new Random(779));
        var temp2 = CountTemp(sRun);
        var layout2 = TempLayoutOk(sRun, run, out var why2);
        Check(chosen2 && temp2 > 0 && run.EventResolved && layout2,
              "第 3 个事件选策略后生成 " + temp2 + " 件战利品，真实形状落临时格不重叠" + (layout2 ? "" : "[" + why2 + "]"));
        // 第 3 个事件分 1 件进背包，再点【返回】→ 结束
        var move2 = sRun.Items.Find(i => i != null && i.Zone == Zone.ExpeditionTemp);
        var moved2 = move2 != null && MoveToBag(move2, mapRun);
        var expectLeft = (temp0 - 1) + temp1 + (temp2 - 1);
        ExpeditionEngine.NextEvent(sRun, run, new Random(780));
        Check(moved2 && run.IsFinished && run.LeftInFieldCount == expectLeft && CountTemp(sRun) == 0
              && run.TempItemIds.Count == 0 && run.NewAddedCount == 2
              && !ExpeditionEngine.CanContinue(sRun, run)
              && ExpeditionEngine.TempCount(sRun, run) == 0
              && ExpeditionEngine.LeftInFieldUnallocated(sRun, run) == expectLeft
              && run.NewUnlockedSpotIds.Count == 0
              && !sRun.Items.Exists(i => i != null && i.Zone == Zone.ExpeditionTemp)
              && sRun.Items.Contains(move1) && sRun.Items.Contains(move2),
              "最后事件【返回】：IsFinished=true；临时区剩余全部留野外（累计 " + expectLeft + " 件）；新放入背包 2 件、包内物品保留");
        Check(sRun.Items.FindAll(i => i != null && i.Zone == Zone.SquadBag && (i.Id == move1.Id || i.Id == move2.Id)).Count == 2
              && run.NewUnlockedSpotIds.Count == 0,
              "结果统计：NewAddedCount 只算本次新放入的 2 件；次数 0→1 无新地点解锁");
        // 已结束再调 NextEvent 幂等
        ExpeditionEngine.NextEvent(sRun, run, new Random(781));
        Check(run.LeftInFieldCount == expectLeft && run.NewAddedCount == 2, "已结束后再调 NextEvent 幂等（不重复计数）");
        // 结果窗 F5 保存：瞬时状态不进存档，ExploredTonight/NightStage/次数/背包物品在存档里
        var dtoF5 = SaveSystem.BuildDto(sRun, null);
        var jF5 = JObject.FromObject(dtoF5);
        Check(dtoF5.ExploredTonight == 1 && dtoF5.NightStage == 1 && dtoF5.ExpeditionCount == 1
              && dtoF5.Items.Count(i => i.Zone == nameof(Zone.SquadBag)) == 2
              && dtoF5.Items.All(i => i.Zone != nameof(Zone.ExpeditionTemp))
              && !jF5.ContainsKey("Run") && !jF5.ContainsKey("NewAddedCount") && !jF5.ContainsKey("TempItemIds"),
              "结果窗 F5 状态：ExploredTonight=1／NightStage=1／次数=1／背包 2 件可存；Run/统计/临时区不进存档");
        // 进入 ④ 夜间生产
        ExpeditionEngine.EnterNightProduction(sRun);
        Check(sRun.NightStage == 2 && sRun.Run == null && CountTemp(sRun) == 0
              && sRun.Items.Contains(move1) && sRun.Items.Contains(move2)
              && mapRun.Allowed(move1, Zone.Floor) && mapRun.Allowed(move1, Zone.Display),
              "EnterNightProduction：NightStage=2、清瞬时 Run/Temp；带回物仍在小队背包，当晚可拖出到 Floor/Display");

        // 行动值：玩家单人上限 4；每个事件触发先扣基础 1，再扣策略额外消耗；用完则下一事件提前返回
        var sAp = Make(1, 1000);
        var runAp = ExpeditionEngine.StartRun(sAp, 72001, new Random(123));
        Check(runAp != null && runAp.MaxActionPoints == 4 && runAp.ActionPoints == 3,
              "行动值：玩家单人 4 点（4+0×4），第 1 个事件触发先扣基础 1 → 余 3");
        var apStrats = Tables.StrategiesForKind(runAp.CurrentEvent.Kind);
        var apStrat2 = apStrats.Find(x => string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()) && x.ActionCost == 2);
        var ap1 = apStrat2 != null && ExpeditionEngine.ChooseStrategy(sAp, runAp, apStrat2.Id, new Random(124));
        var apAfter1 = runAp.ActionPoints;
        ExpeditionEngine.NextEvent(sAp, runAp, new Random(125));
        var apStrats2 = Tables.StrategiesForKind(runAp.CurrentEvent.Kind);
        var apStrat2b = apStrats2.Find(x => string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()) && x.ActionCost == 2);
        var apStrat0b = apStrats2.Find(x => string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()) && x.ActionCost == 0);
        var ap2 = apStrat2b != null && ExpeditionEngine.ChooseStrategy(sAp, runAp, apStrat2b.Id, new Random(126));
        var ap3 = apStrat0b != null && ExpeditionEngine.ChooseStrategy(sAp, runAp, apStrat0b.Id, new Random(126));
        Check(ap1 && apAfter1 == 1 && runAp.EventIndex == 1 && runAp.ActionPoints == 0
              && !ap2 && runAp.PendingStrategy == false && ap3 && runAp.ActionPoints == 0
              && ExpeditionEngine.ContinueEndsRun(runAp),
              "行动值扣减：AP 3 → 选额外 2 费策略 → 1 → 下一事件扣基础 1 → 0 → 选额外 0 费策略成功；点继续将提前返回");
        ExpeditionEngine.NextEvent(sAp, runAp, new Random(127));
        Check(runAp.IsFinished && runAp.EventIndex == 1 && ExpeditionEngine.CompletedEvents(runAp) == 2,
              "行动值不足触发下一事件：NextEvent 提前结束（实际完成 2 个事件，IsFinished=true）");
        // 行动值随出战佣兵成长：1 名 +4、4 名封顶 20
        var sAp1 = WithSquad(new[] { 70011 }, 15, 5000, 0);
        var sAp4 = WithSquad(new[] { 70011, 70012, 70013, 70014 }, 15, 5000, 0);
        Check(ExpeditionEngine.Team(sAp1).ActionPointsMax == 8 && ExpeditionEngine.Team(sAp4).ActionPointsMax == 20
              && ExpeditionEngine.ActionCap == 20,
              "行动值上限：玩家 4 + 每名出战佣兵 4（1 名→8、4 名→20 封顶）；待命不计");
        // 天赋策略门槛与必得材料：无对应天赋不能选；带了对应天赋佣兵可选，且额外获得该类材料并把反馈写进 ChosenFeedback
        var sNoTal = Make(1, 1000);
        var runNoTal = ExpeditionEngine.StartRun(sNoTal, 72001, new Random(321));
        var noTalStrat = runNoTal != null && runNoTal.CurrentEvent != null
            ? Tables.StrategiesForKind(runNoTal.CurrentEvent.Kind).Find(x => x.RequiredTalent == "cook") : null;
        var noTalDenied = noTalStrat != null && !ExpeditionEngine.ChooseStrategy(sNoTal, runNoTal, noTalStrat.Id, new Random(322))
                          && runNoTal.PendingStrategy && CountTemp(sNoTal) == 0;
        var sCook = WithSquad(new[] { 70012 }, 15, 5000, 0);
        var tCook = ExpeditionEngine.Team(sCook);
        var runCook = ExpeditionEngine.StartRun(sCook, 72001, new Random(321));
        var cookStrat = runCook != null && runCook.CurrentEvent != null
            ? Tables.StrategiesForKind(runCook.CurrentEvent.Kind).Find(x => x.RequiredTalent == "cook") : null;
        var cookOk = cookStrat != null && ExpeditionEngine.ChooseStrategy(sCook, runCook, cookStrat.Id, new Random(322));
        var cookTemp = CountTemp(sCook);
        Check(noTalDenied && ExpeditionEngine.TeamHasTalent(tCook, "cook") && !ExpeditionEngine.TeamHasTalent(tCook, "forge")
              && cookOk && runCook.ChosenFeedback.Contains("天赋额外带回")
              && cookTemp >= runCook.CurrentEvent.LootDraws + cookStrat.GrantDraws
              && runCook.LastHighTierBonus == cookStrat.HighTierBonus,
              "天赋策略：无对应天赋队员时不可选（pending、无战利品）；带 70012（烹饪）后可选中并触发「天赋额外带回」，额外获得 " + (cookTemp - (runCook != null && runCook.CurrentEvent != null ? runCook.CurrentEvent.LootDraws : 0)) + " 件材料");

        // AbandonTemp：返回前清理，不重复计入 LeftInFieldCount
        var sAban = Make(1, 1000);
        var runAban = ExpeditionEngine.StartRun(sAban, 72001, new Random(42));
        var abanChosen = ExpeditionEngine.ChooseStrategy(sAban, runAban, FirstStrategyId(runAban), new Random(44));
        var abanT = CountTemp(sAban);
        ExpeditionEngine.AbandonTemp(sAban, runAban);
        Check(abanChosen && abanT > 0 && CountTemp(sAban) == 0 && runAban.LeftInFieldCount == abanT
              && runAban.NewAddedCount == 0 && runAban.IsFinished == false,
              "AbandonTemp：返回前清理临时区并计入留在野外（" + abanT + " 件）；未完成标记不变");
        ExpeditionEngine.NextEvent(sAban, runAban, new Random(43));
        Check(runAban.LeftInFieldCount == abanT && runAban.EventIndex == 1
              && runAban.PendingStrategy && CountTemp(sAban) == 0,
              "AbandonTemp 后再 NextEvent：不重复累计 LeftInFieldCount，进入下一事件（pending、无战利品）");
        Check(ExpeditionEngine.ChooseStrategy(sAban, runAban, FirstStrategyId(runAban), new Random(45))
              && CountTemp(sAban) > 0,
              "AbandonTemp 后下一事件选策略：正常生成新一批临时战利品");

        // 解锁地点统计：次数 A=2 → A+1=3 → 新解锁 72002
        var sUnlock = Make(1, 1000);
        sUnlock.ExpeditionCount = 2;
        var runUnlock = ExpeditionEngine.StartRun(sUnlock, 72001, new Random(5));
        var guard = 0;
        while (runUnlock != null && !runUnlock.IsFinished && guard++ < 10)
        {
            if (runUnlock.PendingStrategy
                && !ExpeditionEngine.ChooseStrategy(sUnlock, runUnlock, FirstStrategyId(runUnlock), new Random(300 + guard)))
                break;
            ExpeditionEngine.NextEvent(sUnlock, runUnlock, new Random(100 + guard));
        }
        Check(runUnlock != null && runUnlock.IsFinished && runUnlock.CountBefore == 2
              && sUnlock.ExpeditionCount == 3
              && Ids(runUnlock.NewUnlockedSpotIds).SequenceEqual(new[] { 72002 })
              && ExpeditionEngine.ListedSpots(sUnlock).Any(x => x.Id == 72002),
              "新地点解锁：次数 2→3，NewUnlockedSpotIds=[72002]（unlock_expeditions==A+1，按 id 升序）");

        // 事件数（5 个地点）与事件权重（72001：45/25/20/10）
        var eventCountOk = true;
        foreach (var sp in Tables.ExpeditionSpots)
        {
            var sx = WithSquad(new[] { 70019, 70020, 70021, 70022 }, 15, 5000, 18);
            var rx = ExpeditionEngine.StartRun(sx, sp.Id, new Random(900 + sp.Id));
            if (rx == null || rx.EventCount != sp.EventCount || rx.EventAt(0) == null) { eventCountOk = false; continue; }
            for (var i = 0; i < sp.EventCount; i++)
            {
                var ev = rx.EventAt(i);
                if (ev == null || ev.SpotId != sp.Id) eventCountOk = false;
            }
        }
        Check(eventCountOk, "事件数：5 个地点按各自 event_count 预抽事件（3/3/4/4/5），事件均属于该地点事件池");

        var sW = Make(1, 1000);
        var trials = 1200;
        var weightCount = new Dictionary<int, int> { { 74001, 0 }, { 74002, 0 }, { 74003, 0 }, { 74004, 0 } };
        var duplicateInTrial = 0;
        var weightBaseOk = true;
        for (var t = 0; t < trials; t++)
        {
            sW.ExploredTonight = 0;
            var rw = ExpeditionEngine.StartRun(sW, 72001, new Random(5000 + t));
            if (rw == null || rw.EventCount != 3) { weightBaseOk = false; break; }
            var seen = new HashSet<int>();
            var dup = false;
            for (var i = 0; i < 3; i++)
            {
                var ev = rw.EventAt(i);
                if (ev == null || ev.SpotId != 72001 || !weightCount.ContainsKey(ev.Id)) { weightBaseOk = false; break; }
                weightCount[ev.Id]++;
                if (!seen.Add(ev.Id)) dup = true;
            }
            if (dup) duplicateInTrial++;
        }
        var weightTotals = weightCount.Values.Sum();
        var weightStatOk = weightBaseOk && weightTotals == trials * 3;
        var expectedWeights = new Dictionary<int, double> { { 74001, 0.45 }, { 74002, 0.25 }, { 74003, 0.20 }, { 74004, 0.10 } };
        foreach (var kv in expectedWeights)
        {
            var exp = weightTotals * kv.Value;
            var tol = 5.0 * Math.Sqrt(weightTotals * kv.Value * (1 - kv.Value)) + 10.0;
            if (weightCount[kv.Key] == 0 || Math.Abs(weightCount[kv.Key] - exp) > tol) weightStatOk = false;
        }
        Check(weightStatOk && duplicateInTrial > 0,
              "事件权重与有放回：72001 抽 " + weightTotals + " 次，计数 45%/25%/20%/10% 在统计容差内（"
              + weightCount[74001] + "/" + weightCount[74002] + "/" + weightCount[74003] + "/" + weightCount[74004]
              + "）；" + duplicateInTrial + " 趟出现同一事件重复");

        // 可复现：同 seed 两次结果一致（事件序列＋各事件选策略后的临时物品 id 序列）；默认 RNG ResetDefaultRng 后可复现
        var sa = Make(1, 1000);
        var sb = Make(1, 1000);
        var ra = ExpeditionEngine.StartRun(sa, 72001, new Random(20261221));
        var rb = ExpeditionEngine.StartRun(sb, 72001, new Random(20261221));
        var sameRun = ra != null && rb != null;
        for (var i = 0; i < 3 && sameRun; i++) if (ra.EventAt(i)?.Id != rb.EventAt(i)?.Id) sameRun = false;
        if (sameRun)
            sameRun = ExpeditionEngine.ChooseStrategy(sa, ra, FirstStrategyId(ra), new Random(111))
                      && ExpeditionEngine.ChooseStrategy(sb, rb, FirstStrategyId(rb), new Random(111));
        var defsA = sa.Items.Where(i => i != null && i.Zone == Zone.ExpeditionTemp).Select(i => i.Def.Id).ToList();
        var defsB = sb.Items.Where(i => i != null && i.Zone == Zone.ExpeditionTemp).Select(i => i.Def.Id).ToList();
        sameRun = sameRun && defsA.Count > 0 && defsA.SequenceEqual(defsB);
        for (var step = 0; step < 2 && sameRun; step++)
        {
            ExpeditionEngine.NextEvent(sa, ra, new Random(700 + step));
            ExpeditionEngine.NextEvent(sb, rb, new Random(700 + step));
            if (ra.EventAt(ra.EventIndex)?.Id != rb.EventAt(rb.EventIndex)?.Id) sameRun = false;
            if (!ExpeditionEngine.ChooseStrategy(sa, ra, FirstStrategyId(ra), new Random(800 + step))
                || !ExpeditionEngine.ChooseStrategy(sb, rb, FirstStrategyId(rb), new Random(800 + step))) sameRun = false;
            var da = sa.Items.Where(i => i != null && i.Zone == Zone.ExpeditionTemp).Select(i => i.Def.Id).ToList();
            var db = sb.Items.Where(i => i != null && i.Zone == Zone.ExpeditionTemp).Select(i => i.Def.Id).ToList();
            if (!da.SequenceEqual(db)) sameRun = false;
        }
        Check(sameRun, "可复现：同一 seed 下事件序列与各事件选策略后的临时物品（物品 id 序列）完全一致");
        ExpeditionEngine.ResetDefaultRng(777);
        var sd1 = Make(1, 1000);
        var rd1 = ExpeditionEngine.StartRun(sd1, 72001);
        var e1 = rd1 != null ? rd1.EventAt(0)?.Id : -1;
        if (rd1 != null) ExpeditionEngine.ChooseStrategy(sd1, rd1, FirstStrategyId(rd1));
        var items1 = sd1.Items.Where(i => i != null && i.Zone == Zone.ExpeditionTemp).Select(i => i.Def.Id).ToList();
        ExpeditionEngine.ResetDefaultRng(777);
        var sd2 = Make(1, 1000);
        var rd2 = ExpeditionEngine.StartRun(sd2, 72001);
        var e2 = rd2 != null ? rd2.EventAt(0)?.Id : -1;
        if (rd2 != null) ExpeditionEngine.ChooseStrategy(sd2, rd2, FirstStrategyId(rd2));
        var items2 = sd2.Items.Where(i => i != null && i.Zone == Zone.ExpeditionTemp).Select(i => i.Def.Id).ToList();
        Check(rd1 != null && rd2 != null && e1 == e2 && items1.Count > 0 && items1.SequenceEqual(items2),
              "默认 seed 固定可复现：ResetDefaultRng 后不传 rng 的出发结果一致");
        ExpeditionEngine.ResetDefaultRng();

        // 加成公式在引擎产出里生效：临时把玩家 bonus_all 改成 100（所有 kind 的 B≈100 → 每抽件数恰为 2×）
        var oldBonusAll = player.BonusAll;
        var sBase = Make(1, 1000);
        var sBoost = Make(1, 1000);
        var runBase = ExpeditionEngine.StartRun(sBase, 72001, new Random(31337));
        ExpeditionRun runBoost;
        try
        {
            player.BonusAll = 100;
            runBoost = ExpeditionEngine.StartRun(sBoost, 72001, new Random(31337));
        }
        finally { player.BonusAll = oldBonusAll; }
        Check(player.BonusAll == oldBonusAll, "（加成测试只临时改表值，已恢复玩家 bonus_all=0）");
        var boostOk = runBase != null && runBoost != null;
        var baseTotal = 0;
        var boostTotal = 0;
        for (var step = 0; step < 3 && boostOk; step++)
        {
            if (!ExpeditionEngine.ChooseStrategy(sBase, runBase, FirstStrategyId(runBase), new Random(9000 + step))
                || !ExpeditionEngine.ChooseStrategy(sBoost, runBoost, FirstStrategyId(runBoost), new Random(9000 + step)))
            {
                boostOk = false;
                break;
            }
            var cb = new Dictionary<int, int>();
            var cx = new Dictionary<int, int>();
            foreach (var it in sBase.Items)
                if (it != null && it.Zone == Zone.ExpeditionTemp) { cb[it.Def.Id] = (cb.TryGetValue(it.Def.Id, out var v) ? v : 0) + 1; baseTotal++; }
            foreach (var it in sBoost.Items)
                if (it != null && it.Zone == Zone.ExpeditionTemp) { cx[it.Def.Id] = (cx.TryGetValue(it.Def.Id, out var v) ? v : 0) + 1; boostTotal++; }
            if (cb.Count == 0) boostOk = false;
            foreach (var kv in cb) if (!cx.TryGetValue(kv.Key, out var x) || x != kv.Value * 2) boostOk = false;
            foreach (var kv in cx) if (!cb.ContainsKey(kv.Key)) boostOk = false;
            if (step < 2)
            {
                ExpeditionEngine.NextEvent(sBase, runBase, new Random(9500 + step));
                ExpeditionEngine.NextEvent(sBoost, runBoost, new Random(9500 + step));
            }
        }
        Check(boostOk && baseTotal > 0 && boostTotal == baseTotal * 2,
              "引擎产出应用加成：同 seed、玩家 bonus_all=100 时每个事件的每件物品产出恰为基础件数的 2 倍（基础共 " + baseTotal + " 件）");

        // 高阶材料权重提升：72001 的 74004（treasure）——按实际产出池现算高/低价权重（含新增垃圾行）
        var sHi = Make(1, 1000);
        var hiLow = 0; var hiN = 0; var hiHigh = 0; var hiD = 0;
        var hiTrials = 10000;
        var hiOk = true;
        var hiRng0 = new Random(777001);     // 共用一条随机流：避免相邻种子在 Mono System.Random 下的相关性
        var hiRng9 = new Random(777002);
        for (var seed = 0; seed < hiTrials; seed++)
        {
            sHi.ExploredTonight = 0;
            var r0 = ExpeditionEngine.StartRun(sHi, 72001, new Random(11000 + seed));
            if (r0 == null || r0.CurrentEvent == null || r0.CurrentEvent.Id != 74004) continue;
            var k0 = Tables.StrategiesForKind(r0.CurrentEvent.Kind);
            var k0s = k0.Find(x => string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()) && x.ActionCost == 0);
            if (k0s == null || !ExpeditionEngine.ChooseStrategy(sHi, r0, k0s.Id, hiRng0)) { hiOk = false; break; }
            foreach (var it in sHi.Items)
                if (it != null && it.Zone == Zone.ExpeditionTemp)
                { hiN++; if (it.Def.PriceSell >= ExpeditionEngine.HighTierPrice) hiLow++; }
            sHi.ExploredTonight = 0;
            var r9 = ExpeditionEngine.StartRun(sHi, 72001, new Random(11000 + seed));
            if (r9 == null || r9.CurrentEvent == null || r9.CurrentEvent.Id != 74004) continue;
            var k9 = Tables.StrategiesForKind(r9.CurrentEvent.Kind);
            var k9s = k9.Find(x => string.IsNullOrEmpty((x.RequiredTalent ?? "").Trim()) && x.ActionCost == 2);
            if (k9s == null || !ExpeditionEngine.ChooseStrategy(sHi, r9, k9s.Id, hiRng9)) { hiOk = false; break; }
            foreach (var it in sHi.Items)
                if (it != null && it.Zone == Zone.ExpeditionTemp)
                { hiD++; if (it.Def.PriceSell >= ExpeditionEngine.HighTierPrice) hiHigh++; }
        }
        var shareLow = hiN > 0 ? (double)hiLow / hiN : 0;
        var shareHigh = hiD > 0 ? (double)hiHigh / hiD : 0;
        double hiW = 0, lowW = 0;      // 按「件数」加权：每行期望件数=(qty_min+qty_max)/2（垃圾行 qty 1-3）
        foreach (var pr in Tables.PoolsOfEvent(74004))
        {
            var def = Tables.Item(pr.ItemId);
            var eq = (pr.QtyMin + pr.QtyMax) * 0.5;
            if (def != null && def.PriceSell >= ExpeditionEngine.HighTierPrice) hiW += pr.Weight * eq; else lowW += pr.Weight * eq;
        }
        var expectLow = hiW / (hiW + lowW);
        var expectHigh = (hiW * 1.9) / (hiW * 1.9 + lowW);
        Check(hiOk && hiN >= 500 && hiD >= 500
              && Math.Abs(shareLow - expectLow) < 0.05 && Math.Abs(shareHigh - expectHigh) < 0.05
              && shareHigh > shareLow + 0.05,
              "高阶材料权重提升（74004，高价权重 " + hiW + " / 低价权重 " + lowW + "）：+0 策略高阶占比 " + shareLow.ToString("0.000")
              + "（n=" + hiN + "），+90 策略 " + shareHigh.ToString("0.000") + "（n=" + hiD + "）");

        // ============================================================ ⑥ 小队背包收容／进出／缩容
        var sBag = Make(1, 1000);
        var mapBag = MapOf(sBag);
        var storageDefs = Tables.Items.Values.Where(ItemRules.IsStorage).ToList();
        Check(storageDefs.Count > 0, "表：存在 storage 类物品（" + storageDefs.Count + " 个）");
        var acceptRuleOk = true;
        foreach (var def in Tables.Items.Values)
        {
            var probe = new ItemInstance { Def = def, Shape = ItemShape.Of(def) };
            probe.W = probe.Shape.W; probe.H = probe.Shape.H;
            var expect = !ItemRules.IsStorage(def);
            if (ExpeditionEngine.SquadBagAccepts(probe) != expect) acceptRuleOk = false;
        }
        Check(acceptRuleOk, "小队背包收容规则：全收物品、仅拒收 storage（kind/container_kind = storage）");
        var matDef = Tables.Item(30014);   // material 1x2，slot_kinds 不含 squad_bag
        var matShape = ItemShape.Of(matDef);
        var matProbe = new ItemInstance { Def = matDef, Shape = matShape, W = matShape.W, H = matShape.H, Zone = Zone.Floor };
        Check(matDef != null && matDef.Kind == "material"
              && (matDef.SlotKinds == null || !matDef.SlotKinds.Contains("squad_bag"))
              && mapBag.Allowed(matProbe, Zone.SquadBag) && mapBag.CanPlace(Zone.SquadBag, 0, 0, matProbe)
              && mapBag.CanPlaceIgnoring(Zone.SquadBag, 0, 0, matProbe, null),
              "小队背包不被 slot_kinds 白名单挡住：slot_kinds 不含 squad_bag 的材料也能从 Floor 拖入并放格");
        var storeDef = storageDefs[0];
        var storeShape = ItemShape.Of(storeDef);
        var storeProbe = new ItemInstance { Def = storeDef, Shape = storeShape, W = storeShape.W, H = storeShape.H, Zone = Zone.Floor };
        var storeProbe2 = new ItemInstance { Def = storeDef, Shape = storeShape, W = storeShape.W, H = storeShape.H, Zone = Zone.Floor };
        Check(!mapBag.Allowed(storeProbe, Zone.SquadBag) && !string.IsNullOrEmpty(mapBag.LastReason)
              && !mapBag.CanPlace(Zone.SquadBag, 0, 0, storeProbe2)
              && !mapBag.CanPlaceIgnoring(Zone.SquadBag, 0, 0, storeProbe2, null)
              && !ExpeditionEngine.SquadBagAccepts(storeProbe),
              "小队背包拒收 storage：Allowed=false 且给出原因（" + mapBag.LastReason + "）、CanPlace=false");
        var realStore = sBag.Place(Zone.Floor, 5, 5, storeDef.Id);
        Check(!mapBag.Allowed(realStore, Zone.SquadBag), "小队背包拒收真实 storage 实例（" + storeDef.Id + "）");
        // 可进可出
        var bagItem = sBag.Place(Zone.SquadBag, 2, 0, 30014);
        var boxDef = Tables.Item(30007);   // 旅行背包：accept *、reject storage
        var boxItem = sBag.Place(Zone.Floor, 0, 0, 30007);
        Check(mapBag.Allowed(bagItem, Zone.Floor) && mapBag.Allowed(bagItem, Zone.Display)
              && !mapBag.Allowed(bagItem, Zone.Counter)
              && ItemRules.TryEnter(boxDef, matDef, out _) && mapBag.Allowed(bagItem, Zone.Bag, boxItem.Id)
              && mapBag.Allowed(matProbe, Zone.Floor) && mapBag.CanPlace(Zone.Floor, 10, 8, matProbe),
              "小队背包可进可出：可拖出到 Floor/Display、可进合法容器（30007）；Counter 不许；Floor 物品可再进包");
        // Temp 不参与格子放置、只能进小队背包
        var sTemp = Make(1, 1000);
        var runTemp = ExpeditionEngine.StartRun(sTemp, 72001, new Random(11));
        var tempChosen = runTemp != null
                         && ExpeditionEngine.ChooseStrategy(sTemp, runTemp, FirstStrategyId(runTemp), new Random(12));
        var mapTemp = MapOf(sTemp);
        var tItem = sTemp.Items.Find(i => i != null && i.Zone == Zone.ExpeditionTemp);
        Check(tempChosen && tItem != null && mapTemp.Allowed(tItem, Zone.SquadBag) && !mapTemp.Allowed(tItem, Zone.Floor)
              && !mapTemp.Allowed(tItem, Zone.Display) && !mapTemp.Allowed(tItem, Zone.Trash)
              && !mapTemp.Allowed(tItem, Zone.ExpeditionTemp)
              && !mapTemp.CanPlace(Zone.ExpeditionTemp, 0, 0, tItem)
              && !mapTemp.Allowed(matProbe, Zone.ExpeditionTemp) && !mapTemp.CanPlace(Zone.ExpeditionTemp, 0, 0, matProbe),
              "临时区不参与格子放置：Temp→SquadBag 允许；Temp→其它区/桶拒绝；任何物品不能拖入 Temp");
        var (tmpC, tmpR) = mapTemp.Size(Zone.SquadBag);
        var foundSpot = mapTemp.FindSpot(Zone.SquadBag, 0, 0, tItem.Shape.W, tItem.Shape.H, tItem, out var spotC, out var spotR);
        Check(tItem != null && foundSpot && spotC >= 0 && spotC + tItem.Shape.W <= tmpC && spotR + tItem.Shape.H <= tmpR,
              "临时区物品可在小队背包找连片空格（FindSpot 命中 " + spotC + "," + spotR + "）");

        // 缩容不丢、不自动移动：4 人 9×7 把 1×1 材料（附魔石 30009）放在最后一行 → 只剩 70014（8×5）后仍留原位
        var sShrink = WithSquad(new[] { 70011, 70012, 70013, 70014 }, 15, 5000, 0);
        var mapShrink = MapOf(sShrink);
        var lowItem = sShrink.Place(Zone.SquadBag, 0, 6, 30009);
        var lowItem2 = sShrink.Place(Zone.SquadBag, 3, 2, 30009);
        var bagCountBefore = sShrink.Items.Count(i => i != null && i.Zone == Zone.SquadBag);
        Check(mapShrink.Size(Zone.SquadBag) == (9, 7) && mapShrink.InBounds(Zone.SquadBag, 0, 6, 1, 1),
              "缩容前：4 人队 9×7，最后一行可放");
        sShrink.SquadExplorerIds.RemoveAll(id => id != 70014);     // 只剩 70014（0列+1行）：8×5
        ExpeditionEngine.SyncSquadBagSize(sShrink, mapShrink);
        var teamShrink = ExpeditionEngine.Team(sShrink);
        var tightShape = ItemShape.Of(Tables.Item(30009));
        var bagProbe = new ItemInstance { Def = Tables.Item(30009), Shape = tightShape, W = tightShape.W, H = tightShape.H, Zone = Zone.Floor };
        var bagProbe2 = new ItemInstance { Def = Tables.Item(30009), Shape = tightShape, W = tightShape.W, H = tightShape.H, Zone = Zone.Floor };
        Check(teamShrink.BagCols == 8 && teamShrink.BagRows == 5 && mapShrink.Size(Zone.SquadBag) == (8, 5)
              && sShrink.Items.Contains(lowItem) && sShrink.Items.Contains(lowItem2)
              && lowItem.Zone == Zone.SquadBag && lowItem.Col == 0 && lowItem.Row == 6
              && lowItem2.Zone == Zone.SquadBag && lowItem2.Col == 3 && lowItem2.Row == 2
              && bagCountBefore == sShrink.Items.Count(i => i != null && i.Zone == Zone.SquadBag)
              && !mapShrink.CanPlace(Zone.SquadBag, 0, 6, bagProbe)
              && !mapShrink.CanPlace(Zone.SquadBag, 0, 6, bagProbe2),
              "缩容不丢不自动移动：9×7→8×5，越界物品仍在原位、件数不变；新物品放不进越界格");
        var bagProbe3 = new ItemInstance { Def = Tables.Item(30009), Shape = tightShape, W = tightShape.W, H = tightShape.H, Zone = Zone.Floor };
        Check(mapShrink.CanPlace(Zone.SquadBag, 7, 4, bagProbe3) && mapShrink.Allowed(lowItem, Zone.Floor),
              "缩容后：能放下的格仍可放入（7,4）；越界旧物品可取出（Allowed→Floor）");

        // ============================================================ ⑦ 存档：新字段可选／读档清洗／F5 状态
        SaveSystem.DeleteAllForTest();
        var at = new DateTime(2026, 12, 21, 12, 0, 0);
        byte[] png = { 1, 2, 3, 4 };
        // 场景 1：③ 夜间（未出发）保存 → 读档恢复 NightStage／已雇／出战／候选／背包物品
        var sSave1 = Make(5, 3000);
        sSave1.ExpeditionCount = 4;                // 已解锁 2 张图 → 可雇 2 名、候选上限 4
        ExpeditionEngine.RefreshHireWindow(sSave1, new Random(3));
        var cand1 = sSave1.HireWindowIds[0];
        var cand2 = sSave1.HireWindowIds[1];
        ExpeditionEngine.Hire(sSave1, cand1);
        ExpeditionEngine.Hire(sSave1, cand2);
        ExpeditionEngine.EnterNightAction(sSave1);
        var mapSave1 = MapOf(sSave1);
        var bagSave1 = sSave1.Place(Zone.SquadBag, 2, 1, 30014);
        var write1 = SaveSystem.TryWrite(1, sSave1, png, at, null, out var werr1);
        var info1 = SaveSystem.Inspect(1);
        var sLoad1 = Make(1, 10);
        var rerr1 = "";
        var restored1 = write1 && SaveSystem.TryRestore(1, sLoad1, out _, out rerr1);
        var loadBag1 = sLoad1.Items.Find(i => i != null && i.Def != null && i.Def.Id == 30014 && i.Zone == Zone.SquadBag);
        Check(write1 && info1.Status == SaveSlotStatus.Readable && restored1
              && sLoad1.Day == 5 && sLoad1.Cash == sSave1.Cash && sLoad1.ExpeditionCount == 4
              && sLoad1.ExploredTonight == 0 && sLoad1.NightStage == 1 && sLoad1.Run == null
              && sLoad1.HiredExplorers.Count == 2 && sLoad1.HiredExplorers.Any(h => h.ExplorerId == cand1 && h.ExpireDay == 12)
              && sLoad1.HiredExplorers.Any(h => h.ExplorerId == cand2 && h.ExpireDay == 12)
              && Ids(sLoad1.SquadExplorerIds).SequenceEqual(Ids(sSave1.SquadExplorerIds))
              && Ids(sLoad1.HireWindowIds).SequenceEqual(Ids(sSave1.HireWindowIds))
              && loadBag1 != null && loadBag1.Col == 2 && loadBag1.Row == 1,
              "读档恢复：Day/Cash/ExpeditionCount=4/NightStage=1/已雇 2 名(ExpireDay=12)/出战/候选窗口/小队背包物品（Zone=SquadBag）"
              + (werr1 + rerr1));
        var dtoJson1 = JObject.Parse(File.ReadAllText(SaveSystem.JsonPath(1)));
        Check(dtoJson1["state"]?["NightStage"]?.Value<int>() == 1 && dtoJson1["state"]?["ExploredTonight"] != null
              && dtoJson1["state"]?["HiredExplorers"]?.Type == JTokenType.Array
              && dtoJson1["state"]?["HiredExplorers"]?[0]?["ExplorerId"] != null,
              "存档 JSON：NightStage／ExploredTonight／HiredExplorers 等新字段落盘，Zone 枚举可存 SquadBag");

        // 场景 2：《探险结果》F5 保存（已完成探险、物品在背包）→ 读档回 ③ explored=1、NightStage=1、结果窗不恢复
        var sSave2 = Make(1, 2000);
        ExpeditionEngine.EnterNightAction(sSave2);
        var runSave2 = ExpeditionEngine.StartRun(sSave2, 72001, new Random(20261221));
        ExpeditionEngine.ChooseStrategy(sSave2, runSave2, FirstStrategyId(runSave2), new Random(390));
        var mapSave2 = MapOf(sSave2);
        var moveSave2 = sSave2.Items.Find(i => i != null && i.Zone == Zone.ExpeditionTemp);
        MoveToBag(moveSave2, mapSave2);
        var step2 = 0;
        while (runSave2 != null && !runSave2.IsFinished && step2++ < 10)
        {
            if (runSave2.PendingStrategy
                && !ExpeditionEngine.ChooseStrategy(sSave2, runSave2, FirstStrategyId(runSave2), new Random(400 + step2)))
                break;
            ExpeditionEngine.NextEvent(sSave2, runSave2, new Random(400 + step2));
        }
        var added2 = runSave2 != null ? runSave2.NewAddedCount : 0;
        var write2 = SaveSystem.TryWrite(2, sSave2, png, at, null, out _);
        var sLoad2 = Make(1, 10);
        var restored2 = SaveSystem.TryRestore(2, sLoad2, out var info2, out _);
        Check(write2 && restored2 && info2.Status == SaveSlotStatus.Readable
              && runSave2 != null && runSave2.IsFinished && added2 == 1
              && sLoad2.Day == 1 && sLoad2.ExploredTonight == 1 && sLoad2.NightStage == 1 && sLoad2.ExpeditionCount == 1
              && sLoad2.Run == null && CountTemp(sLoad2) == 0
              && sLoad2.Items.Exists(i => i != null && i.Id == moveSave2.Id && i.Zone == Zone.SquadBag),
              "读档回 ③（结果窗保存）：ExploredTonight=1／NightStage=1／次数=1／背包物品在、Run 与临时区已清（UI 据此显示【进入夜间生产】）");
        // 读档后进入 ④ 再存：NightStage=2 持久化
        ExpeditionEngine.EnterNightProduction(sLoad2);
        var write3 = SaveSystem.TryWrite(3, sLoad2, png, at.AddMinutes(1), null, out _);
        var sLoad3 = Make(1, 10);
        var restored3 = SaveSystem.TryRestore(3, sLoad3, out _, out _);
        Check(write3 && restored3 && sLoad3.NightStage == 2 && sLoad3.ExploredTonight == 1
              && sLoad3.ExpeditionCount == 1 && sLoad3.Run == null
              && sLoad3.Items.Exists(i => i != null && i.Id == moveSave2.Id && i.Zone == Zone.SquadBag),
              "NightStage 保存：进入 ④ 后存档 NightStage=2，读档恢复 2 且 Run 为空、背包物品保留");

        // 场景 3：读档清洗（引用失效／已到期／重复／超 4 个／open_day／非法阶段／临时区清空）
        var sSani = Make(8, 777);
        sSani.ExpeditionCount = 5;
        var bagSani = sSani.Place(Zone.SquadBag, 1, 0, 30014);
        var tempSani = sSani.Place(Zone.ExpeditionTemp, 0, 0, 30005);
        var dtoSani = SaveSystem.BuildDto(sSani, null);
        dtoSani.HiredExplorers = new List<HiredExplorer>
        {
            new HiredExplorer { ExplorerId = 70011, ExpireDay = 8 },    // 到期 → 剔除
            new HiredExplorer { ExplorerId = 70012, ExpireDay = 15 },   // 留
            new HiredExplorer { ExplorerId = 70012, ExpireDay = 16 },   // 重复 → 剔除
            new HiredExplorer { ExplorerId = 70001, ExpireDay = 15 },   // 玩家 → 剔除
            new HiredExplorer { ExplorerId = 70013, ExpireDay = 9 },    // 留
        };
        dtoSani.SquadExplorerIds = new List<int> { 70011, 70012, 70013, 70012, 70014, 70015, 70016 };
        dtoSani.HireWindowIds = new List<int> { 70012, 70011, 70014, 70014, 70016, 70015, 70020, 70021, 70022 };
        dtoSani.ExpeditionCount = -2;
        dtoSani.ExploredTonight = 3;
        dtoSani.NightStage = 7;
        WriteJson(4, dtoSani, at);
        var info4 = SaveSystem.Inspect(4);
        var sLoad4 = Make(1, 10);
        var restored4 = SaveSystem.TryRestore(4, sLoad4, out _, out _);
        Check(info4.Status == SaveSlotStatus.Readable && restored4
              && Ids(sLoad4.HiredExplorers.Select(h => h.ExplorerId)).SequenceEqual(new[] { 70012, 70013 })
              && Ids(sLoad4.SquadExplorerIds).SequenceEqual(new[] { 70012, 70013 })
              && Ids(sLoad4.HireWindowIds).SequenceEqual(new[] { 70011, 70014, 70016 })
              && sLoad4.ExpeditionCount == 0 && sLoad4.ExploredTonight == 1 && sLoad4.NightStage == 0
              && sLoad4.Run == null
              && sLoad4.Items.Exists(i => i != null && i.Def != null && i.Def.Id == 30014 && i.Zone == Zone.SquadBag)
              && !sLoad4.Items.Exists(i => i != null && i.Zone == Zone.ExpeditionTemp)
              && !sLoad4.Items.Exists(i => i != null && i.Id == tempSani.Id),
              "读档清洗：到期 70011 移出已雇（但可入候选）／玩家与重复已雇剔除／出战只留已雇且去重≤4／候选只留未雇且 open_day≤当天≤HireWindowCap(3)(不补抽)／次数<0 归 0／ExploredTonight 归一／NightStage>2 归 0／临时区物品清除／背包物品保留");

        // 场景 4：旧档缺新字段 → 不 Corrupt，缺省空/0
        var sOld = Make(3, 900);
        var rootOld = JObject.Parse(SaveSystem.BuildJsonFromDto(SaveSystem.BuildDto(sOld, null), at));
        var stOld = (JObject)rootOld["state"];
        foreach (var k in new[] { "HiredExplorers", "SquadExplorerIds", "HireWindowIds", "ExpeditionCount", "ExploredTonight", "NightStage" })
            stOld.Remove(k);
        File.WriteAllText(SaveSystem.JsonPath(5), rootOld.ToString(), new UTF8Encoding(false));
        var info5 = SaveSystem.Inspect(5);
        var sLoad5 = Make(9, 1);
        sLoad5.HiredExplorers.Add(new HiredExplorer { ExplorerId = 70011, ExpireDay = 30 });
        sLoad5.ExpeditionCount = 9; sLoad5.NightStage = 2; sLoad5.ExploredTonight = 1;
        var restored5 = SaveSystem.TryRestore(5, sLoad5, out _, out _);
        Check(info5.Status == SaveSlotStatus.Readable && restored5
              && sLoad5.Day == 3 && sLoad5.Cash == 900
              && sLoad5.HiredExplorers.Count == 0 && sLoad5.SquadExplorerIds.Count == 0 && sLoad5.HireWindowIds.Count == 0
              && sLoad5.ExpeditionCount == 0 && sLoad5.ExploredTonight == 0 && sLoad5.NightStage == 0 && sLoad5.Run == null,
              "旧档兼容：缺 NightStage/HiredExplorers/SquadExplorerIds/HireWindowIds/ExpeditionCount/ExploredTonight 仍可读，按缺省空/0 载入（不判损坏）");

        // 场景 5：已雇列表引用不存在的 explorer.id → 关键引用失效＝Corrupt
        var sBad = Make(2, 500);
        var dtoBad = SaveSystem.BuildDto(sBad, null);
        dtoBad.HiredExplorers = new List<HiredExplorer> { new HiredExplorer { ExplorerId = 79999, ExpireDay = 9 } };
        WriteJson(6, dtoBad, at);
        var info6 = SaveSystem.Inspect(6);
        var sLoad6 = Make(2, 123);
        var restored6 = SaveSystem.TryRestore(6, sLoad6, out _, out var rerr6);
        Check(info6.Status == SaveSlotStatus.Corrupt && !restored6 && sLoad6.Cash == 123,
              "已雇列表 explorer_id 不在表里：判存档损坏（Corrupt），读档失败且当前状态不变（" + info6.Error + "）");

        // ExitNightToNewDay：只复位／清理，不自增 Day 与刷新候选（Day++ 后请调 OnNewDay）
        var sExit = Make(2, 1000);
        ExpeditionEngine.EnterNightAction(sExit);
        var runExit = ExpeditionEngine.StartRun(sExit, 72001, new Random(8));
        ExpeditionEngine.ChooseStrategy(sExit, runExit, FirstStrategyId(runExit), new Random(9));
        ExpeditionEngine.ExitNightToNewDay(sExit);
        Check(sExit.NightStage == 0 && sExit.ExploredTonight == 0 && sExit.Run == null
              && CountTemp(sExit) == 0 && sExit.Day == 2 && sExit.ExpeditionCount == 1,
              "ExitNightToNewDay：清瞬时状态、NightStage=0、ExploredTonight=0；不改 Day／次数（Day++ 后由 OnNewDay 处理到期与候选）");

        SaveSystem.DeleteAllForTest();
        SaveSystem.SaveRootOverride = prevRoot;
    }
}
