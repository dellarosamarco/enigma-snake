using System;
using UnityEngine;
using UnityEngine.UI;

namespace EnigmaSnake
{
    /// <summary>Small helpers to build the interface from code. Sizes are in units of a 1080 x 1920 screen.</summary>
    public static class Ui
    {
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Places a rect by one anchor point (0..1), with the pivot on the same point.</summary>
        public static RectTransform At(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            var a = new Vector2(ax, ay);
            rt.anchorMin = rt.anchorMax = rt.pivot = a;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Picture(Transform parent, string sprite, Color color, bool touch = false)
        {
            var img = Rect(parent, sprite).gameObject.AddComponent<Image>();
            img.sprite = Art.Get(sprite);
            img.color = color;
            img.raycastTarget = touch;
            if (sprite == "panel" || sprite == "button") img.type = Image.Type.Sliced;
            else img.preserveAspect = true;
            return img;
        }

        /// <summary>Dark veil that also stops touches from reaching what is below.</summary>
        public static Image Veil(Transform parent, float alpha)
        {
            var img = Rect(parent, "Veil").gameObject.AddComponent<Image>();
            img.color = new Color(0.08f, 0.06f, 0.12f, alpha);
            Fill(img.rectTransform);
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = Rect(parent, "Text").gameObject.AddComponent<Text>();
            t.font = Art.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(18, size / 2);
            t.resizeTextMaxSize = size;
            return t;
        }

        public static Button Button(Transform parent, Color color, Action click)
        {
            var img = Picture(parent, "button", color, true);
            return Clickable(img, click);
        }

        private static Button Clickable(Image img, Action click)
        {
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1);
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.fadeDuration = 0.05f;
            b.colors = c;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() =>
            {
                App.I.Sound.Play("click", 0.7f);
                click();
            });
            return b;
        }

        public static Button TextButton(Transform parent, string text, Color color, Action click, string icon = null, int size = 52)
        {
            var b = Button(parent, color, click);
            bool dark = color.r * 0.3f + color.g * 0.6f + color.b * 0.1f > 0.62f;
            Color ink = dark ? Theme.Ink : Color.white;
            var t = Label(b.transform, text, size, ink);
            Fill(t.rectTransform, icon == null ? 36 : 130, 16, 36, 12);
            if (icon != null) At(Picture(b.transform, icon, ink).rectTransform, 0, 0.5f, 44, 4, 72, 72);
            return b;
        }

        public static Button IconButton(Transform parent, string icon, Color color, Color ink, Action click)
        {
            var b = Button(parent, color, click);
            var i = Picture(b.transform, icon, ink);
            Fill(i.rectTransform, 30, 34, 30, 26);
            return b;
        }

        public static void Stars(Transform parent, int n, float size, float y)
        {
            for (int i = 0; i < 3; i++)
            {
                var s = Picture(parent, i < n ? "star" : "star_empty", Color.white);
                At(s.rectTransform, 0.5f, 0.5f, (i - 1) * size * 1.08f, y, size, size);
            }
        }

        /// <summary>Vertical scroll area. Returns the content; set its height with sizeDelta.</summary>
        public static RectTransform Scroll(RectTransform area)
        {
            var hit = area.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            area.gameObject.AddComponent<RectMask2D>();
            var content = Rect(area, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var sr = area.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = area;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }
    }

    /// <summary>Keeps its rect inside the part of the screen free from notches and rounded corners.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect last;

        private void OnEnable() { Apply(); }
        private void Update() { if (Screen.safeArea != last) Apply(); }

        private void Apply()
        {
            last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(last.xMin / Screen.width, last.yMin / Screen.height);
            rt.anchorMax = new Vector2(last.xMax / Screen.width, last.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
