using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Game.Data;

namespace Game.Core
{
    /// <summary>cook.inputs 的一条：{item_id,count}。液体 count＝份数（1 份＝10 ml）。</summary>
    public class ItemStack
    {
        public int ItemId;
        public int Count;
    }

    /// <summary>cook.quality_rules 的一条：{cond_key,quality_id}。</summary>
    public class QualityRule
    {
        public string CondKey;
        public int QualityId;
    }

    /// <summary>一口机械里正在跑的那件活（过夜处理；正式菜立即完成不进这里）。</summary>
    public class MachineJob
    {
        public int RecipeId;
        public int Progress;
        public int WorkPerNight;      // 执行那一刻的反弹后每晚工作量（定格）
        public int Sublimation;       // 执行那一刻的升华值（定格）
        public int Maintenance;       // 效率减免后的每夜维护费（定格）
        public int NightsWorked;      // 已经加过进度的夜数（第一晚的维护费在执行时已扣）
        public int OutputQuality;     // 执行那一刻判定的品质档（1–4）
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
        /// <summary>液体 id → 已注入的每一份的品质档（用于 input_quality 把锅底液体算进去）。</summary>
        public readonly Dictionary<int, List<int>> LiquidQuality = new Dictionary<int, List<int>>();
        public bool InProgress => Job != null;
    }

    public class CraftOutcome
    {
        public bool Ok;
        public string Message = "";
        public int Step;              // 第几道校验（0＝通过/非校验动作）
    }

    /// <summary>06 公共生产层 + 07 魔法烹饪规则（纯逻辑，可在命令行/自测里跑）。</summary>
    public static class CraftEngine
    {
        public const int CookCraftId = 110001;
        public const int CookBookHomeId = 30019;
        public const int CookBookMagicId = 30020;
        public const int PotItemId = 30018;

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

        public static Craft Craft(int craftId)
        {
            foreach (var c in Tables.Crafts) if (c.Id == craftId) return c;
            return null;
        }

        // ------------------------------------------------------------------ 解析
        public static List<ItemStack> Stacks(Cook r)
        {
            var list = new List<ItemStack>();
            if (r?.Inputs == null) return list;
            JArray arr = r.Inputs as JArray;
            if (arr == null) return list;
            foreach (var t in arr)
            {
                var o = t as JObject;
                if (o == null) continue;
                int id = o.Value<int?>("item_id") ?? 0;
                int cnt = o.Value<int?>("count") ?? 0;
                if (id > 0 && cnt > 0) list.Add(new ItemStack { ItemId = id, Count = cnt });
            }
            return list;
        }

        public static List<QualityRule> Rules(Cook r)
        {
            var list = new List<QualityRule>();
            if (r?.QualityRules == null) return list;
            JArray arr = r.QualityRules as JArray;
            if (arr == null) return list;
            foreach (var t in arr)
            {
                var o = t as JObject;
                if (o == null) continue;
                var key = (string)o["cond_key"] ?? "";
                int qid = o.Value<int?>("quality_id") ?? 0;
                if (key.Trim().Length > 0) list.Add(new QualityRule { CondKey = key, QualityId = qid });
            }
            return list;
        }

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
            int reduce = efficiency / 100;      // 每满 100 少扣 1 件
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
            // 没写类型＝三类都收，但物品必须至少带一个能量标签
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

        // ------------------------------------------------------------------ 配方可见 / 阅读
        public static bool HoldBook(DemoState st, int bookId)
        {
            if (bookId <= 0) return true;
            foreach (var it in st.Items) if (it.Def != null && it.Def.Id == bookId) return true;
            return false;
        }

        public static bool IsVisible(DemoState st, Cook r)
        {
            if (r == null) return false;
            int day = r.VisibleFromDay > 0 ? r.VisibleFromDay : 1;
            if (st.Day < day) return false;
            return r.UnlockItemId <= 0 || HoldBook(st, r.UnlockItemId);
        }

        public static bool IsRead(DemoState st, Cook r)
            => r != null && (r.UnlockItemId <= 0 || st.ReadRecipes.Contains(r.Id));

        public static void MarkRead(DemoState st, int recipeId) => st.ReadRecipes.Add(recipeId);

        public static List<Cook> RecipesOfBook(DemoState st, int bookId)
        {
            var list = new List<Cook>();
            foreach (var r in Tables.Cooks)
                if (r.UnlockItemId == bookId && IsVisible(st, r)) list.Add(r);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        public static List<Cook> VisibleRecipes(DemoState st)
        {
            var list = new List<Cook>();
            foreach (var r in Tables.Cooks)
                if (IsVisible(st, r)) list.Add(r);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        public static bool IsProcessing(Cook r) => r != null && (r.Name ?? "").StartsWith("镇魔·");

        public static int NightsOf(Cook r, Item machineDef)
        {
            if (r == null || r.WorkNeed <= 0) return 0;
            int w = machineDef != null && machineDef.WorkPerNight > 0 ? machineDef.WorkPerNight : 12;
            return (r.WorkNeed + w - 1) / w;
        }

        // ------------------------------------------------------------------ 输入 / 调味 / 液体规则
        public static bool IsRawMagic(Item def)
        {
            if (def == null) return false;
            // 生料 desc 首行写「魔性：…」；仅用于提示「需先完成处理」，判定仍读 inputs（id）。
            return HasTag(def, "magic") && (def.Desc ?? "").Contains("魔性：");
        }

        public static int CountInArea(DemoState st, int machineId, string area, int itemId)
        {
            int n = 0;
            foreach (var it in st.Items)
                if (it.Zone == Zone.Machine && it.MachineId == machineId && it.MachineArea == area &&
                    it.Def != null && it.Def.Id == itemId) n++;
            return n;
        }

        public static string AllowedSolidReason(DemoState st, MachineState ms, Cook recipe, ItemInstance item)
        {
            if (recipe == null) return "先选一个配方";
            if (item?.Def == null) return "不是这道配方的料";
            if (ms != null && ms.InProgress) return "这台还在用";
            var stacks = Stacks(recipe);
            bool isSolidReq = false;
            foreach (var s in stacks)
            {
                var def = Tables.Item(s.ItemId);
                if (IsLiquid(def)) continue;
                if (s.ItemId == item.Def.Id) { isSolidReq = true; break; }
            }
            bool isSeasoning = recipe.SeasoningIds != null && recipe.SeasoningIds.Contains(item.Def.Id);
            if (isSeasoning)
            {
                int have = ms != null ? CountInArea(st, ms.MachineId, "input", item.Def.Id) : 0;
                if (have >= 1) return "调味一种一件";
                return null;
            }
            if (isSolidReq)
            {
                // 正式菜只接受处理后的素材：若同名生料（未处理的魔性生料）被投到正式菜 → 弹回
                if (!IsProcessing(recipe) && IsRawMagic(item.Def)) return "需先完成处理";
                return null;
            }
            if (IsRawMagic(item.Def)) return "需先完成处理";
            return "不是这道配方的料";
        }

        /// <summary>锅底液体规则：只能加配方内液体；持有不足 / 锅满 / 未选配方都返回原因。</summary>
        public static string LiquidAddReason(DemoState st, ItemInstance machine, MachineState ms, int liquidId)
            => LiquidAddReason(st, machine, ms, liquidId, 10);

        public static string LiquidAddReason(DemoState st, ItemInstance machine, MachineState ms, int liquidId, int amountMl)
        {
            if (machine?.Def == null || ms == null) return "先选一个配方";
            if (ms.InProgress) return "这台还在用";
            if (!ms.SelectedRecipeId.HasValue) return "先选一个配方";
            var recipe = Tables.Cook(ms.SelectedRecipeId.Value);
            if (recipe == null) return "先选一个配方";
            var def = Tables.Item(liquidId);
            if (def == null || !IsLiquid(def)) return "不是这道配方的料";
            bool inRecipe = false;
            foreach (var s in Stacks(recipe)) if (s.ItemId == liquidId) { inRecipe = true; break; }
            if (!inRecipe) return "不是这道配方的料";
            int cap = machine.Def.LiquidCapacity > 0 ? machine.Def.LiquidCapacity : 600;
            if (TotalLiquidMl(ms) + amountMl > cap) return "锅满了";
            if (LiquidStockMl(st, machine, liquidId) >= amountMl) return null;
            return "液体不够";
        }

        /// <summary>玩家持有（不在本机内）的该种液体总 ml。</summary>
        public static int LiquidStockMl(DemoState st, ItemInstance machine, int liquidId)
        {
            int total = 0;
            if (st == null) return 0;
            var ms = machine != null ? MachineOf(st, machine) : null;
            foreach (var it in st.Items)
                if (it?.Def != null && it.Def.Id == liquidId && IsLiquid(it.Def)
                    && (ms == null || it.Zone != Zone.Machine || it.MachineId != ms.MachineId))
                    total += it.Def.LiquidMl;
            return total;
        }

        public static int TotalLiquidMl(MachineState ms)
        {
            int n = 0;
            if (ms == null) return 0;
            foreach (var kv in ms.LiquidMl) n += kv.Value;
            return n;
        }

        /// <summary>单击一次液体按钮：从玩家持有物扣 1 份，锅底 +10 ml。成功返回 true。</summary>
        public static bool AddLiquid(DemoState st, ItemInstance machine, int liquidId, out string msg)
            => AddLiquidAmount(st, machine, liquidId, 10, out msg);

        /// <summary>从一件液体物品取指定 ml 注入锅底；ml 必须为 10 的倍数。</summary>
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
                int stockMl = src.Def.LiquidMl > 0 ? src.Def.LiquidMl : 0;
                int take = Math.Min(stockMl, need);
                int quality = src.Quality > 0 ? src.Quality : 1;
                int remaining = stockMl - take;
                if (remaining == 0) st.Items.Remove(src);
                else src.Def = CloneLiquidDef(src.Def, remaining);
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
                if (it != null && it.Def != null && it.Def.Id == liquidId && IsLiquid(it.Def)
                    && (ms == null || (it.Zone != Zone.Machine || it.MachineId != ms.MachineId))) return it;
            return null;
        }

        static Item CloneLiquidDef(Item source, int remainingMl)
        {
            return new Item
            {
                Id = source.Id, Name = source.Name, EnName = source.EnName, Kind = source.Kind, KindCn = source.KindCn,
                Tags = source.Tags != null ? new List<string>(source.Tags) : new List<string>(), CraftId = source.CraftId,
                Level = source.Level, Size = source.Size, InnerGrid = source.InnerGrid, SlotKinds = source.SlotKinds,
                PriceSell = source.PriceSell, PriceBuy = source.PriceBuy, PriceFake = source.PriceFake, QualityId = source.QualityId,
                TellIds = source.TellIds != null ? new List<int>(source.TellIds) : new List<int>(),
                UnlockProficiencyId = source.UnlockProficiencyId, Stack = source.Stack, Art = source.Art, Desc = source.Desc,
                PriceBase = source.PriceBase, ShapeHoles = source.ShapeHoles, ContainerKind = source.ContainerKind,
                AcceptKind = source.AcceptKind, ChargeMax = source.ChargeMax, IsContainer = source.IsContainer,
                RejectKind = source.RejectKind, LiquidMl = remainingMl, InputArea = source.InputArea,
                OutputArea = source.OutputArea, RuneArea = source.RuneArea, EnergyKinds = source.EnergyKinds,
                WorkPerNight = source.WorkPerNight, LiquidCapacity = source.LiquidCapacity
            };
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

        // ------------------------------------------------------------------ 品质五键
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

        public static QualityInputs ComputeQualityInputs(DemoState st, MachineState ms, Cook recipe, int heat, bool magicFire)
        {
            var qi = new QualityInputs { Heat = heat, MagicFire = magicFire, InputQuality = 4, InputMagic = 0, Portion = 0 };
            if (recipe == null || ms == null) return qi;
            var stacks = Stacks(recipe);
            var solidReq = new HashSet<int>();
            int denom = 0;
            foreach (var s in stacks)
            {
                var def = Tables.Item(s.ItemId);
                denom += s.Count;
                if (!IsLiquid(def)) solidReq.Add(s.ItemId);
            }
            var seasonSet = new HashSet<int>(recipe.SeasoningIds ?? new List<int>());
            var inputs = ItemsIn(st, ms.MachineId, "input");
            int solidCount = 0;
            var magicKinds = new HashSet<int>();
            bool any = false;
            foreach (var it in inputs)
            {
                if (it.Def == null) continue;
                if (seasonSet.Contains(it.Def.Id) || !solidReq.Contains(it.Def.Id)) continue;   // 调味 / 非配方料不计
                any = true;
                qi.InputQuality = Math.Min(qi.InputQuality, it.Quality > 0 ? it.Quality : 1);
                solidCount++;
                if (HasTag(it.Def, "magic")) magicKinds.Add(it.Def.Id);
            }
            int liquidPortions = 0;
            foreach (var s in stacks)
            {
                var def = Tables.Item(s.ItemId);
                if (!IsLiquid(def)) continue;
                int ml = ms.LiquidMl.TryGetValue(s.ItemId, out var v) ? v : 0;
                liquidPortions += ml / 10;
                if (ms.LiquidQuality.TryGetValue(s.ItemId, out var qs))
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

        public static int QualityLevelFor(DemoState st, MachineState ms, Cook recipe, int heat, bool magicFire, int sublimation)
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
            int cap = (recipe?.Name ?? "").Contains("万能精华药水") ? 3 : 4;
            if (best > cap) best = cap;
            if (best < 1) best = 1;
            return best;
        }

        // ------------------------------------------------------------------ 七道校验
        public static int OutputAreaCols(Item machineDef) => MachineCols(machineDef, "output");
        public static int OutputAreaRows(Item machineDef) => MachineRows(machineDef, "output");

        static string OutputCheck(DemoState st, ItemInstance machine, MachineState ms, Cook recipe)
        {
            var def = machine.Def;
            var existing = ItemsIn(st, ms.MachineId, "output");
            if (existing.Count > 0) return "先取走上一件";
            var outDef = Tables.Item(recipe.OutputItemId);
            if (outDef == null) return "输出区放不下，先腾地方";
            // 2026-12-17 口径：液体产物直接留在锅里（锅底液体），不进输出区、不需要容器
            if (outDef.LiquidMl > 0) return null;
            int count = recipe.OutputCount > 0 ? recipe.OutputCount : 1;
            int cols = OutputAreaCols(def), rows = OutputAreaRows(def);
            var shape = ItemShape.Of(outDef);
            var probe = new List<ItemInstance>();
            for (int i = 0; i < count; i++)
            {
                if (!FindSpot("output", probe, shape, cols, rows, out var c, out var r)) return "输出区放不下，先腾地方";
                probe.Add(new ItemInstance { Id = -1 - i, Shape = shape, W = shape.W, H = shape.H, Col = c, Row = r });
            }
            return null;
        }

        public static CraftOutcome Validate(DemoState st, ItemInstance machine, int stepOnly = 0)
        {
            var res = new CraftOutcome();
            if (machine?.Def == null || !IsMachine(machine.Def)) { res.Message = "这台不是机械"; res.Step = 1; return res; }
            var ms = MachineOf(st, machine);
            // 1 机器空闲
            if (ms.Job != null) { res.Message = "这台还在用"; res.Step = 1; return res; }
            // 2 配方：已选中、已读（书在手里 + 读过）
            if (!ms.SelectedRecipeId.HasValue) { res.Message = "先选一个配方"; res.Step = 2; return res; }
            var recipe = Tables.Cook(ms.SelectedRecipeId.Value);
            if (recipe == null) { res.Message = "先选一个配方"; res.Step = 2; return res; }
            if (recipe.UnlockItemId > 0 && (!st.ReadRecipes.Contains(recipe.Id) || !HoldBook(st, recipe.UnlockItemId)))
            { res.Message = "先看配方书"; res.Step = 2; return res; }
            // 3 等级
            var outDef = Tables.Item(recipe.OutputItemId);
            int needLevel = outDef != null ? outDef.Level : 1;
            if (needLevel > st.CraftLevelOf(recipe.CraftId)) { res.Message = "等级还不够，做不了这件"; res.Step = 3; return res; }
            // 4 能量
            int eff = Efficiency(st, ms);
            int eCost = EnergyCost(eff);
            var energy = EnergyItemOf(st, ms.MachineId);
            if (eCost > 0)
            {
                if (energy == null) { res.Message = "缺能量"; res.Step = 4; return res; }
                if (!EnergyKindsAllow(machine.Def, energy.Def)) { res.Message = "这件能量不合这台机器"; res.Step = 4; return res; }
            }
            // 5 材料：输入区食材 → 调味 → 锅底液体
            var stacks = Stacks(recipe);
            var byId = new Dictionary<int, int>();
            foreach (var s in stacks)
            {
                var d = Tables.Item(s.ItemId);
                if (d != null && !IsLiquid(d)) byId[s.ItemId] = (byId.TryGetValue(s.ItemId, out var v) ? v : 0) + s.Count;
            }
            int missing = 0;
            foreach (var kv in byId)
            {
                int have = CountInArea(st, ms.MachineId, "input", kv.Key);
                if (have < kv.Value) missing += kv.Value - have;
            }
            if (missing > 0) { res.Message = "还缺 " + missing + " 件"; res.Step = 5; return res; }
            int missSeason = 0;
            if (recipe.SeasoningIds != null)
                foreach (var sid in recipe.SeasoningIds)
                    if (CountInArea(st, ms.MachineId, "input", sid) < 1) missSeason++;
            if (missSeason > 0) { res.Message = "调味没投齐 · 还缺 " + missSeason + " 种"; res.Step = 5; return res; }
            foreach (var s in stacks)
            {
                var d = Tables.Item(s.ItemId);
                if (!IsLiquid(d)) continue;
                int needMl = s.Count * 10;
                int haveMl = ms.LiquidMl.TryGetValue(s.ItemId, out var ml) ? ml : 0;
                if (haveMl < needMl) { res.Message = "锅底液体不够"; res.Step = 5; return res; }
            }
            // 6 输出区
            var outWhy = OutputCheck(st, machine, ms, recipe);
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

        // ------------------------------------------------------------------ 执行 / 取消 / 出品
        static void ConsumeRecipeMaterials(DemoState st, MachineState ms, Cook recipe)
        {
            var solids = new HashSet<int>();
            var liquids = new HashSet<int>();
            foreach (var s in Stacks(recipe))
            {
                var d = Tables.Item(s.ItemId);
                if (d == null) continue;
                if (IsLiquid(d)) liquids.Add(s.ItemId); else solids.Add(s.ItemId);
            }
            var season = new HashSet<int>(recipe.SeasoningIds ?? new List<int>());
            for (int i = st.Items.Count - 1; i >= 0; i--)
            {
                var it = st.Items[i];
                if (it.Zone != Zone.Machine || it.MachineId != ms.MachineId || it.MachineArea != "input" || it.Def == null) continue;
                if (solids.Contains(it.Def.Id) || season.Contains(it.Def.Id)) st.Items.RemoveAt(i);
            }
            foreach (var lid in liquids)
            {
                ms.LiquidMl.Remove(lid);
                ms.LiquidQuality.Remove(lid);
            }
        }

        static int PlaceOutputs(DemoState st, ItemInstance machine, MachineState ms, Cook recipe, int quality)
        {
            var outDef = Tables.Item(recipe.OutputItemId);
            if (outDef == null) return 0;
            int count = recipe.OutputCount > 0 ? recipe.OutputCount : 1;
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
                int q = quality > 0 ? quality : 1;
                for (int i = 0; i < Math.Max(1, ml / 10); i++) qs.Add(q);
                return count;
            }
            int cols = OutputAreaCols(machine.Def), rows = OutputAreaRows(machine.Def);
            var shape = ItemShape.Of(outDef);
            var placed = 0;
            for (int i = 0; i < count; i++)
            {
                var existing = ItemsIn(st, ms.MachineId, "output");
                if (!FindSpot("output", existing, shape, cols, rows, out var c, out var r)) break;
                var inst = st.Place(Zone.Machine, c, r, recipe.OutputItemId);
                inst.MachineId = ms.MachineId;
                inst.MachineArea = "output";
                inst.Parent = 0;
                inst.Quality = quality;
                placed++;
            }
            return placed;
        }

        public static CraftOutcome Execute(DemoState st, ItemInstance machine)
        {
            var v = Validate(st, machine);
            if (!v.Ok) return v;
            var ms = MachineOf(st, machine);
            var recipe = Tables.Cook(ms.SelectedRecipeId.Value);
            var craft = Craft(recipe.CraftId);
            int eff = Efficiency(st, ms);
            int amp = Amplify(st, ms);
            int sub = Sublimation(st, ms);
            var energy = EnergyItemOf(st, ms.MachineId);
            bool magicFire = IsMagicFire(energy);
            int heat = ms.Heat;
            int maxHeat = magicFire ? 4 : (HasFire(energy) ? 3 : 4);
            if (heat > maxHeat) heat = maxHeat;
            bool magicFireActual = magicFire && heat >= 4 ? true : (magicFire && heat >= 1);
            int quality = QualityLevelFor(st, ms, recipe, heat, magicFire, sub);
            int eCost = EnergyCost(eff);
            var res = new CraftOutcome { Ok = true };
            if (eCost > 0 && energy != null)
            {
                st.Items.Remove(energy);
            }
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
                    OutputQuality = quality,
                };
                res.Message = "今晚开始，明天来看结果";
                st.CraftLog.Add("第 " + st.Day + " 天：开始处理「" + recipe.Name + "」· 0/" + recipe.WorkNeed +
                                " 点（每晚 " + ms.Job.WorkPerNight + " 点）· 扣第一晚维护费 " + maint + " μ");
            }
            else
            {
                ConsumeRecipeMaterials(st, ms, recipe);
                int placed = PlaceOutputs(st, machine, ms, recipe, quality);
                // 成长：仅正式菜（处理法不计）成功出品 +1
                if (!IsProcessing(recipe) && placed > 0) st.AddCraftExp(recipe.CraftId, 1);
                res.Message = "立即出菜";
                st.CraftLog.Add("第 " + st.Day + " 天：出品「" + recipe.Name + "」×" + placed +
                                " · 品质 " + quality + " 档");
            }
            return res;
        }

        /// <summary>取消在制（07：材料留在输入区、锅底液体保留、能量/已扣维护费不退、进度清零、不计熟练度）。</summary>
        public static bool Cancel(DemoState st, ItemInstance machine, out string msg)
        {
            msg = "";
            var ms = MachineOf(st, machine);
            if (ms.Job == null) { msg = "没有可取消的活件"; return false; }
            st.CraftLog.Add("第 " + st.Day + " 天：取消「" + (Tables.Cook(ms.Job.RecipeId)?.Name ?? "?") + "」（材料留在输入区、锅底液体保留；能量与已扣维护费不退）");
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
                var recipe = Tables.Cook(job.RecipeId);
                if (recipe == null) { ms.Job = null; continue; }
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
                if (job.Progress >= recipe.WorkNeed)
                {
                    ConsumeRecipeMaterials(st, ms, recipe);
                    int placed = PlaceOutputs(st, machine, ms, recipe, job.OutputQuality);
                    ms.Job = null;
                    log.Add("「" + recipe.Name + "」出品 " + placed + " 件 · 品质 " + job.OutputQuality + " 档");
                }
                else
                {
                    log.Add("「" + recipe.Name + "」在制中 · " + job.Progress + "/" + recipe.WorkNeed + " 点");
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
                var recipe = Tables.Cook(ms.SelectedRecipeId.Value);
                return AllowedSolidReason(st, ms, recipe, item);
            }
            if (area == "energy")
            {
                if (EnergyItemOf(st, ms.MachineId) != null) return "一次只用一件能量";
                if (!EnergyKindsAllow(machine.Def, item.Def)) return "这件能量不合这台机器";
                if (item.Def.Kind == "material" && HasTag(item.Def, "fire") && (item.Shape.W != 1 || item.Shape.H != 2))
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
            // Energy is one logical item in a 1×2 slot rendered as 2×3 cells.
            if (area == "energy") { col = 0; row = 0; }
            int cols = 8, rows = 6;
            if (area == "rune") { cols = MachineCols(machine.Def, "rune"); rows = MachineRows(machine.Def, "rune"); }
            else if (area == "input") { cols = MachineCols(machine.Def, "input"); rows = MachineRows(machine.Def, "input"); }
            List<ItemInstance> existing;
            existing = ItemsIn(st, ms.MachineId, area);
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
            // 记录旧位置给"弹回"（调用方一般直接不变；这里是成功才移动）
            item.Zone = Zone.Machine;
            item.Parent = 0;
            item.MachineId = ms.MachineId;
            item.MachineArea = area;
            item.Col = col; item.Row = row;
            item.Origin = null;
            item.Tag = "";
            item.Equipped = false;
            // 放入凡火时，若当前火候为 4（魔焰）→ 自动降回 3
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
            if (ms.InProgress) { msg = "这台还在用"; return false; }
            var r = Tables.Cook(recipeId);
            if (r == null) { msg = "先选一个配方"; return false; }
            if (!IsVisible(st, r)) { msg = "先看配方书"; return false; }
            if (!IsRead(st, r)) { msg = "先看配方书"; return false; }
            var outDef = Tables.Item(r.OutputItemId);
            if (outDef != null && outDef.Level > st.CraftLevelOf(r.CraftId)) { msg = "等级还不够，做不了这件"; return false; }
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
            if (ms.Job != null)
            {
                var r = Tables.Cook(ms.Job.RecipeId);
                return "处理中 · " + ms.Job.Progress + "／" + (r != null ? r.WorkNeed : 0) + " 点（每晚 " + ms.Job.WorkPerNight + " 点）";
            }
            if (ItemsIn(st, ms.MachineId, "output").Count > 0) return "好了，取走它";
            if (!ms.SelectedRecipeId.HasValue) return "先选一个配方";
            var recipe = Tables.Cook(ms.SelectedRecipeId.Value);
            if (recipe == null) return "先选一个配方";
            if (recipe.WorkNeed > 0)
                return "要过夜 · " + NightsOf(recipe, machine.Def) + " 晚";
            return "立即出菜";
        }

        public static string PotLine(ItemInstance machine, MachineState ms)
        {
            if (ms == null || ms.LiquidMl.Count == 0) return "锅底：空";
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
