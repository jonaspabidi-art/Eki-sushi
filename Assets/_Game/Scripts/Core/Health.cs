using System;
using UnityEngine;

/// <summary>
/// Hälsa för spelare, fiender och allierade.
/// Tar emot skada, stoppar friendly fire och meddelar när någon dör.
/// </summary>
public class Health : MonoBehaviour
{
    [Tooltip("Max antal hälsopoäng")]
    public float maxHealth = 100f;

    [Header("Återhämtning (0 = av)")]
    [Tooltip("Sekunder utan skada innan hälsan börjar fyllas på")]
    public float regenDelay = 0f;
    [Tooltip("Hälsopoäng per sekund som fylls på")]
    public float regenPerSecond = 0f;

    public float Current { get; private set; }
    public bool IsDead { get; private set; }
    public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;

    // Andra skript kan lyssna på dessa.
    public event Action<DamageInfo> Damaged;
    public event Action<DamageInfo> Died;

    TeamMember member;
    float lastDamageTime = -999f;

    void Awake()
    {
        member = GetComponent<TeamMember>();
        Current = maxHealth;
    }

    void Update()
    {
        // Fyll på hälsan om det gått tillräckligt lång tid sedan senaste skadan.
        if (IsDead || regenPerSecond <= 0f || regenDelay <= 0f) return;
        if (Current < maxHealth && Time.time - lastDamageTime > regenDelay)
        {
            Current = Mathf.Min(maxHealth, Current + regenPerSecond * Time.deltaTime);
        }
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead || info.amount <= 0f) return;

        // Ingen friendly fire: samma lag skadar inte varandra.
        if (member != null && info.attackerTeam == member.team) return;

        Current = Mathf.Max(0f, Current - info.amount);
        lastDamageTime = Time.time;
        Damaged?.Invoke(info);

        if (Current <= 0f) Die(info);
    }

    void Die(DamageInfo info)
    {
        IsDead = true;
        Died?.Invoke(info);

        // Berätta för resten av spelet att någon dog.
        GameEvents.RaiseKill(new KillInfo
        {
            killerName = string.IsNullOrEmpty(info.attackerName) ? "Okänd" : info.attackerName,
            killerTeam = info.attackerTeam,
            killerIsLocalPlayer = info.attackerIsLocalPlayer,
            victimName = member != null ? member.displayName : name,
            victimTeam = member != null ? member.team : Team.Enemy,
            victimIsLocalPlayer = member != null && member.isLocalPlayer,
            isHeadshot = info.isHeadshot,
            victim = gameObject
        });
    }

    /// <summary>Återställer full hälsa, används vid respawn.</summary>
    public void ResetHealth()
    {
        IsDead = false;
        Current = maxHealth;
        lastDamageTime = -999f;
    }
}
