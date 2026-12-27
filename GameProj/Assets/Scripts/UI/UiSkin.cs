using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Data;

namespace Game.UI
{
    /// <summary>
    /// **UI 皮肤**：颜色 / 字号 / 底图 全部来自 `ui_theme` 表。
    ///
    /// 这一层就是"**以后能用正式版资源替换 UI**"的接缝：
    ///   · 表里 <c>sprite</c> 类键留空 → 代码走**色块**（现在）；
    ///   · 表里填上资源名（如 `UI/PanelFrame`）并把图放进 `Resources/UI/` → 代码**自动改用图**，一行代码都不用动。
    /// 同理物品图标走 `item.art`（留空用色块），字体走 `ui_theme.font_*`。
    /// </summary>
    public static class UiSkin
    {
        static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        static readonly Dictionary<int, Font> FontCache = new Dictionary<int, Font>();

        /// <summary>基准分辨率（`ui_theme.stage_w/stage_h`）——所有坐标按它写。</summary>
        public static Vector2 Stage
        {
            get
            {
                int w = ThemePx("stage_w", 1920), h = ThemePx("stage_h", 1080);
                return new Vector2(w < 320 ? 1920 : w, h < 240 ? 1080 : h);
            }
        }

        static UiTheme Row(string key) => Tables.Theme.TryGetValue(key, out var r) ? r : null;

        public static bool Has(string key) => Row(key) != null;

        /// <summary>颜色：`#RRGGBB`；解析不出来就用兜底色。</summary>
        public static Color ThemeColor(string key, Color fallback)
        {
            var row = Row(key);
            if (row == null || string.IsNullOrWhiteSpace(row.Value)) return fallback;
            return ColorUtility.TryParseHtmlString(row.Value.Trim(), out var c) ? c : fallback;
        }

        /// <summary>整数像素 / 字号。</summary>
        public static int ThemePx(string key, int fallback)
        {
            var row = Row(key);
            if (row == null || string.IsNullOrWhiteSpace(row.Value)) return fallback;
            return int.TryParse(row.Value.Trim(), out var v) ? v : fallback;
        }

        /// <summary>小数（ratio / 偏移等）；解析不出来就用兜底值。</summary>
        public static float ThemeFloat(string key, float fallback)
        {
            var row = Row(key);
            if (row == null || string.IsNullOrWhiteSpace(row.Value)) return fallback;
            return float.TryParse(row.Value.Trim(), System.Globalization.NumberStyles.Float,
                                  System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
        }

        /// <summary>底图：表里没填就返回 null（调用方退回色块）。**换正式资源只改表。**</summary>
        public static Sprite ThemeSprite(string key)
        {
            var row = Row(key);
            if (row == null || string.IsNullOrWhiteSpace(row.Value)) return null;
            var path = row.Value.Trim();
            if (SpriteCache.TryGetValue(path, out var hit)) return hit;
            var sp = Resources.Load<Sprite>(path);
            SpriteCache[path] = sp;        // 失败也缓存，避免每帧重试
            if (sp == null) Debug.LogWarning($"[UiSkin] 表里写了底图 {key} = {path}，但 Resources/{path} 里没有——先用色块顶上");
            return sp;
        }

        /// <summary>物品图标：走 `item.art`；没填就 null（用色块）。</summary>
        public static Sprite ItemIcon(Game.Data.Item item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Art)) return null;
            var prefix = Row("item_icon_sprite_prefix");
            var dir = (prefix != null && !string.IsNullOrWhiteSpace(prefix.Value)) ? prefix.Value.Trim().TrimEnd('/') + "/" : "";
            return SpriteAt(dir + item.Art);
        }

        /// <summary>
        /// **这一场用哪个立绘名**（本人 2026-12-10：**一个角色多形象**）：
        /// `event.npc_art` 有值就用它；**留空＝用 `npc.art` 默认形象**（"大部分都不用配"）。
        /// 一个角色的其余形象在 `npc.art_variants` 里声明（清单，用于自查；实际取哪张由事件说了算）。
        /// </summary>
        public static string PortraitArtName(Game.Data.Npc npc, string eventArt)
        {
            if (npc == null) return null;
            if (!string.IsNullOrWhiteSpace(eventArt)) return eventArt.Trim();
            return npc.Art;
        }

        /// <summary>客人立绘：走 `event.npc_art` → 留空回落到 `npc.art`；前缀在 `ui_theme.npc_sprite_prefix`。
        /// 没填返回 null（用占位剪影）。</summary>
        public static Sprite NpcPortrait(Game.Data.Npc npc, string eventArt = null)
        {
            var artName = PortraitArtName(npc, eventArt);
            if (string.IsNullOrWhiteSpace(artName)) return null;
            var prefix = Row("npc_sprite_prefix");
            var dir = (prefix != null && !string.IsNullOrWhiteSpace(prefix.Value)) ? prefix.Value.Trim().TrimEnd('/') + "/" : "";
            return SpriteAt(dir + artName);
        }

        static readonly Dictionary<string, Sprite> AtCache = new Dictionary<string, Sprite>();
        static Sprite SpriteAt(string path)
        {
            if (AtCache.TryGetValue(path, out var hit)) return hit;
            var sp = Resources.Load<Sprite>(path);
            AtCache[path] = sp;
            return sp;
        }

        /// <summary>
        /// 字体：**用系统字体**（动态字体），这样包里不用带字体文件。
        /// 中文必须先能用；将来换正式字体（有商用授权的那种）时，把 ttf 放进 Resources 并在这里改成加载它。
        /// </summary>
        public static Font ThemeFont(int size)
        {
            if (FontCache.TryGetValue(size, out var hit) && hit != null) return hit;
            var f = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Arial" }, size);
            FontCache[size] = f;
            return f;
        }


    }
}
