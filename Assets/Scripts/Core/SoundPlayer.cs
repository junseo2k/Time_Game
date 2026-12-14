using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// BGM 전환과 효과음 재생. 파일이 없으면 무음. 규칙: Docs/Sound/SoundSpecification.md 2·3장
public class SoundPlayer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap() => GameScene.WhenLoaded(() =>
    {
        if (instance) return;
        new GameObject("SoundPlayer").AddComponent<SoundPlayer>();
    });

    [SerializeField, Range(0f, 1f)] float masterVolume = 1f;
    [SerializeField, Range(0f, 1f)] float bgmVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] float sfxVolume = 0.8f;
    [SerializeField] float crossfade = 1f;
    [SerializeField] int maxSameSfx = 2;
    [SerializeField] float pitchJitter = 0.05f;
    [SerializeField, Range(0f, 1f)] float duckVolume = 0.4f;

    [SerializeField] AudioClip explorationBgm;

    // 위험 예고(우선순위 1): 울리는 동안 아래 낮은 우선순위 소리를 줄인다(사양 3-2)
    static readonly string[] Warnings =
        { "sfx_acc_warning", "sfx_acc_windup", "sfx_def_trail_warn", "sfx_rev_windup", "sfx_rev_rewind_warn", "sfx_enemy_windup" };
    static readonly string[] LowPriorityPrefixes = { "sfx_sword", "sfx_jump", "sfx_land", "sfx_dash", "sfx_ui" };

    static SoundPlayer instance;
    float duckUntil;

    AudioSource bgmA;
    AudioSource bgmB;
    bool aIsCurrent;
    string currentBgm = "";
    Coroutine fading;
    readonly Dictionary<string, int> playing = new();
    GameFlow flow;

    void Awake()
    {
        instance = this;
        bgmA = NewBgmSource();
        bgmB = NewBgmSource();
    }

    void OnDisable()
    {
        if (flow) flow.BossEntered -= SilenceBackground;
        flow = null;
    }

    void SilenceBackground()
    {
        if (fading != null) StopCoroutine(fading);
        fading = null;
        currentBgm = null;
        bgmA.Stop();
        bgmB.Stop();
        bgmA.volume = bgmB.volume = 0f;
        if (ambience) ambience.volume = 0f;
    }

    AudioSource NewBgmSource()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.volume = 0f;
        return src;
    }

    // maxConcurrent: 같은 소리 동시 재생 한도(0이면 기본값)
    public static void Play(string name, int maxConcurrent = 0, float pitchMultiplier = 1f)
    {
        if (!instance) return;
        var clip = AssetLibrary.LoadClip(name);
        if (!clip) return;
        int limit = maxConcurrent > 0 ? maxConcurrent : instance.maxSameSfx;
        instance.playing.TryGetValue(name, out int count);
        if (count >= limit) return;
        instance.StartCoroutine(instance.PlayOne(name, clip, pitchMultiplier));
    }

    IEnumerator PlayOne(string name, AudioClip clip, float pitchMultiplier)
    {
        playing.TryGetValue(name, out int count);
        playing[name] = count + 1;
        var src = gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        if (System.Array.IndexOf(Warnings, name) >= 0) duckUntil = Mathf.Max(duckUntil, Time.time + clip.length);
        bool ducked = Time.time < duckUntil && IsLowPriority(name);
        src.volume = masterVolume * sfxVolume * (ducked ? duckVolume : 1f);
        // 반복음 피로를 줄이려고 음높이를 조금씩 바꿈
        src.pitch = Mathf.Max(0.01f, pitchMultiplier * (1f + Random.Range(-pitchJitter, pitchJitter)));
        src.Play();
        yield return new WaitForSecondsRealtime(clip.length / src.pitch);
        Destroy(src);
        playing[name]--;
    }

    static bool IsLowPriority(string name)
    {
        foreach (var prefix in LowPriorityPrefixes)
            if (name.StartsWith(prefix)) return true;
        return false;
    }

    void Update()
    {
        if (!flow)
        {
            flow = FindAnyObjectByType<GameFlow>();
            if (!flow) return;
            flow.BossEntered += SilenceBackground;
        }

        string want = flow.State switch
        {
            GameState.AdvantageSelect => "bgm_start",
            GameState.Board or GameState.BoardShop => "bgm_board",
            GameState.MobIntro or GameState.MobDuel or GameState.MobReturn => "bgm_ch1",
            GameState.Cleared => "bgm_clear",
            _ => null, // 게임 오버: 페이드 아웃
        };
        if (want != currentBgm) SwitchBgm(want);
        UpdateAmbience(flow.State is GameState.MobIntro or GameState.MobDuel or GameState.MobReturn);
    }

    // 일반 방 배경음(지하수로 동굴 울림, 2026-11-13 Sonniss). BGM과 따로 반복, 켜고 끌 때 1초 페이드
    [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.35f;
    AudioSource ambience;

    void UpdateAmbience(bool on)
    {
        if (!ambience)
        {
            var clip = AssetLibrary.LoadClip("amb_ch1");
            if (!clip) return;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = clip;
            ambience.loop = true;
            ambience.volume = 0f;
            ambience.Play();
        }
        float target = on ? masterVolume * ambienceVolume : 0f;
        ambience.volume = Mathf.MoveTowards(ambience.volume, target, Time.deltaTime / Mathf.Max(crossfade, 0.01f));
    }

    void SwitchBgm(string name)
    {
        currentBgm = name;
        var from = aIsCurrent ? bgmA : bgmB;
        var to = aIsCurrent ? bgmB : bgmA;
        aIsCurrent = !aIsCurrent;

        if (fading != null) StopCoroutine(fading);
        to.Stop();
        to.volume = 0f;
        var clip = name == "bgm_ch1" && explorationBgm ? explorationBgm : name != null ? AssetLibrary.LoadClip(name) : null;
        to.clip = clip;
        to.loop = name != "bgm_clear";
        if (clip) to.Play();

        fading = StartCoroutine(Crossfade(from, clip ? to : null));
    }

    IEnumerator Crossfade(AudioSource from, AudioSource to)
    {
        float target = masterVolume * bgmVolume;
        float startFrom = from.volume;
        for (float t = 0f; t < crossfade; t += Time.unscaledDeltaTime)
        {
            float k = t / crossfade;
            from.volume = Mathf.Lerp(startFrom, 0f, k);
            if (to) to.volume = Mathf.Lerp(0f, target, k);
            yield return null;
        }
        from.volume = 0f;
        from.Stop();
        if (to) to.volume = target;
    }
}
