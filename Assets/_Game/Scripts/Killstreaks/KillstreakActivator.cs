using UnityEngine;

/// <summary>
/// Startar en killstreak-effekt. Används av BÅDE mobilen och EventRouter (streamer-events),
/// så att samma effekt kan triggas från olika håll.
/// </summary>
public class KillstreakActivator : MonoBehaviour
{
    public static KillstreakActivator Instance { get; private set; }

    public AudioSource audioSource;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Skapar effektens prefab och startar den.
    /// source = vem som startade, t.ex. "Mobilen" eller "Donation: Kalle".
    /// </summary>
    public KillstreakEffect Activate(KillstreakDefinition def, string source)
    {
        if (def == null) return null;
        if (def.effectPrefab == null)
        {
            Debug.LogWarning($"Killstreak '{def.displayName}' saknar effekt-prefab.");
            return null;
        }

        KillstreakEffect effect = Instantiate(def.effectPrefab);
        effect.name = def.effectPrefab.name;
        effect.Activate(def, source);

        if (audioSource != null)
        {
            audioSource.PlayOneShot(def.activateSound != null ? def.activateSound : PlaceholderAudio.Activate);
        }

        GameEvents.RaiseKillstreakActivated(def, source);
        GameEvents.RaiseNotice($"{def.displayName.ToUpper()}!", new Color(0.4f, 0.9f, 1f));
        return effect;
    }
}
