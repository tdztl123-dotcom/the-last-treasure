using UnityEngine;

/// <summary>
/// Am thanh hieu ung cua game (2D, khong phu thuoc vi tri camera).
/// Cac clip lay tu Resources/Nhi_SoundLibrary (tro toi Assets/Nhi_sound).
/// Goi: Nhi_Sfx.Play(Nhi_Sfx.Sound.Collect) ... Dat san object "Nhi_Sfx" (3 AudioSource)
/// trong scene bang menu "Window > Nhi Tools > Dat san vao scene"; neu scene khong co thi tu tao.
/// </summary>
public sealed class Nhi_Sfx : MonoBehaviour
{
    public enum Sound { Collect, Hit, Jump, Lose, Win, Step }

    public const string LibraryPath = "Nhi_SoundLibrary";

    private static Nhi_Sfx instance;
    private Nhi_SoundLibrary library;
    private AudioSource effects;
    private AudioSource steps;
    private AudioSource music;

    /// <summary>Phat mot am thanh hieu ung.</summary>
    public static void Play(Sound sound)
    {
        Nhi_Sfx sfx = Instance;
        if (sfx)
            sfx.PlayInternal(sound);
    }

    /// <summary>Khoang cach giua 2 buoc chan (giay) khi di het toc do.</summary>
    public static float StepInterval =>
        Instance && instance.library ? instance.library.stepInterval : 0.38f;

    /// <summary>Dung am thang / thua (khi hoi sinh hoac chuyen man).</summary>
    public static void StopResult()
    {
        if (instance && instance.music)
            instance.music.Stop();
    }

    private static Nhi_Sfx Instance
    {
        get
        {
            if (!instance && Application.isPlaying)
            {
                GameObject go = new("Nhi_Sfx");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<Nhi_Sfx>();
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        library = Resources.Load<Nhi_SoundLibrary>(LibraryPath);
        if (!library)
            Debug.LogWarning($"Nhi_Sfx: khong tim thay Resources/{LibraryPath}.asset");

        // Dung 3 AudioSource co san tren object (dat trong scene), thieu thi them.
        AudioSource[] existing = GetComponents<AudioSource>();
        effects = CreateSource(existing, 0);
        steps = CreateSource(existing, 1);
        music = CreateSource(existing, 2);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private AudioSource CreateSource(AudioSource[] existing, int index)
    {
        AudioSource source = index < existing.Length ? existing[index] : gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D
        source.ignoreListenerPause = true;
        return source;
    }

    private void PlayInternal(Sound sound)
    {
        if (!library)
            return;

        switch (sound)
        {
            case Sound.Collect: effects.PlayOneShot(library.collect, library.collectVolume); break;
            case Sound.Hit: effects.PlayOneShot(library.hit, library.hitVolume); break;
            case Sound.Jump: effects.PlayOneShot(library.jump, library.jumpVolume); break;
            case Sound.Step:
                // Moi buoc cat buoc truoc de khong bi chong tieng.
                if (!library.step)
                    return;
                steps.Stop();
                steps.clip = library.step;
                steps.volume = library.stepVolume;
                steps.pitch = Random.Range(0.92f, 1.08f);
                steps.Play();
                break;
            case Sound.Win: PlayResult(library.win, library.winVolume); break;
            case Sound.Lose: PlayResult(library.lose, library.loseVolume); break;
        }
    }

    private void PlayResult(AudioClip clip, float volume)
    {
        if (!clip)
            return;
        steps.Stop();
        music.Stop();
        music.clip = clip;
        music.volume = volume;
        music.Play();
    }
}
