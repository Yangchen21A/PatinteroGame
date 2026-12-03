using UnityEngine;

/// <summary>
/// Week 14: sound feedback. All sounds are generated in code (simple tones), so there are no
/// third-party audio files to license. Every sound also has an on-screen text equivalent.
/// </summary>
public class Sfx : MonoBehaviour
{
    public enum Sound { Click, Point, Tagged, Win, Lose }

    private static Sfx instance;
    private AudioSource source;
    private AudioClip click, point, tagged, win, lose;

    public static void Play(Sound s)
    {
        if (instance == null) instance = new GameObject("Sfx").AddComponent<Sfx>();
        instance.PlayInternal(s);
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

        click  = Tones("click",  0.05f, 880f);
        point  = Tones("point",  0.10f, 660f, 990f);
        tagged = Tones("tagged", 0.18f, 220f, 160f);
        win    = Tones("win",    0.12f, 523f, 659f, 784f, 1047f);
        lose   = Tones("lose",   0.16f, 392f, 330f, 262f);
    }

    private void PlayInternal(Sound s)
    {
        AudioClip clip = s switch
        {
            Sound.Point => point, Sound.Tagged => tagged, Sound.Win => win, Sound.Lose => lose, _ => click
        };
        source.PlayOneShot(clip, 0.6f);
    }

    private static AudioClip Tones(string name, float noteLength, params float[] freqs)
    {
        const int rate = 22050;
        int perNote = Mathf.RoundToInt(rate * noteLength);
        var data = new float[perNote * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / rate;
                float env = 1f - (float)i / perNote;                         // fade out
                float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freqs[n] * t)); // retro square wave
                data[n * perNote + i] = square * env * 0.25f;
            }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
