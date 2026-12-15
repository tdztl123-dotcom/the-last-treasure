using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Page = HAAdventureFlow.Page;

public sealed class HarborAudio : MonoBehaviour
{
    internal enum Cue { Swing1, Swing2, Swing3, Hit, Key, Heal, Gem, Wrong, Gate, Chest, Reveal, Defeat, Click }

    private const string Folder = "HAHarbor/Audio/";
    private const float ThreatRadius = 14f;
    private const float CombatHoldSeconds = 2.4f;
    private static HarborAudio active;

    private readonly Dictionary<Cue, AudioClip> clips = new();
    private readonly AudioSource[] worldVoices = new AudioSource[6];
    private HAAdventureFlow flow;
    private Transform player;
    private AudioSource tavern;
    private AudioSource combat;
    private AudioSource waves;
    private AudioSource feedback;
    private float threatUntil;
    private int nextVoice;
    private int swingVariant;

    internal void Initialize(HAAdventureFlow owner, Transform character)
    {
        flow = owner;
        player = character;
        active = this;
        foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            clips[cue] = Resources.Load<AudioClip>(Folder + cue);

        tavern = CreateLoop("Tavern Music", "Tavern", .42f);
        combat = CreateLoop("Combat Music", "Combat", 0);
        waves = CreateLoop("Harbor Waves", "Waves", .14f);
        feedback = CreateSource("Interface and Results");
        for (int i = 0; i < worldVoices.Length; i++)
        {
            var source = CreateSource("World Effects " + (i + 1));
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 2.5f;
            source.maxDistance = 21;
            worldVoices[i] = source;
        }
    }

    private AudioSource CreateSource(string label)
    {
        var source = new GameObject(label).AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.playOnAwake = false;
        return source;
    }

    private AudioSource CreateLoop(string label, string fileName, float volume)
    {
        var source = CreateSource(label);
        source.clip = Resources.Load<AudioClip>(Folder + fileName);
        source.loop = true;
        source.volume = volume;
        if (source.clip != null) source.Play();
        return source;
    }

    internal void PageChanged(Page page)
    {
        if (page == Page.Victory)
        {
            PlayFeedback(Cue.Chest, .75f);
            StartCoroutine(PlayRevealAfterChest());
        }
        else if (page == Page.Defeat)
        {
            PlayFeedback(Cue.Defeat, .70f);
        }
    }

    private IEnumerator PlayRevealAfterChest()
    {
        yield return new WaitForSecondsRealtime(.40f);
        if (flow.Current == Page.Victory) PlayFeedback(Cue.Reveal, .85f);
    }

    private void Update()
    {
        if (flow == null) return;
        var page = flow.Current;
        bool playing = page == Page.Playing;
        bool result = page == Page.Victory || page == Page.Defeat;
        bool overlay = page == Page.Pause || page == Page.LocalMap;

        if (playing && flow.HasEnemyWithin(player.position, ThreatRadius))
            threatUntil = Time.unscaledTime + CombatHoldSeconds;

        bool threatened = playing && Time.unscaledTime < threatUntil;
        float tavernTarget = result || threatened ? 0 : overlay ? .20f : .43f;
        float combatTarget = threatened ? .55f : 0;
        float shoreline = Mathf.InverseLerp(-12f, -124f, player.position.z);
        float wavesTarget = result ? 0 : playing ? Mathf.Lerp(.09f, .31f, shoreline) : .16f;
        float fade = Time.unscaledDeltaTime * .85f;
        tavern.volume = Mathf.MoveTowards(tavern.volume, tavernTarget, fade);
        combat.volume = Mathf.MoveTowards(combat.volume, combatTarget, fade);
        waves.volume = Mathf.MoveTowards(waves.volume, wavesTarget, fade);
    }

    internal static void PlayClick(GameObject context)
    {
        if (active != null && active.gameObject.scene == context.scene)
            active.PlayFeedback(Cue.Click, .38f);
    }

    internal static void PlaySwing(Transform source)
    {
        if (!CanPlayWorld(source)) return;
        var cue = (Cue)((int)Cue.Swing1 + active.swingVariant);
        active.swingVariant = (active.swingVariant + 1) % 3;
        active.PlayWorld(cue, source.position, .78f);
    }

    internal static void PlayAt(Cue cue, Transform source, float volume = .8f)
    {
        if (CanPlayWorld(source)) active.PlayWorld(cue, source.position, volume);
    }

    private static bool CanPlayWorld(Transform source)
    {
        return active != null && source.gameObject.scene == active.gameObject.scene &&
            active.flow.Current == Page.Playing;
    }

    private void PlayWorld(Cue cue, Vector3 position, float volume)
    {
        if (clips[cue] == null) return;
        for (int i = 0; i < worldVoices.Length; i++)
        {
            int index = (nextVoice + i) % worldVoices.Length;
            var source = worldVoices[index];
            if (source.isPlaying) continue;

            source.transform.position = position;
            source.clip = clips[cue];
            source.volume = volume;
            source.Play();
            nextVoice = (index + 1) % worldVoices.Length;
            return;
        }

        // Leave any world sounds already playing at their positions when all voices are occupied.
        PlayFeedback(cue, volume * .55f);
    }

    private void PlayFeedback(Cue cue, float volume)
    {
        if (clips[cue] != null) feedback.PlayOneShot(clips[cue], volume);
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
    }
}
