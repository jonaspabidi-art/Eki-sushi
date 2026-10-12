using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimap: en ortografisk kamera ovanför spelaren som renderar till en liten textur,
/// som sedan visas i en RawImage uppe till vänster.
/// Låg upplösning (256x256) för att spara prestanda.
/// </summary>
[RequireComponent(typeof(Camera))]
public class MinimapController : MonoBehaviour
{
    public Transform player;
    public RawImage targetImage;
    [Tooltip("Text som visar UAV-tid")]
    public Text uavLabel;

    public float height = 60f;
    [Tooltip("Hur många meter från mitten till kanten som syns")]
    public float viewSize = 35f;
    [Tooltip("Texturens upplösning. Lägre = snabbare")]
    public int resolution = 256;
    [Tooltip("Rotera kartan med kameran (som i CoD)")]
    public bool rotateWithCamera = true;

    Camera cam;
    RenderTexture renderTexture;

    void Awake()
    {
        MinimapBlip.ResetUav(); // ny runda = ingen UAV

        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = viewSize;

        renderTexture = new RenderTexture(resolution, resolution, 16) { name = "MinimapRT" };
        cam.targetTexture = renderTexture;
        if (targetImage != null) targetImage.texture = renderTexture;
    }

    void LateUpdate()
    {
        if (player == null) return;

        transform.position = player.position + Vector3.up * height;
        Camera main = Camera.main;
        float yaw = rotateWithCamera && main != null ? main.transform.eulerAngles.y : 0f;
        transform.rotation = Quaternion.Euler(90f, yaw, 0f); // titta rakt ner

        if (uavLabel != null)
        {
            bool active = MinimapBlip.UavActive;
            uavLabel.enabled = active;
            if (active) uavLabel.text = $"UAV {Mathf.CeilToInt(MinimapBlip.UavTimeLeft)}s";
        }
    }

    void OnDestroy()
    {
        if (renderTexture != null)
        {
            if (cam != null) cam.targetTexture = null;
            renderTexture.Release();
            Destroy(renderTexture);
        }
    }
}
