using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Gemensam grund för alla bots (fiender och allierade).
/// Kan hitta mål, kolla fri sikt, vända sig mot mål och skjuta.
/// "abstract" betyder att klassen inte används direkt, bara ärvs av EnemyBot och AllyBot.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(TeamMember))]
public abstract class BotBase : MonoBehaviour
{
    [Header("Sinnen")]
    [Tooltip("Hur långt bort boten upptäcker mål")]
    public float detectRange = 25f;
    [Tooltip("Ögonens höjd över fötterna")]
    public float eyeHeight = 1.9f;

    [Header("Vapen")]
    public float shootRange = 22f;
    public float fireInterval = 0.4f;
    public float damage = 8f;
    [Tooltip("Spridning i grader. Högre = sämre träffsäkerhet")]
    public float spreadDegrees = 4f;
    public Transform muzzle;
    public TracerLine tracer;
    public AudioSource audioSource;
    public LayerMask hitMask = ~0;

    [Header("Rörelse")]
    [Tooltip("Grader per sekund boten kan vrida sig")]
    public float turnSpeed = 540f;

    // "protected" = synligt för klasser som ärver, men inte för andra.
    protected NavMeshAgent agent;
    protected Health health;
    protected TeamMember member;
    protected TeamMember target;

    float nextFireTime;
    float nextScanTime;

    public bool IsDead => health == null || health.IsDead;
    public TeamMember Member => member;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        member = GetComponent<TeamMember>();
        health.Died += OnDied;
        health.Damaged += OnDamaged;
    }

    protected virtual void OnDestroy()
    {
        if (health != null)
        {
            health.Died -= OnDied;
            health.Damaged -= OnDamaged;
        }
    }

    protected virtual void Update()
    {
        if (IsDead) return;

        // Leta efter nya mål fyra gånger per sekund (billigare än varje bildruta).
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + 0.25f;
            TeamMember found = FindTarget(detectRange);
            if (found != null) target = found;
        }
        if (target != null && !target.IsAlive) target = null;

        Think();
    }

    /// <summary>Här bestämmer varje bottyp vad den ska göra.</summary>
    protected abstract void Think();

    /// <summary>Anropas när boten tar skada. Fiender använder det för att jaga skytten.</summary>
    protected virtual void OnDamaged(DamageInfo info) { }

    protected Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

    /// <summary>Hittar närmaste levande motståndare inom räckvidd som syns.</summary>
    protected TeamMember FindTarget(float range)
    {
        TeamMember best = null;
        float bestDistance = range;
        foreach (TeamMember other in TeamMember.All)
        {
            if (other.team == member.team || !other.IsAlive) continue;
            float distance = Vector3.Distance(transform.position, other.transform.position);
            if (distance < bestDistance && HasLineOfSight(other))
            {
                best = other;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>Fri sikt = det första strålen träffar är målet självt.</summary>
    protected bool HasLineOfSight(TeamMember other)
    {
        Vector3 from = EyePosition;
        Vector3 toTarget = other.AimPoint - from;
        if (Combat.Raycast(from, toTarget.normalized, toTarget.magnitude, hitMask, transform, out RaycastHit hit))
        {
            return hit.collider.GetComponentInParent<TeamMember>() == other;
        }
        return true;
    }

    /// <summary>Vrider boten (bara runt Y-axeln) mot en punkt.</summary>
    protected void FaceTowards(Vector3 position)
    {
        Vector3 direction = position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;
        Quaternion wanted = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, turnSpeed * Time.deltaTime);
    }

    protected void TryShoot(TeamMember other)
    {
        if (Time.time < nextFireTime) return;

        // Skjut bara om vi ungefär tittar mot målet.
        Vector3 flat = other.transform.position - transform.position;
        flat.y = 0f;
        if (Vector3.Angle(transform.forward, flat) > 25f) return;

        nextFireTime = Time.time + fireInterval * Random.Range(0.8f, 1.2f);

        Vector3 origin = muzzle != null ? muzzle.position : EyePosition;
        Vector3 direction = Combat.ApplySpread((other.AimPoint - origin).normalized, spreadDegrees);
        DamageInfo dmg = DamageInfo.From(member, damage);
        Combat.Shoot(origin, direction, shootRange * 1.5f, hitMask, transform, dmg, out Vector3 endPoint);

        if (tracer != null) tracer.Show(origin, endPoint);
        if (audioSource != null) audioSource.PlayOneShot(PlaceholderAudio.Shot, 0.4f);
    }

    /// <summary>Säker version av SetDestination som inte ger fel om boten står utanför NavMesh.</summary>
    protected void MoveTo(Vector3 position)
    {
        if (agent.enabled && agent.isOnNavMesh) agent.SetDestination(position);
    }

    protected void StopMoving()
    {
        if (agent.enabled && agent.isOnNavMesh) agent.ResetPath();
    }

    protected virtual void OnDied(DamageInfo info)
    {
        target = null;
        if (agent.isOnNavMesh) agent.ResetPath();
        agent.enabled = false;

        // Stäng av alla colliders så att döda bots inte stoppar skott.
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        StartCoroutine(FallOver());
    }

    // Enkel "död"-animation: tippa omkull, vänta, försvinn.
    IEnumerator FallOver()
    {
        Quaternion start = transform.rotation;
        Quaternion end = start * Quaternion.Euler(-90f, 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            transform.rotation = Quaternion.Slerp(start, end, t);
            yield return null;
        }
        transform.rotation = end;
        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }
}
