using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    static ItemInstance PotOf(DemoState s)
    {
        foreach (var it in s.Items)
            if (it.Zone != Zone.Machine && it.Def != null && it.Def.Id == 30018) return it;
        return null;
    }

    static ItemInstance InvOf(DemoState s, int itemId)
    {
        foreach (var it in s.Items)
            if (it.Zone != Zone.Machine && it.Def != null && it.Def.Id == itemId) return it;
        return null;
    }

    static DemoState FreshCooking()
    {
        var s = DemoState.CreateDemo();
        s.FillGmCookKit(out _, out _);
        s.Cash = 1000;
        s.SetCraftLevel(CraftEngine.CookCraftId, 4);
        foreach (var r in Tables.Cooks) if (r.UnlockItemId > 0) s.ReadRecipes.Add(r.Id);
        return s;
    }

    static DemoState FreshAlchemy()
    {
        var s = DemoState.CreateDemo();
        s.FillGmAlchemyKit(out _, out _);
        s.Cash = 1000;
        s.SetCraftLevel(CraftEngine.AlchemyCraftId, 4);
        foreach (var r in Tables.Alchemies) if (r.UnlockItemId > 0) s.ReadRecipes.Add(r.Id);
        return s;
    }

    static void AddInv(DemoState s, int itemId, int n = 1)
    {
        for (var i = 0; i < n; i++) s.Place(Zone.Floor, 0, 0, itemId);
    }

    static ItemInstance PutIn(DemoState s, ItemInstance pot, int itemId, string area, out string why)
    {
        var it = InvOf(s, itemId);
        if (it == null)
        {
            it = s.Place(Zone.Floor, 0, 0, itemId);
            foreach (var x in s.Items)
                if (x.Def != null && x.Def.Id == itemId && x.Zone != Zone.Machine && x.Quality <= 0) x.Quality = 1;
        }
        var ok = CraftEngine.PlaceInto(s, pot, it, area, 0, 0, out why);
        return ok ? it : null;
    }

    static void AddLiq(DemoState s, ItemInstance pot, int liquidId, int n, out string why)
    {
        why = "";
        for (var i = 0; i < n; i++)
        {
            if (InvOf(s, liquidId) == null) s.Place(Zone.Floor, 0, 0, liquidId);
            if (!CraftEngine.AddLiquid(s, pot, liquidId, out why)) return;
        }
    }

    static void SelfTestCrafting(CounterScreen scr, DemoState mainSt, Action<bool, string> Check)
    {
        // ---------- ① 表：06 §3.25 字段改动 + 07 配置表 ----------
        var potDef = Tables.Item(30018);
        Check(potDef != null && potDef.Kind == "machine" && potDef.InputArea == "8x6" && potDef.OutputArea == "8x6"
              && potDef.RuneArea == "7x5" && potDef.EnergyKinds == "fire" && potDef.WorkPerNight == 12
              && potDef.LiquidCapacity == 600,
              "表：item 六列＋liquid_ml 落地（魔锅：输入/输出 8x6、符文区 7x5、energy_kinds=fire、每晚 12 点、600 ml）");
        Check(Tables.Item(30027) != null && Tables.Item(30027).LiquidMl == 10 && Tables.Item(30014).LiquidCapacity == 100,
              "表：液体按 liquid_ml>0 识别（净水 10 ml/件）；空瓶 liquid_capacity=100");
        Check(Tables.Item(30038)?.Size == "1x2" && Tables.Item(30039)?.Size == "1x2",
              "表：凡火与魔火均为 1×2 火源物品");
        Check(ItemRules.EnchantFor(Tables.Item(30009), Tables.Item(30126)) == null
              && ItemRules.EnchantFor(Tables.Item(30009), Tables.Item(30008)) != null,
              "附魔规则：附魔石可附武器；兽骨高汤不能作为附魔目标");
        Check(Tables.ItemKinds.Count == 14 && Tables.ItemKinds.ContainsKey("machine") && Tables.ItemKinds["machine"].Id == 34009
              && Tables.ItemKinds["food"].Id == 34013 && Tables.ItemKinds["rune"].Id == 34014
              && !Tables.ItemKinds.ContainsKey("station"),
              "表：item_kind 14 行（功能台→机械 34009；食物 34013；符文 34014；station 退役）");
        Check(Tables.TagColors.Count == 8 && Tables.TagColors.ContainsKey("liquid") && Tables.TagColors.ContainsKey("fire")
              && Tables.TagColors.ContainsKey("nutrient"),
              "表：tag_color 新增 liquid／fire／nutrient（共 8 行）");
        bool hasSocket = false, hasRead = false, hasEff = false, hasSub = false, hasAmp = false;
        foreach (var e in Tables.ItemEffects.Values)
        {
            if (e.UseKind == "socket") hasSocket = true;
            if (e.UseKind == "read") hasRead = true;
            if (e.EffectType == "efficiency") hasEff = true;
            if (e.EffectType == "sublimation") hasSub = true;
            if (e.EffectType == "amplify") hasAmp = true;
        }
        Check(hasSocket && hasRead && hasEff && hasSub && hasAmp,
              "表：item_effect 有 use_kind=socket/read，effect_type=efficiency/sublimation/amplify");
        Craft cookingCraft = null;
        foreach (var c in Tables.Crafts) if (c.Id == CraftEngine.CookCraftId) cookingCraft = c;
        var tables = new HashSet<string>();
        foreach (var c in Tables.Crafts) tables.Add(c.RuleTable);
        Check(Tables.Crafts.Count == 4 && cookingCraft != null && cookingCraft.RuleTable == "cook"
              && cookingCraft.MachineItemId == 30018 && cookingCraft.UnlockItemId == 30019
              && cookingCraft.MaintenanceCost == 15 && cookingCraft.LevelMax == 4 && cookingCraft.GrowthSource == "output"
              && tables.Contains("alchemy") && tables.Contains("forge") && tables.Contains("garden"),
              "表：craft 4 行；烹饪 machine_item_id=30018、维护费 15、4 级、growth_source=output；四张规则表各自保留");
        Check(Mathf.Abs(Tables.Quality(33001).Multiplier - 0.7f) < 0.001f && Mathf.Abs(Tables.Quality(33002).Multiplier - 1.0f) < 0.001f
              && Mathf.Abs(Tables.Quality(33003).Multiplier - 1.4f) < 0.001f && Mathf.Abs(Tables.Quality(33004).Multiplier - 1.9f) < 0.001f,
              "表：quality 四档倍率 ＝ 0.7／1.0／1.4／1.9（06／07 数值需求）");
        int dishN = 0, procN = 0, potionN = 0, badLiquid = 0, badFormal = 0;
        foreach (var r in Tables.Cooks)
        {
            var stacks = CraftEngine.Stacks(r);
            bool hasLiq = false;
            foreach (var s in stacks) { var d = Tables.Item(s.ItemId); if (d != null && d.LiquidMl > 0) hasLiq = true; }
            if (!hasLiq) badLiquid++;
            if (r.Name.StartsWith("镇魔·"))
            {
                if (r.Name.Contains("万能精华药水")) potionN++; else procN++;
            }
            else
            {
                dishN++;
                if (r.WorkNeed != 0) badFormal++;
            }
        }
        Check(dishN == 18 && procN == 13 && potionN == 13 && badLiquid == 0 && badFormal == 0,
              $"表：cook 44 行＝18 道正式菜（work_need 全 0）＋13 条对应辅料处理法＋13 条万能精华药水处理法；每条都有液体条目（缺液体 {badLiquid}）");
        Check(Tables.Cook(120101) != null && Tables.Cook(120101).Name == "镇魔·霜晶·烈焰蜥尾肉"
              && Tables.Cook(120201) != null && Tables.Cook(120201).Name == "镇魔·万能精华药水·烈焰蜥尾肉"
              && Tables.Cook(120017) != null && Tables.Cook(120017).Name == "红龙全席"
              && Tables.Cook(120006).WorkNeed == 0 && Tables.Cook(120006).OutputItemId == 30206 && Tables.Cook(120006).HeatLevel == 3,
              "表：处理法命名「镇魔·〈辅料〉·〈生料名〉」＋万能精华药水行；首日菜用红莓果煎饼（火候 3）");
        Check(Tables.Item(30037) != null && Tables.Item(30037).Name == "万能精华药水",
              "表：魔法药水已改名「万能精华药水」");
        bool liqPotionNoWater = true;
        foreach (var rid in new[] { 120212, 120213 })
        {
            var pr = Tables.Cook(rid);
            if (pr == null) { liqPotionNoWater = false; continue; }
            foreach (var st in CraftEngine.Stacks(pr)) if (st.ItemId == 30027) liqPotionNoWater = false;
        }
        Check(liqPotionNoWater, "表：万能精华药水处理液体生料（红龙涎/兽骨高汤）不另加水");
        int rawMagic = 0, processedOk = 0, rawDesc = 0;
        for (var id = 30101; id <= 30125; id += 2)
        {
            var raw = Tables.Item(id); var proc = Tables.Item(id + 1);
            if (raw != null && (raw.Desc ?? "").Contains("魔性：")) rawDesc++;
            if (raw != null && ItemRules.HasTag(raw, "magic")) rawMagic++;
            if (proc != null && ItemRules.HasTag(proc, "magic") && !(proc.Desc ?? "").Contains("魔性：")) processedOk++;
        }
        Check(rawDesc == 13 && rawMagic == 13 && processedOk == 13,
              "表：13 种生料 desc 写「魔性：…（配…）」、tags 含 magic；镇魔后同名不同 id、tags 含 magic 且不再标魔性");

        // ---------- ② 符文三轴 / 数值 ----------
        Check(CraftEngine.WorkPerNight(potDef, 0) == 12 && CraftEngine.WorkPerNight(potDef, 50) == 18
              && CraftEngine.WorkPerNight(potDef, 100) == 24,
              "公式：每晚工作量 ＝ ceil(12×(1+增幅%))：0→12、+50%→18、+100%→24");
        Check(CraftEngine.MaintenanceAfter(15, 20) == 12 && CraftEngine.MaintenanceAfter(15, 100) == 0
              && CraftEngine.EnergyCost(20) == 1 && CraftEngine.EnergyCost(100) == 0 && CraftEngine.EnergyCost(200) == 0,
              "公式：效率 20% 维护费 15→12；100% 维护费 0、能量少扣 1 件（最低 0）");
        var sRune = FreshCooking(); var potRune = PotOf(sRune);
        PutIn(sRune, potRune, 30041, "rune", out _); PutIn(sRune, potRune, 30042, "rune", out _); PutIn(sRune, potRune, 30043, "rune", out _);
        var msRune = CraftEngine.MachineOf(sRune, potRune);
        Check(CraftEngine.Efficiency(sRune, msRune) == 20 && CraftEngine.Sublimation(sRune, msRune) == 100
              && CraftEngine.Amplify(sRune, msRune) == 100,
              "符文：同机三枚（效率20／升华100／增幅100）数值累加，放进符文区才生效");

        // ---------- ③ 品质五键 ----------
        var sQ = FreshCooking(); var potQ = PotOf(sQ);
        CraftEngine.SetRecipe(sQ, potQ, 120001, out _);
        AddLiq(sQ, potQ, 30027, 4, out _);
        PutIn(sQ, potQ, 30021, "input", out _); PutIn(sQ, potQ, 30025, "input", out _); PutIn(sQ, potQ, 30029, "input", out _);
        var msQ = CraftEngine.MachineOf(sQ, potQ);
        int qBase = CraftEngine.QualityLevelFor(sQ, msQ, Tables.Cook(120001), 2, false, 0);
        Check(qBase == 2, "品质：只照配方投料＋火候达标准 2 档 → 2 档（07 数值第 5 条）");
        foreach (var it in CraftEngine.ItemsIn(sQ, potQ.Id, "input")) if (it.Def.Id != 30029) it.Quality = 2;
        foreach (var kv in msQ.LiquidQuality) for (var i = 0; i < kv.Value.Count; i++) kv.Value[i] = 2;
        int q3 = CraftEngine.QualityLevelFor(sQ, msQ, Tables.Cook(120001), 2, false, 0);
        Check(q3 == 3, "品质：最低品质≥2 且火候达标准 2 档 → 3 档");
        foreach (var it in CraftEngine.ItemsIn(sQ, potQ.Id, "input")) if (it.Def.Id != 30029) it.Quality = 3;
        foreach (var kv in msQ.LiquidQuality) for (var i = 0; i < kv.Value.Count; i++) kv.Value[i] = 3;
        int q4 = CraftEngine.QualityLevelFor(sQ, msQ, Tables.Cook(120001), 2, true, 0);
        Check(q4 == 4, "品质：魔火＋火候达标准＋最低品质≥3 → 4 档");
        int qSub = CraftEngine.QualityLevelFor(sQ, msQ, Tables.Cook(120001), 2, false, 100);
        Check(qSub == 4, "品质：升华每满 100 在条件判定后 +1 档（3→4）");
        int qCap = CraftEngine.QualityLevelFor(sQ, msQ, Tables.Cook(120001), 2, true, 500);
        Check(qCap == 4, "品质：升华加档封顶 4 档");

        // input_magic 按种类、调味不计；portion 按(食材份＋液体份)/配方总份向下取整
        var sMagic = FreshCooking(); var potMagic = PotOf(sMagic);
        CraftEngine.SetRecipe(sMagic, potMagic, 120017, out _);
        AddLiq(sMagic, potMagic, 30124, 2, out _); AddLiq(sMagic, potMagic, 30028, 1, out _);
        PutIn(sMagic, potMagic, 30112, "input", out _); PutIn(sMagic, potMagic, 30122, "input", out _);
        PutIn(sMagic, potMagic, 30114, "input", out _); PutIn(sMagic, potMagic, 30030, "input", out _);
        var qiMagic = CraftEngine.ComputeQualityInputs(sMagic, CraftEngine.MachineOf(sMagic, potMagic), Tables.Cook(120017), 4, true);
        Check(qiMagic.InputMagic == 3 && qiMagic.InputQuality == 1,
              "品质：input_magic 按魔物素材种类计（全席 3 种）；调味月光盐不计入 input_quality");
        foreach (var it in CraftEngine.ItemsIn(sMagic, potMagic.Id, "input")) if (it.Def.Id != 30030) it.Quality = 3;
        foreach (var kv in CraftEngine.MachineOf(sMagic, potMagic).LiquidQuality) for (var i = 0; i < kv.Value.Count; i++) kv.Value[i] = 3;
        int qMagic = CraftEngine.QualityLevelFor(sMagic, CraftEngine.MachineOf(sMagic, potMagic), Tables.Cook(120017), 4, true, 0);
        Check(qMagic == 4, "品质：魔火＋魔焰 4＋全席三类魔物素材＋最低品质 3 → 4 档");
        var sPortion = FreshCooking(); var potPortion = PotOf(sPortion);
        CraftEngine.SetRecipe(sPortion, potPortion, 120006, out _);
        AddLiq(sPortion, potPortion, 30027, 2, out _);
        PutIn(sPortion, potPortion, 30024, "input", out _); PutIn(sPortion, potPortion, 30025, "input", out _);
        var msPort = CraftEngine.MachineOf(sPortion, potPortion);
        int p1 = CraftEngine.ComputeQualityInputs(sPortion, msPort, Tables.Cook(120006), 3, false).Portion;
        AddInv(sPortion, 30024, 1); AddInv(sPortion, 30025, 1); AddLiq(sPortion, potPortion, 30027, 2, out _);
        PutIn(sPortion, potPortion, 30024, "input", out _); PutIn(sPortion, potPortion, 30025, "input", out _);
        int p2 = CraftEngine.ComputeQualityInputs(sPortion, msPort, Tables.Cook(120006), 3, false).Portion;
        Check(p1 == 1 && p2 == 2, $"品质：portion 只计食材＋液体份数（配方份数→{p1}，加量后→{p2}；调味不计）");

        // ---------- ④ 七道校验 ----------
        var sV = FreshCooking(); sV.SetCraftLevel(CraftEngine.CookCraftId, 1); var potV = PotOf(sV);
        var msV = CraftEngine.MachineOf(sV, potV);
        var v0 = CraftEngine.Validate(sV, potV);
        Check(v0.Step == 2 && v0.Message == "先选一个配方", "七道校验 2：未选配方 →「先选一个配方」");
        sV.ReadRecipes.Remove(120001);
        msV.SelectedRecipeId = 120001;      // 未读
        var vUnread = CraftEngine.Validate(sV, potV);
        Check(vUnread.Step == 2 && vUnread.Message == "先看配方书", "七道校验 2：已选未读 →「先看配方书」");
        sV.ReadRecipes.Add(120001);
        msV.SelectedRecipeId = 120007; sV.ReadRecipes.Add(120007);
        var vLv = CraftEngine.Validate(sV, potV);
        Check(vLv.Step == 3 && vLv.Message == "等级还不够，做不了这件", "七道校验 3：配方 2 级、熟练度 1 级 →「等级还不够，做不了这件」");
        sV.SetCraftLevel(CraftEngine.CookCraftId, 4);
        CraftEngine.SetRecipe(sV, potV, 120001, out _);
        var vNoEnergy = CraftEngine.Validate(sV, potV);
        Check(vNoEnergy.Step == 4 && vNoEnergy.Message == "缺能量", "七道校验 4：无火源 →「缺能量」");
        var wrongEnergy = InvOf(sV, 30009) ?? sV.Place(Zone.Floor, 0, 0, 30009);
        wrongEnergy.Zone = Zone.Machine; wrongEnergy.MachineId = potV.Id; wrongEnergy.MachineArea = "energy";
        wrongEnergy.Col = 0; wrongEnergy.Row = 0;
        var vBadEnergy = CraftEngine.Validate(sV, potV);
        Check(vBadEnergy.Step == 4 && vBadEnergy.Message == "这件能量不合这台机器", "七道校验 4：魔锅只吃 fire；魔法物品不合 →「这件能量不合这台机器」");
        // 把错误的能量拖回并换凡火
        foreach (var it in CraftEngine.ItemsIn(sV, potV.Id, "energy")) { it.Zone = Zone.Floor; it.MachineId = 0; it.MachineArea = ""; }
        PutIn(sV, potV, 30038, "energy", out _);
        var vMat = CraftEngine.Validate(sV, potV);
        Check(vMat.Step == 5 && vMat.Message == "还缺 2 件", "七道校验 5：输入区缺料 →「还缺 2 件」");
        PutIn(sV, potV, 30021, "input", out _); PutIn(sV, potV, 30025, "input", out _);
        var vSea = CraftEngine.Validate(sV, potV);
        Check(vSea.Step == 5 && vSea.Message == "调味没投齐 · 还缺 1 种", "七道校验 5：缺调味 →「调味没投齐 · 还缺 1 种」");
        PutIn(sV, potV, 30029, "input", out _);
        var vLiq = CraftEngine.Validate(sV, potV);
        Check(vLiq.Step == 5 && vLiq.Message == "锅底液体不够", "七道校验 5：锅底液体不足 →「锅底液体不够」");
        AddLiq(sV, potV, 30027, 4, out _);
        // 输出区占用
        var outBlock = sV.Place(Zone.Machine, 0, 0, 30201);
        outBlock.MachineId = potV.Id; outBlock.MachineArea = "output";
        var vOut = CraftEngine.Validate(sV, potV);
        Check(vOut.Step == 6 && vOut.Message == "先取走上一件", "七道校验 6：输出区有未取产物 →「先取走上一件」");
        sV.Items.Remove(outBlock);
        int cntBeforeOk = sV.Items.Count; int cashBeforeOk = sV.Cash;
        var vOk = CraftEngine.Validate(sV, potV);
        Check(vOk.Ok && vOk.Step == 0, "七道校验：七项全过 → 可执行");
        Check(sV.Cash == cashBeforeOk && sV.Items.Count == cntBeforeOk,
              "七道校验：校验本身不扣任何物品与钱（能量/材料/液体仍在）");

        // 维护费第 7 道（处理法）
        var sM = FreshCooking(); sM.Cash = 0; var potM = PotOf(sM);
        CraftEngine.SetRecipe(sM, potM, 120101, out _);
        AddLiq(sM, potM, 30027, 2, out _);
        PutIn(sM, potM, 30101, "input", out _); PutIn(sM, potM, 30033, "input", out _); PutIn(sM, potM, 30038, "energy", out _);
        var vMaint = CraftEngine.Validate(sM, potM);
        Check(vMaint.Step == 7 && vMaint.Message == "今晚付不起这份维护费", "七道校验 7：处理法 work_need>0 且现金不足 →「今晚付不起这份维护费」");
        int itemsBefore = sM.Items.Count;
        var failed = CraftEngine.Execute(sM, potM);
        Check(!failed.Ok && sM.Items.Count == itemsBefore && sM.Cash == 0, "执行失败不扣任何东西（现金 0 时维护费不过，物品数不变）");

        // ---------- ⑤ 食材处理流程（11 步）＋ 过夜 / 取消 / 输出占用 / 维护费 ----------
        var sP = FreshCooking(); var potP = PotOf(sP);
        int waterBefore = 0; foreach (var it in sP.Items) if (it.Zone != Zone.Machine && it.Def != null && it.Def.Id == 30027) waterBefore++;
        CraftEngine.SetRecipe(sP, potP, 120101, out var selMsg);
        var msP = CraftEngine.MachineOf(sP, potP);
        Check(msP.SelectedRecipeId == 120101 && msP.Heat == 3, "处理流程 3：选中镇魔处理法 → 火候自动落标准档 3");
        AddLiq(sP, potP, 30027, 2, out _);
        int waterAfter = 0; foreach (var it in sP.Items) if (it.Zone != Zone.Machine && it.Def != null && it.Def.Id == 30027) waterAfter++;
        Check(msP.LiquidMl[30027] == 20 && waterAfter == waterBefore - 2, "处理流程 4：每次液体按钮 +10 ml 并从持有物扣 1 份（净水 2 份 = 20 ml）");
        PutIn(sP, potP, 30101, "input", out _); PutIn(sP, potP, 30033, "input", out _);
        PutIn(sP, potP, 30038, "energy", out _);
        int cashP = sP.Cash; int beforeExp = sP.CraftExps.TryGetValue(CraftEngine.CookCraftId, out var e0) ? e0 : 0;
        var run1 = CraftEngine.Execute(sP, potP);
        Check(run1.Ok && msP.Job != null && msP.Job.Progress == 0 && msP.Job.WorkPerNight == 12 && msP.Job.Maintenance == 15,
              "处理流程 9：执行通过 → 扣火源与第一晚维护费、进入在制（0/12 点、每晚 12 点）");
        Check(sP.Cash == cashP - 15 && CraftEngine.EnergyItemOf(sP, potP.Id) == null && CraftEngine.ItemsIn(sP, potP.Id, "input").Count == 2
              && msP.LiquidMl[30027] == 20,
              "处理流程 9：锁定时输入区材料与锅底液体仍在（出品那刻才消耗）；火源已扣；维护费 −15");
        var vBusy = CraftEngine.Validate(sP, potP);
        Check(vBusy.Step == 1 && vBusy.Message == "这台还在用", "单锅同一时刻一件：在制中再校验 →「这台还在用」");
        int cashCancel = sP.Cash; int expCancel = sP.CraftExps.TryGetValue(CraftEngine.CookCraftId, out var e1) ? e1 : 0;
        CraftEngine.Cancel(sP, potP, out _);
        Check(msP.Job == null && CraftEngine.ItemsIn(sP, potP.Id, "input").Count == 2 && msP.LiquidMl[30027] == 20
              && sP.Cash == cashCancel && CraftEngine.EnergyItemOf(sP, potP.Id) == null
              && (sP.CraftExps.TryGetValue(CraftEngine.CookCraftId, out var e2) ? e2 : 0) == expCancel,
              "取消：固体材料留在输入区、锅底液体保留在锅内；能量/维护费不退；进度清零、不计熟练度");
        // 重新执行（第二件凡火）
        PutIn(sP, potP, 30038, "energy", out _);
        var run2 = CraftEngine.Execute(sP, potP);
        Check(run2.Ok, "取消后可马上重新执行（重新校验、重新扣能量与维护费）");
        string nightLog = CraftEngine.OnNight(sP);
        var outs = CraftEngine.ItemsIn(sP, potP.Id, "output");
        Check(msP.Job == null && outs.Count == 3 && outs[0].Def.Id == 30102 && outs[0].Quality == 3
              && CraftEngine.ItemsIn(sP, potP.Id, "input").Count == 0 && !msP.LiquidMl.ContainsKey(30027),
              "处理流程 10–11：过夜满 12 点当夜产出 3 件镇魔后食材；输入区材料与锅底液体在出品时消耗（凡火标准火候=3档）");
        AddInv(sP, 30101, 1); AddInv(sP, 30033, 1);
        PutIn(sP, potP, 30101, "input", out _); PutIn(sP, potP, 30033, "input", out _);
        AddLiq(sP, potP, 30027, 2, out _); PutIn(sP, potP, 30038, "energy", out _);
        var vOutBusy = CraftEngine.Validate(sP, potP);
        Check(vOutBusy.Step == 6 && vOutBusy.Message == "先取走上一件", "输出区占用：未取产物前不能开始下一件 →「先取走上一件」");
        // 魔火→对应辅料 4 档
        var sMF = FreshCooking(); var potMF = PotOf(sMF);
        CraftEngine.SetRecipe(sMF, potMF, 120101, out _);
        AddLiq(sMF, potMF, 30027, 2, out _); PutIn(sMF, potMF, 30101, "input", out _); PutIn(sMF, potMF, 30033, "input", out _);
        PutIn(sMF, potMF, 30039, "energy", out _);
        CraftEngine.Execute(sMF, potMF); CraftEngine.OnNight(sMF);
        var outsMF = CraftEngine.ItemsIn(sMF, potMF.Id, "output");
        Check(outsMF.Count == 3 && outsMF[0].Quality == 4, "镇魔品质：对应辅料＋魔火＋标准火候 → 4 档");
        // 24 点两晚 + 第二晚维护费 / 付不起停一晚
        var s2N = FreshCooking(); var pot2N = PotOf(s2N);
        CraftEngine.SetRecipe(s2N, pot2N, 120105, out _);
        AddLiq(s2N, pot2N, 30027, 2, out _); PutIn(s2N, pot2N, 30109, "input", out _); PutIn(s2N, pot2N, 30034, "input", out _);
        PutIn(s2N, pot2N, 30038, "energy", out _);
        int c0 = s2N.Cash;
        CraftEngine.Execute(s2N, pot2N);
        var ms2 = CraftEngine.MachineOf(s2N, pot2N);
        CraftEngine.OnNight(s2N);
        Check(ms2.Job != null && ms2.Job.Progress == 12 && CraftEngine.ItemsIn(s2N, pot2N.Id, "output").Count == 0,
              "过夜进度：24 点处理法第一夜 12/24，不满额不出品");
        s2N.Cash = 10;       // 第二晚付不起 15
        int cLow = s2N.Cash;
        CraftEngine.OnNight(s2N);
        Check(ms2.Job != null && ms2.Job.Progress == 12 && s2N.Cash == cLow,
              "维护费：付不起的那夜既不推进进度也不扣钱（停在 12/24）");
        s2N.Cash = 100;
        CraftEngine.OnNight(s2N);
        Check(ms2.Job == null && CraftEngine.ItemsIn(s2N, pot2N.Id, "output").Count == 3 && s2N.Cash == 85,
              "维护费：现金够了的下一夜自动接着走并扣第二晚 15 μ，满额当夜出品 3 件");
        // 增幅 +100%：2 晚缩成 1 晚
        var sAmp = FreshCooking(); var potAmp = PotOf(sAmp);
        PutIn(sAmp, potAmp, 30043, "rune", out _);
        CraftEngine.SetRecipe(sAmp, potAmp, 120105, out _);
        AddLiq(sAmp, potAmp, 30027, 2, out _); PutIn(sAmp, potAmp, 30109, "input", out _); PutIn(sAmp, potAmp, 30034, "input", out _);
        PutIn(sAmp, potAmp, 30038, "energy", out _);
        CraftEngine.Execute(sAmp, potAmp);
        var msAmp = CraftEngine.MachineOf(sAmp, potAmp);
        Check(msAmp.Job != null && msAmp.Job.WorkPerNight == 24, "增幅符文：+100% → 每晚工作量 12→24 点");
        CraftEngine.OnNight(sAmp);
        Check(msAmp.Job == null && CraftEngine.ItemsIn(sAmp, potAmp.Id, "output").Count == 3,
              "增幅：24 点的两晚处理缩为 1 晚（增幅提升每晚工作量，不改产出件数）");
        // 液体生料处理：红龙涎/兽骨高汤走锅底；液体产物直接留在锅里（不进输出区、不需容器）
        var sLiqOut = FreshCooking(); var potLO = PotOf(sLiqOut);
        AddInv(sLiqOut, 30125, 1);
        PutIn(sLiqOut, potLO, 30043, "rune", out _);
        CraftEngine.SetRecipe(sLiqOut, potLO, 120113, out _);
        AddLiq(sLiqOut, potLO, 30125, 2, out _);
        PutIn(sLiqOut, potLO, 30034, "input", out _);
        PutIn(sLiqOut, potLO, 30039, "energy", out _);
        var vNeedBox = CraftEngine.Validate(sLiqOut, potLO);
        Check(msLO_HeatCheck(sLiqOut, potLO), "液体生料处理：标准火候 2（焰髓），魔火可调");
        Check(vNeedBox.Ok && vNeedBox.Step == 0, "液体产物：不再要求容器（直接留在锅里）");
        var emptyBottle = InvOf(sLiqOut, 30014) ?? sLiqOut.Place(Zone.Floor, 0, 0, 30014);
        Check(!CraftEngine.PlaceInto(sLiqOut, potLO, emptyBottle, "container", 0, 0, out var boxWhy) && boxWhy.Length > 0,
              "机械窗：容器位已取消（空瓶放不进机械）");
        var rxLO = CraftEngine.Execute(sLiqOut, potLO); CraftEngine.OnNight(sLiqOut);
        var msLO = CraftEngine.MachineOf(sLiqOut, potLO);
        Check(rxLO.Ok && CraftEngine.ItemsIn(sLiqOut, potLO.Id, "output").Count == 0
              && msLO.LiquidMl.TryGetValue(30126, out var loMl) && loMl == 20 && msLO.Job == null,
              "液体生料处理：过夜后 2 份镇魔后高汤（20 ml）直接留在锅里，输出区为空");
        // 万能精华药水处理液体生料：只需 2 份生料＋精华药水，不另加水
        var sPotion2 = FreshCooking(); var potPotion2 = PotOf(sPotion2);
        CraftEngine.SetRecipe(sPotion2, potPotion2, 120212, out _);
        AddLiq(sPotion2, potPotion2, 30123, 2, out _);
        PutIn(sPotion2, potPotion2, 30037, "input", out _);
        PutIn(sPotion2, potPotion2, 30039, "energy", out _);
        Check(CraftEngine.Validate(sPotion2, potPotion2).Ok, "万能精华药水·液体生料：2 份红龙涎＋精华药水，不另加水，校验通过");

        // 液体物品可一次注入多瓶：按 10 ml 累计扣量，逐瓶保留品质
        var sPartial = FreshCooking(); var potPartial = PotOf(sPartial);
        sPartial.Items.RemoveAll(it => it.Zone != Zone.Machine && it.Def != null && it.Def.Id == 30027);
        CraftEngine.SetRecipe(sPartial, potPartial, 120001, out _);
        var liqPartialA = sPartial.Place(Zone.Floor, 0, 0, 30027); liqPartialA.Quality = 3;
        var liqPartialB = sPartial.Place(Zone.Floor, 0, 0, 30027); liqPartialB.Quality = 2;
        var partialOk = CraftEngine.AddLiquidAmount(sPartial, potPartial, 30027, 20, out var partialWhy);
        var remainingMl = CraftEngine.FindLiquidSource(sPartial, potPartial, 30027)?.Def.LiquidMl ?? 0;
        var partialMs = CraftEngine.MachineOf(sPartial, potPartial);
        Check(partialOk && partialWhy.Length == 0 && remainingMl == 0
              && partialMs.LiquidMl.TryGetValue(30027, out var partialPotMl) && partialPotMl == 20
              && partialMs.LiquidQuality[30027].Count == 2 && partialMs.LiquidQuality[30027][0] == 3
              && partialMs.LiquidQuality[30027][1] == 2,
              "液体投锅：一次加入 20 ml 会合并两瓶净水，锅得 20 ml 且逐份继承品质");
        var liqPartialC = sPartial.Place(Zone.Floor, 0, 0, 30027);
        Check(!CraftEngine.AddLiquidAmount(sPartial, potPartial, 30027, 20, out var tooMuchWhy)
              && tooMuchWhy == "液体不够" && CraftEngine.LiquidStockMl(sPartial, potPartial, 30027) == 10,
              "液体投锅：可用量不足时不扣库存、不改锅底");

        // ---------- ⑥ 烹饪制作流程（8 步）＋ 立即出菜 / 换配方 / 配方外液体 ----------
        var sD = FreshCooking(); var potD = PotOf(sD);
        CraftEngine.SetRecipe(sD, potD, 120001, out _);
        var msD = CraftEngine.MachineOf(sD, potD);
        AddLiq(sD, potD, 30027, 4, out _);
        PutIn(sD, potD, 30021, "input", out _); PutIn(sD, potD, 30025, "input", out _); PutIn(sD, potD, 30029, "input", out _);
        PutIn(sD, potD, 30038, "energy", out _);
        int cashD = sD.Cash; int expD0 = sD.CraftExps.TryGetValue(CraftEngine.CookCraftId, out var ed0) ? ed0 : 0;
        Check(msD.Heat == 2, "烹饪流程 3：选中家常菜 → 火候自动为标准档 2；状态「立即出菜」");
        var execD = CraftEngine.Execute(sD, potD);
        var outD = CraftEngine.ItemsIn(sD, potD.Id, "output");
        Check(execD.Ok && execD.Message == "立即出菜" && msD.Job == null && sD.Cash == cashD
              && outD.Count == 1 && outD[0].Def.Id == 30201 && outD[0].Quality == 2
              && CraftEngine.ItemsIn(sD, potD.Id, "input").Count == 0 && !msD.LiquidMl.ContainsKey(30027)
              && CraftEngine.EnergyItemOf(sD, potD.Id) == null,
              "烹饪流程 7–8：正式菜当场出菜（不进入在制、不收维护费）；扣火源、消耗材料与锅底液体；产物 1 件进输出区");
        int expD1 = sD.CraftExps.TryGetValue(CraftEngine.CookCraftId, out var ed1) ? ed1 : 0;
        Check(expD1 == expD0 + 1, "成长：一次正式菜成功出品 → 该玩法熟练度 +1 次（处理法不计）");
        // 换配方不清空 / 错料弹回
        var sSw = FreshCooking(); var potSw = PotOf(sSw);
        CraftEngine.SetRecipe(sSw, potSw, 120001, out _);
        AddLiq(sSw, potSw, 30027, 2, out _);
        PutIn(sSw, potSw, 30021, "input", out _); PutIn(sSw, potSw, 30025, "input", out _);
        var msSw = CraftEngine.MachineOf(sSw, potSw);
        int inBefore = CraftEngine.ItemsIn(sSw, potSw.Id, "input").Count; int mlBefore = msSw.LiquidMl[30027];
        CraftEngine.SetRecipe(sSw, potSw, 120002, out _);
        Check(msSw.SelectedRecipeId == 120002 && CraftEngine.ItemsIn(sSw, potSw.Id, "input").Count == inBefore
              && msSw.LiquidMl[30027] == mlBefore,
              "换配方不消耗、不自动清空：输入区与锅底液体原样保留，火候重新落新配方标准档");
        var rawReason = CraftEngine.AllowedSolidReason(sSw, msSw, Tables.Cook(120002), InvOf(sSw, 30101) ?? sSw.Place(Zone.Floor, 0, 0, 30101));
        var wrongReason = CraftEngine.AllowedSolidReason(sSw, msSw, Tables.Cook(120002), sSw.Place(Zone.Floor, 0, 0, 30021));
        Check(rawReason == "需先完成处理" && wrongReason == "不是这道配方的料",
              "投料限制：未处理的魔物生料 →「需先完成处理」；非配方材料 →「不是这道配方的料」");
        PutIn(sSw, potSw, 30029, "input", out _);
        var dupSea = sSw.Place(Zone.Floor, 0, 0, 30029);
        Check(CraftEngine.AllowedSolidReason(sSw, msSw, Tables.Cook(120002), dupSea) == "调味一种一件",
              "调味：同种第二件弹回 →「调味一种一件」");
        // 配方外液体不参与判定、不消耗、保留在锅内
        var sOutL = FreshCooking(); var potOL = PotOf(sOutL);
        CraftEngine.SetRecipe(sOutL, potOL, 120001, out _);
        var msOL = CraftEngine.MachineOf(sOutL, potOL);
        msOL.LiquidMl[30028] = 10; msOL.LiquidQuality[30028] = new List<int> { 1 };
        AddLiq(sOutL, potOL, 30027, 4, out _);
        PutIn(sOutL, potOL, 30021, "input", out _); PutIn(sOutL, potOL, 30025, "input", out _); PutIn(sOutL, potOL, 30029, "input", out _);
        PutIn(sOutL, potOL, 30038, "energy", out _);
        var outLRes = CraftEngine.Execute(sOutL, potOL);
        Check(outLRes.Ok && msOL.LiquidMl.ContainsKey(30028) && msOL.LiquidMl[30028] == 10 && !msOL.LiquidMl.ContainsKey(30027),
              "配方外液体：不参与判定、不消耗、留在锅内；配方内液体（净水 4 份）当场消耗");
        // 火候 / 凡火 vs 魔火
        var sH = FreshCooking(); var potH = PotOf(sH);
        PutIn(sH, potH, 30038, "energy", out _);
        CraftEngine.SetRecipe(sH, potH, 120016, out var hMsg1);
        var msH = CraftEngine.MachineOf(sH, potH);
        Check(msH.Heat == 3 && hMsg1 == "凡火到不了魔焰", "火候：标准 4 的菜用凡火 → 自动落 3 档并提示「凡火到不了魔焰」");
        CraftEngine.AdjustHeat(sH, potH, +1, out var hMsg2);
        Check(msH.Heat == 3 && hMsg2 == "凡火到不了魔焰", "火候：凡火上限 3，【火＋】在 3 档不再上 4");
        foreach (var it in CraftEngine.ItemsIn(sH, potH.Id, "energy")) { it.Zone = Zone.Floor; it.MachineId = 0; it.MachineArea = ""; }
        PutIn(sH, potH, 30039, "energy", out _);
        CraftEngine.SetRecipe(sH, potH, 120016, out var hMsg3);
        Check(msH.Heat == 4 && hMsg3 == "", "火候：换魔火后可选 4 档「魔焰」；标准 4 的菜自动落 4 档");
        CraftEngine.AdjustHeat(sH, potH, -1, out _);
        Check(msH.Heat == 3, "火候：每次【火−】／【火＋】调整 1 档（4→3）");

        // ---------- ⑥b 首道菜与 1–4 级各至少一条端到端跑通（选第一条正式菜，按表投料） ----------
        for (var lv = 1; lv <= 4; lv++)
        {
            Cook pick = null;
            foreach (var r in Tables.Cooks)
            {
                if (CraftEngine.IsProcessing(r)) continue;
                var od = Tables.Item(r.OutputItemId);
                if (od != null && od.Level == lv) { pick = r; break; }
            }
            Check(pick != null, "内容覆盖：等级 " + lv + " 至少有一道正式菜配置");
            if (pick == null) continue;
            var sx = FreshCooking();
            sx.SetCraftLevel(CraftEngine.CookCraftId, lv);
            var potx = PotOf(sx);
            var selOk = CraftEngine.SetRecipe(sx, potx, pick.Id, out var selWhy);
            foreach (var inp in CraftEngine.Stacks(pick))
            {
                var d = Tables.Item(inp.ItemId);
                if (d == null) continue;
                if (CraftEngine.IsLiquid(d))
                {
                    int have = 0; foreach (var it in sx.Items) if (it.Zone != Zone.Machine && it.Def != null && it.Def.Id == inp.ItemId) have++;
                    if (have < inp.Count + 1) AddInv(sx, inp.ItemId, inp.Count + 1 - have);
                    AddLiq(sx, potx, inp.ItemId, inp.Count, out var lw);
                }
                else
                {
                    for (var k = 0; k < inp.Count; k++) PutIn(sx, potx, inp.ItemId, "input", out _);
                }
            }
            if (pick.SeasoningIds != null)
                foreach (var sid in pick.SeasoningIds) PutIn(sx, potx, sid, "input", out _);
            // 标准火候 4 的菜用魔火；其余用凡火
            PutIn(sx, potx, pick.HeatLevel >= 4 ? 30039 : 30038, "energy", out _);
            var rx = CraftEngine.Execute(sx, potx);
            var ox = CraftEngine.ItemsIn(sx, potx.Id, "output");
            Check(selOk && rx.Ok && rx.Message == "立即出菜" && ox.Count == pick.OutputCount && ox[0].Def.Id == pick.OutputItemId,
                  "等级 " + lv + " 端到端：「" + pick.Name + "」立即出菜 ×" + pick.OutputCount + "（当场出、无在制）");
        }

        // ---------- ⑦ 界面：机械窗 + 配方书（主场景上验一次） ----------
        mainSt.FillGmCookKit(out _, out _);
        scr.Refresh();
        var mainPot = PotOf(mainSt);
        if (mainPot != null)
        {
            scr.ResetMachineWindowPos();
            mainSt.SetCraftLevel(CraftEngine.CookCraftId, 4);
            foreach (var r in Tables.Cooks) if (r.UnlockItemId > 0) mainSt.ReadRecipes.Add(r.Id);
            scr.Refresh();
            scr.UsePrimary(mainPot);
            Check(scr.MachineWindowOpen && scr.HasButton("m-exec") && scr.MachineStatusNow == "先选一个配方",
                  "界面：双击魔锅打开机械功能弹窗（五区＋右侧执行按钮；未选配方状态「先选一个配方」）");
            var msz = scr.MachineWindowSize;
            Check(Math.Abs(msz.x - 1360f) < 0.5f && Math.Abs(msz.y - 410f) < 0.5f,
                  $"界面：机械窗高度减半（{msz.x}×{msz.y}），功能区横向一排（输入→符文→容器→配方→输出→火候→执行）");
            Check(scr.HasButton("m-recipe-open") && scr.HasButton("m-container") && scr.HasButton("m-empty-pot")
                  && !scr.HasButton("m-recipe-120001"),
                  "界面：配方只留一个按钮；锅位不带格子（只画锅的文字图标）；倒空在右下角");
            Check(scr.MachineTestTip(mainPot).Contains("液体容量：600 ml")
                  && scr.MachinePotItemAt(scr.MachinePotScreenPoint) == mainPot,
                  "界面：悬停锅位的「锅」→ 锅详情含「液体容量：600 ml」");
            Check(scr.MachineEnergyScreenPoint.x > scr.MachinePotScreenPoint.x,
                  "界面：能量槽放在锅的右侧");
            scr.MachineTestSelect(mainPot, 120001, out _);
            scr.Refresh();
            Check(scr.MachineWindowOpen && scr.MachineStatusNow == "立即出菜" && scr.MachinePotLineNow.Contains("锅底")
                  && scr.MachineHeatLineNow.Contains("标准 2"),
                  "界面：选中家常菜后状态「立即出菜」，锅底液体行与火候行显示（07 界面字样）");
            Check(scr.RecipeQualityText(Tables.Cook(120006)).Contains("使用魔火")
                  && scr.RecipeQualityText(Tables.Cook(120006)).Contains("火候至少3档")
                  && !scr.RecipeQualityText(Tables.Cook(120006)).Contains("magic=1"),
                  "界面：菜谱品质条件转成中文，不显示英文 cond_key");
            var liquidForUi = InvOf(mainSt, 30027);
            if (liquidForUi == null) liquidForUi = mainSt.PlaceFree(Zone.Floor, 30027);
            var liqZoneBefore = liquidForUi.Zone;
            Check(scr.TryHandleMachinePotClick(scr.MachinePotScreenPoint) && !scr.LiquidDialogOpen,
                  "界面：点锅图标不再弹「设置用量」提示、也不开窗");
            // 把液体拖到锅图标 → 弹用量窗
            scr.BeginDrag(liquidForUi);
            scr.DropAt(scr.MachinePotScreenPoint);
            Check(scr.LiquidDialogOpen
                  && scr.HasButton("liquid-minus") && scr.HasButton("liquid-plus") && scr.HasButton("liquid-confirm")
                  && scr.LiquidDialogAmountMl == 10 && liquidForUi.Zone == liqZoneBefore,
                  "界面：把净水拖到锅图标 → 弹出用量窗口（默认 10 ml，物品还没被扣）");
            Check(scr.PressButton("liquid-plus") && scr.LiquidDialogAmountMl == 20, "界面：液体用量窗 +10 ml → 20 ml");
            Check(scr.PressButton("liquid-minus") && scr.LiquidDialogAmountMl == 10, "界面：液体用量窗 −10 ml → 10 ml");
            scr.TryHandleLiquidDialogClick(scr.MachinePotScreenPoint);
            Check(!scr.LiquidDialogOpen, "界面：点用量窗外关闭液体用量窗");
            scr.BeginDrag(liquidForUi);
            scr.DropAt(scr.MachinePotScreenPoint);
            Check(scr.LiquidDialogOpen, "界面：再拖净水到锅图标 → 重新弹出用量窗");
            scr.PressButton("liquid-plus");
            Check(scr.PressButton("liquid-confirm") && !scr.LiquidDialogOpen && scr.MachinePotLineNow.Contains("净水"),
                  "界面：用量窗确定 → 20 ml 净水加入锅底");
            CraftEngine.EmptyPot(CraftEngine.MachineOf(mainSt, mainPot));
            scr.Refresh();
            // 双击／右键食材：直接放进输入区（像容器一样，不用精确拖到格子上）
            var ingForUi = InvOf(mainSt, 30021) ?? mainSt.PlaceFree(Zone.Floor, 30021);
            if (ingForUi != null && ingForUi.Zone != Zone.Machine)
            {
                scr.UsePrimary(ingForUi);
                Check(ingForUi.Zone == Zone.Machine && ingForUi.MachineArea == "input",
                      "界面：双击食材 → 自动放进输入区");
            }
            var ingMenu = InvOf(mainSt, 30025) ?? mainSt.PlaceFree(Zone.Floor, 30025);
            if (ingMenu != null && ingMenu.Zone != Zone.Machine)
            {
                scr.ShowItemMenu(ingMenu, new Vector2(600f, 500f));
                Check(scr.MenuTexts.Contains("放入输入区"), "界面：机械窗开着时右键食材菜单有「放入输入区」");
                scr.ClickMenuItem(0);
                Check(ingMenu.Zone == Zone.Machine && ingMenu.MachineArea == "input",
                      "界面：右键「放入输入区」→ 食材进输入区");
            }
            // 火源槽：明确的 1×2 两格，拖凡火进去能放下
            var fireForUi = InvOf(mainSt, 30038);
            if (fireForUi == null) fireForUi = mainSt.PlaceFree(Zone.Floor, 30038);
            if (fireForUi != null)
            {
                Check(scr.EnergyGridCells == 2, $"界面：火源槽画出 1×2＝2 个格子（现在 {scr.EnergyGridCells} 格）");
                scr.BeginDrag(fireForUi);
                scr.DropAt(scr.MachineEnergyScreenPoint);
                Check(fireForUi.Zone == Zone.Machine && fireForUi.MachineArea == "energy",
                      "界面：把凡火拖进火源槽 → 放进能量槽");
                scr.BeginDrag(fireForUi);
                scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
            }
            // Ctrl 最近窗口栈（2026-12-20 本人定）：默认主↔柜台；开容器后主↔容器；再开机器后容器↔机器
            var gmBoxForCtrl = InvOf(mainSt, DemoState.GmStoreItemId);
            if (gmBoxForCtrl != null)
            {
                if (!scr.MachineWindowOpen) scr.UsePrimary(mainPot); // 后续配方测试需要机械窗开着，这里不关
                scr.OpenContainer(gmBoxForCtrl);                     // 储藏区后打开 → 在栈顶
                Check(scr.CtrlStackText.StartsWith("container:" + gmBoxForCtrl.Id + ">machine:" + mainPot.Id + ">floor>counter"),
                      $"Ctrl 窗口栈：最近打开的在最前（{scr.CtrlStackText}）");
                var ctrlItem = mainSt.PlaceFree(Zone.Floor, 30021);
                Check(ctrlItem != null && scr.CtrlMove(ctrlItem) && ctrlItem.Zone == Zone.Bag && ctrlItem.Parent == gmBoxForCtrl.Id,
                      $"Ctrl（主物品栏 → 最近储藏区）：→ {ctrlItem.Zone}/{ctrlItem.Parent}");
                Check(scr.CtrlMove(ctrlItem) && ctrlItem.Zone == Zone.Machine && ctrlItem.MachineArea == "input",
                      $"Ctrl（储藏区 → 最近机械窗输入区）：→ {ctrlItem.Zone}/{ctrlItem.MachineArea}");
                Check(scr.CtrlMove(ctrlItem) && ctrlItem.Zone == Zone.Bag && ctrlItem.Parent == gmBoxForCtrl.Id,
                      $"Ctrl（机械窗 → 回最近储藏区）：→ {ctrlItem.Zone}/{ctrlItem.Parent}");
                var ctrlSword = InvOf(mainSt, 30008);
                if (ctrlSword != null && ctrlSword != ctrlItem)
                {
                    if (ctrlSword.Zone != Zone.Floor) { scr.CtrlMove(ctrlSword); }
                    Check(scr.CtrlMove(ctrlSword) && ctrlSword.Zone == Zone.Bag && ctrlSword.Parent == gmBoxForCtrl.Id,
                          "Ctrl（剑 从主物品栏 → 最近储藏区）");
                    Check(scr.CtrlMove(ctrlSword) && ctrlSword.Zone == Zone.Floor,
                          $"Ctrl：机械窗收不了剑 → 跳过机械窗、落到下一个候选主物品栏（{ctrlSword.Zone}）");
                }
                // 点击窗口置顶 → 算最近使用、移到栈顶
                Check(scr.RaiseOverlayAt(scr.OverlayCanvasToScreen(scr.MachineTitleCanvasPoint))
                      && scr.CtrlStackText.StartsWith("machine:" + mainPot.Id + ">container:" + gmBoxForCtrl.Id + ">"),
                      $"Ctrl 窗口栈：点机械窗置顶后它排最前（{scr.CtrlStackText}）");
                Check(scr.RaiseOverlayAt(scr.WindowPointScreen(gmBoxForCtrl, 100f, 560f))
                      && scr.CtrlStackText.StartsWith("container:" + gmBoxForCtrl.Id + ">"),
                      $"Ctrl 窗口栈：点储藏区置顶后它排最前（{scr.CtrlStackText}）");
                // 关掉就移除
                scr.CloseContainer(gmBoxForCtrl);
                Check(!scr.CtrlStackText.Contains("container:"), $"Ctrl 窗口栈：关掉储藏区就移除（{scr.CtrlStackText}）");
                // 交易柜台玩家的货保持固定回主物品栏（不跟栈走）
                var counterItem = mainSt.Place(Zone.Counter, 3, 3, 30006);
                if (counterItem != null) counterItem.Origin = Zone.Floor;    // 正常从主物品栏摆上台面的玩家货
                Check(counterItem != null && scr.CtrlMove(counterItem) && counterItem.Zone == Zone.Floor,
                      $"Ctrl：台面玩家的货保持固定回主物品栏（{counterItem.Zone}）");
                scr.CloseMachineForTest();
                Check(!scr.CtrlStackText.Contains("machine:"), $"Ctrl 窗口栈：关掉机械窗就移除（{scr.CtrlStackText}）");
                scr.UsePrimary(mainPot);                             // 重新打开，给后面的配方列表用例用
                scr.CloseAllContainer();
            }
            var tip = scr.MachineTestTip(InvOf(mainSt, 30101) ?? mainSt.Place(Zone.Floor, 0, 0, 30101));
            Check(tip.Contains("魔性：炽性（配霜晶）") && tip.Contains("品质："),
                  "界面：悬停生料详情卡显示「魔性：炽性（配霜晶）」与品质档");

            // 配方按钮 → 容器式配方列表（只列已解锁；每项 2×2 格；可翻页）
            Check(!scr.RecipePickerOpen && !scr.PressButton("rp-card-120001"),
                  "界面：配方列表默认不显示（要点【配方】按钮才展开）");
            var unlockedN = 0;
            foreach (var r in Tables.Cooks) if (CraftEngine.IsVisible(mainSt, r) && CraftEngine.IsRead(mainSt, r)) unlockedN++;
            var pickBox = InvOf(mainSt, DemoState.GmStoreItemId);
            if (pickBox != null) scr.OpenContainer(pickBox);       // 背后的储藏区窗口开着
            Check(scr.PressButton("m-recipe-open") && scr.RecipePickerOpen,
                  "界面：点【配方】按钮打开已解锁配方列表");
            if (pickBox != null)
            {
                var pickPt = scr.RecipePickerCenterScreen();
                var stackBeforePick = scr.CtrlStackText;
                Check(scr.RecipePickerAboveWindow(pickBox), "配方选择弹窗：打开后在背后的储藏区窗口上面");
                Check(scr.PopupUnder(pickPt) && !scr.RaiseOverlayAt(pickPt)
                      && scr.RecipePickerAboveWindow(pickBox) && scr.CtrlStackText == stackBeforePick,
                      "配方选择弹窗：点弹窗内不会把背后的储藏区提上来（不穿透）");
                Check(scr.ItemAt(pickPt) == null, "配方选择弹窗：弹窗区域不命中背后物品");
                scr.CloseContainer(pickBox);
                scr.Refresh();
            }
            Check(scr.RecipePickerTotal == unlockedN && scr.RecipePickerCardCount == Math.Min(24, unlockedN)
                  && scr.RecipePickerPageCount == Math.Max(1, (unlockedN + 23) / 24),
                  $"界面：配方列表只列已解锁（共 {scr.RecipePickerTotal} 条；每页 24 个 2×2 格）");
            var firstPageIds = new List<int>(scr.RecipePickerCardIds);
            Check(scr.PressButton("rp-next") && scr.RecipePickerPage == 1 && scr.RecipePickerCardIds.Count > 0
                  && scr.RecipePickerCardIds[0] != firstPageIds[0], "界面：配方列表可翻页");
            mainSt.ReadRecipes.Remove(120101);
            scr.Refresh();
            Check(scr.RecipePickerTotal == unlockedN - 1, "界面：未解锁（未读）的配方不进配方列表");
            mainSt.ReadRecipes.Add(120101);
            scr.Refresh();
            var pickId = scr.RecipePickerCardIds[0];
            Check(scr.PressButton("rp-card-" + pickId) && !scr.RecipePickerOpen
                  && CraftEngine.MachineOf(mainSt, mainPot).SelectedRecipeId == pickId,
                  "界面：点一个 2×2 配方格即选中并关闭列表");

            // 窗口拖动 ＋ 位置记忆
            var mp0 = scr.MachineWindowPos;
            Check(scr.StartMachineWindowDragAtCanvas(scr.MachineTitleCanvasPoint), "界面：按住机械窗标题栏可拖动");
            scr.DragMachineWindowBy(new Vector2(40f, 30f));
            scr.EndMachineWindowDrag();
            var mp1 = scr.MachineWindowPos;
            Check(Math.Abs(mp1.x - (mp0.x + 40f)) < 0.01f && Math.Abs(mp1.y - (mp0.y + 30f)) < 0.01f,
                  $"界面：机械窗拖动生效（{mp0} → {mp1}）");
            // 真实鼠标拖动方向（屏幕 y 向上）：鼠标向下 → 窗口向下（别一次跳到顶上）
            scr.StartMachineWindowDragAtCanvas(scr.MachineTitleCanvasPoint);
            var beforeScreenDrag = scr.MachineWindowPos;
            scr.DragMachineWindowTo(Vector2.zero, new Vector2(0f, -30f));
            scr.EndMachineWindowDrag();
            mp1 = scr.MachineWindowPos;
            Check(mp1.y > beforeScreenDrag.y,
                  $"界面：鼠标向下拖 → 窗口向下（{beforeScreenDrag.y} → {mp1.y}），不会跳到顶上");
            // 窗口内空白处也能拖；按在按钮上不抢按钮的点击
            Check(scr.StartMachineWindowDragAtCanvas(scr.MachineWindowPos + new Vector2(700f, 390f)),
                  "界面：窗口内空白处按住也能拖动");
            scr.EndMachineWindowDrag();
            Check(!scr.StartMachineWindowDragAtCanvas(scr.MachineWindowPos + new Vector2(638f + 68f, 102f + 87f)),
                  "界面：按在按钮上不进入拖窗（按钮照常可点）");
            Check(Math.Abs(PlayerPrefs.GetFloat("machine_win_x", -1f) - mp1.x) < 0.01f
                  && Math.Abs(PlayerPrefs.GetFloat("machine_win_y", -1f) - mp1.y) < 0.01f,
                  "界面：机械窗上次位置写入偏好（重开沿用）");
            scr.CloseMachineForTest();
            scr.UsePrimary(mainPot);
            Check(scr.MachineWindowOpen && Math.Abs(scr.MachineWindowPos.x - mp1.x) < 0.01f
                  && Math.Abs(scr.MachineWindowPos.y - mp1.y) < 0.01f,
                  "界面：机械窗重开回到上次拖动位置");
            scr.ResetMachineWindowPos();
            scr.CloseMachineForTest();
            Check(!scr.MachineWindowOpen, "界面：关闭机械窗");

            // 多窗口层级（2026-12-20 本人反馈）：储藏区窗口开着时打开魔锅，机械窗要置顶；点谁谁置顶
            var gmBoxForUi = InvOf(mainSt, DemoState.GmStoreItemId);
            if (gmBoxForUi != null)
            {
                Check(scr.OpenContainer(gmBoxForUi) && scr.IsWindowOpen(gmBoxForUi), "界面：打开 GM 储藏区窗口");
                scr.UsePrimary(mainPot);
                Check(scr.MachineWindowOpen && !scr.IsWindowAboveMachine(gmBoxForUi),
                      "界面：储藏区窗口开着时打开魔锅 → 机械窗置顶（不被储藏区压住）");
                Check(scr.RaiseOverlayAt(scr.WindowPointScreen(gmBoxForUi, 100f, 560f)) && scr.IsWindowAboveMachine(gmBoxForUi),
                      "界面：点被魔锅盖住的储藏区（露出来的部分）→ 储藏区窗口置顶");
                Check(scr.RaiseOverlayAt(scr.OverlayCanvasToScreen(scr.MachineTitleCanvasPoint)) && !scr.IsWindowAboveMachine(gmBoxForUi),
                      "界面：再点魔锅窗口 → 机械窗重新置顶");
                scr.CloseMachineForTest();
                scr.CloseAllContainer();
            }
            else Check(false, "界面：找不到 GM 储藏区（多窗口层级用例前置）");
        }
        else Check(false, "界面：主场景找不到魔锅（演示套件未摆下？）");
        var mainBook = InvOf(mainSt, 30020);
        if (mainBook != null)
        {
            scr.UsePrimary(mainBook);
            Check(scr.BookWindowOpen && scr.HasButton("b-close"), "界面：双击配方书打开配方书弹窗（列表＋制作说明入口）");
            scr.CloseBookForTest();
            Check(!scr.BookWindowOpen, "界面：关闭配方书弹窗");
        }
        else Check(false, "界面：主场景找不到《魔物采食图鉴》");
    }

    static bool msLO_HeatCheck(DemoState s, ItemInstance pot)
    {
        var ms = CraftEngine.MachineOf(s, pot);
        var sel = ms.SelectedRecipeId.HasValue ? Tables.Cook(ms.SelectedRecipeId.Value) : null;
        return sel != null && ms.Heat == sel.HeatLevel;
    }

    static void SelfTestAlchemy(CounterScreen scr, Action<bool, string> Check)
    {
        // ---------- 表：08 第二版结构、基底、工具转换 ----------
        var craftA = Tables.Craft(CraftEngine.AlchemyCraftId);
        Check(Tables.Alchemies.Count == 6 && craftA != null && craftA.MachineItemId == 30300 && craftA.UnlockItemId == 30393
              && craftA.RuleTable == "alchemy" && craftA.MaintenanceCost == 25,
              "表：alchemy 6 行；炼金术机械=30300、开线工具=30393、维护费 25");
        bool baseOk = false;
        var baseG = Tables.Globals.TryGetValue("alchemy_base_liquid_ids", out var baseRaw) ? baseRaw : "";
        baseOk = baseG.Contains("30027") && baseG.Contains("30303") && baseG.Contains("30304");
        Check(baseOk && Tables.Item(30300)?.LiquidCapacity == 600 && Tables.Item(30300)?.WorkPerNight == 12
              && Tables.Item(30001)?.Kind == "medicine" && Tables.Item(30320)?.Kind == "medicine",
              "表：三种基底 id 在 global；炼金釜 600 ml／每晚 12 点；药水 medicine");
        var r1 = RecipeRegistry.Recipe(130001);
        Check(r1 != null && r1.BaseItems.Count == 1 && r1.AuxItems.Count == 2 && r1.Liquids.Count == 1
              && r1.FailItemId == 30311 && r1.Solids.Count == 3 && r1.RequiredTotal == 6 && r1.WorkNeed == 12 && r1.HeatLevel == 2,
              "表：清创药水归一化（主药 1、辅料 2、液体 1、失败产物 30311、要求总量 6 点、work_need 12）");
        int procRows = 0;
        foreach (var e in Tables.ItemEffects.Values) if (e.UseKind == "process") procRows++;
        Check(procRows == 4 && ItemProcessing.CanProcess(Tables.Item(30301), Tables.Item(30309))
              && ItemProcessing.CanProcess(Tables.Item(30301), Tables.Item(30310))
              && ItemProcessing.CanProcess(Tables.Item(30302), Tables.Item(30035))
              && ItemProcessing.CanProcess(Tables.Item(30302), Tables.Item(30310))
              && !ItemProcessing.CanProcess(Tables.Item(30301), Tables.Item(30035)),
              "表：item_effect 4 条 process 转换（研磨月光花/焰铃花、萃取苦艾草/焰铃花）");
        var qtext = scr.RecipeQualityText(r1);
        var dtext = scr.RecipeDetailText(RecipeRegistry.Recipe(130003));
        Check(qtext.Contains("输入最低品质") && qtext.Contains("投料比例") && !qtext.Contains("magic=") && !qtext.Contains("cond_key")
              && dtext.Contains("主药") && dtext.Contains("辅料") && dtext.Contains("基底与萃取液")
              && dtext.Contains("失败产物") && !dtext.Contains("cond_key"),
              "界面文字：炼金品质条件转中文（不露 cond_key）；制作说明写主药/辅料/基底与萃取液/失败产物");

        // ---------- 基底必需 / 液体不足 ----------
        var sBase = FreshAlchemy(); var potB = InvOf(sBase, 30300);
        CraftEngine.SetRecipe(sBase, potB, 130001, out _);
        PutIn(sBase, potB, 30023, "input", out _); PutIn(sBase, potB, 30023, "input", out _);
        PutIn(sBase, potB, 30029, "input", out _); PutIn(sBase, potB, 30036, "input", out _);
        PutIn(sBase, potB, 30038, "energy", out _);
        var vNoBase = CraftEngine.Validate(sBase, potB);
        Check(vNoBase.Step == 5 && vNoBase.Message == "缺基底液体", "炼金校验 5：未注入基底 →「缺基底液体」");
        AddLiq(sBase, potB, 30027, 1, out _);
        var vShortBase = CraftEngine.Validate(sBase, potB);
        Check(vShortBase.Step == 5 && vShortBase.Message == "锅底液体不够", "炼金校验 5：基底不足 →「锅底液体不够」");
        AddLiq(sBase, potB, 30027, 1, out _);
        var vBaseOk = CraftEngine.Validate(sBase, potB);
        Check(vBaseOk.Ok, "炼金校验 5：净水 2 份＋主药/辅料齐 → 校验通过");
        var msB = CraftEngine.MachineOf(sBase, potB);
        foreach (var it in CraftEngine.ItemsIn(sBase, potB.Id, "input")) it.Quality = 2;
        if (msB.LiquidQuality.TryGetValue(30027, out var ql)) for (var i = 0; i < ql.Count; i++) ql[i] = 2;
        msB.LiquidMl[30028] = 10; msB.LiquidQuality[30028] = new List<int> { 4 }; // 配方外液体：不参与
        var qiA = CraftEngine.ComputeQualityInputs(sBase, msB, r1, 2, false);
        Check(qiA.InputQuality == 2 && qiA.InputMagic == 0 && qiA.Portion == 1,
              "炼金品质：input_quality 取主药/辅料/配方内液体最低档（配方外液体与品质不计）；portion=1");

        // ---------- 火候不足 → 失败产物（品质 1、不给熟练度） ----------
        var sH = FreshAlchemy(); var potH = InvOf(sH, 30300);
        CraftEngine.SetRecipe(sH, potH, 130001, out _);
        CraftEngine.AdjustHeat(sH, potH, -1, out _);
        AddLiq(sH, potH, 30027, 2, out _);
        PutIn(sH, potH, 30023, "input", out _); PutIn(sH, potH, 30023, "input", out _);
        PutIn(sH, potH, 30029, "input", out _); PutIn(sH, potH, 30036, "input", out _);
        PutIn(sH, potH, 30038, "energy", out _);
        var msH = CraftEngine.MachineOf(sH, potH);
        int expH0 = sH.CraftExps.TryGetValue(CraftEngine.AlchemyCraftId, out var eh0) ? eh0 : 0;
        var runH = CraftEngine.Execute(sH, potH);
        Check(runH.Ok && msH.Job != null && msH.Job.WillFail && msH.Job.OutputQuality == 1
              && CraftEngine.StatusLine(sH, potH).Contains("熬制中") && CraftEngine.StatusLine(sH, potH).Contains("将失败"),
              "炼金：火候低于门槛在执行时预判失败（熬制中 · 将失败；品质锁定 1 档）");
        CraftEngine.OnNight(sH);
        var outH = CraftEngine.ItemsIn(sH, potH.Id, "output");
        int expH1 = sH.CraftExps.TryGetValue(CraftEngine.AlchemyCraftId, out var eh1) ? eh1 : 0;
        Check(msH.Job == null && outH.Count == 1 && outH[0].Def.Id == 30311 && outH[0].Quality == 1
              && CraftEngine.ItemsIn(sH, potH.Id, "input").Count == 0 && !msH.LiquidMl.ContainsKey(30027)
              && expH1 == expH0,
              "炼金：火候不足过夜后产出 1 件失败产物（品质 1 档）、消耗材料与配方内液体、不给熟练度");

        // ---------- 配比超过 2 倍 → 失败产物；取消不产出 ----------
        var sO = FreshAlchemy(); var potO = InvOf(sO, 30300);
        CraftEngine.SetRecipe(sO, potO, 130001, out _);
        AddLiq(sO, potO, 30027, 9, out _);
        PutIn(sO, potO, 30023, "input", out _); PutIn(sO, potO, 30023, "input", out _);
        PutIn(sO, potO, 30029, "input", out _); PutIn(sO, potO, 30036, "input", out _);
        PutIn(sO, potO, 30038, "energy", out _);
        var msO = CraftEngine.MachineOf(sO, potO);
        var vO = CraftEngine.Validate(sO, potO);
        var runO = CraftEngine.Execute(sO, potO);
        Check(vO.Ok && runO.Ok && msO.Job != null && msO.Job.WillFail, "炼金：总投料 13 > 6×2 → 预判配比过量失败（校验仍按失败产物查输出区）");
        int cashOCancel = sO.Cash; int inOCancel = CraftEngine.ItemsIn(sO, potO.Id, "input").Count;
        CraftEngine.Cancel(sO, potO, out _);
        Check(msO.Job == null && CraftEngine.ItemsIn(sO, potO.Id, "input").Count == inOCancel
              && msO.LiquidMl[30027] == 90 && sO.Cash == cashOCancel
              && CraftEngine.ItemsIn(sO, potO.Id, "output").Count == 0 && CraftEngine.EnergyItemOf(sO, potO.Id) == null,
              "炼金取消：材料仍在输入区、锅底液体保留、不产出失败产物；能量与已扣维护费不退");

        // ---------- 恰好 2 倍仍成功；成功药水过夜出品并给熟练度 ----------
        var sB = FreshAlchemy(); var potBs = InvOf(sB, 30300);
        CraftEngine.SetRecipe(sB, potBs, 130001, out _);
        AddLiq(sB, potBs, 30027, 8, out _);
        PutIn(sB, potBs, 30023, "input", out _); PutIn(sB, potBs, 30023, "input", out _);
        PutIn(sB, potBs, 30029, "input", out _); PutIn(sB, potBs, 30036, "input", out _);
        PutIn(sB, potBs, 30038, "energy", out _);
        var msBs = CraftEngine.MachineOf(sB, potBs);
        int expB0 = sB.CraftExps.TryGetValue(CraftEngine.AlchemyCraftId, out var eb0) ? eb0 : 0;
        Check(CraftEngine.Validate(sB, potBs).Ok, "炼金：总投料正好 2 倍（12＝6×2）仍可执行");
        foreach (var it in CraftEngine.ItemsIn(sB, potBs.Id, "input")) it.Quality = 2;
        if (msBs.LiquidQuality.TryGetValue(30027, out var qB)) for (var i = 0; i < qB.Count; i++) qB[i] = 2;
        CraftEngine.Execute(sB, potBs);
        Check(msBs.Job != null && !msBs.Job.WillFail, "炼金：2 倍上限等于 2 倍不算过量");
        CraftEngine.OnNight(sB);
        var outB = CraftEngine.ItemsIn(sB, potBs.Id, "output");
        int expB1 = sB.CraftExps.TryGetValue(CraftEngine.AlchemyCraftId, out var eb1) ? eb1 : 0;
        Check(msBs.Job == null && outB.Count == 1 && outB[0].Def.Id == 30320 && outB[0].Quality >= 2
              && expB1 == expB0 + 1 && !msBs.LiquidMl.ContainsKey(30027),
              "炼金成功：过夜出品清创药水 ×1、品质≥2、熟练度 +1、材料与配方内液体消耗");

        // ---------- 魔火门槛：火候 4 的配方用凡火达不到 ----------
        var sF = FreshAlchemy(); var potF = InvOf(sF, 30300);
        CraftEngine.SetRecipe(sF, potF, 130005, out var selF);
        AddLiq(sF, potF, 30304, 3, out _); AddLiq(sF, potF, 30306, 2, out _);
        PutIn(sF, potF, 30121, "input", out _); PutIn(sF, potF, 30121, "input", out _);
        PutIn(sF, potF, 30308, "input", out _); PutIn(sF, potF, 30308, "input", out _); PutIn(sF, potF, 30009, "input", out _);
        PutIn(sF, potF, 30038, "energy", out var fireWhy);
        var msF = CraftEngine.MachineOf(sF, potF);
        Check(msF.Heat == 3 && msF.SelectedRecipeId == 130005, $"炼金火候：标准 4 的配方装凡火 → 火候落到 3（{selF}/{fireWhy}）");
        CraftEngine.Execute(sF, potF);
        Check(msF.Job != null && msF.Job.WillFail, "炼金火候门槛：heat_level=4 用凡火 → 失败产物");

        // ---------- 研磨 / 萃取工具（不消耗工具、品质继承、整批原子） ----------
        var ts = new DemoState { Day = 1, Cash = 1000 };
        var sizes = new Dictionary<Zone, (int, int)>
        {
            { Zone.Floor, (24, 10) }, { Zone.Counter, (18, 4) }, { Zone.Display, (10, 6) },
            { Zone.Bag, (40, 20) }, { Zone.Npc, (18, 4) }, { Zone.Trash, (8, 8) },
        };
        var map = new ZoneMap(ts, sizes);
        var grinder = ts.Place(Zone.Floor, 0, 0, 30301);
        var moon = ts.Place(Zone.Floor, 4, 4, 30309); moon.Quality = 3;
        var gr = ItemProcessing.ProcessOne(ts, map, grinder, moon);
        var powder = null as ItemInstance;
        foreach (var it in ts.Items) if (it.Def != null && it.Def.Id == 30307) powder = it;
        Check(gr.Ok && gr.Processed == 1 && !ts.Items.Contains(moon) && ts.Items.Contains(grinder)
              && powder != null && powder.Col == 4 && powder.Row == 4 && powder.Quality == 3,
              "研磨器：月光花→月光花粉（同格落位、品质继承、工具不消耗、不占夜晚）");
        var extractor = ts.Place(Zone.Floor, 0, 2, 30302);
        var herb = ts.Place(Zone.Floor, 8, 4, 30035); herb.Quality = 2;
        var er = ItemProcessing.ProcessOne(ts, map, extractor, herb);
        var extract = null as ItemInstance;
        foreach (var it in ts.Items) if (it.Def != null && it.Def.Id == 30305) extract = it;
        Check(er.Ok && extract != null && extract.Quality == 2 && extract.Def.LiquidMl == 10 && extract.RemainingMl == 10
              && ts.Items.Contains(extractor),
              "萃取器：苦艾草→苦艾草萃取液（品质继承、1 件＝10 ml、工具不消耗）");
        var ts2 = new DemoState { Day = 1, Cash = 1000 };
        var map2 = new ZoneMap(ts2, sizes);
        var g2 = ts2.Place(Zone.Floor, 0, 0, 30301);
        var m1 = ts2.Place(Zone.Floor, 2, 2, 30309);
        var m2 = ts2.Place(Zone.Floor, 6, 2, 30309);
        var bad = ts2.Place(Zone.Floor, 10, 2, 30022);
        var batchBad = ItemProcessing.ProcessBatch(ts2, map2, g2, new List<ItemInstance> { m1, bad });
        Check(!batchBad.Ok && batchBad.Message == "这件材料不能用来加工" && ts2.Items.Contains(m1) && ts2.Items.Contains(bad),
              "框选批量：含不合法材料 → 整批不加工（任一件不合法整批不动）");
        var batchOk = ItemProcessing.ProcessBatch(ts2, map2, g2, new List<ItemInstance> { m1, m2 });
        Check(batchOk.Ok && batchOk.Processed == 2 && !ts2.Items.Contains(m1) && !ts2.Items.Contains(m2),
              "框选批量：两件月光花各加工 1 件（整批成功）");

        // ---------- 存档：失败判定与液体剩余 ml 往返 ----------
        var sSave = FreshAlchemy(); var potSave = InvOf(sSave, 30300);
        CraftEngine.SetRecipe(sSave, potSave, 130001, out _);
        CraftEngine.AdjustHeat(sSave, potSave, -1, out _);
        AddLiq(sSave, potSave, 30027, 2, out _);
        PutIn(sSave, potSave, 30023, "input", out _); PutIn(sSave, potSave, 30023, "input", out _);
        PutIn(sSave, potSave, 30029, "input", out _); PutIn(sSave, potSave, 30036, "input", out _);
        PutIn(sSave, potSave, 30038, "energy", out _);
        var bottleS = InvOf(sSave, 30027); bottleS.RemainingMl = 7;
        int bottleSId = bottleS.Id;
        CraftEngine.Execute(sSave, potSave);
        var dtoSave = SaveSystem.BuildDto(sSave, null);
        bool dtoMl = false, dtoFail = false;
        foreach (var di in dtoSave.Items) if (di.Id == bottleSId && di.RemainingMl == 7) dtoMl = true;
        foreach (var kv in dtoSave.Machines)
            if (kv.Key == potSave.Id && kv.Value.Job != null && kv.Value.Job.WillFail) dtoFail = true;
        var sLoaded = new DemoState();
        SaveSystem.ApplyState(sLoaded, dtoSave);
        var lBottle = sLoaded.Items.Find(x => x.Id == bottleSId);
        var lPot = InvOf(sLoaded, 30300);
        var lms = lPot != null ? CraftEngine.MachineOf(sLoaded, lPot) : null;
        Check(dtoMl && dtoFail && lBottle != null && lBottle.RemainingMl == 7
              && lms != null && lms.Job != null && lms.Job.WillFail,
              "存档：液体剩余 ml（7）与在制预判失败（WillFail）写入 DTO 并读回不变");
    }
}
