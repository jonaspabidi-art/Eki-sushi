using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Små hjälpfunktioner för att skapa uGUI-objekt med kod.
/// Används både av Editor-skriptet (bygger HUD:en) och i spelet (mobilens kontakter, killfeed).
/// Använder Unitys inbyggda typsnitt så att inget behöver importeras.
/// </summary>
public static class UiFactory
{
    static Font font;

    public static Font DefaultFont
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI-lagret
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>Placerar en RectTransform. anchor/pivot: (0,0)=nere vänster, (1,1)=uppe höger.</summary>
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>Gör så att RectTransform fyller hela föräldern (med marginal).</summary>
    public static RectTransform Stretch(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
        return rt;
    }

    public static Image CreateImage(string name, Transform parent, Color color)
    {
        RectTransform rt = CreateRect(name, parent);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Text CreateText(string name, Transform parent, string text, int fontSize,
                                  TextAnchor alignment, Color color, FontStyle style = FontStyle.Normal)
    {
        RectTransform rt = CreateRect(name, parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = DefaultFont;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.alignment = alignment;
        t.color = color;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        // Liten skugga gör texten läsbar mot ljus bakgrund.
        Shadow shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }
}
