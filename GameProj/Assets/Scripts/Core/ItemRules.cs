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
        public const string MagicPouch = "magic_pouch";

        // ---------- 容器与收容 ----------

        public static bool HasTag(Item def, string tag)
            => def?.Tags != null && def.Tags.Contains(tag);

        /// <summary>
        /// 详情卡上的方括号标签——**只出 `tags`**：类型另有「类型 〈中文〉」一行，不再把 `kind` 塞进来重复一遍
        /// （本人 2026-12-12：原来 `[signboard]` 与「类型 招牌」是同一件事写两遍）。
        /// 名字读 `tag_color.cn`（`[magic]` → `[魔法]`）；没登记的标签按原值保留，
        /// 但**没登记又正好是个 `item.kind` 的跳过**——卡片上不留英文原始值。
        /// </summary>
        public static string TagsOf(Item def)
        {
            if (def?.Tags == null) return "";
            var sb = new System.Text.StringBuilder();
            var seen = new List<string>();
            foreach (var t in def.Tags)
            {
                if (string.IsNullOrEmpty(t) || seen.Contains(t)) continue;
                seen.Add(t);
                if (t == def.Kind) continue;                                     // 类型已单独一行
                var row = Tables.TagColorOf(t);
                if (row != null && !string.IsNullOrEmpty(row.Cn))
                {
                    sb.Append('[').Append(row.Cn).Append("] ");
                    continue;
                }
                if (Tables.ItemKinds.ContainsKey(t)) continue;                    // 是个 kind 却没登记中文 → 宁可不显示
                sb.Append('[').Append(t).Append("] ");                            // 没登记的标签保留原值
            }
            return sb.ToString().TrimEnd();
        }

        /// <summary>**是不是容器只看 `is_container`**（本人 2026-12-08：不再看 `inner_grid` 非空、也不再看 `slot_kinds`）。</summary>
        public static bool IsContainer(Item def) => def != null && def.IsContainer;

        // ---------- SY-19 小队背包收容（15 篇第五版：写死「全收物品、拒收 storage」） ----------

        /// <summary>
        /// 是不是储藏类：`kind == "storage"` 或 `container_kind == "storage"`。
        /// 15 篇：小队背包拒收 storage（既拒收储藏类容器本身，也不让它进小队背包）。
        /// </summary>
        public static bool IsStorage(Item def)
            => def != null && (def.Kind == "storage" || def.ContainerKind == "storage");

        /// <summary>
        /// 小队背包收容判定（写死，不读 `accept_kind`/`reject_kind`）：物品实例合法且不是 storage → 收；其余拒收。
        /// 存放位置/连片空格由 `ZoneMap` 另行判定（沿用 02 篇）。
        /// </summary>
        public static bool SquadBagAccepts(ItemInstance it)
            => it != null && it.Def != null && !IsStorage(it.Def);

        /// <summary>
        /// 清单命中判定（`accept_kind` / `reject_kind` 共用）：`*` 通配；
        /// 否则按 **kind / sub_kind / tags / container_kind** 比。
        /// </summary>
        public static bool ListHits(List<string> list, Item item)
        {
            if (list == null || list.Count == 0 || item == null) return false;
            foreach (var k in list)
            {
                if (string.IsNullOrWhiteSpace(k)) continue;
                if (k == "*") return true;
                if (k == item.Kind) return true;
                if (!string.IsNullOrEmpty(item.ContainerKind) && k == item.ContainerKind) return true;
                if (HasTag(item, k)) return true;
            }
            return false;
        }

        /// <summary>
        /// **能不能放进这件容器**（本人 2026-12-08 定的三步）：
        /// ① 目标不是容器 → 拒；② 命中 `reject_kind` → 拒（**优先**）；③ `accept_kind` 空 或 命中 `*`/具体项 → 收，否则拒。
        /// 魔法物品不再有代码级特例，**收不收全看配置**。
        /// </summary>
        public static bool TryEnter(Item container, Item item, out string reason)
        {
            reason = null;
            if (!IsContainer(container) || item == null) { reason = "这里放不下这个东西"; return false; }
            if (ListHits(container.RejectKind, item)) { reason = "「" + item.Name + "」不能放进" + container.Name; return false; }
            if (container.AcceptKind == null || container.AcceptKind.Count == 0) return true;      // 留空 = 全收
            if (ListHits(container.AcceptKind, item)) return true;
            reason = container.Name + "装不了这类东西";
            return false;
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
        public static float ParamFloat(string p, string key, float fallback = 0f)
            => ParseParams(p).TryGetValue(key, out var v)
               && float.TryParse(v, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : fallback;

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
                if (t == target.Kind) return true;
                if (HasTag(target, t)) return true;
            }
            return false;
        }

        /// <summary>找到"这件施加源能作用到那件对象"的那条配置（按 id 升序取第一条）。</summary>
        public static ItemEffect EnchantFor(Item source, Item target)
        {
            if (source == null || target == null) return null;
            // 附魔只能由明确配置了 enchant 效果的附魔道具发起，目标只按该效果的 target_kind 匹配
            // （附魔石配的是 weapon／armor）；use 效果和普通食材、料理不能因此变成附魔。
            foreach (var e in Tables.EffectsOf(source.Id))
            {
                if (e.UseKind != "enchant") continue;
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
                case Zone.Signboard:
                    return Zone.Floor;                                     // 招牌位 → 取下回店铺主物品栏（05 篇）
                case Zone.Floor:
                    return lastOpenedContainer ?? Zone.Counter;            // 主物品栏 → 最近打开的容器，没有就上台面
                default:
                    blocked = "这里不支持快捷移动";
                    return from;
            }
        }
    }
}
