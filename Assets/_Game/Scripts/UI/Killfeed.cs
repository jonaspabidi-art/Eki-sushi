using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Killfeed uppe till höger: "Du » [HS] Kenta". Visar även notiser (upplåsta kontakter, donationer).
/// </summary>
public class Killfeed : MonoBehaviour
{
    [Tooltip("Behållare med VerticalLayoutGroup där raderna läggs")]
    public RectTransform container;
    public int maxEntries = 6;
    public float entryLifetime = 6f;
    public int fontSize = 20;

    public Color playerTeamColor = new Color(0.35f, 0.75f, 1f);
    public Color enemyTeamColor = new Color(1f, 0.35f, 0.3f);

    struct Entry
    {
        public Text text;
        public float removeTime;
    }

    readonly List<Entry> entries = new List<Entry>();

    void OnEnable()
    {
        GameEvents.Kill += OnKill;
        GameEvents.Notice += OnNotice;
    }

    void OnDisable()
    {
        GameEvents.Kill -= OnKill;
        GameEvents.Notice -= OnNotice;
    }

    void OnKill(KillInfo kill)
    {
        string killer = Colored(kill.killerName, kill.killerTeam);
        string victim = Colored(kill.victimName, kill.victimTeam);
        string marker = kill.isHeadshot ? " <color=#FFD54F>[HS]</color> " : "  ";
        Add($"{killer}  »{marker}{victim}", Color.white);
    }

    void OnNotice(string message, Color color)
    {
        Add(message, color);
    }

    // Rich text: <color=#RRGGBB>text</color> färgar en del av texten.
    string Colored(string text, Team team)
    {
        Color c = team == Team.Player ? playerTeamColor : enemyTeamColor;
        return $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{text}</color>";
    }

    void Add(string message, Color color)
    {
        if (container == null) return;

        Text text = UiFactory.CreateText("Entry", container, message, fontSize, TextAnchor.MiddleRight, color, FontStyle.Bold);
        entries.Add(new Entry { text = text, removeTime = Time.time + entryLifetime });

        // Ta bort de äldsta om det blir för många.
        while (entries.Count > maxEntries) RemoveAt(0);
    }

    void Update()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (Time.time >= entries[i].removeTime) RemoveAt(i);
        }
    }

    void RemoveAt(int index)
    {
        if (entries[index].text != null) Destroy(entries[index].text.gameObject);
        entries.RemoveAt(index);
    }
}
