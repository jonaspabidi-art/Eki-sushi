using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// "Ring grabbarna": skapar allierade vid kartans kant som springer till spelaren och hjälper till.
/// De försvinner efter Duration sekunder eller när alla har dött.
/// </summary>
public class CallCrewEffect : KillstreakEffect
{
    public AllyBot allyPrefab;

    [Min(1)] public int allyCount = 3;

    [Tooltip("Namn i killfeeden. Byt fritt.")]
    public List<string> allyNames = new List<string> { "Grabb 1", "Grabb 2", "Grabb 3" };

    readonly List<AllyBot> allies = new List<AllyBot>();

    protected override IEnumerator Run()
    {
        GameRefs refs = GameRefs.Instance;
        if (allyPrefab == null || refs == null || refs.player == null) yield break;

        Transform spawn = ClosestSpawnToPlayer(refs);
        Vector3 basePosition = spawn != null ? spawn.position : refs.player.transform.position + Vector3.back * 30f;
        Quaternion rotation = spawn != null ? spawn.rotation : Quaternion.identity;

        for (int i = 0; i < allyCount; i++)
        {
            // Sprid ut dem lite så att de inte står i varandra.
            Vector3 position = basePosition + new Vector3((i - (allyCount - 1) * 0.5f) * 1.5f, 0f, 0f);
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 5f, NavMesh.AllAreas)) position = hit.position;

            AllyBot ally = Instantiate(allyPrefab, position, rotation);
            ally.followIndex = i;
            if (allyNames.Count > 0) ally.Member.displayName = allyNames[i % allyNames.Count];
            allies.Add(ally);
        }

        // Vänta tills tiden är slut eller alla är döda.
        float endTime = Time.time + Duration;
        while (Time.time < endTime && AnyAlive()) yield return null;

        RemoveAllies();
    }

    // Vi väljer kantpunkten närmast spelaren så att grabbarna kommer fram snabbt.
    Transform ClosestSpawnToPlayer(GameRefs refs)
    {
        Transform best = null;
        float bestDistance = float.MaxValue;
        if (refs.allySpawnPoints == null) return null;
        foreach (Transform p in refs.allySpawnPoints)
        {
            if (p == null) continue;
            float d = Vector3.Distance(p.position, refs.player.transform.position);
            if (d < bestDistance) { bestDistance = d; best = p; }
        }
        return best;
    }

    bool AnyAlive()
    {
        foreach (AllyBot a in allies)
        {
            if (a != null && !a.IsDead) return true;
        }
        return false;
    }

    void RemoveAllies()
    {
        foreach (AllyBot a in allies)
        {
            if (a != null && !a.IsDead) Destroy(a.gameObject);
        }
        allies.Clear();
    }

    void OnDestroy()
    {
        RemoveAllies();
    }
}
