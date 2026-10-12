using UnityEngine;

/// <summary>
/// Allt som behövs för att beskriva en träff.
/// "struct" är en liten datatyp som kopieras i stället för att delas, perfekt för sådant här.
/// </summary>
public struct DamageInfo
{
    public float amount;            // Hur mycket skada
    public bool isHeadshot;         // Sätts av Hitbox om träffen var i huvudet
    public Vector3 point;           // Var träffen skedde

    public Team attackerTeam;       // Vilket lag skytten tillhör (används mot friendly fire)
    public string attackerName;     // Visas i killfeeden
    public bool attackerIsLocalPlayer;
    public GameObject attacker;

    /// <summary>Snabbt sätt att skapa skada från en lagmedlem.</summary>
    public static DamageInfo From(TeamMember attacker, float amount)
    {
        return new DamageInfo
        {
            amount = amount,
            attackerTeam = attacker.team,
            attackerName = attacker.displayName,
            attackerIsLocalPlayer = attacker.isLocalPlayer,
            attacker = attacker.gameObject
        };
    }
}
