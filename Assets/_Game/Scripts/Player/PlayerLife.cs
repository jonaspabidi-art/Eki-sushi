using System.Collections;
using StarterAssets;
using UnityEngine;

/// <summary>
/// Hanterar spelarens död och respawn.
/// Vid död: stäng av styrningen, vänta, flytta till en säker spawnpunkt, full hälsa och ammo.
/// </summary>
[RequireComponent(typeof(Health))]
public class PlayerLife : MonoBehaviour
{
    [Tooltip("Sekunder innan respawn")]
    public float respawnDelay = 3f;

    public float RespawnTimeLeft => Mathf.Max(0f, respawnAt - Time.time);

    Health health;
    ThirdPersonController controller;   // Från Starter Assets
    CharacterController characterController;
    PlayerShooter shooter;
    float respawnAt;

    void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<ThirdPersonController>();
        characterController = GetComponent<CharacterController>();
        shooter = GetComponent<PlayerShooter>();
    }

    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    void OnDied(DamageInfo info)
    {
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        GameEvents.RaisePlayerDied();
        if (controller != null) controller.enabled = false;
        respawnAt = Time.time + respawnDelay;

        yield return new WaitForSeconds(respawnDelay);

        // Välj spawnpunkten längst bort från fienderna.
        Transform spawn = GameRefs.Instance != null
            ? GameRefs.SafestPoint(GameRefs.Instance.playerSpawnPoints, Team.Player)
            : null;

        if (spawn != null)
        {
            // CharacterController måste stängas av en stund, annars "studsar" den tillbaka.
            if (characterController != null) characterController.enabled = false;
            transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            if (characterController != null) characterController.enabled = true;
        }

        health.ResetHealth();
        if (shooter != null) shooter.Refill();
        if (controller != null) controller.enabled = true;
        GameEvents.RaisePlayerRespawned();
    }
}
