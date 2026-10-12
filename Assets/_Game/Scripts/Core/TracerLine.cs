using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Ritar ett kort spårljus (en linje) för ett skott. Billigt: en LineRenderer som tänds en kort stund.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class TracerLine : MonoBehaviour
{
    public float visibleTime = 0.04f;
    public float width = 0.03f;
    public Color color = new Color(1f, 0.85f, 0.4f, 1f);

    static Material sharedMaterial; // Ett material som delas av alla spårljus
    LineRenderer line;
    float hideTime;

    void Awake()
    {
        if (sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            sharedMaterial = new Material(shader);
        }

        line = GetComponent<LineRenderer>();
        line.sharedMaterial = sharedMaterial;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = width;
        line.endWidth = width * 0.5f;
        line.startColor = color;
        line.endColor = color;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
    }

    public void Show(Vector3 from, Vector3 to)
    {
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.enabled = true;
        hideTime = Time.time + visibleTime;
    }

    void Update()
    {
        if (line.enabled && Time.time >= hideTime) line.enabled = false;
    }
}
