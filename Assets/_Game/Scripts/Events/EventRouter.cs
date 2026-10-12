using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tar emot externa händelser (donationer osv.) och startar killstreaks enligt regler som ställs in i inspektorn.
/// Exempel: "donation" på minst 50 kr → "Ring grabbarna".
/// Hittar automatiskt alla IExternalEventSource i scenen när spelet startar.
/// </summary>
public class EventRouter : MonoBehaviour
{
    [Serializable]
    public class EventRule
    {
        [Tooltip("Vilken typ av händelse, t.ex. \"donation\"")]
        public string eventType = "donation";
        [Tooltip("Minsta belopp för att regeln ska gälla")]
        [Min(0)] public float minAmount = 0f;
        [Tooltip("Killstreak som startas")]
        public KillstreakDefinition killstreak;
    }

    [Tooltip("Regler. Den regel med högst minAmount som uppfylls vinner.")]
    public List<EventRule> rules = new List<EventRule>();

    readonly List<IExternalEventSource> sources = new List<IExternalEventSource>();

    void Start()
    {
        // Leta upp alla komponenter i scenen som är händelsekällor.
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb is IExternalEventSource source) Register(source);
        }
    }

    void OnDestroy()
    {
        foreach (IExternalEventSource s in sources) s.EventReceived -= HandleEvent;
        sources.Clear();
    }

    /// <summary>Lägg till en källa manuellt (t.ex. en nätverkskälla som inte är en komponent).</summary>
    public void Register(IExternalEventSource source)
    {
        if (source == null || sources.Contains(source)) return;
        sources.Add(source);
        source.EventReceived += HandleEvent;
    }

    public void Unregister(IExternalEventSource source)
    {
        if (source == null || !sources.Remove(source)) return;
        source.EventReceived -= HandleEvent;
    }

    public void HandleEvent(ExternalEvent e)
    {
        EventRule best = null;
        foreach (EventRule rule in rules)
        {
            if (rule.killstreak == null) continue;
            if (!string.Equals(rule.eventType, e.eventType, StringComparison.OrdinalIgnoreCase)) continue;
            if (e.amount < rule.minAmount) continue;
            if (best == null || rule.minAmount > best.minAmount) best = rule;
        }

        if (best == null)
        {
            Debug.Log($"EventRouter: ingen regel för {e.eventType} ({e.amount}) från {e.userName}");
            return;
        }

        GameEvents.RaiseNotice($"{e.userName} skickade {e.amount:0} kr » {best.killstreak.codeWord}!", new Color(0.7f, 0.5f, 1f));
        if (KillstreakActivator.Instance != null)
        {
            KillstreakActivator.Instance.Activate(best.killstreak, $"{e.sourceName}: {e.userName}");
        }
    }
}
