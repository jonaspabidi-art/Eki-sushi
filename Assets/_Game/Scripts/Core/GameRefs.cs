using UnityEngine;

/// <summary>
/// Samlar referenser till saker i scenen som många skript behöver:
/// spelaren, spawnpunkter och bilens rutt. Finns en per scen.
/// Nås från andra skript via GameRefs.Instance.
/// </summary>
public class GameRefs : MonoBehaviour
{
    public static GameRefs Instance { get; private set; }

    public TeamMember player;

    [Tooltip("Där spelaren kan respawna")]
    public Transform[] playerSpawnPoints;

    [Tooltip("Punkter vid kartans kant där allierade dyker upp")]
    public Transform[] allySpawnPoints;

    [Tooltip("Bilens rutt, i ordning. Första punkten ska ligga utanför kartan.")]
    public Transform[] carRoute;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Väljer den punkt som ligger längst bort från närmaste fiende till "myTeam".
    /// </summary>
    public static Transform SafestPoint(Transform[] points, Team myTeam)
    {
        if (points == null || points.Length == 0) return null;

        Transform best = points[0];
        float bestScore = -1f;
        foreach (Transform p in points)
        {
            if (p == null) continue;
            float nearestEnemy = float.MaxValue;
            foreach (TeamMember m in TeamMember.All)
            {
                if (m.team == myTeam || !m.IsAlive) continue;
                nearestEnemy = Mathf.Min(nearestEnemy, Vector3.Distance(p.position, m.transform.position));
            }
            if (nearestEnemy > bestScore)
            {
                bestScore = nearestEnemy;
                best = p;
            }
        }
        return best;
    }
}
