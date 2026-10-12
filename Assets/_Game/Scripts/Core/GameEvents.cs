using System;
using UnityEngine;

/// <summary>
/// Information om en kill. Skickas till killfeed, poäng, killstreaks och popups.
/// </summary>
public struct KillInfo
{
    public string killerName;
    public Team killerTeam;
    public bool killerIsLocalPlayer;

    public string victimName;
    public Team victimTeam;
    public bool victimIsLocalPlayer;

    public bool isHeadshot;
    public GameObject victim;
}

/// <summary>
/// En central "anslagstavla" för händelser i spelet.
/// Skript kan lyssna (+=) på händelser utan att känna till varandra.
/// Viktigt: den som lyssnar ska alltid sluta lyssna (-=) i OnDisable,
/// annars kan döda objekt få anrop när scenen laddas om.
/// </summary>
public static class GameEvents
{
    public static event Action<KillInfo> Kill;
    public static event Action PlayerDied;
    public static event Action PlayerRespawned;

    /// <summary>En killstreak startade. string = källan, t.ex. "Mobilen" eller "Donation".</summary>
    public static event Action<KillstreakDefinition, string> KillstreakActivated;

    /// <summary>Ett kort meddelande till killfeeden, t.ex. "Ny kontakt upplåst".</summary>
    public static event Action<string, Color> Notice;

    /// <summary>Rundan är slut. true = spelarens lag vann.</summary>
    public static event Action<bool> GameOver;

    // "?.Invoke" anropar bara om någon lyssnar (annars är eventet null).
    public static void RaiseKill(KillInfo info) => Kill?.Invoke(info);
    public static void RaisePlayerDied() => PlayerDied?.Invoke();
    public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
    public static void RaiseKillstreakActivated(KillstreakDefinition def, string source) => KillstreakActivated?.Invoke(def, source);
    public static void RaiseNotice(string text, Color color) => Notice?.Invoke(text, color);
    public static void RaiseGameOver(bool playerWon) => GameOver?.Invoke(playerWon);
}
