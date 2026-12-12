using System;
using UnityEngine;

// 결전 화면이 쓰는 박자 시계. GameFlow 큐 맨 앞 박자의 시작·타격 시각을 재고, 끝나면 CompleteDuelBeat로 넘긴다
public sealed class DuelBeatPlayer
{
    readonly GameFlow flow;
    float start = -1f;
    float hitAt;

    public DuelBeatPlayer(GameFlow flow) => this.flow = flow;

    public bool Active { get; private set; }
    public DuelBeat Beat { get; private set; }
    public float Duration { get; private set; }
    public bool HitDone { get; private set; }
    // 마지막 타격 순간(unscaledTime). 번쩍임·흔들림 경과 시간 계산용
    public float HitTime { get; private set; } = -100f;
    public float Elapsed => Active ? Time.unscaledTime - start : 0f;
    public float Progress => Active && Duration > 0f ? Mathf.Clamp01(Elapsed / Duration) : 0f;
    public float SinceHit => Time.unscaledTime - HitTime;
    // 때리는 쪽이 다가간 정도(0~1): 타격 직전에 도착해 머물다가 박자 끝에 제자리로 돌아온다
    public float Approach => Active ? Mathf.SmoothStep(0f, 1f, Mathf.Min(
        Elapsed / Mathf.Max(0.01f, hitAt * 0.8f),
        (Duration - Elapsed) / Mathf.Max(0.01f, Mathf.Min(0.2f, Duration - hitAt)))) : 0f;

    public void Reset()
    {
        Active = false;
        start = -1f;
        HitDone = false;
        HitTime = -100f;
    }

    public void Tick(Func<DuelBeat, (float duration, float hitAt)> timing, Action<DuelBeat> onStart, Action<DuelBeat> onHit)
    {
        if (!flow.TryPeekDuelBeat(out var beat))
        {
            Active = false;
            start = -1f;
            return;
        }

        if (!Active)
        {
            Active = true;
            start = Time.unscaledTime;
            Beat = beat;
            HitDone = false;
            (Duration, hitAt) = timing(beat);
            onStart?.Invoke(beat);
        }

        float t = Elapsed;
        if (!HitDone && t >= hitAt)
        {
            HitDone = true;
            HitTime = Time.unscaledTime;
            onHit?.Invoke(Beat);
        }

        if (t >= Duration)
        {
            Active = false;
            start = -1f;
            flow.CompleteDuelBeat();
        }
    }
}
