using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Game.Data;

namespace Game.Core
{
    /// <summary>一口机械里正在跑的那件活（过夜处理；正式菜/立即完成不进这里）。</summary>
    public class MachineJob
    {
        public int RecipeId;
        public int Progress;
        public int WorkPerNight;      // 执行那一刻的增幅后每晚工作量（定格）
        public int Sublimation;       // 执行那一刻的升华值（定格）
        public int Maintenance;       // 效率减免后的每夜维护费（定格）
        public int NightsWorked;      // 已经加过进度的夜数（第一晚的维护费在执行时已扣）
        public int Strikes;           // 已经完成的锻打次数（锻造专用；每过一夜 +1）
        public int OutputQuality;     // 执行那一刻判定的品质档（1–4；失败固定 1）
        public bool WillFail;         // 执行那一刻预判：炼金的火候不足/配比过量
    }

    /// <summary>
    /// 一台机械的运行态：能量 1 件、符文区、输入区、输出区、锅底液体、选中配方／火候、在制活件。
    /// 物品本体仍放在 DemoState.Items 里（Zone.Machine + MachineId + MachineArea），方便拖动／悬停／自测。
    /// </summary>
    public class MachineState
    {
        public int MachineId;
        public int? SelectedRecipeId;
        public int Heat = 1;
        public MachineJob Job;
        /// <summary>液体 id → ml（1 份＝10 ml）。</summary>
        public readonly Dictionary<int, int> LiquidMl = new Dictionary<int, int>();
        /// <summary>液体 id → 已注入的每一份（10 ml）的品质档。</summary>
        public readonly Dictionary<int, List<int>> LiquidQuality = new Dictionary<int, List<int>>();
        public bool InProgress => Job != null;
    }

    public class CraftOutcome
    {
        public bool Ok;
        public string Message = "";
        public int Step;              // 第几道校验（0＝通过/非校验动作）
        public int GrowthLineId;      // 13 篇：本次成长事件的成长线（无成长＝0）
        public int GrowthExp;         // 13 篇：本次成长事件折算出的经验点数 n
        public int GrowthNewLevel;    // 13 篇：本次事件后该线的新等级（自动升级）
    }

    /// <summary>
    /// 生产管线统一门面（06 总纲 + 07/08 两玩法）：配方、材料、输入/输出区、锅底液体、
    /// 火候、品质、工作量与失败产物全部走 RecipeSpec；玩法差异只在 RecipeRegistry 的 CraftProfile。
    /// </summary>
    public static class CraftEngine
    {
        public const int CookCraftId = 110001;
        public const int AlchemyCraftId = 110002;
        public const int ForgeCraftId = 110003;
        public const int CookBookHomeId = 30019;
        public const int CookBookMagicId = 30020;
        public const int FoodGuideItemId = 30044;
        public const int PotItemId = 30018;
        public const int AlchemyMachineItemId = 30300;

        public static bool IsFoodGuide(Item def) => def != null && def.Id == FoodGuideItemId;

        /// <summary>13 篇第三版：三条生产线统一恢复等级门槛（烹饪 2026-12-20 的临时取消已删除）。</summary>
        public static bool LevelGateApplies(RecipeSpec r) => r != null;

        public static bool LevelOk(DemoState st, RecipeSpec r)
        {
            if (r == null || !LevelGateApplies(r)) return true;
            var outDef = r.OutputDef;
            return outDef == null || outDef.Level <= st.CraftLevelOf(r.CraftId);
        }

        public static MachineState MachineOf(DemoState st, ItemInstance machine)
        {
            if (st == null || machine == null) return null;
            return MachineOf(st, machine.Id);
        }

        public static MachineState MachineOf(DemoState st, int machineId)
        {
            if (!st.Machines.TryGetValue(machineId, out var ms))
            {
                ms = new MachineState { MachineId = machineId };
                st.Machines[machineId] = ms;
            }
            return ms;
        }

        public static bool IsMachine(Item def)
            => def != null && !string.IsNullOrEmpty(def.InputArea);

        public static bool IsCookingMachine(Item def)
            => def != null && def.Kind == "machine" && def.CraftId == CookCraftId;

        public static Craft Craft(int craftId) => Tables.Craft(craftId);

        // ------------------------------------------------------------------ 解析（兼容旧 Cook 调用点 + 统一 RecipeSpec）
        public static List<ItemStack> Stacks(RecipeSpec r)
        {
            var list = new List<ItemStack>();
            if (r == null) return list;
            list.AddRange(r.Solids);
            list.AddRange(r.Liquids);
            return list;
        }

        public static List<ItemStack> Stacks(Cook r)
            => Stacks(r != null ? RecipeRegistry.Recipe(r.Id) : null);

        public static List<ItemStack> Seasonings(RecipeSpec r)
            => r != null && r.Seasonings != null ? new List<ItemStack>(r.Seasonings) : new List<ItemStack>();

        public static List<QualityRule> Rules(RecipeSpec r)
            => r != null && r.Rules != null ? new List<QualityRule>(r.Rules) : new List<QualityRule>();

        public static List<QualityRule> Rules(Cook r)
            => Rules(r != null ? RecipeRegistry.Recipe(r.Id) : null);

        public static bool IsLiquid(Item def) => def != null && def.LiquidMl > 0;

        public static bool HasTag(Item def, string tag) => ItemRules.HasTag(def, tag);

        public static void ParseArea(string s, int fallbackCols, int fallbackRows, out int cols, out int rows)
        {
            cols = fallbackCols; rows = fallbackRows;
            if (string.IsNullOrWhiteSpace(s)) return;
            Tables.ParseSize(s, out cols, out rows);
        }

        public static int MachineCols(Item machineDef, string area, int fallbackCols = 8, int fallbackRows = 6)
        {
            var text = area == "rune" ? machineDef?.RuneArea : area == "output" ? machineDef?.OutputArea : machineDef?.InputArea;
            ParseArea(text, fallbackCols, fallbackRows, out var c, out var r);
            return c;
        }

        public static int MachineRows(Item machineDef, string area, int fallbackCols = 8, int fallbackRows = 6)
        {
            var text = area == "rune" ? machineDef?.RuneArea : area == "output" ? machineDef?.OutputArea : machineDef?.InputArea;
            ParseArea(text, fallbackCols, fallbackRows, out var c, out var r);
            return r;
        }

        public static List<ItemInstance> ItemsIn(DemoState st, int machineId, string area)
        {
            var list = new List<ItemInstance>();
            foreach (var it in st.Items)
                if (it.Zone == Zone.Machine && it.MachineId == machineId && it.MachineArea == area) list.Add(it);
            return list;
        }

        public static int CountInArea(DemoState st, int machineId, string area, int itemId)
        {
            int n = 0;
            foreach (var it in st.Items)
                if (it.Zone == Zone.Machine && it.MachineId == machineId && it.MachineArea == area &&
                    it.Def != null && it.Def.Id == itemId) n++;
            return n;
        }

        // ------------------------------------------------------------------ 符文三轴
        public static int EffectValue(ItemEffect e)
        {
            if (e == null) return 0;
            return ItemRules.ParamInt(e.EffectParams ?? "", "value", 0);
        }

        public static int Needle(DemoState st, MachineState ms, string effectType)
        {
            int sum = 0;
            var machineId = ms != null ? ms.MachineId : 0;
            foreach (var it in st.Items)
            {
                if (it.Zone != Zone.Machine || it.MachineId != machineId || it.MachineArea != "rune" || it.Def == null) continue;
                foreach (var e in Tables.EffectsOf(it.Def.Id))
                    if (e.UseKind == "socket" && e.EffectType == effectType) sum += EffectValue(e);
            }
            return sum;
        }

        public static int Efficiency(DemoState st, MachineState ms) => Needle(st, ms, "efficiency");
        public static int Sublimation(DemoState st, MachineState ms) => Needle(st, ms, "sublimation");
        public static int Amplify(DemoState st, MachineState ms) => Needle(st, ms, "amplify");

        public static int WorkPerNight(Item machineDef, int amplify)
        {
            int baseW = machineDef != null && machineDef.WorkPerNight > 0 ? machineDef.WorkPerNight : 12;
            double v = baseW * (1.0 + amplify / 100.0);
            return (int)Math.Ceiling(v - 1e-9);
        }

        public static int MaintenanceAfter(int baseCost, int efficiency)
        {
            if (baseCost <= 0) return 0;
            double v = baseCost * (1.0 - efficiency / 100.0);
            if (v < 0) v = 0;
            return (int)Math.Floor(v + 1e-9);
        }

        public static int EnergyCost(int efficiency)
        {
            int reduce = efficiency / 100;
            int c = 1 - reduce;
            return c < 0 ? 0 : c;
        }

        public static bool EnergyKindsAllow(Item machineDef, Item energyDef)
        {
            if (energyDef == null) return false;
            var kinds = (machineDef?.EnergyKinds ?? "").Trim();
            if (kinds.Length == 0) kinds = "magic,fire,nutrient";
            bool any = false;
            foreach (var raw in kinds.Split(new[] { ',', '，', ';', '；' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var k = raw.Trim();
                if (k.Length == 0) continue;
                any = true;
                if (HasTag(energyDef, k)) return true;
            }
            if (!any)
                return HasTag(energyDef, "magic") || HasTag(energyDef, "fire") || HasTag(energyDef, "nutrient");
            return false;
        }

        public static ItemInstance EnergyItemOf(DemoState st, int machineId)
        {
            foreach (var it in st.Items)
                if (it.Zone == Zone.Machine && it.MachineId == machineId && it.MachineArea == "energy") return it;
            return null;
        }

        public static bool IsMagicFire(ItemInstance energy)
            => energy?.Def != null && HasTag(energy.Def, "fire") && HasTag(energy.Def, "magic");

        public static bool HasFire(ItemInstance energy)
            => energy?.Def != null && HasTag(energy.Def, "fire");

        // ------------------------------------------------------------------ 配方可见 / 阅读（兼容 Cook 入口）
        public static bool HoldBook(DemoState st, int bookId) => RecipeRegistry.HoldBook(st, bookId);

        public static bool IsVisible(DemoState st, RecipeSpec r) => RecipeRegistry.IsVisible(st, r);

        public static bool IsVisible(DemoState st, Cook r)
            => r != null && RecipeRegistry.IsVisible(st, RecipeRegistry.Recipe(r.Id));

        public static bool IsRead(DemoState st, RecipeSpec r) => RecipeRegistry.IsRead(st, r);

        public static bool IsRead(DemoState st, Cook r)
            => r != null && RecipeRegistry.IsRead(st, RecipeRegistry.Recipe(r.Id));

        public static void MarkRead(DemoState st, int recipeId) => RecipeRegistry.MarkRead(st, recipeId);

        public static List<Cook> RecipesOfBook(DemoState st, int bookId)
        {
            var list = new List<Cook>();
            foreach (var spec in RecipeRegistry.RecipesOfBook(st, bookId))
            {
                var c = Tables.Cook(spec.Id);
                if (c != null) list.Add(c);
            }
            return list;
        }

        public static List<RecipeSpec> VisibleRecipesSpec(DemoState st, int craftId = 0)
            => RecipeRegistry.VisibleRecipes(st, craftId);

        /// <summary>旧接口：只返回烹饪配方，按 id 升序。</summary>
        public static List<Cook> VisibleRecipes(DemoState st)
        {
            var list = new List<Cook>();
            foreach (var spec in RecipeRegistry.VisibleRecipes(st, CookCraftId))
            {
                var c = Tables.Cook(spec.Id);
                if (c != null) list.Add(c);
            }
            return list;
        }

        /// <summary>处理法＝产出中间材料（material）的配方；不再看「镇魔·」名字前缀。</summary>
        public static bool IsProcessingSpec(RecipeSpec r)
            => r != null && r.OutputDef != null && r.OutputDef.Kind == "material";

        public static bool IsProcessing(Cook r)
            => r != null && IsProcessingSpec(RecipeRegistry.Recipe(r.Id));

        public static int NightsOf(RecipeSpec r, Item machineDef)
        {
            if (r == null || r.WorkNeed <= 0) return 0;
            int w = machineDef != null && machineDef.WorkPerNight > 0 ? machineDef.WorkPerNight : 12;
            int nights = (r.WorkNeed + w - 1) / w;
            if (r.StrikeTimes > nights) nights = r.StrikeTimes;
            return nights;
        }

        public static int NightsOf(Cook r, Item machineDef)
            => r != null ? NightsOf(RecipeRegistry.Recipe(r.Id), machineDef) : 0;

        // ------------------------------------------------------------------ 材料 / 液体规则
        public static bool IsRawMagic(Item def)
        {
            if (def == null) return false;
            return HasTag(def, "magic") && (def.Desc ?? "").Contains("魔性：");
        }

        public static string AllowedSolidReason(DemoState st, MachineState ms, RecipeSpec recipe, ItemInstance item)
        {
            if (recipe == null) return "先选一个配方";
            if (item?.Def == null) return "不是这道配方的料";
            if (ms != null && ms.InProgress) return "这台还在用";
            if (recipe.MainItemId > 0)
            {
                int mainHave = ms != null ? CountInArea(st, ms.MachineId, "input", item.Def.Id) : 0;
                if (item.Def.Id == recipe.MainItemId)
                    return mainHave >= 1 ? "胚子只放 1 件" : null;
                if (recipe.HasSolid(item.Def.Id)) return null;
                var forgeHint = RecipeRegistry.PrerequisiteHint(item.Def.Id, recipe);
                if (forgeHint != null) return forgeHint;
                if (IsRawMagic(item.Def)) return "需先完成处理";
                return "不是这道配方的料";
            }
            if (recipe.IsSeasoning(item.Def.Id))
            {
                int have = ms != null ? CountInArea(st, ms.MachineId, "input", item.Def.Id) : 0;
                if (have >= 1) return "调味一种一件";
                return null;
            }
            if (recipe.HasSolid(item.Def.Id)) return null;
            // 原料不能顶替产物：研磨/萃取/处理法关系由数据推导
            var hint = RecipeRegistry.PrerequisiteHint(item.Def.Id, recipe);
            if (hint != null) return hint;
            if (IsRawMagic(item.Def)) return "需先完成处理";
            return "不是这道配方的料";
        }

        public static string AllowedSolidReason(DemoState st, MachineState ms, Cook recipe, ItemInstance item)
            => AllowedSolidReason(st, ms, recipe != null ? RecipeRegistry.Recipe(recipe.Id) : null, item);

        public static int LiquidMlOf(ItemInstance it)
        {
            if (it?.Def == null || it.Def.LiquidMl <= 0) return 0;
            return it.RemainingMl > 0 ? it.RemainingMl : it.Def.LiquidMl;
        }

        /// <summary>锅底液体规则：只能加当前配方需要的液体；返回失败原因（null＝可加）。</summary>
        public static string LiquidAddReason(DemoState st, ItemInstance machine, MachineState ms, int liquidId, int amountMl)
        {
            if (machine?.Def == null || ms == null) return "先选一个配方";
            if (ms.InProgress) return "这台还在用";
            if (!ms.SelectedRecipeId.HasValue) return "先选一个配方";
            var recipe = RecipeRegistry.Recipe(ms.SelectedRecipeId.Value);
            if (recipe == null) return "先选一个配方";
            var def = Tables.Item(liquidId);
            if (def == null || !IsLiquid(def)) return "不是这道配方的料";
            if (!recipe.HasLiquid(liquidId)) return "这道配方不需要这种液体";
            int cap = machine.Def.LiquidCapacity > 0 ? machine.Def.LiquidCapacity : 600;
            if (TotalLiquidMl(ms) + amountMl > cap) return "锅满了";
            if (LiquidStockMl(st, machine, liquidId) >= amountMl) return null;
            return "液体不够";
        }

        public static string LiquidAddReason(DemoState st, ItemInstance machine, MachineState ms, int liquidId)
            => LiquidAddReason(st, machine, ms, liquidId, 10);

        /// <summary>玩家持有（不在本机内）的该种液体总 ml（各瓶按剩余 ml 计）。</summary>
        public static int LiquidStockMl(DemoState st, ItemInstance machine, int liquidId)
        {
            int total = 0;
            if (st == null) return 0;
            var ms = machine != null ? MachineOf(st, machine) : null;
            foreach (var it in st.Items)
            {
                if (it?.Def == null || it.Def.Id != liquidId || !IsLiquid(it.Def)) continue;
                if (ms != null && it.Zone == Zone.Machine && it.MachineId == ms.MachineId) continue;
                total += LiquidMlOf(it);
            }
            return total;
        }

        public static int TotalLiquidMl(MachineState ms)
        {
            int n = 0;
            if (ms == null) return 0;
            foreach (var kv in ms.LiquidMl) n += kv.Value;
            return n;
        }

        public static bool AddLiquid(DemoState st, ItemInstance machine, int liquidId, out string msg)
            => AddLiquidAmount(st, machine, liquidId, 10, out msg);

        /// <summary>从玩家持有的同种液体按 ml 跨瓶扣减注入锅底；ml 必须是 10 的倍数。</summary>
        public static bool AddLiquidAmount(DemoState st, ItemInstance machine, int liquidId, int amountMl, out string msg)
        {
            msg = "";
            if (amountMl <= 0 || amountMl % 10 != 0) { msg = "用量必须是 10 ml 的倍数"; return false; }
            var ms = MachineOf(st, machine);
            var why = LiquidAddReason(st, machine, ms, liquidId, amountMl);
            if (why != null) { msg = why; return false; }
            if (!ms.LiquidQuality.TryGetValue(liquidId, out var qs))
            {
                qs = new List<int>();
                ms.LiquidQuality[liquidId] = qs;
            }
            int need = amountMl;
            while (need > 0)
            {
                var src = FindLiquidSource(st, machine, liquidId);
                if (src == null) { msg = "液体不够"; return false; }
                int stock = LiquidMlOf(src);
                if (stock <= 0) { st.Items.Remove(src); continue; }
                int take = Math.Min(stock, need);
                int quality = src.Quality > 0 ? src.Quality : 1;
                if (take >= stock) st.Items.Remove(src);
                else src.RemainingMl = stock - take;
                ms.LiquidMl[liquidId] = (ms.LiquidMl.TryGetValue(liquidId, out var old) ? old : 0) + take;
                for (int i = 0; i < take / 10; i++) qs.Add(quality);
                need -= take;
            }
            return true;
        }

        public static ItemInstance FindLiquidSource(DemoState st, ItemInstance machine, int liquidId)
        {
            if (st == null) return null;
            var ms = machine != null ? MachineOf(st, machine) : null;
            foreach (var it in st.Items)
            {
                if (it?.Def == null || it.Def.Id != liquidId || !IsLiquid(it.Def)) continue;
                if (ms != null && it.Zone == Zone.Machine && it.MachineId == ms.MachineId) continue;
                if (LiquidMlOf(it) > 0) return it;
            }
            return null;
        }

        public static void EmptyPot(MachineState ms)
        {
            if (ms == null) return;
            ms.LiquidMl.Clear();
            ms.LiquidQuality.Clear();
        }

        public static int LiquidPortions(MachineState ms, int liquidId)
            => ms != null && ms.LiquidMl.TryGetValue(liquidId, out var ml) ? ml / 10 : 0;

        // ------------------------------------------------------------------ 占格辅助（元素只做不旋转的矩形/掏空形状）
        public static bool CanPlace(string area, List<ItemInstance> existing, ItemShape shape, int col, int row, int cols, int rows, ItemInstance ignore)
        {
            if (col < 0 || row < 0 || col + shape.W > cols || row + shape.H > rows) return false;
            foreach (var e in existing)
            {
                if (e == ignore) continue;
                if (shape.Hits(e.Shape, e.Col - col, e.Row - row)) return false;
            }
            return true;
        }

        public static bool FindSpot(string area, List<ItemInstance> existing, ItemShape shape, int cols, int rows,
                                    out int col, out int row, ItemInstance ignore = null)
        {
            col = row = -1;
            for (var r = 0; r + shape.H <= rows; r++)
                for (var c = 0; c + shape.W <= cols; c++)
                    if (CanPlace(area, existing, shape, c, r, cols, rows, ignore)) { col = c; row = r; return true; }
            return false;
        }

        // ------------------------------------------------------------------ 品质（五键统一判定）
        public static int QualityLevelOfId(int qualityId)
        {
            if (qualityId >= 33001 && qualityId <= 33999)
            {
                var q = Tables.Quality(qualityId);
                if (q != null && q.Level > 0) return q.Level;
                return qualityId - 33000;
            }
            return qualityId >= 1 && qualityId <= 4 ? qualityId : 1;
        }

        public class QualityInputs
        {
            public int Heat;
            public bool MagicFire;
            public int InputQuality;
            public int InputMagic;
            public int Portion;
        }

        public static QualityInputs ComputeQualityInputs(DemoState st, MachineState ms, RecipeSpec recipe, int heat, bool magicFire)
        {
            var qi = new QualityInputs { Heat = heat, MagicFire = magicFire, InputQuality = 4, InputMagic = 0, Portion = 0 };
            if (recipe == null || ms == null) { qi.InputQuality = 1; return qi; }
            int denom = recipe.RequiredTotal;
            var magicKinds = new HashSet<int>();
            int solidCount = 0;
            bool any = false;
            foreach (var it in ItemsIn(st, ms.MachineId, "input"))
            {
                if (it?.Def == null) continue;
                if (recipe.IsSeasoning(it.Def.Id)) continue;   // 调味不参与品质与比例
                if (!recipe.HasSolid(it.Def.Id)) continue;     // 配方外材料不计
                any = true;
                qi.InputQuality = Math.Min(qi.InputQuality, it.Quality > 0 ? it.Quality : 1);
                solidCount++;
                if (HasTag(it.Def, "magic")) magicKinds.Add(it.Def.Id);
            }
            int liquidPortions = 0;
            foreach (var req in recipe.Liquids)
            {
                int ml = ms.LiquidMl.TryGetValue(req.ItemId, out var v) ? v : 0;
                liquidPortions += ml / 10;
                if (ms.LiquidQuality.TryGetValue(req.ItemId, out var qs))
                    foreach (var q in qs)
                    {
                        any = true;
                        qi.InputQuality = Math.Min(qi.InputQuality, q > 0 ? q : 1);
                    }
            }
            if (!any) qi.InputQuality = 1;
            qi.InputMagic = magicKinds.Count;
            qi.Portion = denom > 0 ? (solidCount + liquidPortions) / denom : 0;
            return qi;
        }

        public static QualityInputs ComputeQualityInputs(DemoState st, MachineState ms, Cook recipe, int heat, bool magicFire)
            => ComputeQualityInputs(st, ms, recipe != null ? RecipeRegistry.Recipe(recipe.Id) : null, heat, magicFire);

        static bool EvalRule(string cond, QualityInputs qi)
        {
            if (string.IsNullOrWhiteSpace(cond)) return false;
            foreach (var raw in cond.Split('&'))
            {
                var clause = raw.Trim();
                if (clause.Length == 0) continue;
                string op = null;
                int idx = -1;
                foreach (var candidate in new[] { ">=", "<=", "=" })
                {
                    idx = clause.IndexOf(candidate, StringComparison.Ordinal);
                    if (idx > 0) { op = candidate; break; }
                }
                if (op == null) return false;
                var key = clause.Substring(0, idx).Trim();
                var valStr = clause.Substring(idx + op.Length).Trim();
                if (!int.TryParse(valStr, out var val)) return false;
                int actual;
                switch (key)
                {
                    case "heat": actual = qi.Heat; break;
                    case "magic": actual = qi.MagicFire ? 1 : 0; break;
                    case "input_quality": actual = qi.InputQuality; break;
                    case "input_magic": actual = qi.InputMagic; break;
                    case "portion": actual = qi.Portion; break;
                    default: return false;
                }
                bool ok = op == "=" ? actual == val : op == ">=" ? actual >= val : actual <= val;
                if (!ok) return false;
            }
            return true;
        }

        /// <summary>配方可达到的品质上限：有规则时＝规则里最高档（如万能精华药水处理法只配到 3 档），无规则默认 4。</summary>
        public static int QualityCap(RecipeSpec recipe)
        {
            if (recipe == null || recipe.Rules == null || recipe.Rules.Count == 0) return 4;
            int cap = 1;
            foreach (var r in recipe.Rules) cap = Math.Max(cap, QualityLevelOfId(r.QualityId));
            return Math.Max(1, Math.Min(4, cap));
        }

        public static int QualityLevelFor(DemoState st, MachineState ms, RecipeSpec recipe, int heat, bool magicFire, int sublimation)
        {
            var qi = ComputeQualityInputs(st, ms, recipe, heat, magicFire);
            int best = 1;
            foreach (var r in Rules(recipe))
            {
                if (!EvalRule(r.CondKey, qi)) continue;
                int lv = QualityLevelOfId(r.QualityId);
                if (lv > best) best = lv;
            }
            best += sublimation / 100;
            int cap = QualityCap(recipe);
            if (best > cap) best = cap;
            // 13 篇《成长线等级效果规则》：成品最终品质档 = min(06 篇品质判定结果, 该线当前等级)
            if (recipe != null)
            {
                int lineLevel = st.CraftLevelOf(recipe.CraftId);
                if (lineLevel >= 1 && best > lineLevel) best = lineLevel;
            }
            if (best < 1) best = 1;
            return best;
        }

        public static int QualityLevelFor(DemoState st, MachineState ms, Cook recipe, int heat, bool magicFire, int sublimation)
            => QualityLevelFor(st, ms, recipe != null ? RecipeRegistry.Recipe(recipe.Id) : null, heat, magicFire, sublimation);

        // ------------------------------------------------------------------ 本次实际结果（成功 / 失败产物）
        public class OutcomePlan
        {
            public bool Ok;
            public bool WillFail;
            public int OutputItemId;
            public int OutputCount;
            public int Quality;
            public RecipeSpec Recipe;
        }

        public static int EffectiveHeat(MachineState ms, ItemInstance energy)
        {
            bool magicFire = IsMagicFire(energy);
            int maxHeat = magicFire ? 4 : (HasFire(energy) ? 3 : 4);
            int heat = ms != null ? ms.Heat : 1;
            if (heat > maxHeat) heat = maxHeat;
            if (heat < 1) heat = 1;
            return heat;
        }

        static int ActualRecipeSolidCount(DemoState st, MachineState ms, RecipeSpec recipe)
        {
            int n = 0;
            foreach (var it in ItemsIn(st, ms.MachineId, "input"))
                if (it?.Def != null && recipe.HasSolid(it.Def.Id)) n++;
            return n;
        }

        static int ActualRecipeLiquidPortions(MachineState ms, RecipeSpec recipe)
        {
            int n = 0;
            foreach (var req in recipe.Liquids)
                if (ms.LiquidMl.TryGetValue(req.ItemId, out var ml)) n += ml / 10;
            return n;
        }

        static bool IsPortionOver(DemoState st, MachineState ms, RecipeSpec recipe, ProductionProfile profile)
        {
            if (profile == null || profile.PortionFailFactor <= 0) return false;
            int actual = ActualRecipeSolidCount(st, ms, recipe) + ActualRecipeLiquidPortions(ms, recipe);
            return actual > recipe.RequiredTotal * profile.PortionFailFactor;
        }

        public static OutcomePlan BuildOutcomePlan(DemoState st, ItemInstance machine, MachineState ms, RecipeSpec recipe,
                                                   ItemInstance energy, int efficiency, int sublimation)
        {
            var plan = new OutcomePlan { Ok = recipe != null, Recipe = recipe };
            if (recipe == null) return plan;
            var profile = RecipeRegistry.ProfileOfRecipe(recipe);
            int heat = EffectiveHeat(ms, energy);
            bool magicFire = IsMagicFire(energy);
            bool fail = false;
            if (profile.HeatIsMinimum && heat < recipe.HeatLevel) fail = true;
            if (IsPortionOver(st, ms, recipe, profile)) fail = true;
            plan.WillFail = fail;
            if (fail)
            {
                plan.OutputItemId = recipe.FailItemId;
                plan.OutputCount = 1;
                plan.Quality = 1;
            }
            else
            {
                plan.OutputItemId = recipe.OutputItemId;
                plan.OutputCount = recipe.OutputCount > 0 ? recipe.OutputCount : 1;
                plan.Quality = QualityLevelFor(st, ms, recipe, heat, magicFire, sublimation);
            }
            return plan;
        }

        static string OutputCheck(DemoState st, ItemInstance machine, MachineState ms, RecipeSpec recipe, OutcomePlan plan)
        {
            var existing = ItemsIn(st, ms.MachineId, "output");
            if (existing.Count > 0) return "先取走上一件";
            var outDef = Tables.Item(plan.OutputItemId);
            if (outDef == null) return "输出区放不下，先腾地方";
            // 液体产物直接留在锅里（锅底液体），不进输出区、不需要容器
            if (outDef.LiquidMl > 0) return null;
            int count = plan.OutputCount > 0 ? plan.OutputCount : 1;
            int cols = MachineCols(machine.Def, "output"), rows = MachineRows(machine.Def, "output");
            var shape = ItemShape.Of(outDef);
            var probe = new List<ItemInstance>();
            for (int i = 0; i < count; i++)
            {
                if (!FindSpot("output", probe, shape, cols, rows, out var c, out var r)) return "输出区放不下，先腾地方";
                probe.Add(new ItemInstance { Id = -1 - i, Shape = shape, W = shape.W, H = shape.H, Col = c, Row = r });
            }
            return null;
        }

        // ------------------------------------------------------------------ 七道校验
        public static int OutputAreaCols(Item machineDef) => MachineCols(machineDef, "output");
        public static int OutputAreaRows(Item machineDef) => MachineRows(machineDef, "output");

        public static CraftOutcome Validate(DemoState st, ItemInstance machine, int stepOnly = 0)
        {
            var res = new CraftOutcome();
            if (machine?.Def == null || !IsMachine(machine.Def)) { res.Message = "这台不是机械"; res.Step = 1; return res; }
            var ms = MachineOf(st, machine);
            // 1 机器空闲
            if (ms.Job != null) { res.Message = "这台还在用"; res.Step = 1; return res; }
            // 2 配方：已选中、已读（书在手里 + 读过）
            if (!ms.SelectedRecipeId.HasValue) { res.Message = "先选一个配方"; res.Step = 2; return res; }
            var recipe = RecipeRegistry.Recipe(ms.SelectedRecipeId.Value);
            if (recipe == null) { res.Message = "先选一个配方"; res.Step = 2; return res; }
            if (recipe.UnlockItemId > 0 && (!st.ReadRecipes.Contains(recipe.Id) || !HoldBook(st, recipe.UnlockItemId)))
            { res.Message = "先看配方书"; res.Step = 2; return res; }
            // 3 等级
            var outDef = recipe.OutputDef;
            int needLevel = outDef != null ? outDef.Level : 1;
            if (LevelGateApplies(recipe) && needLevel > st.CraftLevelOf(recipe.CraftId)) { res.Message = "等级还不够，做不了这件"; res.Step = 3; return res; }
            // 4 能量
            int eff = Efficiency(st, ms);
            int eCost = EnergyCost(eff);
            var energy = EnergyItemOf(st, ms.MachineId);
            if (eCost > 0)
            {
                if (energy == null) { res.Message = "缺能量"; res.Step = 4; return res; }
                if (!EnergyKindsAllow(machine.Def, energy.Def)) { res.Message = "这件能量不合这台机器"; res.Step = 4; return res; }
            }
            // 5 材料：输入区固体 → 调味 → 锅底液体
            if (recipe.MainItemId > 0)
            {
                if (CountInArea(st, ms.MachineId, "input", recipe.MainItemId) < 1)
                { res.Message = "缺胚子"; res.Step = 5; return res; }
                int missingAddon = 0;
                foreach (var a in recipe.Addons)
                {
                    int have = CountInArea(st, ms.MachineId, "input", a.ItemId);
                    if (have < a.Count) missingAddon += a.Count - have;
                }
                if (missingAddon > 0) { res.Message = "还缺 " + missingAddon + " 件"; res.Step = 5; return res; }
            }
            else
            {
                var byId = new Dictionary<int, int>();
                foreach (var s in recipe.Solids)
                    byId[s.ItemId] = (byId.TryGetValue(s.ItemId, out var v) ? v : 0) + s.Count;
                int missing = 0;
                foreach (var kv in byId)
                {
                    int have = CountInArea(st, ms.MachineId, "input", kv.Key);
                    if (have < kv.Value) missing += kv.Value - have;
                }
                if (missing > 0) { res.Message = "还缺 " + missing + " 件"; res.Step = 5; return res; }
            }
            int missSeason = 0;
            if (recipe.Seasonings != null)
                foreach (var sid in recipe.Seasonings)
                    if (CountInArea(st, ms.MachineId, "input", sid.ItemId) < (sid.Count > 0 ? sid.Count : 1)) missSeason++;
            if (missSeason > 0) { res.Message = "调味没投齐 · 还缺 " + missSeason + " 种"; res.Step = 5; return res; }
            var profile = RecipeRegistry.ProfileOfRecipe(recipe);
            if (profile.RequireBaseLiquid)
            {
                bool hasBaseEntry = false;
                int baseId = 0;
                foreach (var req in recipe.Liquids)
                    if (profile.BaseLiquidIds.Contains(req.ItemId)) { hasBaseEntry = true; baseId = req.ItemId; break; }
                if (hasBaseEntry && (!ms.LiquidMl.TryGetValue(baseId, out var baseMl) || baseMl <= 0))
                { res.Message = "缺基底液体"; res.Step = 5; return res; }
            }
            foreach (var s in recipe.Liquids)
            {
                int needMl = s.Count * 10;
                int haveMl = ms.LiquidMl.TryGetValue(s.ItemId, out var ml) ? ml : 0;
                if (haveMl < needMl) { res.Message = "锅底液体不够"; res.Step = 5; return res; }
            }
            // 6 输出区（按本次真实结果：药水或失败产物）
            int amp = Amplify(st, ms);
            int sub = Sublimation(st, ms);
            var plan = BuildOutcomePlan(st, machine, ms, recipe, energy, eff, sub);
            var outWhy = OutputCheck(st, machine, ms, recipe, plan);
            if (outWhy != null) { res.Message = outWhy; res.Step = 6; return res; }
            // 7 维护费（仅 work_need > 0）
            if (recipe.WorkNeed > 0)
            {
                var craft = Craft(recipe.CraftId);
                int baseMaint = craft != null ? craft.MaintenanceCost : 0;
                int maint = MaintenanceAfter(baseMaint, eff);
                if (st.Cash < maint) { res.Message = "今晚付不起这份维护费"; res.Step = 7; return res; }
            }
            res.Ok = true; res.Step = 0; res.Message = "";
            return res;
        }

        // ------------------------------------------------------------------ 执行 / 取消 / 结算
        static void ConsumeRecipeMaterials(DemoState st, MachineState ms, RecipeSpec recipe)
        {
            var solids = new HashSet<int>();
            var season = new HashSet<int>();
            foreach (var s in recipe.Solids) solids.Add(s.ItemId);
            foreach (var s in recipe.Seasonings) season.Add(s.ItemId);
            for (int i = st.Items.Count - 1; i >= 0; i--)
            {
                var it = st.Items[i];
                if (it.Zone != Zone.Machine || it.MachineId != ms.MachineId || it.MachineArea != "input" || it.Def == null) continue;
                if (solids.Contains(it.Def.Id) || season.Contains(it.Def.Id)) st.Items.RemoveAt(i);
            }
            foreach (var req in recipe.Liquids)
            {
                ms.LiquidMl.Remove(req.ItemId);
                ms.LiquidQuality.Remove(req.ItemId);
            }
        }

        static OutcomePlan PlanFromJob(RecipeSpec recipe, MachineJob job)
        {
            var plan = new OutcomePlan { Ok = recipe != null, Recipe = recipe, WillFail = job.WillFail };
            if (job.WillFail)
            {
                plan.OutputItemId = recipe.FailItemId;
                plan.OutputCount = 1;
                plan.Quality = 1;
            }
            else
            {
                plan.OutputItemId = recipe.OutputItemId;
                plan.OutputCount = recipe.OutputCount > 0 ? recipe.OutputCount : 1;
                plan.Quality = job.OutputQuality > 0 ? job.OutputQuality : 1;
            }
            return plan;
        }

        static int PlaceOutputs(DemoState st, ItemInstance machine, MachineState ms, RecipeSpec recipe, OutcomePlan plan)
        {
            var outDef = Tables.Item(plan.OutputItemId);
            if (outDef == null) return 0;
            int count = plan.OutputCount > 0 ? plan.OutputCount : 1;
            int quality = plan.Quality > 0 ? plan.Quality : 1;
            if (outDef.LiquidMl > 0)
            {
                // 液体产物直接放进锅里：记入锅底液体（ml）＋逐份品质，不进输出区
                int ml = count * outDef.LiquidMl;
                ms.LiquidMl[outDef.Id] = (ms.LiquidMl.TryGetValue(outDef.Id, out var old) ? old : 0) + ml;
                if (!ms.LiquidQuality.TryGetValue(outDef.Id, out var qs))
                {
                    qs = new List<int>();
                    ms.LiquidQuality[outDef.Id] = qs;
                }
                for (int i = 0; i < Math.Max(1, ml / 10); i++) qs.Add(quality);
                return count;
            }
            int cols = OutputAreaCols(machine.Def), rows = OutputAreaRows(machine.Def);
            var shape = ItemShape.Of(outDef);
            var placed = 0;
            for (int i = 0; i < count; i++)
            {
                var existing = ItemsIn(st, ms.MachineId, "output");
                if (!FindSpot("output", existing, shape, cols, rows, out var c, out var r)) break;
                var inst = st.Place(Zone.Machine, c, r, plan.OutputItemId);
                inst.MachineId = ms.MachineId;
                inst.MachineArea = "output";
                inst.Parent = 0;
                inst.Quality = quality;
                placed++;
            }
            return placed;
        }

        static bool GrantsGrowth(RecipeSpec recipe, bool willFail)
        {
            if (willFail || recipe == null) return false;
            var prof = RecipeRegistry.ProfileOfRecipe(recipe);
            var outDef = recipe.OutputDef;
            return outDef != null && prof.GrowthOutputKinds.Contains(outDef.Kind ?? "");
        }

        /// <summary>
        /// 13 篇第三版《物品价值折算规则》：本次成功产出价值 V → n = max(1, floor(V / value_per_exp))，
        /// 记入该玩法接入的成长线（按 skill_line.id）。返回本次成长经验 n（未启用／无成长线＝0）。
        /// </summary>
        static int GrantOutputGrowth(DemoState st, RecipeSpec recipe, OutcomePlan plan, int placed, out int newLevel)
        {
            newLevel = 0;
            if (st == null || recipe == null || plan == null || placed <= 0) return 0;
            int lineId = DemoState.LineIdForCraft(recipe.CraftId);
            var line = Tables.SkillLine(lineId);
            if (line == null || line.ValuePerExp <= 0) return 0;
            if (plan.WillFail || !GrantsGrowth(recipe, plan.WillFail)) return 0;
            var outDef = Tables.Item(plan.OutputItemId);
            if (outDef == null) return 0;
            int actualMl = outDef.LiquidMl > 0 ? placed * outDef.LiquidMl : 0;
            double v = GrowthEngine.OutputValue(plan.OutputItemId, placed, plan.Quality, actualMl);
            int n = GrowthEngine.ExpFromValue(v, line.ValuePerExp);
            int before = st.SkillLevelOf(lineId);
            GrowthEngine.AddExp(st, lineId, n, out var after);
            newLevel = after > before ? after : 0;
            return n;
        }

        public static string GrowthToast(int lineId, int n)
        {
            if (lineId <= 0 || n <= 0) return "";
            var line = Tables.SkillLine(lineId);
            if (line == null) return "";
            return Tables.T("growth_toast_exp", "{0}熟练度 +{1}")
                .Replace("{0}", line.Name).Replace("{1}", n.ToString());
        }

        public static string GrowthLevelToast(int lineId, int newLevel)
        {
            if (lineId <= 0 || newLevel <= 1) return "";
            var line = Tables.SkillLine(lineId);
            if (line == null) return "";
            return Tables.T("growth_toast_up", "{0}升到第 {1} 级")
                .Replace("{0}", line.Name).Replace("{1}", newLevel.ToString());
        }

        public static CraftOutcome Execute(DemoState st, ItemInstance machine)
        {
            var v = Validate(st, machine);
            if (!v.Ok) return v;
            var ms = MachineOf(st, machine);
            var recipe = RecipeRegistry.Recipe(ms.SelectedRecipeId.Value);
            var craft = Craft(recipe.CraftId);
            var profile = RecipeRegistry.ProfileOfRecipe(recipe);
            int eff = Efficiency(st, ms);
            int amp = Amplify(st, ms);
            int sub = Sublimation(st, ms);
            var energy = EnergyItemOf(st, ms.MachineId);
            int heat = EffectiveHeat(ms, energy);
            bool magicFire = IsMagicFire(energy);
            var plan = BuildOutcomePlan(st, machine, ms, recipe, energy, eff, sub);
            int maxHeat = magicFire ? 4 : (HasFire(energy) ? 3 : 4);
            if (ms.Heat > maxHeat) ms.Heat = maxHeat;
            int eCost = EnergyCost(eff);
            var res = new CraftOutcome { Ok = true };
            if (eCost > 0 && energy != null) st.Items.Remove(energy);
            if (recipe.WorkNeed > 0)
            {
                int baseMaint = craft != null ? craft.MaintenanceCost : 0;
                int maint = MaintenanceAfter(baseMaint, eff);
                st.Cash -= maint;
                ms.Job = new MachineJob
                {
                    RecipeId = recipe.Id,
                    Progress = 0,
                    WorkPerNight = WorkPerNight(machine.Def, amp),
                    Sublimation = sub,
                    Maintenance = maint,
                    NightsWorked = 0,
                    Strikes = 0,
                    OutputQuality = plan.Quality,
                    WillFail = plan.WillFail,
                };
                res.Message = "今晚开始，明天来看结果";
                st.CraftLog.Add("第 " + st.Day + " 天：开始" + profile.InProgressWord + "「" + recipe.Name + "」· 0/" + recipe.WorkNeed +
                                " 点（每晚 " + ms.Job.WorkPerNight + " 点）· 扣第一晚维护费 " + maint + " μ" +
                                (plan.WillFail ? " · 已预判将失败" : ""));
            }
            else
            {
                ConsumeRecipeMaterials(st, ms, recipe);
                int placed = PlaceOutputs(st, machine, ms, recipe, plan);
                // 成长：仅成功产出最终成品（处理法产物 material、失败产物都不计）；按产出价值折算经验
                if (GrantsGrowth(recipe, plan.WillFail) && placed > 0)
                {
                    int gLine = DemoState.LineIdForCraft(recipe.CraftId);
                    int gExp = GrantOutputGrowth(st, recipe, plan, placed, out var gNewLv);
                    res.GrowthLineId = gLine;
                    res.GrowthExp = gExp;
                    res.GrowthNewLevel = gNewLv;
                }
                res.Message = profile.ImmediateToast;
                st.CraftLog.Add("第 " + st.Day + " 天：出品「" + recipe.Name + "」×" + placed +
                                " · 品质 " + plan.Quality + " 档" + (plan.WillFail ? "（失败产物）" : ""));
            }
            return res;
        }

        /// <summary>取消在制（材料留在输入区、锅底液体保留、能量/已扣维护费不退、进度清零、不计熟练度）。</summary>
        public static bool Cancel(DemoState st, ItemInstance machine, out string msg)
        {
            msg = "";
            var ms = MachineOf(st, machine);
            if (ms.Job == null) { msg = "没有可取消的活件"; return false; }
            var r = RecipeRegistry.Recipe(ms.Job.RecipeId);
            st.CraftLog.Add("第 " + st.Day + " 天：取消「" + (r != null ? r.Name : "?") + "」（材料留在输入区、锅底液体保留；能量与已扣维护费不退）");
            ms.Job = null;
            msg = "已取消：材料留在输入区，锅底液体保留；能量与已扣维护费不退";
            return true;
        }

        /// <summary>过夜：所有机械的在制活件推进一夜。返回本夜日志。</summary>
        public static string OnNight(DemoState st)
        {
            var log = new List<string>();
            foreach (var kv in st.Machines)
            {
                var ms = kv.Value;
                if (ms?.Job == null) continue;
                ItemInstance machine = null;
                foreach (var it in st.Items) if (it.Id == ms.MachineId) { machine = it; break; }
                if (machine == null) continue;
                var job = ms.Job;
                var recipe = RecipeRegistry.Recipe(job.RecipeId);
                if (recipe == null) { ms.Job = null; continue; }
                var profile = RecipeRegistry.ProfileOfRecipe(recipe);
                // 第一晚维护费执行时已扣；从第二晚起，每夜先扣维护费，付不起这夜不推进
                if (job.NightsWorked >= 1)
                {
                    if (st.Cash < job.Maintenance)
                    {
                        log.Add("「" + recipe.Name + "」今晚付不起维护费，这条线停了一晚");
                        continue;
                    }
                    st.Cash -= job.Maintenance;
                }
                job.Progress += job.WorkPerNight;
                job.NightsWorked++;
                job.Strikes++;
                bool workDone = job.Progress >= recipe.WorkNeed;
                bool strikeDone = recipe.StrikeTimes <= 0 || job.Strikes >= recipe.StrikeTimes;
                if (workDone && strikeDone)
                {
                    var plan = PlanFromJob(recipe, job);
                    ConsumeRecipeMaterials(st, ms, recipe);
                    int placed = PlaceOutputs(st, machine, ms, recipe, plan);
                    ms.Job = null;
                    if (plan.WillFail)
                        log.Add("「" + recipe.Name + "」失败，产出 " + placed + " 件失败产物 · 品质 1 档");
                    else
                    {
                        int gLine = DemoState.LineIdForCraft(recipe.CraftId);
                        int gExp = GrantOutputGrowth(st, recipe, plan, placed, out var gNewLv);
                        log.Add("「" + recipe.Name + "」出品 " + placed + " 件 · 品质 " + plan.Quality + " 档" +
                                (gExp > 0 ? " · " + GrowthToast(gLine, gExp) : "") +
                                (gNewLv > 1 ? " · " + GrowthLevelToast(gLine, gNewLv) : ""));
                    }
                }
                else
                {
                    string line = "「" + recipe.Name + "」" + profile.InProgressWord + " · " + job.Progress + "/" + recipe.WorkNeed + " 点";
                    if (recipe.StrikeTimes > 0) line += " · 锻打 " + job.Strikes + "/" + recipe.StrikeTimes + " 次";
                    log.Add(line);
                }
            }
            st.LastCraftNightLog = string.Join("；", log);
            return st.LastCraftNightLog;
        }

        // ------------------------------------------------------------------ 机械内投放（界面与自测共用）
        public static string PlaceIntoReason(DemoState st, ItemInstance machine, MachineState ms, ItemInstance item, string area)
        {
            if (machine?.Def == null || item?.Def == null) return "这里放不下这个东西";
            if (ms.InProgress) return "这台还在用";
            if (area == "input")
            {
                if (!ms.SelectedRecipeId.HasValue) return "先选一个配方";
                var recipe = RecipeRegistry.Recipe(ms.SelectedRecipeId.Value);
                return AllowedSolidReason(st, ms, recipe, item);
            }
            if (area == "energy")
            {
                if (EnergyItemOf(st, ms.MachineId) != null) return "一次只用一件能量";
                if (!EnergyKindsAllow(machine.Def, item.Def)) return "这件能量不合这台机器";
                if (HasTag(item.Def, "fire") && (item.W != 1 || item.H != 2))
                    return "火源需要 1×2 的火源物品";
                return null;
            }
            if (area == "rune")
            {
                if (item.Def.Kind != "rune") return "符文区只能放符文";
                return null;
            }
            return "这里放不下这个东西";
        }

        public static bool PlaceInto(DemoState st, ItemInstance machine, ItemInstance item, string area, int col, int row, out string msg)
        {
            msg = "";
            var ms = MachineOf(st, machine);
            var why = PlaceIntoReason(st, machine, ms, item, area);
            if (why != null) { msg = why; return false; }
            if (area == "energy") { col = 0; row = 0; }
            int cols = 8, rows = 6;
            if (area == "rune") { cols = MachineCols(machine.Def, "rune"); rows = MachineRows(machine.Def, "rune"); }
            else if (area == "input") { cols = MachineCols(machine.Def, "input"); rows = MachineRows(machine.Def, "input"); }
            else if (area == "output") { cols = MachineCols(machine.Def, "output"); rows = MachineRows(machine.Def, "output"); }
            List<ItemInstance> existing = ItemsIn(st, ms.MachineId, area);
            if (area == "energy")
            {
                if (ItemsIn(st, ms.MachineId, "energy").Count > 0) { msg = "一次只用一件能量"; return false; }
                if (item.W != 1 || item.H != 2) { msg = "火源需要 1×2 的火源物品"; return false; }
                col = 0; row = 0;
            }
            else if (!CanPlace(area, existing, item.Shape, col, row, cols, rows, item))
            {
                if (!FindSpot(area, existing, item.Shape, cols, rows, out col, out row, item))
                {
                    msg = area == "rune" ? "符文区放不下了" : area == "input" ? "输入区放不下" : "这里放不下这个东西";
                    return false;
                }
            }
            if (item.Zone == Zone.Machine && item.MachineId == ms.MachineId && item.MachineArea == "energy" && area != "energy")
                item.MachineArea = area;
            item.Zone = Zone.Machine;
            item.Parent = 0;
            item.MachineId = ms.MachineId;
            item.MachineArea = area;
            item.Col = col; item.Row = row;
            item.Origin = null;
            item.Tag = "";
            item.Equipped = false;
            if (area == "energy" && ms.Heat > 3 && !IsMagicFire(item))
            {
                ms.Heat = 3;
                msg = "凡火到不了魔焰";
            }
            return true;
        }

        public static bool SetRecipe(DemoState st, ItemInstance machine, int recipeId, out string msg)
        {
            msg = "";
            var ms = MachineOf(st, machine);
            if (machine?.Def == null) { msg = "这台不是机械"; return false; }
            if (ms.InProgress) { msg = "这台还在用"; return false; }
            var r = RecipeRegistry.Recipe(recipeId);
            if (r == null) { msg = "先选一个配方"; return false; }
            if (r.CraftId != machine.Def.CraftId)
            {
                // 只允许选本机械所属玩法的配方
                msg = "这道配方不属于这台机械";
                return false;
            }
            if (!RecipeRegistry.IsVisible(st, r)) { msg = "先看配方书"; return false; }
            if (!RecipeRegistry.IsRead(st, r)) { msg = "先看配方书"; return false; }
            var outDef = r.OutputDef;
            if (LevelGateApplies(r) && outDef != null && outDef.Level > st.CraftLevelOf(r.CraftId)) { msg = "等级还不够，做不了这件"; return false; }
            ms.SelectedRecipeId = recipeId;
            ms.Heat = r.HeatLevel;
            var energy = EnergyItemOf(st, ms.MachineId);
            if (energy != null && HasFire(energy) && !IsMagicFire(energy) && ms.Heat > 3)
            {
                ms.Heat = 3;
                msg = "凡火到不了魔焰";
            }
            return true;
        }

        public static bool AdjustHeat(DemoState st, ItemInstance machine, int delta, out string msg)
        {
            msg = "";
            var ms = MachineOf(st, machine);
            if (ms.InProgress) { msg = "这台还在用"; return false; }
            var energy = EnergyItemOf(st, ms.MachineId);
            int max = energy != null && HasFire(energy) && !IsMagicFire(energy) ? 3 : 4;
            int next = ms.Heat + delta;
            if (next > max)
            {
                if (max == 3) msg = "凡火到不了魔焰";
                next = max;
            }
            if (next < 1) next = 1;
            ms.Heat = next;
            return true;
        }

        public static string StatusLine(DemoState st, ItemInstance machine)
        {
            var ms = MachineOf(st, machine);
            if (machine?.Def == null) return "";
            if (ms.Job != null)
            {
                var r = RecipeRegistry.Recipe(ms.Job.RecipeId);
                var p = RecipeRegistry.ProfileOfRecipe(r);
                string s = p.InProgressWord + " · " + ms.Job.Progress + "／" + (r != null ? r.WorkNeed : 0) +
                           " 点（每晚 " + ms.Job.WorkPerNight + " 点";
                if (r != null && r.StrikeTimes > 0)
                    s += "，锻打 " + ms.Job.Strikes + "／" + r.StrikeTimes + " 次";
                s += "）";
                if (ms.Job.WillFail) s += " · 将失败";
                return s;
            }
            if (ItemsIn(st, ms.MachineId, "output").Count > 0) return "好了，取走它";
            if (!ms.SelectedRecipeId.HasValue) return "先选一个配方";
            var recipe = RecipeRegistry.Recipe(ms.SelectedRecipeId.Value);
            if (recipe == null) return "先选一个配方";
            var profile = RecipeRegistry.ProfileOfRecipe(recipe);
            if (profile.HeatIsMinimum)
            {
                string s;
                if (recipe.StrikeTimes > 0)
                {
                    var main = recipe.MainDef;
                    s = "标准火候 " + recipe.HeatLevel + " · 工作量 " + recipe.WorkNeed + " 点 · 锻打 " +
                        recipe.StrikeTimes + " 次；胚子：" + (main != null ? main.Name : "");
                }
                else
                {
                    s = "标准火候 " + recipe.HeatLevel + " · 工作量 " + recipe.WorkNeed + " 点";
                }
                var energy = EnergyItemOf(st, ms.MachineId);
                int heat = EffectiveHeat(ms, energy);
                if (heat < recipe.HeatLevel) s += " · 火候不足，会得到失败产物";
                else if (IsPortionOver(st, ms, recipe, profile)) s += " · 配比过量，会得到失败产物";
                return s;
            }
            if (recipe.WorkNeed > 0)
                return "要过夜 · " + NightsOf(recipe, machine.Def) + " 晚";
            return profile.ImmediateStatus;
        }

        public static string PotLine(ItemInstance machine, MachineState ms)
        {
            if (ms == null || ms.LiquidMl.Count == 0) return "锅底是空的";
            var parts = new List<string>();
            int total = 0;
            foreach (var kv in ms.LiquidMl)
            {
                var def = Tables.Item(kv.Key);
                parts.Add((def != null ? def.Name : kv.Key.ToString()) + " " + kv.Value);
                total += kv.Value;
            }
            int cap = machine?.Def != null && machine.Def.LiquidCapacity > 0 ? machine.Def.LiquidCapacity : 600;
            return "锅底：" + string.Join(" · ", parts) + " · 共 " + total + "／" + cap + " ml";
        }
    }
}
