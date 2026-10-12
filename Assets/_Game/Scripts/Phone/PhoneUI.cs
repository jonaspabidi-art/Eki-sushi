using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Mobilen längst ner till höger. Tab öppnar/stänger.
/// Kontaktlistan byggs automatiskt från KillstreakManager.killstreaks, så nya killstreaks dyker upp av sig själva.
/// Låsta kontakter är gråa. Klicka på en upplåst kontakt → "Ringer..." i 2 sekunder → effekten startar.
/// </summary>
public class PhoneUI : MonoBehaviour
{
    /// <summary>true när mobilen är uppe. Andra skript (t.ex. vapnet) kollar detta.</summary>
    public static bool IsOpen { get; private set; }

    [Header("Referenser (sätts av scenbyggaren)")]
    public RectTransform phoneRoot;
    public RectTransform contactList;
    public GameObject callingPanel;
    public Text callingTitle;
    public Text callingSubtitle;
    public Text statusText;
    public AudioSource audioSource;
    [Tooltip("Starter Assets-kontrollern, så att kameran låses när mobilen är uppe")]
    public ThirdPersonController playerController;

    [Header("Inställningar")]
    [Tooltip("Hur länge det ringer innan effekten startar")]
    public float callDuration = 2f;
    public float slideSpeed = 12f;
    public Vector2 openPosition = new Vector2(-20f, 150f);
    public Vector2 closedPosition = new Vector2(-20f, -520f);

    [Header("Färger")]
    public Color lockedColor = new Color(0.25f, 0.25f, 0.27f, 1f);
    public Color availableColor = new Color(0.15f, 0.55f, 0.3f, 1f);
    public Color usedColor = new Color(0.2f, 0.2f, 0.35f, 1f);

    // En rad i kontaktlistan.
    class ContactRow
    {
        public KillstreakDefinition definition;
        public Button button;
        public Image background;
        public Text title;
        public Text subtitle;
    }

    readonly List<ContactRow> rows = new List<ContactRow>();
    bool isCalling;

    void Start()
    {
        BuildRows();
        SetOpen(false);
        if (phoneRoot != null) phoneRoot.anchoredPosition = closedPosition;
        if (callingPanel != null) callingPanel.SetActive(false);
    }

    void OnDisable()
    {
        IsOpen = false;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.tabKey.wasPressedThisFrame) SetOpen(!IsOpen);

        // Glid upp/ner mjukt.
        if (phoneRoot != null)
        {
            Vector2 target = IsOpen ? openPosition : closedPosition;
            float t = 1f - Mathf.Exp(-slideSpeed * Time.unscaledDeltaTime);
            phoneRoot.anchoredPosition = Vector2.Lerp(phoneRoot.anchoredPosition, target, t);
        }

        RefreshRows();
    }

    void SetOpen(bool open)
    {
        IsOpen = open;
        // Visa muspekaren när mobilen är uppe så att man kan klicka.
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        if (playerController != null) playerController.LockCameraPosition = open;
    }

    void BuildRows()
    {
        KillstreakManager manager = KillstreakManager.Instance;
        if (manager == null || contactList == null) return;

        foreach (KillstreakDefinition def in manager.killstreaks)
        {
            ContactRow row = new ContactRow { definition = def };

            row.background = UiFactory.CreateImage(def.codeWord, contactList, lockedColor);
            row.background.raycastTarget = true; // måste vara klickbar
            LayoutElement layout = row.background.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 64f;

            row.button = row.background.gameObject.AddComponent<Button>();
            row.button.targetGraphic = row.background;
            // "() => ..." är en liten anonym funktion som körs vid klick.
            row.button.onClick.AddListener(() => OnContactClicked(row));

            row.title = UiFactory.CreateText("Namn", row.background.transform, def.codeWord, 22, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
            UiFactory.Stretch(row.title.rectTransform, 8f);

            row.subtitle = UiFactory.CreateText("Info", row.background.transform, "", 14, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.75f));
            UiFactory.Stretch(row.subtitle.rectTransform, 8f);

            rows.Add(row);
        }
    }

    void RefreshRows()
    {
        KillstreakManager manager = KillstreakManager.Instance;
        if (manager == null) return;

        if (statusText != null) statusText.text = $"Streak: {manager.CurrentStreak}";

        foreach (ContactRow row in rows)
        {
            KillstreakDefinition def = row.definition;
            bool unlocked = manager.IsUnlocked(def);
            bool used = manager.IsUsed(def);
            bool available = unlocked && !used;

            row.button.interactable = available && !isCalling && IsOpen;

            if (!unlocked)
            {
                row.background.color = lockedColor;
                row.title.color = new Color(1f, 1f, 1f, 0.35f);
                row.subtitle.text = $"LÅST  •  {manager.CurrentStreak}/{def.killsRequired} kills";
            }
            else if (used)
            {
                row.background.color = usedColor;
                row.title.color = new Color(1f, 1f, 1f, 0.6f);
                row.subtitle.text = "Redan ringd";
            }
            else
            {
                row.background.color = availableColor;
                row.title.color = Color.white;
                row.subtitle.text = string.IsNullOrEmpty(def.description) ? "Klicka för att ringa" : def.description;
            }
        }
    }

    void OnContactClicked(ContactRow row)
    {
        KillstreakManager manager = KillstreakManager.Instance;
        if (isCalling || manager == null || !manager.IsAvailable(row.definition)) return;
        StartCoroutine(CallRoutine(row.definition));
    }

    IEnumerator CallRoutine(KillstreakDefinition def)
    {
        isCalling = true;
        KillstreakManager.Instance.MarkUsed(def); // markera direkt så man inte kan dubbelklicka

        if (callingPanel != null) callingPanel.SetActive(true);
        if (callingSubtitle != null) callingSubtitle.text = def.displayName;

        if (audioSource != null)
        {
            audioSource.clip = def.callSound != null ? def.callSound : PlaceholderAudio.Ring;
            audioSource.Play();
        }

        // "Ringer..." med prickar som tickar.
        for (float t = 0f; t < callDuration; t += Time.deltaTime)
        {
            int dots = 1 + (int)(t * 3f) % 3;
            if (callingTitle != null) callingTitle.text = $"Ringer {def.codeWord}{new string('.', dots)}";
            yield return null;
        }

        if (audioSource != null) audioSource.Stop();
        if (callingPanel != null) callingPanel.SetActive(false);
        isCalling = false;

        if (KillstreakActivator.Instance != null) KillstreakActivator.Instance.Activate(def, "Mobilen");
        SetOpen(false);
    }
}
