using System;

/// <summary>
/// En händelse som kommer utifrån, t.ex. en donation eller prenumeration från en stream.
/// </summary>
[Serializable]
public struct ExternalEvent
{
    public string sourceName;   // T.ex. "Debug", "Twitch", "Streamlabs"
    public string eventType;    // T.ex. "donation", "sub", "raid"
    public string userName;     // Vem som skickade
    public float amount;        // Belopp (kronor, antal subs osv.)
    public string message;      // Valfritt meddelande
}

/// <summary>
/// Allt som kan skicka externa händelser implementerar detta interface.
/// Ett interface är ett "kontrakt": klassen lovar att ha de här medlemmarna.
/// Senare kan en TwitchEventSource eller StreamlabsEventSource implementera samma sak
/// utan att EventRouter behöver ändras.
/// </summary>
public interface IExternalEventSource
{
    string SourceName { get; }
    event Action<ExternalEvent> EventReceived;
}
