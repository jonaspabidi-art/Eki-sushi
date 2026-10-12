using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Testkälla: tangenterna 1–3 låtsas att någon donerar.
/// Beloppen matchas mot reglerna i EventRouter, som bestämmer vilken killstreak som startar.
/// Ingen nätverkskoppling, bara för test.
/// </summary>
public class DebugEventSource : MonoBehaviour, IExternalEventSource
{
    [Serializable]
    public class DebugDonation
    {
        public Key key = Key.Digit1;
        public string userName = "Testtittare";
        public float amount = 20f;
        public string eventType = "donation";
    }

    public List<DebugDonation> donations = new List<DebugDonation>
    {
        new DebugDonation { key = Key.Digit1, userName = "Snålgrisen", amount = 20f },
        new DebugDonation { key = Key.Digit2, userName = "Mellanmjölk", amount = 50f },
        new DebugDonation { key = Key.Digit3, userName = "Storsponsorn", amount = 100f },
    };

    public string SourceName => "Debug";
    public event Action<ExternalEvent> EventReceived;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        foreach (DebugDonation d in donations)
        {
            if (!keyboard[d.key].wasPressedThisFrame) continue;
            EventReceived?.Invoke(new ExternalEvent
            {
                sourceName = SourceName,
                eventType = d.eventType,
                userName = d.userName,
                amount = d.amount,
                message = "Testdonation"
            });
        }
    }
}
