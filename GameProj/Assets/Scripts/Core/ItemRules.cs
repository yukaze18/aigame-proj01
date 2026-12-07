using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>
    /// **物品与容器的规则**（本人 2026-12-07 六版口径）：容器收容判定、容量与消耗、使用配置查询、
    /// 区域整理排序、Ctrl 快捷移动分派。纯逻辑、不碰界面。
    /// 规则唯一源：[02 篇](../../../../策划/功能文档/02-物品系统与背包·储藏区.md)。
    /// </summary>
    public static class ItemRules
    {
        public const string TagMagic = "magic";
        public const string ContainerSlot = "container";      // slot_kinds 里"能被装进容器"这个值
        public const string MagicPouch = "magic_pouch";

        // ---------- 容器与收容 ----------

        public static bool HasTag(Item def, string tag)
            => def?.Tags != null && def.Tags.Contains(tag);

        /// <summary>详情卡上的方括号标签（kind / sub_kind / tags 合成，可重叠多类）。</summary>
        public static string TagsOf(Item def)
        {
            if (def == null) return "";
            var list = new List<string>();
            void Add(string s) { if (!string.IsNullOrEmpty(s) && !list.Contains(s)) list.Add(s); }
            if (def.Tags != null) foreach (var t in def.Tags) Add(t);
            Add(def.Kind);
            Add(def.SubKind);
            var sb = new System.Text.StringBuilder();
            foreach (var t in list) sb.Append('[').Append(t).Append("] ");
            return sb.ToString().TrimEnd();
        }

        /// <summary>是不是容器（有 inner_grid）。</summary>
        public static bool IsContainer(Item def)
            => def != null && !string.IsNullOrEmpty(def.InnerGrid);

        /// <summary>能不能被放进容器：`slot_kinds` 含 `container`（默认不含 = 进不了任何容器）。</summary>
        public static bool CanEnterAnyContainer(Item def)
            => def != null && def.SlotKinds != null && def.SlotKinds.Contains(ContainerSlot);

        /// <summary>容器的 `accept_kind` 白名单：`*` = 除魔法物品外都收；否则命中标签 / kind / sub_kind 才收。</summary>
        public static bool Accepts(Item container, Item item)
        {
            if (container?.AcceptKind == null || container.AcceptKind.Count == 0) return false;
            foreach (var k in container.AcceptKind)
            {
                if (k == "*") return true;
                if (item == null) continue;
                if (k == item.Kind || k == item.SubKind) return true;
                if (HasTag(item, k)) return true;
            }
            return false;
        }

        /// <summary>
        /// 把 <paramref name="item"/> 放进容器 <paramref name="container"/> 行不行。
        /// 三条按顺序判：**魔法物品只能进魔法口袋** → **能不能被装进容器** → **容器收不收它**。
        /// 不行时 <paramref name="reason"/> 就是要飘的那句话。
        /// </summary>
        public static bool TryEnter(Item container, Item item, out string reason)
        {
            reason = null;
            if (!IsContainer(container) || item == null) { reason = "这里放不下这个东西"; return false; }

            var isMagic = HasTag(item, TagMagic);
            var isPouch = container.ContainerKind == MagicPouch;
            if (isMagic && !isPouch) { reason = "魔法物品只能放进魔法口袋"; return false; }
            if (!isMagic && isPouch) { reason = "魔法口袋只装魔法物品"; return false; }

            if (!CanEnterAnyContainer(item)) { reason = "这个东西进不了容器"; return false; }
            if (!Accepts(container, item)) { reason = "这个容器装不下它"; return false; }
            return true;
        }

        // ---------- 使用配置与容量 ----------

        public static List<ItemEffect> EffectsOf(int itemId) => Tables.EffectsOf(itemId);

        public static ItemEffect EffectOf(int itemId, string useKind)
        {
            foreach (var e in Tables.EffectsOf(itemId))
                if (e.UseKind == useKind) return e;
            return null;
        }

        /// <summary>`effect_params`（`k=v; k=v`）→ 字典。</summary>
        public static Dictionary<string, string> ParseParams(string p)
        {
            var d = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(p)) return d;
            foreach (var token in p.Split(';', '；'))
            {
                var t = token.Trim();
                if (t.Length == 0) continue;
                var i = t.IndexOf('=');
                if (i <= 0) continue;
                d[t.Substring(0, i).Trim().ToLowerInvariant()] = t.Substring(i + 1).Trim();
            }
            return d;
        }

        public static int ParamInt(string p, string key, int fallback = 0)
            => ParseParams(p).TryGetValue(key, out var v) && int.TryParse(v, out var n) ? n : fallback;

        /// <summary>一次施加消耗多少容量（按物品配：同源对不同目标可以不一样）。</summary>
        public static int CostOf(ItemEffect e) => e == null ? 0 : ParamInt(e.EffectParams, "cost", 0);

        /// <summary>施加源够不够扣（不够就飘字）。</summary>
        public static bool HasChargeFor(ItemInstance src, ItemEffect e)
            => src != null && src.Charge >= CostOf(e);

        /// <summary>扣容量；扣到 0 留成"空壳"（物品不消失，本人 2026-12-07）。</summary>
        public static bool SpendCharge(ItemInstance src, ItemEffect e)
        {
            if (!HasChargeFor(src, e)) return false;
            src.Charge -= CostOf(e);
            if (src.Charge < 0) src.Charge = 0;
            return true;
        }

        public static bool IsShell(ItemInstance it) => it != null && it.Def != null
            && it.Def.ChargeMax > 0 && it.Charge <= 0;

        // ---------- 容器装备与外出携带（02 篇《容器装备与外出携带规则》） ----------

        /// <summary>当前**装备中的容器**（装备位起步 1 个，所以最多取到一件）。</summary>
        public static ItemInstance EquippedContainer(DemoState s)
        {
            if (s == null) return null;
            foreach (var it in s.Items)
                if (it.Equipped && IsContainer(it.Def)) return it;
            return null;
        }

        /// <summary>
        /// **携带区**：外出场景里"装备中的容器的内部"就是携带区。
        /// 没装备容器 → 没有携带区（`cols=rows=0`）。
        /// </summary>
        public static bool CarryArea(DemoState s, out int cols, out int rows)
        {
            cols = rows = 0;
            var c = EquippedContainer(s);
            if (c?.Def == null || string.IsNullOrEmpty(c.Def.InnerGrid)) return false;
            Tables.ParseSize(c.Def.InnerGrid, out cols, out rows);
            return cols > 0 && rows > 0;
        }

        /// <summary>**带回来的唯一途径**：东西得在装备中的容器里（02 篇写死）。</summary>
        public static bool CanBringBack(DemoState s, ItemInstance it)
        {
            if (s == null || it == null) return false;
            var c = EquippedContainer(s);
            return c != null && it.Zone == Zone.Bag && it.Parent == c.Id;
        }

        /// <summary>带上路的东西清单（外出回来时"跟着走"的那些）。</summary>
        public static List<ItemInstance> CarryList(DemoState s)
        {
            var list = new List<ItemInstance>();
            if (s == null) return list;
            var c = EquippedContainer(s);
            if (c == null) return list;
            foreach (var it in s.Items) if (it.Zone == Zone.Bag && it.Parent == c.Id) list.Add(it);
            return list;
        }

        // ---------- 区域整理 ----------

        /// <summary>
        /// 「整理物品」的**排序**（本人 2026-12-07）：按**外接矩形面积从大到小**，同面积按 `item.id` 升序。
        /// 落位由 `ZoneMap.TidyInto` 从左上角逐格找连片空位。
        /// </summary>
        public static List<ItemInstance> TidyOrder(List<ItemInstance> items)
        {
            var list = new List<ItemInstance>(items);
            list.Sort((a, b) =>
            {
                var areaA = a.Shape.BoxArea;
                var areaB = b.Shape.BoxArea;
                if (areaA != areaB) return areaB.CompareTo(areaA);
                var idA = a.Def != null ? a.Def.Id : 0;
                var idB = b.Def != null ? b.Def.Id : 0;
                return idA.CompareTo(idB);
            });
            return list;
        }

        // ---------- 物品间交互（附魔／施加） ----------

        /// <summary>`target_kind` 匹配对象：可以是 **标签 / kind / sub_kind**，逗号分隔，命中任一即算。</summary>
        public static bool TargetMatches(string targetKind, Item target)
        {
            if (target == null || string.IsNullOrEmpty(targetKind)) return false;
            if (targetKind == "self") return true;
            if (targetKind == "none") return false;
            foreach (var k in targetKind.Split(',', '，', '|'))
            {
                var t = k.Trim();
                if (t.Length == 0) continue;
                if (t == target.Kind || t == target.SubKind) return true;
                if (HasTag(target, t)) return true;
            }
            return false;
        }

        /// <summary>找到"这件施加源能作用到那件对象"的那条配置（按 id 升序取第一条）。</summary>
        public static ItemEffect EnchantFor(Item source, Item target)
        {
            if (source == null || target == null) return null;
            foreach (var e in Tables.EffectsOf(source.Id))
            {
                if (e.UseKind != "enchant" && e.UseKind != "use") continue;
                if (TargetMatches(e.TargetKind, target)) return e;
            }
            return null;
        }

        /// <summary>把效果写进目标（现在做 `add_attr`；钱的增减由界面层管）。返回给玩家看的一句话。</summary>
        public static string ApplyEffect(ItemEffect e, ItemInstance target)
        {
            if (e == null || target == null) return "";
            switch (e.EffectType)
            {
                case "add_attr":
                    var attr = ParseParams(e.EffectParams).TryGetValue("attr", out var a) && a.Length > 0 ? a : "attr";
                    var val = ParamInt(e.EffectParams, "value", 1);
                    var cur = target.Attrs.TryGetValue(attr, out var c) ? c : 0;
                    target.Attrs[attr] = cur + val;
                    return attr + " +" + val;
                case "grant_money":
                    return "钱 +" + ParamInt(e.EffectParams, "value", 0);
                case "notify":
                    // 只飘一句话，不改任何数（药水这类"先占位、效果以后拓展"的用它）
                    return ParseParams(e.EffectParams).TryGetValue("text", out var msg) && msg.Length > 0 ? msg : "已使用";
                default:
                    return e.EffectType;
            }
        }

        // ---------- Ctrl 快捷移动（店铺场景） ----------

        /// <summary>
        /// **Ctrl＋左键**的去处（02 篇《快捷移动规则》，分派表属于**店铺场景**；新场景各自补表）。
        /// </summary>
        public static Zone CtrlDestination(Zone from, bool isNpcGoods, Zone? lastOpenedContainer,
                                           out string blocked)
        {
            blocked = null;
            switch (from)
            {
                case Zone.Npc:
                    return Zone.Counter;                                  // 客人的货 → 摆上台面
                case Zone.Counter:
                    return isNpcGoods ? Zone.Npc : Zone.Floor;             // 台面：客人的回他那、自己的回主物品栏
                case Zone.Bag:
                    return Zone.Floor;                                     // 容器里 → 取出来
                case Zone.Display:
                    return Zone.Floor;                                     // 展示柜 → 玩家的货归位
                case Zone.Trash:
                    return Zone.Floor;                                     // 垃圾桶 → 取回
                case Zone.Floor:
                    return lastOpenedContainer ?? Zone.Counter;            // 主物品栏 → 最近打开的容器，没有就上台面
                default:
                    blocked = "这里不支持快捷移动";
                    return from;
            }
        }
    }
}
