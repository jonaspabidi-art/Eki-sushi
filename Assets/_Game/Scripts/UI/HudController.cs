using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD:en: ammo och hälsa nere till höger, lagpoäng högst upp, sikte i mitten,
/// och stora meddelanden (död, vinst/förlust).
/// </summary>
public class HudController : MonoBehaviour
{
    [Header("Spelaren")]
    public PlayerShooter shooter;
    public Health playerHealth;
    public PlayerLife playerLife;
    public CameraModeController cameraModes;

    [Header("Ammo och hälsa")]
    public Text ammoText;
    public Text healthText;
    [Tooltip("Fyllningen i hälsomätaren (pivot till vänster)")]
    public RectTransform healthFill;
    public Image healthFillImage;
    public Text streakText;

    [Header("Poäng")]
    public Text scoreText;
    public Text scoreGoalText;

    [Header("Mitten")]
    public Text centerText;
    [Tooltip("Fyra streck: upp, ner, vänster, höger")]
    public RectTransform[] crosshairBars;
    public float crosshairBaseGap = 6f;
    public float crosshairGapPerDegree = 7f;

    string gameOverMessage;
    float hitMarkerUntil;
    bool lastHitWasHead;

    void OnEnable()
    {
        GameEvents.GameOver += OnGameOver;
        if (shooter != null) shooter.HitConfirmed += OnHitConfirmed;
    }

    void OnDisable()
    {
        GameEvents.GameOver -= OnGameOver;
        if (shooter != null) shooter.HitConfirmed -= OnHitConfirmed;
    }

    void OnGameOver(bool playerWon)
    {
        gameOverMessage = playerWon ? "VINST!\n<size=28>Ni tog gatan.</size>" : "FÖRLUST\n<size=28>Gatan är deras.</size>";
    }

    void OnHitConfirmed(bool headshot)
    {
        hitMarkerUntil = Time.time + 0.12f;
        lastHitWasHead = headshot;
    }

    void Update()
    {
        UpdateAmmoAndHealth();
        UpdateScore();
        UpdateCenter();
        UpdateCrosshair();
    }

    void UpdateAmmoAndHealth()
    {
        if (shooter != null && ammoText != null)
        {
            ammoText.text = shooter.IsReloading
                ? "<size=26>LADDAR OM…</size>"
                : $"{shooter.AmmoInMagazine}<size=24> / {shooter.ReserveAmmo}</size>";
        }

        if (playerHealth != null)
        {
            float n = playerHealth.Normalized;
            if (healthText != null) healthText.text = Mathf.CeilToInt(playerHealth.Current).ToString();
            if (healthFill != null) healthFill.localScale = new Vector3(n, 1f, 1f);
            if (healthFillImage != null) healthFillImage.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(0.3f, 0.9f, 0.4f), n);
        }

        if (streakText != null && KillstreakManager.Instance != null)
        {
            streakText.text = $"STREAK {KillstreakManager.Instance.CurrentStreak}   •   [TAB] MOBIL   •   [V] KAMERA";
        }
    }

    void UpdateScore()
    {
        TeamScoreManager score = TeamScoreManager.Instance;
        if (score == null) return;
        if (scoreText != null)
        {
            scoreText.text = $"<color=#5AB8FF>DITT LAG  {score.PlayerTeamScore}</color>   –   <color=#FF5A4D>{score.EnemyTeamScore}  FIENDER</color>";
        }
        if (scoreGoalText != null) scoreGoalText.text = $"Först till {score.scoreToWin}   •   Poäng: {score.PlayerPoints}";
    }

    void UpdateCenter()
    {
        if (centerText == null) return;

        if (!string.IsNullOrEmpty(gameOverMessage))
        {
            centerText.text = gameOverMessage;
        }
        else if (playerHealth != null && playerHealth.IsDead)
        {
            float t = playerLife != null ? playerLife.RespawnTimeLeft : 0f;
            centerText.text = $"DU DOG\n<size=26>Respawn om {Mathf.CeilToInt(t)}</size>";
        }
        else
        {
            centerText.text = "";
        }
    }

    void UpdateCrosshair()
    {
        if (crosshairBars == null || crosshairBars.Length < 4) return;

        bool dead = playerHealth != null && playerHealth.IsDead;
        // I ADS (förstaperson + sikta) används vapnets sikte i stället för hårkorset.
        bool ads = cameraModes != null && cameraModes.IsFirstPerson && shooter != null && shooter.IsAiming;
        bool show = !dead && !ads && !PhoneUI.IsOpen;

        float spread = shooter != null ? shooter.CurrentSpread : 1f;
        float gap = crosshairBaseGap + spread * crosshairGapPerDegree;

        // Hitmarker: korset blir rött (huvud) eller vitt-gult (kropp) en kort stund.
        Color color = Time.time < hitMarkerUntil
            ? (lastHitWasHead ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.9f, 0.4f))
            : new Color(1f, 1f, 1f, 0.85f);

        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        for (int i = 0; i < 4; i++)
        {
            RectTransform bar = crosshairBars[i];
            if (bar == null) continue;
            bar.gameObject.SetActive(show);
            bar.anchoredPosition = directions[i] * gap;
            Image img = bar.GetComponent<Image>();
            if (img != null) img.color = color;
        }
    }
}
