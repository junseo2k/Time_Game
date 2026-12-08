using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class TimePresentation : MonoBehaviour
{
    [SerializeField, Min(0f)] float introDuration = 0.65f;
    [SerializeField, Min(1f)] float introZoom = 1.35f;
    [SerializeField, Range(0f, 100f)] float bossDesaturation = 70f;
    [SerializeField, Min(0f)] float colorReturnDuration = 0.25f;
    [SerializeField, Range(0.01f, 1f)] float victorySlowScale = 0.35f;
    [SerializeField, Min(0f)] float victorySlowDuration = 0.5f;
    [SerializeField, Min(1f)] float victoryZoom = 1.2f;
    [SerializeField, Range(0f, 100f)] float rewindDesaturation = 100f;
    [SerializeField, Range(0f, 1f)] float rewindLineOpacity = 0.22f;
    [SerializeField] float rewindLineSpeed = 900f;

    GameFlow flow;
    RoomManager rooms;
    HUD hud;
    CameraFollow follow;
    UniversalAdditionalCameraData cameraData;
    Volume volume;
    VolumeProfile profile;
    ColorAdjustments colors;
    bool restorePostProcessing;
    bool rewinding;
    float bossColor;
    Coroutine sequence;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap() => GameScene.WhenLoaded(() =>
    {
        var gameFlow = FindAnyObjectByType<GameFlow>();
        if (gameFlow && !gameFlow.GetComponent<TimePresentation>())
            gameFlow.gameObject.AddComponent<TimePresentation>();
    });

    void OnEnable()
    {
        flow = GetComponent<GameFlow>();
        if (!flow) return;
        flow.BossIntroPresentationRequested += OnBossEntered;
        flow.BossVictoryPresentationRequested += OnBossDefeated;
        flow.StateChanged += OnStateChanged;
        flow.RunReset += ResetPresentation;
        RewindSystem.FreezeStarted += OnRewindStarted;
        RewindSystem.FreezeEnded += OnRewindEnded;
    }

    void OnDisable()
    {
        if (flow)
        {
            flow.BossIntroPresentationRequested -= OnBossEntered;
            flow.BossVictoryPresentationRequested -= OnBossDefeated;
            flow.StateChanged -= OnStateChanged;
            flow.RunReset -= ResetPresentation;
        }
        RewindSystem.FreezeStarted -= OnRewindStarted;
        RewindSystem.FreezeEnded -= OnRewindEnded;
        ResetPresentation();
        ReleaseColorEffect();
        if (flow && flow.isActiveAndEnabled && gameObject.scene.isLoaded)
        {
            flow.CompleteBossIntroPresentation();
            flow.CompleteBossVictory();
        }
    }

    void BindView()
    {
        if (!rooms) rooms = FindAnyObjectByType<RoomManager>();
        if (!hud) hud = FindAnyObjectByType<HUD>();
        Camera camera = Camera.main;
        if (camera && !follow) follow = camera.GetComponent<CameraFollow>();
        if (!camera || volume) return;

        cameraData = camera.GetUniversalAdditionalCameraData();
        restorePostProcessing = cameraData.renderPostProcessing;
        cameraData.renderPostProcessing = true;
        var volumeObject = new GameObject("Time Presentation Volume");
        volumeObject.transform.SetParent(camera.transform, false);
        // Put the temporary volume on a layer that the camera's volume stack reads.
        int mask = cameraData.volumeLayerMask.value;
        for (int layer = 0; layer < 32; layer++)
        {
            if ((mask & (1 << layer)) == 0) continue;
            volumeObject.layer = layer;
            break;
        }
        volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;
        colors = profile.Add<ColorAdjustments>(false);
        colors.saturation.overrideState = true;
        ApplyColor();
    }

    void ReleaseColorEffect()
    {
        if (cameraData) cameraData.renderPostProcessing = restorePostProcessing;
        if (volume)
        {
            volume.enabled = false;
            Destroy(volume.gameObject);
        }
        if (profile) Destroy(profile);
        volume = null;
        profile = null;
        colors = null;
        cameraData = null;
    }

    void OnBossEntered()
    {
        BindView();
        bossColor = bossDesaturation;
        ApplyColor();
        if (introDuration > 0f) sequence = StartCoroutine(BossIntro());
        else flow.CompleteBossIntroPresentation();
    }

    IEnumerator BossIntro()
    {
        if (hud) hud.HideForBossIntro = true;
        var boss = rooms ? rooms.CurrentBoss : null;
        for (float elapsed = 0f; elapsed < introDuration; elapsed += PresentationDelta)
        {
            if (follow)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / introDuration);
                follow.SetPresentationZoom(Mathf.Lerp(introZoom, 1f, progress), boss ? boss.transform : null);
            }
            yield return null;
        }
        RestoreFraming();
        sequence = null;
        flow.CompleteBossIntroPresentation();
    }

    void OnBossDefeated()
    {
        StopSequence();
        BindView();
        sequence = StartCoroutine(BossVictory());
    }

    IEnumerator BossVictory()
    {
        // Give the HUD one frame to start the turn before waiting for it.
        yield return null;
        float turn = hud ? hud.ClockTurnDuration : 0f;
        for (float elapsed = 0f; elapsed < turn; elapsed += PresentationDelta)
            yield return null;

        flow.NotifyBossClockTurned();
        if (flow.State != GameState.BossVictory) yield break;

        float startColor = bossColor;
        for (float elapsed = 0f; elapsed < colorReturnDuration; elapsed += PresentationDelta)
        {
            bossColor = Mathf.Lerp(startColor, 0f, elapsed / colorReturnDuration);
            ApplyColor();
            yield return null;
        }
        bossColor = 0f;
        ApplyColor();

        if (victorySlowDuration > 0f)
        {
            TimeControl.Slow(this, victorySlowScale);
            for (float elapsed = 0f; elapsed < victorySlowDuration; elapsed += PresentationDelta)
            {
                if (follow)
                {
                    float progress = Mathf.SmoothStep(0f, 1f, elapsed / victorySlowDuration);
                    follow.SetPresentationZoom(Mathf.Lerp(victoryZoom, 1f, progress));
                }
                yield return null;
            }
        }

        TimeControl.Release(this);
        RestoreFraming();
        sequence = null;
        flow.CompleteBossVictory();
    }

    static float PresentationDelta => TimeControl.IsStopped ? 0f : Time.unscaledDeltaTime;

    void OnStateChanged(GameState state)
    {
        if (state != GameState.Playing && state != GameState.BossIntro && state != GameState.BossVictory)
            ResetPresentation();
    }

    void ResetPresentation()
    {
        StopSequence();
        rewinding = false;
        bossColor = 0f;
        ApplyColor();
    }

    void StopSequence()
    {
        if (sequence != null) StopCoroutine(sequence);
        sequence = null;
        TimeControl.Release(this);
        RestoreFraming();
    }

    void RestoreFraming()
    {
        if (hud) hud.HideForBossIntro = false;
        if (follow) follow.RestorePresentationZoom();
    }

    void OnRewindStarted()
    {
        BindView();
        rewinding = true;
        ApplyColor();
    }

    void OnRewindEnded()
    {
        rewinding = false;
        ApplyColor();
    }

    void ApplyColor()
    {
        if (!colors) return;
        float strength = rewinding ? Mathf.Max(bossColor, rewindDesaturation) : bossColor;
        volume.weight = strength > 0f ? 1f : 0f;
        colors.saturation.value = -strength;
    }

    void OnGUI()
    {
        if (!rewinding || Event.current.type != EventType.Repaint) return;
        const float spacing = 48f;
        float offset = Mathf.Repeat(-Time.unscaledTime * rewindLineSpeed, spacing);
        Color previous = GUI.color;
        GUI.color = new Color(0.78f, 0.88f, 1f, rewindLineOpacity);
        for (float y = offset - spacing; y < Screen.height; y += spacing)
            GUI.DrawTexture(new Rect(0f, y, Screen.width, 2f), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
