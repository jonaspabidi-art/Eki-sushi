using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup-text i mitten av skärmen när spelaren får en kill: "+100 ELIMINERAD" eller "+150 HEADSHOT".
/// Texten flyter uppåt och tonar bort.
/// </summary>
public class HitPopup : MonoBehaviour
{
    public RectTransform container;
    public float lifetime = 1.2f;
    public float riseSpeed = 50f;
    public int fontSize = 30;

    public Color killColor = Color.white;
    public Color headshotColor = new Color(1f, 0.82f, 0.25f);

    class Popup
    {
        public Text text;
        public float age;
        public Color baseColor;
    }

    readonly List<Popup> popups = new List<Popup>();

    void OnEnable() => GameEvents.Kill += OnKill;
    void OnDisable() => GameEvents.Kill -= OnKill;

    void OnKill(KillInfo kill)
    {
        if (!kill.killerIsLocalPlayer || kill.victimIsLocalPlayer) return;

        int points = TeamScoreManager.Instance != null ? TeamScoreManager.Instance.PointsFor(kill) : 100;
        string label = kill.isHeadshot ? "HEADSHOT" : "ELIMINERAD";
        Show($"+{points} {label}", kill.isHeadshot ? headshotColor : killColor);
    }

    public void Show(string message, Color color)
    {
        if (container == null) return;

        Text text = UiFactory.CreateText("Popup", container, message, fontSize, TextAnchor.MiddleCenter, color, FontStyle.Bold);
        RectTransform rt = text.rectTransform;
        UiFactory.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -popups.Count * 34f), new Vector2(500f, 40f));
        popups.Add(new Popup { text = text, baseColor = color });
    }

    void Update()
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            Popup p = popups[i];
            p.age += Time.unscaledDeltaTime;

            // Flyt uppåt och tona bort under sista halvan.
            p.text.rectTransform.anchoredPosition += Vector2.up * riseSpeed * Time.unscaledDeltaTime;
            float fade = Mathf.Clamp01((lifetime - p.age) / (lifetime * 0.5f));
            p.text.color = new Color(p.baseColor.r, p.baseColor.g, p.baseColor.b, fade);

            if (p.age >= lifetime)
            {
                Destroy(p.text.gameObject);
                popups.RemoveAt(i);
            }
        }
    }
}
