using System.Collections.Generic;
using Game.Data;

namespace Game.Data
{
    /// <summary>
    /// 表门面：加载所有表、建索引、给上层提供只读查询。**规则数字一律从这里来，不写死在代码里。**
    /// 表清单与字段以 <c>GameProj/DataTables/表结构.md</c> 为准；改表后跑 <c>Tools/export-tables.py</c>。
    /// </summary>
    public static class Tables
    {
        public static readonly Dictionary<int, Item> Items = new Dictionary<int, Item>();
        public static readonly Dictionary<int, Quality> Qualities = new Dictionary<int, Quality>();
        public static readonly List<Craft> Crafts = new List<Craft>();
        public static readonly List<Cook> Cooks = new List<Cook>();
        static readonly Dictionary<int, Cook> _cooksById = new Dictionary<int, Cook>();
        public static Cook Cook(int id) => _cooksById.TryGetValue(id, out var v) ? v : null;
        /// <summary>炼金配方（alchemy）：与 cook 一起归一化进 RecipeRegistry。</summary>
        public static readonly List<Alchemy> Alchemies = new List<Alchemy>();
        static readonly Dictionary<int, Alchemy> _alchemiesById = new Dictionary<int, Alchemy>();
        public static Alchemy Alchemy(int id) => _alchemiesById.TryGetValue(id, out var v) ? v : null;
        static readonly Dictionary<int, Craft> _craftsById = new Dictionary<int, Craft>();
        public static Craft Craft(int id) => _craftsById.TryGetValue(id, out var v) ? v : null;
        public static readonly List<Proficiency> Proficiencies = new List<Proficiency>();
        public static readonly Dictionary<int, Npc> Npcs = new Dictionary<int, Npc>();
        /// <summary>event：**一次到访**（谁演、形态、起步预算、期望、带来的货）——03 篇</summary>
        public static readonly Dictionary<int, Event> Events = new Dictionary<int, Event>();
        /// <summary>对话（`dialogue` 表，§3.21 骨架）：`event.dialogue_arrive` 指向这里。</summary>
        public static readonly Dictionary<int, Game.Data.Dialogue> Dialogues = new Dictionary<int, Game.Data.Dialogue>();
        public static Game.Data.Dialogue DialogueOf(int id) => Dialogues.TryGetValue(id, out var v) ? v : null;
        /// <summary>tag_color：标签名 → 颜色（面板上 [标签] 用它的色与中文名；**物品名不带色**，两者一眼分得开）</summary>
        public static readonly Dictionary<string, TagColor> TagColors = new Dictionary<string, TagColor>();
        public static TagColor TagColorOf(string tag)
            => !string.IsNullOrEmpty(tag) && TagColors.TryGetValue(tag, out var v) ? v : null;

        /// <summary>item_kind：物品类型字典（`kind` → 中文名／说明）。**界面显示类型名只读这里，代码里不再写死**</summary>
        public static readonly Dictionary<string, ItemKind> ItemKinds = new Dictionary<string, ItemKind>();

        /// <summary>类型的中文名（读 `item_kind.cn`；没登记就退回原值，方便一眼看出是哪张表缺行）。</summary>
        public static string KindCnOf(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return "";
            return ItemKinds.TryGetValue(kind, out var v) && !string.IsNullOrEmpty(v.Cn) ? v.Cn : kind;
        }

        /// <summary>level：**店铺等级**（一行一个等级；`day_from` 决定从第几天起生效）——2026-12-10 替代逐天的 `day` 表</summary>
        public static readonly List<Level> Levels = new List<Level>();
        /// <summary>global：全局参数（key → value 字符串；房租的起点／递增比例／周期都在这）</summary>
        public static readonly Dictionary<string, string> Globals = new Dictionary<string, string>();

        /// <summary>今天的店铺等级：`day_from ≤ 今天` 里**最大的那一行**（没有就 null）。**不做按天特判**。</summary>
        public static Level LevelFor(int day)
        {
            Level best = null;
            foreach (var r in Levels)
                if (r.DayFrom <= day && (best == null || r.DayFrom > best.DayFrom)) best = r;
            return best;
        }

        public static int GInt(string key, int fallback)
            => Globals.TryGetValue(key, out var v) && int.TryParse(v, out var n) ? n : fallback;

        public static float GFloat(string key, float fallback)
            => Globals.TryGetValue(key, out var v)
               && float.TryParse(v, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : fallback;
        /// <summary>item_effect：效果 id → 行（使用类型 / 对象类型 / 效果参数）</summary>
        public static readonly Dictionary<int, ItemEffect> ItemEffects = new Dictionary<int, ItemEffect>();
        /// <summary>item_effect 按物品分组：item_id → 它的使用配置（**按 id 升序，界面按这个顺序生效**）</summary>
        static readonly Dictionary<int, List<ItemEffect>> _effectsByItem = new Dictionary<int, List<ItemEffect>>();
        /// <summary>ui_theme：key → 行（颜色／字号／底图名）</summary>
        public static readonly Dictionary<string, UiTheme> Theme = new Dictionary<string, UiTheme>();
        /// <summary>ui_layout：区域 key → 行（坐标与格子）</summary>
        public static readonly Dictionary<string, UiLayout> Layout = new Dictionary<string, UiLayout>();

        public const string SceneShop = "shop";
        public const string SceneTrip = "trip";

        /// <summary>
        /// **区域由场景声明**（02 篇）：取某个场景的区域表。
        /// 留空的 `scene` 归店铺场景（老行为不变）。
        /// </summary>
        public static List<UiLayout> LayoutOf(string scene)
        {
            var list = new List<UiLayout>();
            foreach (var r in Layout.Values)
            {
                var s = string.IsNullOrEmpty(r.Scene) ? SceneShop : r.Scene;
                if (s == scene) list.Add(r);
            }
            return list;
        }

        /// <summary>这个 key 属于哪个场景（没写 = 店铺）。</summary>
        public static string SceneOf(string key)
            => Layout.TryGetValue(key, out var r) && !string.IsNullOrEmpty(r.Scene) ? r.Scene : SceneShop;
        /// <summary>ui_text：key → 界面原文</summary>
        public static readonly Dictionary<string, string> Text = new Dictionary<string, string>();

        static bool _loaded;

        public static void LoadAll()
        {
            if (_loaded) return;
            _loaded = true;

            foreach (var r in TableLoader.Load<ItemTable>("item").rows) Items[r.Id] = r;
            foreach (var r in TableLoader.Load<ItemEffectTable>("item_effect").rows)
            {
                ItemEffects[r.Id] = r;
                if (!_effectsByItem.TryGetValue(r.ItemId, out var list))
                {
                    list = new List<ItemEffect>();
                    _effectsByItem[r.ItemId] = list;
                }
                list.Add(r);
            }
            foreach (var kv in _effectsByItem) kv.Value.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var r in TableLoader.Load<QualityTable>("quality").rows) Qualities[r.Id] = r;
            foreach (var r in TableLoader.Load<CraftTable>("craft").rows) { Crafts.Add(r); _craftsById[r.Id] = r; }
            foreach (var r in TableLoader.Load<CookTable>("cook").rows) { Cooks.Add(r); _cooksById[r.Id] = r; }
            foreach (var r in TableLoader.Load<AlchemyTable>("alchemy").rows) { Alchemies.Add(r); _alchemiesById[r.Id] = r; }
            foreach (var r in TableLoader.Load<ProficiencyTable>("proficiency").rows) Proficiencies.Add(r);
            foreach (var r in TableLoader.Load<NpcTable>("npc").rows) Npcs[r.Id] = r;
            foreach (var r in TableLoader.Load<EventTable>("event").rows) Events[r.Id] = r;
            foreach (var r in TableLoader.Load<DialogueTable>("dialogue").rows) Dialogues[r.Id] = r;
            foreach (var r in TableLoader.Load<LevelTable>("level").rows) Levels.Add(r);
            Levels.Sort((a, b) => a.DayFrom.CompareTo(b.DayFrom));
            foreach (var r in TableLoader.Load<GlobalTable>("global").rows) Globals[r.Id] = r.Value;
            foreach (var r in TableLoader.Load<TagColorTable>("tag_color").rows) TagColors[r.Id] = r;
            foreach (var r in TableLoader.Load<ItemKindTable>("item_kind").rows) ItemKinds[r.Kind] = r;
            foreach (var r in TableLoader.Load<UiThemeTable>("ui_theme").rows) Theme[r.Key] = r;
            foreach (var r in TableLoader.Load<UiLayoutTable>("ui_layout").rows) Layout[r.Key] = r;
            foreach (var r in TableLoader.Load<UiTextTable>("ui_text").rows) Text[r.Key] = r.Text;

            UnityEngine.Debug.Log($"[Tables] 载入完成：物品 {Items.Count} · 品质 {Qualities.Count} · 人物 {Npcs.Count} · " +
                                  $"事件 {Events.Count} · 等级 {Levels.Count} · 全局 {Globals.Count} · 标签色 {TagColors.Count} · " +
                                  $"类型字典 {ItemKinds.Count} · " +
                                  $"使用配置 {ItemEffects.Count} · 主题 {Theme.Count} · 版式 {Layout.Count} · 文案 {Text.Count} · " +
                                  $"玩法 {Crafts.Count} · 烹饪配方 {Cooks.Count} · 炼金配方 {Alchemies.Count} · 熟练度 {Proficiencies.Count}");
        }

        public static string T(string key, string fallback = "")
            => Text.TryGetValue(key, out var v) ? v : fallback;

        public static Item Item(int id) => Items.TryGetValue(id, out var v) ? v : null;

        /// <summary>这件物品的全部使用配置（按 id 升序；没有就返回空表）。</summary>
        public static List<ItemEffect> EffectsOf(int itemId)
            => _effectsByItem.TryGetValue(itemId, out var v) ? v : EmptyEffects;

        static readonly List<ItemEffect> EmptyEffects = new List<ItemEffect>();

        /// <summary>这件物品有没有某种使用类型（例：`open` / `enchant` / `equip`）。</summary>
        public static bool HasUse(int itemId, string useKind)
        {
            foreach (var e in EffectsOf(itemId)) if (e.UseKind == useKind) return true;
            return false;
        }

        public static Quality Quality(int id) => Qualities.TryGetValue(id, out var v) ? v : null;
        public static Quality QualityByLevel(int level)
        {
            foreach (var q in Qualities.Values) if (q.Level == level) return q;
            return null;
        }

        public static Npc Npc(int id) => Npcs.TryGetValue(id, out var v) ? v : null;

        /// <summary>解析 `宽x高`（物品形状）。</summary>
        public static void ParseSize(string size, out int w, out int h)
        {
            w = 1; h = 1;
            if (string.IsNullOrWhiteSpace(size)) return;
            var parts = size.ToLowerInvariant().Split('x');
            if (parts.Length != 2) return;
            int.TryParse(parts[0].Trim(), out w);
            int.TryParse(parts[1].Trim(), out h);
            if (w < 1) w = 1;
            if (h < 1) h = 1;
        }

        /// <summary>一排空格格的像素长度（格数 × 边长 ＋ 间隙）。</summary>
        public static float SpanPx(UiLayout region, int count)
            => count * region.Cell + (count - 1) * region.Gap;
    }
}
