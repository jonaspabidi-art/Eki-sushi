using UnityEngine;

/// <summary>
/// En prick på minimapen. Pricken är ett platt objekt på lagret "MinimapIcon",
/// som bara minimap-kameran ser. Fiendernas prickar syns bara när UAV är aktiv.
/// </summary>
public class MinimapBlip : MonoBehaviour
{
    [Tooltip("Pricken (renderas bara av minimap-kameran)")]
    public Renderer blipRenderer;

    [Tooltip("Bocka i för fiender: syns bara när UAV är aktiv")]
    public bool onlyVisibleDuringUav = true;

    [Tooltip("Pricken ligger på denna höjd, ovanför hustaken, så att den alltid syns")]
    public float height = 40f;

    // Delas av alla prickar: när UAV:n slutar.
    static float revealUntil;

    public static bool UavActive => Time.time < revealUntil;
    public static float UavTimeLeft => Mathf.Max(0f, revealUntil - Time.time);

    /// <summary>Visa alla fiender i 'duration' sekunder. Flera UAV:er förlänger tiden.</summary>
    public static void RevealEnemies(float duration)
    {
        revealUntil = Mathf.Max(revealUntil, Time.time) + duration;
    }

    public static void ResetUav() => revealUntil = 0f;

    Health health;

    void Awake()
    {
        health = GetComponentInParent<Health>();
    }

    void LateUpdate()
    {
        if (blipRenderer == null) return;

        bool alive = health == null || !health.IsDead;
        bool visible = alive && (!onlyVisibleDuringUav || UavActive);
        blipRenderer.enabled = visible;

        if (visible)
        {
            // Håll pricken platt och högt upp, oavsett hur boten roterar.
            blipRenderer.transform.SetPositionAndRotation(
                new Vector3(transform.position.x, height, transform.position.z),
                Quaternion.identity);
        }
    }
}
