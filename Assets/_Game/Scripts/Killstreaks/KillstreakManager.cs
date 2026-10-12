using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Räknar spelarens kills i rad (streak). Nollställs när spelaren dör.
/// Håller också listan med killstreaks och vilka som redan använts under nuvarande streak.
/// </summary>
public class KillstreakManager : MonoBehaviour
{
    public static KillstreakManager Instance { get; private set; }

    [Tooltip("Alla killstreaks som finns i mobilen. Lägg till nya här.")]
    public List<KillstreakDefinition> killstreaks = new List<KillstreakDefinition>();

    public int CurrentStreak { get; private set; }
    public int BestStreak { get; private set; }

    /// <summary>Anropas när streaken ändras (UI kan lyssna).</summary>
    public event Action StreakChanged;

    // HashSet = en lista utan dubbletter som är snabb att söka i.
    readonly HashSet<KillstreakDefinition> usedThisStreak = new HashSet<KillstreakDefinition>();

    void Awake()
    {
        Instance = this;
        killstreaks.RemoveAll(k => k == null);
        // Sortera på antal kills så att mobilen visar dem i rätt ordning.
        killstreaks.Sort((a, b) => a.killsRequired.CompareTo(b.killsRequired));
    }

    void OnEnable()
    {
        GameEvents.Kill += OnKill;
        GameEvents.PlayerDied += OnPlayerDied;
    }

    void OnDisable()
    {
        GameEvents.Kill -= OnKill;
        GameEvents.PlayerDied -= OnPlayerDied;
    }

    void OnKill(KillInfo kill)
    {
        // Bara spelarens egna kills räknas.
        if (!kill.killerIsLocalPlayer || kill.victimIsLocalPlayer) return;

        CurrentStreak++;
        BestStreak = Mathf.Max(BestStreak, CurrentStreak);
        StreakChanged?.Invoke();

        // Meddela när en ny kontakt låses upp.
        foreach (KillstreakDefinition def in killstreaks)
        {
            if (def.killsRequired == CurrentStreak)
            {
                GameEvents.RaiseNotice($"Ny kontakt: {def.codeWord}  [TAB]", new Color(1f, 0.85f, 0.2f));
            }
        }
    }

    void OnPlayerDied()
    {
        CurrentStreak = 0;
        usedThisStreak.Clear();
        StreakChanged?.Invoke();
    }

    public bool IsUnlocked(KillstreakDefinition def) => CurrentStreak >= def.killsRequired;
    public bool IsUsed(KillstreakDefinition def) => usedThisStreak.Contains(def);
    public bool IsAvailable(KillstreakDefinition def) => IsUnlocked(def) && !IsUsed(def);

    /// <summary>Markera att killstreaken ringts (kan bara användas en gång per streak).</summary>
    public void MarkUsed(KillstreakDefinition def) => usedThisStreak.Add(def);
}
