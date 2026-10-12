using UnityEngine;

/// <summary>
/// Hjälpfunktioner för hitscan-skjutning som delas av spelare, bots och bilen.
/// Hitscan = skottet träffar direkt längs en rak linje (raycast), ingen kula flyger.
/// </summary>
public static class Combat
{
    // Återanvänd samma array för att slippa skapa skräp i minnet varje skott.
    static readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    /// <summary>
    /// Skjuter en stråle och returnerar den närmaste träffen som INTE tillhör ignoreRoot
    /// (så att man inte träffar sig själv).
    /// </summary>
    public static bool Raycast(Vector3 origin, Vector3 direction, float range, LayerMask mask,
                               Transform ignoreRoot, out RaycastHit closest)
    {
        closest = default;
        int count = Physics.RaycastNonAlloc(origin, direction, hitBuffer, range, mask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hitBuffer[i];
            if (ignoreRoot != null && hit.collider.transform.IsChildOf(ignoreRoot)) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                closest = hit;
                found = true;
            }
        }
        return found;
    }

    /// <summary>
    /// Skjuter ett skott. Om något med en Hitbox träffas får det skada.
    /// endPoint = var skottet tog slut (för att rita spårljus).
    /// </summary>
    public static Hitbox Shoot(Vector3 origin, Vector3 direction, float range, LayerMask mask,
                               Transform ignoreRoot, DamageInfo damage, out Vector3 endPoint)
    {
        endPoint = origin + direction * range;
        if (!Raycast(origin, direction, range, mask, ignoreRoot, out RaycastHit hit)) return null;

        endPoint = hit.point;
        Hitbox hitbox = hit.collider.GetComponent<Hitbox>();
        if (hitbox != null)
        {
            damage.point = hit.point;
            hitbox.ApplyHit(damage);
        }
        return hitbox;
    }

    /// <summary>
    /// Vrider en riktning slumpmässigt inom en kon (spridning i grader).
    /// </summary>
    public static Vector3 ApplySpread(Vector3 direction, float spreadDegrees)
    {
        if (spreadDegrees <= 0f) return direction;
        Vector2 offset = Random.insideUnitCircle * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
        Quaternion look = Quaternion.LookRotation(direction);
        return (look * new Vector3(offset.x, offset.y, 1f)).normalized;
    }
}
