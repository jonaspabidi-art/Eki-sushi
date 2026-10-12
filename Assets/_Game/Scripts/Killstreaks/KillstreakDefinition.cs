using UnityEngine;

/// <summary>
/// En killstreak som data (ScriptableObject). Skapas i Unity via
/// högerklick i Project-fönstret → Create → Game → Killstreak.
/// Inget namn eller antal kills finns i koden, allt ställs in här.
/// </summary>
[CreateAssetMenu(menuName = "Game/Killstreak", fileName = "NewKillstreak")]
public class KillstreakDefinition : ScriptableObject
{
    [Header("Visning")]
    [Tooltip("Fullt namn, visas i killfeed och notiser. T.ex. \"Ring snitchen\"")]
    public string displayName = "Ny killstreak";

    [Tooltip("Kodordet som står i mobilens kontaktlista. T.ex. \"Snitchen\"")]
    public string codeWord = "Kontakt";

    [Tooltip("Kort förklaring som visas i mobilen")]
    [TextArea(2, 4)]
    public string description = "";

    [Header("Regler")]
    [Tooltip("Antal kills i rad som krävs för att låsa upp")]
    [Min(1)] public int killsRequired = 3;

    [Tooltip("Hur länge effekten varar i sekunder (effekten bestämmer själv hur värdet används)")]
    [Min(0)] public float duration = 15f;

    [Header("Effekt")]
    [Tooltip("Prefab med en komponent som ärver från KillstreakEffect")]
    public KillstreakEffect effectPrefab;

    [Header("Ljud (lämna tomt = placeholder-ljud)")]
    [Tooltip("Spelas under \"Ringer...\" i mobilen")]
    public AudioClip callSound;
    [Tooltip("Spelas när effekten startar")]
    public AudioClip activateSound;
}
