using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sitter på allt som kan skjuta eller bli skjutet: spelaren, fiender och allierade.
/// Håller koll på lag och vilket namn som visas i killfeeden.
/// </summary>
public class TeamMember : MonoBehaviour
{
    // En statisk lista med alla aktiva lagmedlemmar.
    // "static" betyder att listan delas av alla TeamMember-objekt,
    // så att bots snabbt kan hitta mål utan att söka igenom hela scenen.
    public static readonly List<TeamMember> All = new List<TeamMember>();

    [Tooltip("Vilket lag objektet tillhör")]
    public Team team = Team.Enemy;

    [Tooltip("Namnet som visas i killfeeden")]
    public string displayName = "Okänd";

    [Tooltip("Bocka i för den lokala spelaren (den du styr)")]
    public bool isLocalPlayer;

    [Tooltip("Höjd över fötterna där andra siktar (ungefär bröstet)")]
    public float aimHeight = 1.3f;

    // Egenskap (property) som bara går att läsa utifrån.
    public Health Health { get; private set; }

    // => är en kortform för en property som räknas ut varje gång den läses.
    public bool IsAlive => Health == null || !Health.IsDead;
    public Vector3 AimPoint => transform.position + Vector3.up * aimHeight;

    void Awake()
    {
        Health = GetComponent<Health>();
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
}
