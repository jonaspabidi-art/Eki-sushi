using UnityEngine;

/// <summary>
/// Allierad ("grabbarna"): springer till spelaren, följer efter och skjuter fiender i närheten.
/// Hur länge den finns kvar styrs av CallCrewEffect.
/// </summary>
public class AllyBot : BotBase
{
    [Header("Följa spelaren")]
    public float runSpeed = 6f;
    [Tooltip("Hur nära spelaren boten vill vara")]
    public float followDistance = 4f;

    [Tooltip("Sätts av CallCrewEffect så att grabbarna sprider ut sig runt spelaren")]
    [HideInInspector] public int followIndex;

    float nextPathTime;

    protected override void Think()
    {
        if (!agent.isOnNavMesh) return;
        agent.speed = runSpeed;

        // Släpp mål som kommit för långt bort.
        if (target != null && Vector3.Distance(transform.position, target.transform.position) > detectRange * 1.3f)
        {
            target = null;
        }

        FollowPlayer();

        if (target != null)
        {
            agent.updateRotation = false;
            FaceTowards(target.transform.position);
            if (Vector3.Distance(transform.position, target.transform.position) <= shootRange && HasLineOfSight(target))
            {
                TryShoot(target);
            }
        }
        else
        {
            agent.updateRotation = true;
        }
    }

    void FollowPlayer()
    {
        if (Time.time < nextPathTime) return;
        nextPathTime = Time.time + 0.25f;

        TeamMember player = GameRefs.Instance != null ? GameRefs.Instance.player : null;
        if (player == null || !player.IsAlive) { StopMoving(); return; }

        // Varje allierad får en egen plats bakom spelaren (120 grader isär).
        Vector3 offset = Quaternion.Euler(0f, followIndex * 120f, 0f) * (player.transform.forward * -2.5f);
        Vector3 goal = player.transform.position + offset;

        if (Vector3.Distance(transform.position, player.transform.position) > followDistance) MoveTo(goal);
        else StopMoving();
    }
}
