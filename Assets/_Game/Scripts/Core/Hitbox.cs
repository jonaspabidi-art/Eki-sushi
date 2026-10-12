using UnityEngine;

/// <summary>
/// Läggs på en collider (t.ex. kropp eller huvud).
/// När ett skott träffar collidern skickas skadan vidare till ägarens Health,
/// multiplicerad med damageMultiplier. Huvudet har högre multiplikator = headshots gör mer skada.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Hitbox : MonoBehaviour
{
    [Tooltip("Vems hälsa som tar skadan. Lämnas tom = letar uppåt i hierarkin.")]
    public Health owner;

    [Tooltip("Bocka i för huvudet")]
    public bool isHead;

    [Tooltip("Skada multipliceras med detta. Huvud t.ex. 2.0")]
    public float damageMultiplier = 1f;

    public TeamMember Member => owner != null ? owner.GetComponent<TeamMember>() : null;

    void Awake()
    {
        if (owner == null) owner = GetComponentInParent<Health>();
    }

    /// <summary>Tar emot en träff. Returnerar false om ägaren redan är död.</summary>
    public bool ApplyHit(DamageInfo info)
    {
        if (owner == null || owner.IsDead) return false;
        info.amount *= damageMultiplier;
        info.isHeadshot = isHead;
        owner.TakeDamage(info);
        return true;
    }
}
