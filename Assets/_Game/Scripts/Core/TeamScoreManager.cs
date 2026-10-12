using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Räknar lagpoäng (kills per lag). Först till scoreToWin vinner, sedan startar rundan om.
/// Räknar också spelarens personliga poäng (100 per kill, extra för headshot).
/// </summary>
public class TeamScoreManager : MonoBehaviour
{
    public static TeamScoreManager Instance { get; private set; }

    [Tooltip("Antal kills som krävs för att vinna rundan")]
    public int scoreToWin = 30;

    [Header("Personliga poäng")]
    public int killPoints = 100;
    public int headshotBonus = 50;

    [Tooltip("Sekunder innan ny runda startar")]
    public float restartDelay = 6f;

    public int PlayerTeamScore { get; private set; }
    public int EnemyTeamScore { get; private set; }
    public int PlayerPoints { get; private set; }
    public bool IsGameOver { get; private set; }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f; // säkerhet om förra rundan slutade i slowmotion
    }

    void OnEnable() => GameEvents.Kill += OnKill;
    void OnDisable() => GameEvents.Kill -= OnKill;

    public int PointsFor(KillInfo kill) => killPoints + (kill.isHeadshot ? headshotBonus : 0);

    void OnKill(KillInfo kill)
    {
        if (IsGameOver || kill.killerTeam == kill.victimTeam) return;

        if (kill.killerTeam == Team.Player) PlayerTeamScore++;
        else EnemyTeamScore++;

        if (kill.killerIsLocalPlayer) PlayerPoints += PointsFor(kill);

        if (PlayerTeamScore >= scoreToWin) StartCoroutine(EndRound(true));
        else if (EnemyTeamScore >= scoreToWin) StartCoroutine(EndRound(false));
    }

    // En "coroutine" är en funktion som kan pausa (yield) och fortsätta senare.
    IEnumerator EndRound(bool playerWon)
    {
        IsGameOver = true;
        GameEvents.RaiseGameOver(playerWon);

        Time.timeScale = 0.3f; // dramatisk slowmotion
        yield return new WaitForSecondsRealtime(restartDelay);
        Time.timeScale = 1f;

        // Ladda om samma scen = ny runda. Kameraläget sparas i PlayerPrefs.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
