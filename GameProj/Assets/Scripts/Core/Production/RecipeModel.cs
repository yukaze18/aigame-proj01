using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Game.Data;

namespace Game.Core
{
    /// <summary>配方里的一条 {item_id,count}：count 是最低件数（液体是份数，1 份＝10 ml）。</summary>
    public class ItemStack
    {
        public int ItemId;
        public int Count;
    }

    /// <summary>配方 quality_rules 的一条 {cond_key,quality_id}。</summary>
    public class QualityRule
    {
        public string CondKey;
        public int QualityId;
    }

    /// <summary>
    /// 统一配方模型：cook / alchemy 行加载时归一化到这里。
    /// 引擎与界面只面对 <see cref="RecipeSpec"/>，不再直接区分两张配方表的类型。
    /// </summary>
    public class RecipeSpec
    {
        public int Id;
        public int CraftId;
        public string RuleTable = "";
        public string Name = "";
        public string Desc = "";
        public int UnlockItemId;
        public int VisibleFromDay;
        public int WorkNeed;
        public int HeatLevel;
        public int StrikeTimes;
        public int MainItemId;
        public int OutputItemId;
        public int OutputCount;
        public int FailItemId;
        public List<ItemStack> Addons = new List<ItemStack>();
        public List<ItemStack> Solids = new List<ItemStack>();
        public List<ItemStack> BaseItems = new List<ItemStack>();
        public List<ItemStack> AuxItems = new List<ItemStack>();
        public List<ItemStack> Liquids = new List<ItemStack>();
        public List<ItemStack> Seasonings = new List<ItemStack>();
        public List<QualityRule> Rules = new List<QualityRule>();

        public Item OutputDef => Tables.Item(OutputItemId);
        public Item FailDef => Tables.Item(FailItemId);
        public Item MainDef => Tables.Item(MainItemId);
        public bool IsImmediate => WorkNeed <= 0;
        public bool IsForge => MainItemId > 0;
        public int SolidRequiredTotal { get { int n = 0; foreach (var s in Solids) n += s.Count; return n; } }
        public int LiquidRequiredTotal { get { int n = 0; foreach (var s in Liquids) n += s.Count; return n; } }
        /// <summary>portion 的分母：固体要求件数＋液体要求份数（调味不算）。</summary>
        public int RequiredTotal => SolidRequiredTotal + LiquidRequiredTotal;

        public bool IsSeasoning(int itemId)
        {
            foreach (var s in Seasonings) if (s.ItemId == itemId) return true;
            return false;
        }

        public int RequiredSolidCount(int itemId)
        {
            int n = 0;
            foreach (var s in Solids) if (s.ItemId == itemId) n += s.Count;
            return n;
        }

        public int RequiredLiquidCount(int itemId)
        {
            int n = 0;
            foreach (var s in Liquids) if (s.ItemId == itemId) n += s.Count;
            return n;
        }

        public bool HasLiquid(int itemId) => RequiredLiquidCount(itemId) > 0;
        public bool HasSolid(int itemId) => RequiredSolidCount(itemId) > 0;

        public List<ItemStack> AllRequirements()
        {
            var list = new List<ItemStack>();
            list.AddRange(Solids);
            list.AddRange(Liquids);
            return list;
        }
    }

    /// <summary>
    /// 一条生产玩法与另一条的少量差异；差异之外的规则全部走同一条管线。
    /// </summary>
    public class ProductionProfile
    {
        public string RuleTable = "";
        public string VesselGlyph = "锅";
        public string VesselWord = "锅";
        public string ClickVesselHint = "把液体拖到锅图标上加入";
        public string InProgressWord = "处理中";
        public string ImmediateStatus = "立即出菜";
        public string ImmediateToast = "立即出菜";
        /// <summary>true＝heat_level 是最低成功火候；false＝标准火候（偏离只影响品质条件）。</summary>
        public bool HeatIsMinimum;
        /// <summary>0＝无配比失败；2＝实际总投料超过要求总量 2 倍整批失败。</summary>
        public int PortionFailFactor;
        public bool RequireBaseLiquid;
        public HashSet<int> BaseLiquidIds = new HashSet<int>();
        /// <summary>允许出现在 quality_rules 的 cond_key 键（校验与界面显示共用）。</summary>
        public HashSet<string> QualityKeys = new HashSet<string>();
        /// <summary>成功出品时，只有产物 kind 命中这些集合才计熟练度（中间材料/失败产物不计）。</summary>
        public HashSet<string> GrowthOutputKinds = new HashSet<string>();
        public bool ShowSeasonings;
        public bool ShowFailureInfo;
        public bool ShowLiquidUi = true;
        public string LiquidRejectHint = "这里不收液体";
    }

    /// <summary>
    /// 配方注册表：把 cook / alchemy 两表归一化成 <see cref="RecipeSpec"/>，并提供可见/已读/书单查询。
    /// </summary>
    public static class RecipeRegistry
    {
        static bool _built;
        static readonly List<RecipeSpec> _all = new List<RecipeSpec>();
        static readonly Dictionary<int, RecipeSpec> _byId = new Dictionary<int, RecipeSpec>();
        static readonly Dictionary<string, ProductionProfile> _profiles = new Dictionary<string, ProductionProfile>();

        public static void EnsureBuilt()
        {
            if (_built) return;
            _built = true;
            _all.Clear();
            _byId.Clear();
            BuildProfiles();
            foreach (var r in Tables.Cooks) Add(FromCook(r));
            foreach (var r in Tables.Alchemies) Add(FromAlchemy(r));
            foreach (var r in Tables.Forges) Add(FromForge(r));
        }

        /// <summary>自测/重载用：表重新加载后强制重建。</summary>
        public static void Invalidate()
        {
            _built = false;
            _all.Clear();
            _byId.Clear();
        }

        static void Add(RecipeSpec r)
        {
            if (r == null || r.Id <= 0) return;
            if (!_byId.ContainsKey(r.Id)) _all.Add(r);
            _byId[r.Id] = r;
        }

        public static List<RecipeSpec> All
        {
            get { EnsureBuilt(); return _all; }
        }

        public static RecipeSpec Recipe(int recipeId)
        {
            EnsureBuilt();
            return _byId.TryGetValue(recipeId, out var r) ? r : null;
        }

        public static ProductionProfile ProfileOfRule(string ruleTable)
        {
            EnsureBuilt();
            return ruleTable != null && _profiles.TryGetValue(ruleTable, out var p) ? p : _profiles["cook"];
        }

        public static ProductionProfile ProfileOfRecipe(RecipeSpec r)
            => r == null ? _profiles["cook"] : ProfileOfRule(r.RuleTable);

        public static ProductionProfile ProfileOfCraft(int craftId)
        {
            var c = Tables.Craft(craftId);
            return ProfileOfRule(c != null ? c.RuleTable : "cook");
        }

        static void BuildProfiles()
        {
            _profiles.Clear();
            var cook = new ProductionProfile
            {
                RuleTable = "cook",
                VesselGlyph = "锅",
                VesselWord = "锅",
                ClickVesselHint = "把液体拖到锅图标上加入",
                InProgressWord = "处理中",
                ImmediateStatus = "立即出菜",
                ImmediateToast = "立即出菜",
                HeatIsMinimum = false,
                PortionFailFactor = 0,
                RequireBaseLiquid = false,
                ShowSeasonings = true,
                ShowFailureInfo = false,
            };
            cook.QualityKeys = new HashSet<string> { "heat", "magic", "input_quality", "input_magic", "portion" };
            cook.GrowthOutputKinds = new HashSet<string> { "food" };
            _profiles["cook"] = cook;

            var alchemy = new ProductionProfile
            {
                RuleTable = "alchemy",
                VesselGlyph = "釜",
                VesselWord = "釜",
                ClickVesselHint = "把液体拖到釜图标上加入",
                InProgressWord = "熬制中",
                ImmediateStatus = "立即出菜",
                ImmediateToast = "立即出菜",
                HeatIsMinimum = true,
                PortionFailFactor = 2,
                RequireBaseLiquid = true,
                ShowSeasonings = false,
                ShowFailureInfo = true,
            };
            alchemy.QualityKeys = new HashSet<string> { "heat", "magic", "input_quality", "portion" };
            alchemy.GrowthOutputKinds = new HashSet<string> { "medicine" };
            var baseRaw = Tables.Globals.TryGetValue("alchemy_base_liquid_ids", out var raw) ? raw : "";
            foreach (var part in (baseRaw ?? "").Replace('，', ',').Split(','))
            {
                var t = part.Trim();
                if (int.TryParse(t, out var id) && id > 0) alchemy.BaseLiquidIds.Add(id);
            }
            _profiles["alchemy"] = alchemy;

            var forge = new ProductionProfile
            {
                RuleTable = "forge",
                VesselGlyph = "炉",
                VesselWord = "炉",
                ClickVesselHint = "锻造不需要液体",
                InProgressWord = "锻造中",
                ImmediateStatus = "立即出品",
                ImmediateToast = "立即出品",
                HeatIsMinimum = true,
                PortionFailFactor = 2,
                RequireBaseLiquid = false,
                ShowSeasonings = false,
                ShowFailureInfo = true,
                ShowLiquidUi = false,
                LiquidRejectHint = "锻造不需要液体",
            };
            forge.QualityKeys = new HashSet<string> { "heat", "magic", "input_quality", "portion" };
            forge.GrowthOutputKinds = new HashSet<string> { "equip" };
            _profiles["forge"] = forge;
        }

        static List<ItemStack> ParseStacks(JToken token)
        {
            var list = new List<ItemStack>();
            if (token == null) return list;
            var arr = token as JArray;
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

        static List<QualityRule> ParseRules(JToken token)
        {
            var list = new List<QualityRule>();
            if (token == null) return list;
            var arr = token as JArray;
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

        public static RecipeSpec FromCook(Cook r)
        {
            if (r == null) return null;
            var spec = new RecipeSpec
            {
                Id = r.Id, CraftId = r.CraftId, RuleTable = "cook", Name = r.Name ?? "", Desc = r.Desc ?? "",
                UnlockItemId = r.UnlockItemId, VisibleFromDay = r.VisibleFromDay,
                WorkNeed = r.WorkNeed, HeatLevel = r.HeatLevel,
                OutputItemId = r.OutputItemId, OutputCount = r.OutputCount, FailItemId = 0,
                Rules = ParseRules(r.QualityRules),
            };
            foreach (var s in ParseStacks(r.Inputs))
            {
                var def = Tables.Item(s.ItemId);
                if (def != null && def.LiquidMl > 0) spec.Liquids.Add(s);
                else spec.Solids.Add(s);
            }
            if (r.SeasoningIds != null)
                foreach (var sid in r.SeasoningIds)
                    if (sid > 0) spec.Seasonings.Add(new ItemStack { ItemId = sid, Count = 1 });
            return spec;
        }

        public static RecipeSpec FromAlchemy(Alchemy r)
        {
            if (r == null) return null;
            var spec = new RecipeSpec
            {
                Id = r.Id, CraftId = r.CraftId, RuleTable = "alchemy", Name = r.Name ?? "", Desc = r.Desc ?? "",
                UnlockItemId = r.UnlockItemId, VisibleFromDay = r.VisibleFromDay,
                WorkNeed = r.WorkNeed, HeatLevel = r.HeatLevel,
                OutputItemId = r.OutputItemId, OutputCount = r.OutputCount, FailItemId = r.FailItemId,
                Rules = ParseRules(r.QualityRules),
            };
            spec.BaseItems.AddRange(ParseStacks(r.BaseItems));
            spec.AuxItems.AddRange(ParseStacks(r.AuxItems));
            spec.Solids.AddRange(spec.BaseItems);
            spec.Solids.AddRange(spec.AuxItems);
            spec.Liquids.AddRange(ParseStacks(r.LiquidItems));
            return spec;
        }

        public static RecipeSpec FromForge(Forge r)
        {
            if (r == null) return null;
            var spec = new RecipeSpec
            {
                Id = r.Id, CraftId = r.CraftId, RuleTable = "forge", Name = r.Name ?? "", Desc = r.Desc ?? "",
                UnlockItemId = r.UnlockItemId, VisibleFromDay = r.VisibleFromDay,
                WorkNeed = r.WorkNeed, HeatLevel = r.HeatLevel,
                StrikeTimes = r.StrikeTimes, MainItemId = r.MainItemId,
                OutputItemId = r.OutputItemId, OutputCount = r.OutputCount, FailItemId = r.FailItemId,
                Rules = ParseRules(r.QualityRules),
            };
            if (r.MainItemId > 0) spec.Solids.Add(new ItemStack { ItemId = r.MainItemId, Count = 1 });
            spec.Addons.AddRange(ParseStacks(r.AddonItems));
            spec.Solids.AddRange(spec.Addons);
            return spec;
        }

        public static bool HoldBook(DemoState st, int bookId)
        {
            if (bookId <= 0) return true;
            if (st == null) return false;
            foreach (var it in st.Items)
                if (it?.Def != null && it.Def.Id == bookId) return true;
            return false;
        }

        public static bool IsVisible(DemoState st, RecipeSpec r)
        {
            if (r == null) return false;
            int day = r.VisibleFromDay > 0 ? r.VisibleFromDay : 1;
            if (st == null || st.Day < day) return false;
            return r.UnlockItemId <= 0 || HoldBook(st, r.UnlockItemId);
        }

        public static bool IsRead(DemoState st, RecipeSpec r)
            => r != null && st != null && (r.UnlockItemId <= 0 || st.ReadRecipes.Contains(r.Id));

        public static void MarkRead(DemoState st, int recipeId)
        {
            if (st != null && recipeId > 0) st.ReadRecipes.Add(recipeId);
        }

        /// <summary>某件配方书包含的配方（按 unlock_item_id 倒查；跨 cook / alchemy）。</summary>
        public static List<RecipeSpec> RecipesOfBook(DemoState st, int bookId)
        {
            EnsureBuilt();
            var list = new List<RecipeSpec>();
            if (bookId <= 0) return list;
            foreach (var r in _all)
                if (r.UnlockItemId == bookId && IsVisible(st, r)) list.Add(r);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>已解锁（可见＋持有配方书）的配方；craftId＝0 时跨所有玩法。</summary>
        public static List<RecipeSpec> VisibleRecipes(DemoState st, int craftId = 0)
        {
            EnsureBuilt();
            var list = new List<RecipeSpec>();
            foreach (var r in _all)
                if ((craftId == 0 || r.CraftId == craftId) && IsVisible(st, r)) list.Add(r);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        public static int MachineItemOfCraft(int craftId)
        {
            var c = Tables.Craft(craftId);
            return c != null ? c.MachineItemId : 0;
        }

        /// <summary>机械/工具等配方的前置转换提示（研磨、萃取、处理法）。</summary>
        public static string PrerequisiteHint(int placedItemId, RecipeSpec recipe)
        {
            EnsureBuilt();
            if (recipe == null) return null;
            // ① item_effect 的 process 行：from → to
            foreach (var e in Tables.ItemEffects.Values)
            {
                if (e == null || e.UseKind != "process") continue;
                var p = ItemRules.ParseParams(e.EffectParams ?? "");
                if (!p.TryGetValue("from", out var f) || !int.TryParse(f, out var from) || from != placedItemId) continue;
                if (!p.TryGetValue("to", out var t) || !int.TryParse(t, out var to)) continue;
                if (!recipe.HasSolid(to) && !recipe.HasLiquid(to)) continue;
                if (e.EffectType == "grind") return "需先研磨";
                if (e.EffectType == "extract") return "需先萃取";
            }
            // ② 其他配方以它为输入并产出本配方需要的材料（烹饪处理法）
            foreach (var r in _all)
            {
                if (r == recipe || r.OutputItemId <= 0) continue;
                if (!recipe.HasSolid(r.OutputItemId) && !recipe.HasLiquid(r.OutputItemId)) continue;
                bool uses = false;
                foreach (var s in r.Solids) if (s.ItemId == placedItemId) { uses = true; break; }
                if (!uses) foreach (var s in r.Liquids) if (s.ItemId == placedItemId) { uses = true; break; }
                if (uses) return "需先完成处理";
            }
            return null;
        }
    }

    // 兼容旧调用点的薄查询（规则仍只在 RecipeRegistry / CraftEngine 里一份）。
    public static partial class TablesCompat
    {
    }
}
