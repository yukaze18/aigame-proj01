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
            var img = Panel(parent, name, pos, size, colorKey, fallback, spriteKey);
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
    }
}
