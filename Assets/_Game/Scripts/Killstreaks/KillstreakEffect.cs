using System.Collections;
using UnityEngine;

/// <summary>
/// Basklass för alla killstreak-effekter.
/// Så här gör du en ny effekt:
///   1. Skapa en klass som ärver från KillstreakEffect.
///   2. Skriv vad den gör i Run() (en coroutine).
///   3. Lägg komponenten på en tom prefab och dra in prefaben i en KillstreakDefinition.
/// När Run() är klar förstörs effekten automatiskt.
/// </summary>
public abstract class KillstreakEffect : MonoBehaviour
{
    /// <summary>Datat som startade effekten (namn, varaktighet osv).</summary>
    protected KillstreakDefinition Definition { get; private set; }

    /// <summary>Var effekten kom ifrån, t.ex. "Mobilen" eller "Donation: Kalle".</summary>
    protected string Source { get; private set; }

    protected float Duration => Definition != null ? Definition.duration : 10f;

    /// <summary>Namnet som visas i killfeeden när effekten dödar någon.</summary>
    protected string KillfeedName => Definition != null ? Definition.codeWord : name;

    /// <summary>Anropas av KillstreakActivator direkt efter att prefaben skapats.</summary>
    public void Activate(KillstreakDefinition definition, string source)
    {
        Definition = definition;
        Source = source;
        StartCoroutine(RunAndCleanUp());
    }

    IEnumerator RunAndCleanUp()
    {
        yield return Run();
        Destroy(gameObject);
    }

    /// <summary>Här skriver varje effekt vad den gör.</summary>
    protected abstract IEnumerator Run();

    /// <summary>Skapar skada som räknas till spelarens lag.</summary>
    protected DamageInfo MakeDamage(float amount)
    {
        return new DamageInfo
        {
            amount = amount,
            attackerTeam = Team.Player,
            attackerName = KillfeedName,
            attackerIsLocalPlayer = false, // killstreak-kills räknas inte till din egen streak
            attacker = gameObject
        };
    }
}
