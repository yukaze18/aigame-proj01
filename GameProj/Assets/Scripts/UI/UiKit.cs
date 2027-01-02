using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 用代码搭 uGUI 的小工具（**不摆预制体**：界面全部运行时生成，见 架构方案 §3.1）。
    ///
    /// **坐标约定（全项目统一，照文档与 HTML 原型）**：左上角为原点、**x 向右为正、y 向下为正**，
    /// 基准分辨率取 `ui_theme.stage_w/stage_h`（1920×1080）。
    /// 内部把 y 取负交给 uGUI（它的 pivot 在左上时向上是正）——**调用方一律写"向下为正"**，
    /// 这样 `ui_layout` 表、01 篇 §界面规格、`01-店铺-交互原型.html` 的坐标表是同一套数字。
    /// </summary>
    public static class UiKit
    {
        static Vector2 Anchored(Vector2 pos) => new Vector2(pos.x, -pos.y);

        public static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = pivot;
            rt.anchoredPosition = Anchored(pos);
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>左上角定位的方块（可带图或色）。</summary>
        public static Image Panel(Transform parent, string name, Vector2 pos, Vector2 size,
                                  string colorKey, Color fallback, string spriteKey = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Anchored(pos);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            var sp = spriteKey != null ? UiSkin.ThemeSprite(spriteKey) : null;
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
            else img.color = UiSkin.ThemeColor(colorKey, fallback);
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int fontSize, Color color,
                                 Vector2 pos, Vector2 size, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Anchored(pos);
            rt.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = UiSkin.ThemeFont(fontSize);
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        public static Button Btn(Transform parent, string name, string label, int fontSize,
                                 Vector2 pos, Vector2 size, System.Action onClick,
                                 string colorKey, Color fallback, string spriteKey = null)
        {
            // **通用 UI 框架（2027-01-02）**：标准按钮默认套木质 9 宫格皮肤；
            // 显式传了 spriteKey 或尺寸太小的按钮（如 ✕）保持原色块。
            var resolvedSprite = spriteKey;
            if (resolvedSprite == null && size.x >= 64f && size.y >= 40f)
            {
                switch (colorKey)
                {
                    case "btn_bg": resolvedSprite = "ui_button_wood_sprite"; break;
                    case "mode_bar_bg": resolvedSprite = "ui_button_secondary_sprite"; break;
                    case "btn_close_bg": resolvedSprite = "ui_button_danger_sprite"; break;
                    case "btn_open_bg": resolvedSprite = "ui_button_green_sprite"; break;
                }
            }
            var img = Panel(parent, name, pos, size, colorKey, fallback, resolvedSprite);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var t = Label(img.transform, "Label", label, fontSize, UiSkin.ThemeColor("btn_fg", Color.white),
                          new Vector2(0f, 0f), size, TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = new Vector2(0f, 0f);
            t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchoredPosition = Vector2.zero;
            t.rectTransform.sizeDelta = Vector2.zero;
            return btn;
        }

        public static void SetLabel(Button btn, string text)
        {
            var t = btn.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        /// <summary>
        /// **场景道具**：按钮换成透明 PNG（Simple / 保持比例 / 白色），并给一点 hover 暖色与按下反馈。
        /// 表里没填 sprite 或图不存在 → 返回 false，调用方保留原色块（游戏不会因为缺图坏掉）。
        /// <param name="fill">true＝铺满整个矩形（不保持比例，整屏底图/要严丝合缝贴满的件用）；默认 false＝保持比例居中。</param>
        /// </summary>
        public static bool UseSprite(Button btn, string spriteKey, bool fill = false)
        {
            if (btn == null || spriteKey == null) return false;
            var sp = UiSkin.ThemeSprite(spriteKey);
            if (sp == null) return false;
            var img = btn.GetComponent<Image>();
            if (img == null) return false;
            img.sprite = sp;
            img.type = Image.Type.Simple;
            img.preserveAspect = !fill;
            img.color = Color.white;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.92f, 0.70f, 1f);
            cb.pressedColor = new Color(0.78f, 0.74f, 0.66f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            cb.fadeDuration = 0.06f;
            btn.colors = cb;
            return true;
        }

        /// <summary>把按钮文字变成物件下方的小号说明条（带描边，压在场景上也看得清）。</summary>
        public static void Caption(Button btn, int fontSize = 13)
        {
            if (btn == null) return;
            var t = btn.GetComponentInChildren<Text>();
            if (t == null) return;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 2f);
            rt.sizeDelta = new Vector2(0f, 20f);
            t.alignment = TextAnchor.LowerCenter;
            t.fontSize = fontSize;
            t.color = new Color(0.96f, 0.92f, 0.82f, 0.95f);
            Shadow(t);
        }

        /// <summary>文字保持居中（写在木牌等物件上）。</summary>
        public static void CenterLabel(Button btn, int fontSize = 16)
        {
            if (btn == null) return;
            var t = btn.GetComponentInChildren<Text>();
            if (t == null) return;
            t.alignment = TextAnchor.MiddleCenter;
            t.fontSize = fontSize;
            t.color = new Color(0.97f, 0.93f, 0.82f, 1f);
            Shadow(t);
        }

        /// <summary>给文字加一层深色描边（场景底上保证可读）。</summary>
        public static void Shadow(Text t)
        {
            if (t == null) return;
            var ol = t.GetComponent<Outline>();
            if (ol == null) ol = t.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.85f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);
        }

        static Sprite _roundRect;

        /// <summary>
        /// **程序生成的圆角矩形**（9 宫格，白色，靠 Image.color 上色）——给标签做底框用，不依赖美术资源。
        /// 半径 8、贴图 32×32、边缘抗锯齿；用法：`img.sprite = UiKit.RoundRect(); img.type = Image.Type.Sliced;`
        /// </summary>
        public static Sprite RoundRect()
        {
            if (_roundRect != null) return _roundRect;
            const int S = 32, R = 8;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < S; y++)
                for (var x = 0; x < S; x++)
                {
                    var dx = x < R ? R - x - 0.5f : (x >= S - R ? x - (S - R) + 0.5f : 0f);
                    var dy = y < R ? R - y - 0.5f : (y >= S - R ? y - (S - R) + 0.5f : 0f);
                    if (dx <= 0f || dy <= 0f) { tex.SetPixel(x, y, new Color(1f, 1f, 1f, 1f)); continue; }
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(R - d + 0.5f)));
                }
            tex.Apply();
            _roundRect = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0,
                                       SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            return _roundRect;
        }

        /// <summary>底色上该用白字还是黑字（够亮就用深色字）。</summary>
        public static Color InkOn(Color bg)
        {
            var l = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
            return l > 0.62f ? new Color(0.12f, 0.11f, 0.10f) : Color.white;
        }
    }
}
