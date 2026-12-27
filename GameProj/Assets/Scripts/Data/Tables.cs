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
        /// <summary>19 篇：职业（profession，一行一个职业）；开局三选一，只决定起始物品。</summary>
        public static readonly Dictionary<int, Profession> Professions = new Dictionary<int, Profession>();
        public static Profession Profession(int id) => Professions.TryGetValue(id, out var v) ? v : null;
        public static List<Profession> SortedProfessions()
        {
            var list = new List<Profession>(Professions.Values);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }
        public static readonly List<Cook> Cooks = new List<Cook>();
        static readonly Dictionary<int, Cook> _cooksById = new Dictionary<int, Cook>();
        public static Cook Cook(int id) => _cooksById.TryGetValue(id, out var v) ? v : null;
        /// <summary>炼金配方（alchemy）：与 cook 一起归一化进 RecipeRegistry。</summary>
        public static readonly List<Alchemy> Alchemies = new List<Alchemy>();
        static readonly Dictionary<int, Alchemy> _alchemiesById = new Dictionary<int, Alchemy>();
        public static Alchemy Alchemy(int id) => _alchemiesById.TryGetValue(id, out var v) ? v : null;
        /// <summary>锻造配方（forge）：与 cook/alchemy 一起归一化进 RecipeRegistry。</summary>
        public static readonly List<Forge> Forges = new List<Forge>();
        static readonly Dictionary<int, Forge> _forgesById = new Dictionary<int, Forge>();
        public static Forge Forge(int id) => _forgesById.TryGetValue(id, out var v) ? v : null;
        static readonly Dictionary<int, Craft> _craftsById = new Dictionary<int, Craft>();
        public static Craft Craft(int id) => _craftsById.TryGetValue(id, out var v) ? v : null;
        public static readonly List<Proficiency> Proficiencies = new List<Proficiency>();
        /// <summary>13 篇：成长线（skill_line，一行一条）；按 id 升序的列表用于状态页成长线列表。</summary>
        public static readonly Dictionary<int, SkillLine> SkillLines = new Dictionary<int, SkillLine>();
        public static SkillLine SkillLine(int id) => SkillLines.TryGetValue(id, out var v) ? v : null;
        static readonly Dictionary<int, Dictionary<int, Proficiency>> _profByLine = new Dictionary<int, Dictionary<int, Proficiency>>();
        public static Proficiency Prof(int lineId, int level)
            => _profByLine.TryGetValue(lineId, out var byLv) && byLv.TryGetValue(level, out var p) ? p : null;
        public static List<SkillLine> SortedSkillLines()
        {
            var list = new List<SkillLine>(SkillLines.Values);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }
        public static readonly Dictionary<int, Npc> Npcs = new Dictionary<int, Npc>();
        /// <summary>event：**一次到访**（谁演、形态、起步预算、期望、带来的货）——03 篇</summary>
        public static readonly Dictionary<int, Event> Events = new Dictionary<int, Event>();
        /// <summary>对话（`dialogue` 表，§3.21 骨架）：`event.dialogue_arrive` 指向这里。</summary>
        public static readonly Dictionary<int, Game.Data.Dialogue> Dialogues = new Dictionary<int, Game.Data.Dialogue>();
        public static Game.Data.Dialogue DialogueOf(int id) => Dialogues.TryGetValue(id, out var v) ? v : null;
        /// <summary>17 篇：环境状态（`env_state`，一行一个状态；固定按日期段、随机按权重抽取）。</summary>
        public static readonly Dictionary<int, EnvState> EnvStates = new Dictionary<int, EnvState>();
        public static EnvState EnvState(int id) => EnvStates.TryGetValue(id, out var v) ? v : null;
        /// <summary>17 篇：环境效果（`env_effect`，一行一个效果）；按 env_id 分组、id 升序。</summary>
        static readonly Dictionary<int, List<EnvEffect>> _envEffectsByEnv = new Dictionary<int, List<EnvEffect>>();
        static readonly List<EnvEffect> EmptyEnvEffects = new List<EnvEffect>();
        public static List<EnvEffect> EnvEffectsOf(int envId)
            => _envEffectsByEnv.TryGetValue(envId, out var v) ? v : EmptyEnvEffects;
        /// <summary>11 篇（2026-12-22）：对话台词（`dialogue_line`，**一句一行**）。按对话 id 分组、order 升序。</summary>
        public static readonly Dictionary<int, DialogueLine> DialogueLines = new Dictionary<int, DialogueLine>();
        static readonly Dictionary<int, List<DialogueLine>> _linesByDialogue = new Dictionary<int, List<DialogueLine>>();
        static readonly List<DialogueLine> EmptyLines = new List<DialogueLine>();
        public static List<DialogueLine> LinesOfDialogue(int dialogueId)
            => _linesByDialogue.TryGetValue(dialogueId, out var v) ? v : EmptyLines;
        /// <summary>11 篇：对话选项（`dialogue_option`，§3.22）。按对话 id 分组、order 升序。</summary>
        public static readonly Dictionary<int, DialogueOption> DialogueOptions = new Dictionary<int, DialogueOption>();
        static readonly Dictionary<int, List<DialogueOption>> _optionsByDialogue = new Dictionary<int, List<DialogueOption>>();
        static readonly List<DialogueOption> EmptyOptions = new List<DialogueOption>();
        public static List<DialogueOption> OptionsOfDialogue(int dialogueId)
            => _optionsByDialogue.TryGetValue(dialogueId, out var v) ? v : EmptyOptions;
        /// <summary>11 篇：好感度档位（`affection`，§3.14）。按 npc 分组、need 升序。</summary>
        public static readonly List<Affection> Affections = new List<Affection>();
        static readonly Dictionary<int, List<Affection>> _affectionsByNpc = new Dictionary<int, List<Affection>>();
        static readonly List<Affection> EmptyAffections = new List<Affection>();
        public static List<Affection> AffectionsOf(int npcId)
            => _affectionsByNpc.TryGetValue(npcId, out var v) ? v : EmptyAffections;
        /// <summary>11 篇：派系（`faction`，§3.15）。16 篇落表前先用名字与归属。</summary>
        public static readonly Dictionary<int, Faction> Factions = new Dictionary<int, Faction>();
        public static Faction FactionOf(int id) => Factions.TryGetValue(id, out var v) ? v : null;
        /// <summary>16 篇：势力声望节点效果（`faction_tier`，§3.15b）；按当前势力声望派生生效。</summary>
        public static readonly List<FactionTier> FactionTiers = new List<FactionTier>();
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

        // ── SY-19 夜晚行动（15 篇第五版）──
        public static readonly Dictionary<int, Explorer> Explorers = new Dictionary<int, Explorer>();
        public static readonly List<ExpeditionSpot> ExpeditionSpots = new List<ExpeditionSpot>();
        static readonly Dictionary<int, ExpeditionSpot> _spotsById = new Dictionary<int, ExpeditionSpot>();
        public static ExpeditionSpot Spot(int id) => _spotsById.TryGetValue(id, out var v) ? v : null;
        public static readonly List<ExpeditionEvent> ExpeditionEvents = new List<ExpeditionEvent>();
        static readonly Dictionary<int, ExpeditionEvent> _expeditionEventsById = new Dictionary<int, ExpeditionEvent>();
        public static ExpeditionEvent ExpeditionEvent(int id) => _expeditionEventsById.TryGetValue(id, out var v) ? v : null;
        public static readonly List<ExpeditionPool> ExpeditionPools = new List<ExpeditionPool>();
        static readonly Dictionary<int, List<ExpeditionPool>> _poolsByEvent = new Dictionary<int, List<ExpeditionPool>>();
        public static List<ExpeditionPool> PoolsOfEvent(int eventId)
            => _poolsByEvent.TryGetValue(eventId, out var v) ? v : EmptyExpeditionPools;
        static readonly List<ExpeditionPool> EmptyExpeditionPools = new List<ExpeditionPool>();
        public static readonly List<ExpeditionStrategy> ExpeditionStrategies = new List<ExpeditionStrategy>();
        static readonly Dictionary<string, List<ExpeditionStrategy>> _strategiesByKind = new Dictionary<string, List<ExpeditionStrategy>>();
        public static List<ExpeditionStrategy> StrategiesForKind(string kind)
            => !string.IsNullOrEmpty(kind) && _strategiesByKind.TryGetValue(kind, out var v) ? v : EmptyStrategies;
        static readonly List<ExpeditionStrategy> EmptyStrategies = new List<ExpeditionStrategy>();
        public static Explorer PlayerExplorer { get; private set; }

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
        /// <summary>npc_art_layout：立绘资源名 → 显示覆盖（缩放/偏移；缺行＝跟全局）</summary>
        public static readonly Dictionary<string, NpcArtLayout> ArtLayouts = new Dictionary<string, NpcArtLayout>();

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
            foreach (var r in TableLoader.Load<ProfessionTable>("profession").rows) Professions[r.Id] = r;
            foreach (var r in TableLoader.Load<CookTable>("cook").rows) { Cooks.Add(r); _cooksById[r.Id] = r; }
            foreach (var r in TableLoader.Load<AlchemyTable>("alchemy").rows) { Alchemies.Add(r); _alchemiesById[r.Id] = r; }
            foreach (var r in TableLoader.Load<ForgeTable>("forge").rows) { Forges.Add(r); _forgesById[r.Id] = r; }
            foreach (var r in TableLoader.Load<ProficiencyTable>("proficiency").rows)
            {
                Proficiencies.Add(r);
                if (!_profByLine.TryGetValue(r.LineId, out var byLv))
                {
                    byLv = new Dictionary<int, Proficiency>();
                    _profByLine[r.LineId] = byLv;
                }
                byLv[r.Level] = r;
            }
            foreach (var r in TableLoader.Load<SkillLineTable>("skill_line").rows) SkillLines[r.Id] = r;
            foreach (var r in TableLoader.Load<NpcTable>("npc").rows) Npcs[r.Id] = r;
            foreach (var r in TableLoader.Load<EventTable>("event").rows) Events[r.Id] = r;
            foreach (var r in TableLoader.Load<EnvStateTable>("env_state").rows) EnvStates[r.Id] = r;
            foreach (var r in TableLoader.Load<EnvEffectTable>("env_effect").rows)
            {
                if (!_envEffectsByEnv.TryGetValue(r.EnvId, out var el))
                {
                    el = new List<EnvEffect>(); _envEffectsByEnv[r.EnvId] = el;
                }
                el.Add(r);
            }
            foreach (var kv in _envEffectsByEnv)
                kv.Value.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var r in TableLoader.Load<DialogueTable>("dialogue").rows) Dialogues[r.Id] = r;
            // 11 篇：对话台词（一句一行）
            foreach (var r in TableLoader.Load<DialogueLineTable>("dialogue_line").rows)
            {
                DialogueLines[r.Id] = r;
                if (!_linesByDialogue.TryGetValue(r.DialogueId, out var ll))
                {
                    ll = new List<DialogueLine>(); _linesByDialogue[r.DialogueId] = ll;
                }
                ll.Add(r);
            }
            foreach (var kv in _linesByDialogue)
                kv.Value.Sort((a, b) => { var c = a.Order.CompareTo(b.Order); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            // 11 篇：对话选项 / 好感度档位 / 派系
            foreach (var r in TableLoader.Load<DialogueOptionTable>("dialogue_option").rows)
            {
                DialogueOptions[r.Id] = r;
                if (!_optionsByDialogue.TryGetValue(r.DialogueId, out var ol))
                {
                    ol = new List<DialogueOption>(); _optionsByDialogue[r.DialogueId] = ol;
                }
                ol.Add(r);
            }
            foreach (var kv in _optionsByDialogue)
                kv.Value.Sort((a, b) => { var c = a.Order.CompareTo(b.Order); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            foreach (var r in TableLoader.Load<AffectionTable>("affection").rows)
            {
                Affections.Add(r);
                if (!_affectionsByNpc.TryGetValue(r.NpcId, out var al))
                {
                    al = new List<Affection>(); _affectionsByNpc[r.NpcId] = al;
                }
                al.Add(r);
            }
            foreach (var kv in _affectionsByNpc) kv.Value.Sort((a, b) => a.Need.CompareTo(b.Need));
            foreach (var r in TableLoader.Load<FactionTable>("faction").rows) Factions[r.Id] = r;
            foreach (var r in TableLoader.Load<FactionTierTable>("faction_tier").rows) FactionTiers.Add(r);
            foreach (var r in TableLoader.Load<LevelTable>("level").rows) Levels.Add(r);
            Levels.Sort((a, b) => a.DayFrom.CompareTo(b.DayFrom));
            foreach (var r in TableLoader.Load<GlobalTable>("global").rows) Globals[r.Id] = r.Value;
            foreach (var r in TableLoader.Load<ExplorerTable>("explorer").rows)
            {
                Explorers[r.Id] = r;
                if (r.IsPlayer == 1) PlayerExplorer = r;
            }
            foreach (var r in TableLoader.Load<ExpeditionSpotTable>("expedition_spot").rows)
            {
                ExpeditionSpots.Add(r); _spotsById[r.Id] = r;
            }
            ExpeditionSpots.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var r in TableLoader.Load<ExpeditionEventTable>("expedition_event").rows)
            {
                ExpeditionEvents.Add(r); _expeditionEventsById[r.Id] = r;
            }
            foreach (var r in TableLoader.Load<ExpeditionPoolTable>("expedition_pool").rows)
            {
                ExpeditionPools.Add(r);
                if (!_poolsByEvent.TryGetValue(r.EventId, out var list))
                {
                    list = new List<ExpeditionPool>(); _poolsByEvent[r.EventId] = list;
                }
                list.Add(r);
            }
            foreach (var kv in _poolsByEvent) kv.Value.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var r in TableLoader.Load<ExpeditionStrategyTable>("expedition_strategy").rows)
            {
                ExpeditionStrategies.Add(r);
                if (!_strategiesByKind.TryGetValue(r.Kind ?? "", out var sl))
                {
                    sl = new List<ExpeditionStrategy>(); _strategiesByKind[r.Kind ?? ""] = sl;
                }
                sl.Add(r);
            }
            foreach (var kv in _strategiesByKind) kv.Value.Sort((a, b) => a.ActionCost != b.ActionCost ? a.ActionCost.CompareTo(b.ActionCost) : a.Id.CompareTo(b.Id));
            foreach (var r in TableLoader.Load<TagColorTable>("tag_color").rows) TagColors[r.Id] = r;
            foreach (var r in TableLoader.Load<ItemKindTable>("item_kind").rows) ItemKinds[r.Kind] = r;
            foreach (var r in TableLoader.Load<UiThemeTable>("ui_theme").rows) Theme[r.Key] = r;
            foreach (var r in TableLoader.Load<UiLayoutTable>("ui_layout").rows) Layout[r.Key] = r;
            foreach (var r in TableLoader.Load<UiTextTable>("ui_text").rows) Text[r.Key] = r.Text;
            foreach (var r in TableLoader.Load<NpcArtLayoutTable>("npc_art_layout").rows) ArtLayouts[r.Art] = r;

            UnityEngine.Debug.Log($"[Tables] 载入完成：物品 {Items.Count} · 品质 {Qualities.Count} · 人物 {Npcs.Count} · " +
                                  $"事件 {Events.Count} · 等级 {Levels.Count} · 全局 {Globals.Count} · 标签色 {TagColors.Count} · " +
                                  $"类型字典 {ItemKinds.Count} · " +
                                  $"使用配置 {ItemEffects.Count} · 主题 {Theme.Count} · 版式 {Layout.Count} · 文案 {Text.Count} · " +
                                  $"玩法 {Crafts.Count} · 烹饪配方 {Cooks.Count} · 炼金配方 {Alchemies.Count} · 锻造配方 {Forges.Count} · " +
                                  $"成长线 {SkillLines.Count} · 熟练度 {Proficiencies.Count}");
            UnityEngine.Debug.Log($"[Tables] 夜晚行动：探险者 {Explorers.Count} · 地点 {ExpeditionSpots.Count} · 事件 {ExpeditionEvents.Count} · 产出池 {ExpeditionPools.Count} · 策略 {ExpeditionStrategies.Count}");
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

        /// <summary>某张立绘的显示覆盖（`npc_art_layout`）；没有就返回 null（＝跟全局）。</summary>
        public static NpcArtLayout ArtLayout(string art)
            => string.IsNullOrEmpty(art) ? null : (ArtLayouts.TryGetValue(art, out var v) ? v : null);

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
