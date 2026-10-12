using UnityEngine;

/// <summary>
/// Fiende: patrullerar mellan punkter, jagar spelaren (eller allierade) inom ett visst avstånd och skjuter.
/// Om den blir skjuten jagar den skytten även om den inte såg hen.
/// </summary>
public class EnemyBot : BotBase
{
    [Header("Patrull")]
    [Tooltip("Sätts automatiskt av EnemySpawner")]
    public Transform[] patrolPoints;
    public float patrolSpeed = 2.5f;
    public float chaseSpeed = 4.5f;

    [Tooltip("Boten stannar och skjuter när den är så här nära")]
    public float preferredDistance = 12f;

    [Tooltip("Sekunder boten minns var målet senast syntes")]
    public float memoryTime = 4f;

    Vector3 lastSeenPosition;
    float forgetTime;
    float nextPathTime;

    protected override void Think()
    {
        if (!agent.isOnNavMesh) return;

        if (target != null) Chase();
        else Patrol();
    }

    void Chase()
    {
        agent.speed = chaseSpeed;
        agent.updateRotation = false; // vi vrider själva mot målet

        bool canSee = HasLineOfSight(target);
        float distance = Vector3.Distance(transform.position, target.transform.position);

        if (canSee)
        {
            lastSeenPosition = target.transform.position;
            forgetTime = Time.time + memoryTime;
        }

        // Uppdatera vägen fem gånger per sekund.
        if (Time.time >= nextPathTime)
        {
            nextPathTime = Time.time + 0.2f;
            if (canSee && distance <= preferredDistance) StopMoving();
            else MoveTo(lastSeenPosition);
        }

        FaceTowards(canSee ? target.transform.position : transform.position + agent.velocity);
        if (canSee && distance <= shootRange) TryShoot(target);

        // Tappa målet om vi inte sett det på ett tag.
        if (!canSee && Time.time > forgetTime) target = null;
    }

    void Patrol()
    {
        agent.speed = patrolSpeed;
        agent.updateRotation = true;
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        // Gå till en ny slumpad punkt när vi är framme.
        if (!agent.pathPending && agent.remainingDistance < 1f)
        {
            Transform next = patrolPoints[Random.Range(0, patrolPoints.Length)];
            if (next != null) MoveTo(next.position);
        }
    }

    protected override void OnDamaged(DamageInfo info)
    {
        // Blev vi skjutna? Jaga skytten.
        if (info.attacker == null) return;
        TeamMember attacker = info.attacker.GetComponent<TeamMember>();
        if (attacker != null && attacker.IsAlive)
        {
            target = attacker;
            lastSeenPosition = attacker.transform.position;
            forgetTime = Time.time + memoryTime;
        }
    }
}
