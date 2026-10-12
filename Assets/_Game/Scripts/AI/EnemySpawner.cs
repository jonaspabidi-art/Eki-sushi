using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Skapar fiender när spelet startar och ersätter döda fiender efter en stund,
/// så att det alltid finns ungefär enemyCount fiender på kartan.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public EnemyBot enemyPrefab;

    [Range(1, 12)]
    public int enemyCount = 5;

    public Transform[] spawnPoints;
    public Transform[] patrolPoints;

    [Tooltip("Sekunder innan en död fiende ersätts")]
    public float respawnDelay = 5f;

    [Tooltip("Nya fiender dyker inte upp närmare spelaren än så här")]
    public float minDistanceFromPlayer = 25f;

    [Tooltip("Namn som visas i killfeeden. Byt fritt.")]
    public List<string> enemyNames = new List<string> { "Kenta", "Jonte", "Ricky", "Bullen", "Sigge", "Dogge", "Lillis", "Tompa" };

    int nameIndex;

    void Start()
    {
        if (enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("EnemySpawner: prefab eller spawnpunkter saknas.");
            return;
        }
        for (int i = 0; i < enemyCount; i++) Spawn(spawnPoints[i % spawnPoints.Length]);
    }

    void Spawn(Transform point)
    {
        Vector3 position = point.position;
        // Se till att positionen ligger på NavMesh.
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 5f, NavMesh.AllAreas)) position = hit.position;

        EnemyBot enemy = Instantiate(enemyPrefab, position, point.rotation);
        enemy.patrolPoints = patrolPoints;
        enemy.Member.displayName = NextName();

        // När fienden dör: vänta och skapa en ny.
        enemy.GetComponent<Health>().Died += _ => StartCoroutine(RespawnLater());
    }

    IEnumerator RespawnLater()
    {
        yield return new WaitForSeconds(respawnDelay);
        if (TeamScoreManager.Instance != null && TeamScoreManager.Instance.IsGameOver) yield break;
        Spawn(PickSpawnPoint());
    }

    Transform PickSpawnPoint()
    {
        TeamMember player = GameRefs.Instance != null ? GameRefs.Instance.player : null;
        if (player == null) return spawnPoints[Random.Range(0, spawnPoints.Length)];

        // Samla punkter som ligger tillräckligt långt från spelaren och välj en slumpmässigt.
        List<Transform> ok = new List<Transform>();
        foreach (Transform p in spawnPoints)
        {
            if (Vector3.Distance(p.position, player.transform.position) >= minDistanceFromPlayer) ok.Add(p);
        }
        if (ok.Count > 0) return ok[Random.Range(0, ok.Count)];
        return GameRefs.SafestPoint(spawnPoints, Team.Enemy);
    }

    string NextName()
    {
        if (enemyNames == null || enemyNames.Count == 0) return "Fiende";
        string n = enemyNames[nameIndex % enemyNames.Count];
        nameIndex++;
        return n;
    }
}
