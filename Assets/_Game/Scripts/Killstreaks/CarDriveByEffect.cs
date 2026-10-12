using System.Collections;
using UnityEngine;

/// <summary>
/// "Ring RS6an": en bil kör längs en förutbestämd rutt (GameRefs.carRoute),
/// skjuter automatiskt på fiender som är bredvid bilen och kör sedan ut från kartan.
/// </summary>
public class CarDriveByEffect : KillstreakEffect
{
    [Header("Körning")]
    public float speed = 16f;
    [Tooltip("Grader per sekund bilen kan svänga")]
    public float turnSpeed = 240f;

    [Header("Vapen")]
    [Tooltip("Hur långt ut från bilens sidor den skjuter")]
    public float sideRange = 14f;
    public float fireInterval = 0.12f;
    public float damage = 34f;
    public float spreadDegrees = 2f;
    public LayerMask hitMask = ~0;
    public TracerLine leftGun;
    public TracerLine rightGun;

    [Header("Bilens mått och utseende")]
    public float carHalfWidth = 1f;
    public float carHalfLength = 2.3f;
    public float wheelRadius = 0.35f;
    public Transform[] wheels;
    public AudioSource audioSource;

    float nextFireTime;

    protected override IEnumerator Run()
    {
        Transform[] route = GameRefs.Instance != null ? GameRefs.Instance.carRoute : null;
        if (route == null || route.Length < 2)
        {
            Debug.LogWarning("RS6an: ingen rutt hittades (GameRefs.carRoute).");
            yield break;
        }

        // Börja på första punkten, riktad mot nästa.
        transform.position = route[0].position;
        transform.rotation = Quaternion.LookRotation(route[1].position - route[0].position);

        // Duration fungerar som maxtid (säkerhet om något går fel).
        float maxEndTime = Duration > 0f ? Time.time + Duration : float.MaxValue;

        for (int i = 1; i < route.Length; i++)
        {
            while (Time.time < maxEndTime)
            {
                Vector3 toPoint = route[i].position - transform.position;
                toPoint.y = 0f;
                if (toPoint.magnitude < 0.3f) break; // framme vid punkten

                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(toPoint), turnSpeed * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, route[i].position, speed * Time.deltaTime);

                SpinWheels();
                ShootSides();
                yield return null;
            }
        }
    }

    void SpinWheels()
    {
        if (wheels == null) return;
        // Hjulen är cylindrar som lagts ner, så de rullar runt sin egen Y-axel.
        float degrees = speed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg;
        foreach (Transform w in wheels)
        {
            if (w != null) w.Rotate(Vector3.up, degrees, Space.Self);
        }
    }

    void ShootSides()
    {
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireInterval;

        TeamMember bestLeft = null, bestRight = null;
        float leftDistance = float.MaxValue, rightDistance = float.MaxValue;

        foreach (TeamMember m in TeamMember.All)
        {
            if (m.team != Team.Enemy || !m.IsAlive) continue;

            // Gör om fiendens position till bilens eget koordinatsystem:
            // x = åt sidan (minus = vänster), z = framåt/bakåt.
            Vector3 local = transform.InverseTransformPoint(m.AimPoint);
            float side = Mathf.Abs(local.x);

            if (Mathf.Abs(local.z) > carHalfLength + sideRange * 0.6f) continue; // för långt fram/bak
            if (side < carHalfWidth * 0.5f || side > carHalfWidth + sideRange) continue; // inte vid sidan

            if (local.x < 0f && side < leftDistance) { leftDistance = side; bestLeft = m; }
            if (local.x > 0f && side < rightDistance) { rightDistance = side; bestRight = m; }
        }

        ShootAt(leftGun, bestLeft);
        ShootAt(rightGun, bestRight);
    }

    void ShootAt(TracerLine gun, TeamMember victim)
    {
        if (gun == null || victim == null) return;
        Vector3 origin = gun.transform.position;
        Vector3 direction = Combat.ApplySpread((victim.AimPoint - origin).normalized, spreadDegrees);
        Combat.Shoot(origin, direction, sideRange * 2f, hitMask, transform, MakeDamage(damage), out Vector3 end);
        gun.Show(origin, end);
        if (audioSource != null) audioSource.PlayOneShot(PlaceholderAudio.Shot, 0.5f);
    }
}
