using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Spelarens vapen: hitscan-skjutning (vänsterklick), sikta (högerklick), ladda om (R).
/// Spridningen beror på om man siktar och vilket kameraläge man är i.
/// </summary>
[RequireComponent(typeof(TeamMember), typeof(Health))]
public class PlayerShooter : MonoBehaviour
{
    [Header("Vapen")]
    public float damage = 25f;
    [Tooltip("Sekunder mellan skott (0,1 = 600 skott/minut)")]
    public float fireInterval = 0.1f;
    public int magazineSize = 30;
    public int startReserveAmmo = 150;
    public float reloadTime = 1.6f;
    public float range = 250f;

    [Header("Spridning i grader")]
    [Tooltip("Skjuta utan att sikta (båda lägena)")]
    public float hipSpread = 3.5f;
    [Tooltip("Sikta i tredjeperson")]
    public float thirdPersonAimSpread = 1f;
    [Tooltip("Sikta ner i kornet i förstaperson (ADS)")]
    public float adsSpread = 0.15f;

    [Header("Referenser")]
    public CameraModeController cameraModes;
    [Tooltip("Varifrån spårljuset ritas i tredjeperson")]
    public Transform thirdPersonMuzzle;
    [Tooltip("Varifrån spårljuset ritas i förstaperson (viewmodelns pipa)")]
    public Transform firstPersonMuzzle;
    public TracerLine tracer;
    public AudioSource audioSource;
    [Tooltip("Lämna tom = genererat placeholder-ljud")]
    public AudioClip shotSound;
    [Tooltip("Vilka lager skotten kan träffa")]
    public LayerMask hitMask = ~0;

    public int AmmoInMagazine { get; private set; }
    public int ReserveAmmo { get; private set; }
    public bool IsReloading { get; private set; }
    public bool IsAiming { get; private set; }
    public float CurrentSpread { get; private set; }

    /// <summary>Anropas när vi träffar en fiende. true = huvudträff. Används för hitmarker.</summary>
    public event Action<bool> HitConfirmed;

    TeamMember member;
    Health health;
    Camera cam;
    float nextFireTime;
    float reloadDoneTime;
    float lastShotTime = -999f;

    bool IsFirstPerson => cameraModes != null && cameraModes.IsFirstPerson;

    void Awake()
    {
        member = GetComponent<TeamMember>();
        health = GetComponent<Health>();
        Refill();
    }

    /// <summary>Fullt magasin och full reserv (vid respawn).</summary>
    public void Refill()
    {
        AmmoInMagazine = magazineSize;
        ReserveAmmo = startReserveAmmo;
        IsReloading = false;
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        // Saker som hindrar skjutning: död, mobilen uppe, rundan slut.
        bool blocked = health.IsDead || PhoneUI.IsOpen || mouse == null || cam == null
                       || (TeamScoreManager.Instance != null && TeamScoreManager.Instance.IsGameOver);

        IsAiming = !blocked && !IsReloading && mouse.rightButton.isPressed;

        // Välj spridning beroende på läge.
        if (!IsAiming) CurrentSpread = hipSpread;
        else CurrentSpread = IsFirstPerson ? adsSpread : thirdPersonAimSpread;

        if (IsReloading && Time.time >= reloadDoneTime) FinishReload();
        if (blocked) return;

        if (keyboard != null && keyboard.rKey.wasPressedThisFrame) StartReload();

        // Automatvapen: håll inne vänster musknapp.
        if (mouse.leftButton.isPressed && !IsReloading && Time.time >= nextFireTime)
        {
            if (AmmoInMagazine > 0) Fire();
            else StartReload();
        }
    }

    void LateUpdate()
    {
        // När man siktar, skjuter eller är i förstaperson vänds kroppen mot kamerans riktning.
        // (Starter Assets vänder annars kroppen åt det håll man går.)
        if (health.IsDead || cam == null) return;
        bool recentlyShot = Time.time - lastShotTime < 0.6f;
        if (IsAiming || recentlyShot || IsFirstPerson)
        {
            transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
        }
    }

    void Fire()
    {
        nextFireTime = Time.time + fireInterval;
        lastShotTime = Time.time;
        AmmoInMagazine--;

        Transform camT = cam.transform;
        Vector3 direction = Combat.ApplySpread(camT.forward, CurrentSpread);

        // Strålen startar i höjd med spelaren, inte vid kameran.
        // Annars kan man i tredjeperson träffa saker som står mellan kameran och spelaren.
        float skip = Mathf.Max(0f, Vector3.Dot(member.AimPoint - camT.position, camT.forward));
        Vector3 origin = camT.position + camT.forward * skip;

        DamageInfo dmg = DamageInfo.From(member, damage);
        Hitbox hit = Combat.Shoot(origin, direction, range, hitMask, transform, dmg, out Vector3 endPoint);

        // Hitmarker bara om vi träffade någon i ett annat lag.
        if (hit != null && hit.Member != null && hit.Member.team != member.team)
        {
            HitConfirmed?.Invoke(hit.isHead);
        }

        Transform muzzle = IsFirstPerson ? firstPersonMuzzle : thirdPersonMuzzle;
        if (tracer != null && muzzle != null) tracer.Show(muzzle.position, endPoint);

        if (audioSource != null) audioSource.PlayOneShot(shotSound != null ? shotSound : PlaceholderAudio.Shot, 0.6f);
        if (cameraModes != null) cameraModes.Kick();
    }

    void StartReload()
    {
        if (IsReloading || AmmoInMagazine >= magazineSize || ReserveAmmo <= 0) return;
        IsReloading = true;
        reloadDoneTime = Time.time + reloadTime;
    }

    void FinishReload()
    {
        IsReloading = false;
        int needed = magazineSize - AmmoInMagazine;
        int taken = Mathf.Min(needed, ReserveAmmo);
        AmmoInMagazine += taken;
        ReserveAmmo -= taken;
    }
}
