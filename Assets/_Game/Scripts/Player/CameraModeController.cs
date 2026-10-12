using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Växlar mellan tredjeperson och förstaperson med V.
/// - Två Cinemachine-kameror; den aktiva slås på och CinemachineBrain blandar mjukt mellan dem.
/// - I förstaperson göms spelarens kropp (lagret "PlayerBody") och viewmodel-vapnet visas.
/// - Zoomar när man siktar (högerklick).
/// - Valt läge sparas i PlayerPrefs och finns kvar efter omstart av rundan.
/// </summary>
public class CameraModeController : MonoBehaviour
{
    const string PrefsKey = "EkiGame_FirstPerson";

    [Header("Kameror")]
    public CinemachineCamera thirdPersonCamera;
    public CinemachineCamera firstPersonCamera;
    public Camera mainCamera;
    public PlayerShooter shooter;

    [Header("Övergång")]
    [Tooltip("Sekunder för den mjuka övergången mellan lägena")]
    public float blendTime = 0.2f;

    [Header("Tredjeperson")]
    public float thirdPersonFov = 55f;
    public float thirdPersonAimFov = 40f;
    public float thirdPersonDistance = 3.5f;
    [Tooltip("Avstånd när man siktar = närmare axeln")]
    public float thirdPersonAimDistance = 1.4f;

    [Header("Förstaperson")]
    public float firstPersonFov = 70f;
    public float adsFov = 45f;

    [Tooltip("Hur snabbt zoomen ändras")]
    public float zoomSpeed = 12f;

    [Header("Viewmodel (vapnet i förstaperson)")]
    public Transform viewmodel;
    public Vector3 hipPosition = new Vector3(0.22f, -0.2f, 0.45f);
    [Tooltip("Position när man siktar. Y väljs så att vapnets sikte hamnar mitt i bild.")]
    public Vector3 adsPosition = new Vector3(0f, -0.065f, 0.28f);

    [Tooltip("Lagret som spelarens kropp ligger på")]
    public string playerBodyLayer = "PlayerBody";

    public bool IsFirstPerson { get; private set; }

    CinemachineThirdPersonFollow thirdPersonFollow;
    Health health;
    float switchTime = -999f;
    float kick;
    int bodyMask;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        health = GetComponent<Health>();
        if (thirdPersonCamera != null) thirdPersonFollow = thirdPersonCamera.GetComponent<CinemachineThirdPersonFollow>();

        // Ställ in den mjuka övergången på kamerans "hjärna".
        CinemachineBrain brain = mainCamera != null ? mainCamera.GetComponent<CinemachineBrain>() : null;
        if (brain != null)
        {
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendTime);
        }

        int layer = LayerMask.NameToLayer(playerBodyLayer);
        bodyMask = layer >= 0 ? 1 << layer : 0;

        // Läs sparat läge (1 = förstaperson).
        SetMode(PlayerPrefs.GetInt(PrefsKey, 0) == 1, false);
        switchTime = -999f; // ingen övergång vid start
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.vKey.wasPressedThisFrame && !PhoneUI.IsOpen)
        {
            SetMode(!IsFirstPerson, true);
        }

        UpdateZoom();
        UpdateVisibility();
        UpdateViewmodel();
    }

    void SetMode(bool firstPerson, bool save)
    {
        IsFirstPerson = firstPerson;
        switchTime = Time.time;

        // Bara en kamera är aktiv åt gången. Brain blandar automatiskt.
        if (thirdPersonCamera != null) thirdPersonCamera.gameObject.SetActive(!firstPerson);
        if (firstPersonCamera != null) firstPersonCamera.gameObject.SetActive(firstPerson);

        if (save)
        {
            PlayerPrefs.SetInt(PrefsKey, firstPerson ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    void UpdateZoom()
    {
        bool aiming = shooter != null && shooter.IsAiming;
        // Mjuk övergång som inte beror på bildfrekvensen.
        float t = 1f - Mathf.Exp(-zoomSpeed * Time.deltaTime);

        if (thirdPersonCamera != null)
        {
            float targetFov = aiming ? thirdPersonAimFov : thirdPersonFov;
            thirdPersonCamera.Lens.FieldOfView = Mathf.Lerp(thirdPersonCamera.Lens.FieldOfView, targetFov, t);
        }
        if (thirdPersonFollow != null)
        {
            float targetDistance = aiming ? thirdPersonAimDistance : thirdPersonDistance;
            thirdPersonFollow.CameraDistance = Mathf.Lerp(thirdPersonFollow.CameraDistance, targetDistance, t);
        }
        if (firstPersonCamera != null)
        {
            float targetFov = aiming ? adsFov : firstPersonFov;
            firstPersonCamera.Lens.FieldOfView = Mathf.Lerp(firstPersonCamera.Lens.FieldOfView, targetFov, t);
        }
    }

    void UpdateVisibility()
    {
        // Göm kroppen först en bit in i övergången så att den inte "poppar" bort direkt.
        bool blendMostlyDone = Time.time - switchTime >= blendTime * 0.6f;
        bool hideBody = IsFirstPerson && blendMostlyDone;

        if (mainCamera != null && bodyMask != 0)
        {
            int mask = mainCamera.cullingMask;
            mainCamera.cullingMask = hideBody ? (mask & ~bodyMask) : (mask | bodyMask);
        }

        if (viewmodel != null)
        {
            bool alive = health == null || !health.IsDead;
            bool show = IsFirstPerson && blendMostlyDone && alive;
            if (viewmodel.gameObject.activeSelf != show) viewmodel.gameObject.SetActive(show);
        }
    }

    void UpdateViewmodel()
    {
        if (viewmodel == null) return;
        bool aiming = shooter != null && shooter.IsAiming;
        float t = 1f - Mathf.Exp(-zoomSpeed * 1.5f * Time.deltaTime);

        // Rekyl: vapnet knuffas bakåt och glider tillbaka.
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-20f * Time.deltaTime));
        Vector3 target = (aiming ? adsPosition : hipPosition) + Vector3.back * kick;
        viewmodel.localPosition = Vector3.Lerp(viewmodel.localPosition, target, t);
    }

    /// <summary>Anropas av vapnet vid varje skott.</summary>
    public void Kick()
    {
        kick = Mathf.Min(kick + 0.025f, 0.07f);
    }
}
