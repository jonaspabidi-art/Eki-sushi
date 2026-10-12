using UnityEngine;

/// <summary>
/// Genererar enkla ljud med kod så att spelet låter något innan riktiga ljudfiler finns.
/// Byt ut dem genom att dra in egna AudioClips i inspektorn (t.ex. "Call Sound" på en killstreak).
/// </summary>
public static class PlaceholderAudio
{
    const int SampleRate = 22050;
    static AudioClip ring, shot, activate;

    // Ljuden skapas första gången de behövs och sparas sedan.
    public static AudioClip Ring => ring != null ? ring : (ring = MakeRing());
    public static AudioClip Shot => shot != null ? shot : (shot = MakeShot());
    public static AudioClip Activate => activate != null ? activate : (activate = MakeActivate());

    // Svensk ringsignal är en ton på 425 Hz.
    static AudioClip MakeRing()
    {
        float length = 2f;
        float[] data = new float[(int)(SampleRate * length)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            bool on = (t % 1f) < 0.6f; // 0,6 s ton, 0,4 s tyst
            data[i] = on ? 0.25f * Mathf.Sin(2f * Mathf.PI * 425f * t) : 0f;
        }
        return Create("Placeholder_Ring", data);
    }

    // Brus som snabbt tonar ut = "pang".
    static AudioClip MakeShot()
    {
        float length = 0.15f;
        float[] data = new float[(int)(SampleRate * length)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            data[i] = Random.Range(-1f, 1f) * Mathf.Exp(-t * 35f) * 0.6f;
        }
        return Create("Placeholder_Shot", data);
    }

    // En stigande ton = "aktiverat!".
    static AudioClip MakeActivate()
    {
        float length = 0.5f;
        float[] data = new float[(int)(SampleRate * length)];
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float freq = Mathf.Lerp(400f, 1000f, t / length);
            phase += 2f * Mathf.PI * freq / SampleRate;
            data[i] = Mathf.Sin(phase) * 0.25f * (1f - t / length);
        }
        return Create("Placeholder_Activate", data);
    }

    static AudioClip Create(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
