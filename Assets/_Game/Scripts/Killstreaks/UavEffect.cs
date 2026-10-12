using System.Collections;
using UnityEngine;

/// <summary>
/// UAV ("Ring snitchen"): alla fiender syns som röda prickar på minimapen under Duration sekunder.
/// </summary>
public class UavEffect : KillstreakEffect
{
    protected override IEnumerator Run()
    {
        MinimapBlip.RevealEnemies(Duration);
        yield return new WaitForSeconds(Duration);
    }
}
