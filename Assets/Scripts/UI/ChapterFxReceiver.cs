using System.Collections;
using UnityEngine;

// ChapterDialogue 이벤트를 받아 1장 연출 효과(pixelfx)를 재생한다. 효과는 신호만 받고 스스로 끝나며 게임 진행을 막지 않는다.
// 새 호출·방 전환·런 리셋 때 이전 효과를 지운다.
[RequireComponent(typeof(GameFlow))]
public sealed class ChapterFxReceiver : MonoBehaviour
{
    const string Ember = "fx_holy_sun_body_form", Orb = "fx_holy_power_orb", Arrive = "fx_holy_power_arrive";

    [SerializeField, Min(0.1f)] float orbSeconds = 0.9f;
    [SerializeField, Min(0f)] float orbArcHeight = 1.5f;
    // 플레이어 기준점은 몸 가운데, 효과 원점은 발밑
    [SerializeField] Vector3 playerFeetOffset = new(0f, -0.8f, 0f);

    GameFlow flow;
    FxPlayer ember, orb;
    Coroutine flight, forming;
    SpriteRenderer[] hidden;

    void OnEnable()
    {
        flow = GetComponent<GameFlow>();
        flow.StageChanged += OnStageChanged;
        flow.RunReset += ClearAll;
    }

    void OnDisable()
    {
        flow.StageChanged -= OnStageChanged;
        flow.RunReset -= ClearAll;
        ClearAll();
    }

    void OnStageChanged(int _) => ClearAll();

    // 불씨가 모여 몸이 되는 동안 실제 캐릭터를 숨기고, 효과가 끝나면 다시 보인다. 효과 원점 = 스프라이트 가운데
    public void PlayRebirth(Vector3 playerPosition)
    {
        Kill(ref ember);
        ShowPlayer();
        ember = FxPlayer.Spawn(Ember, playerPosition);
        if (!ember) return;
        var player = FindAnyObjectByType<PlayerController>();
        hidden = player ? player.GetComponentsInChildren<SpriteRenderer>() : null;
        if (hidden != null)
            foreach (var r in hidden) r.enabled = false;
        forming = StartCoroutine(RevealWhenFormed());
    }

    IEnumerator RevealWhenFormed()
    {
        while (ember) yield return null;
        forming = null;
        ShowPlayer();
    }

    void ShowPlayer()
    {
        if (forming != null) StopCoroutine(forming);
        forming = null;
        if (hidden != null)
            foreach (var r in hidden) if (r) r.enabled = true;
        hidden = null;
    }

    public void PlayPowerRecovered(Vector3 bossPosition, Vector3 playerPosition)
    {
        if (flight != null) StopCoroutine(flight);
        Kill(ref orb);
        orb = FxPlayer.Spawn(Orb, bossPosition);
        if (orb) flight = StartCoroutine(Fly(bossPosition, playerPosition));
    }

    IEnumerator Fly(Vector3 from, Vector3 fallbackTarget)
    {
        var player = FindAnyObjectByType<PlayerController>();
        float t = 0f;
        Vector3 to = fallbackTarget;
        while (t < 1f && orb)
        {
            // 슬로가 남아 있어도 같은 길이로 날아가도록 실제 시간 사용
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / orbSeconds);
            if (player) to = player.transform.position;
            float k = Mathf.SmoothStep(0f, 1f, t);
            float arc = Mathf.Min(orbArcHeight, Vector3.Distance(from, to) * 0.3f) * Mathf.Sin(Mathf.PI * k);
            orb.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * arc;
            yield return null;
        }
        Kill(ref orb);
        flight = null;
        FxPlayer.Spawn(Arrive, (player ? player.transform.position : to) + playerFeetOffset);
    }

    void ClearAll()
    {
        if (flight != null) StopCoroutine(flight);
        flight = null;
        Kill(ref ember);
        Kill(ref orb);
        ShowPlayer();
    }

    static void Kill(ref FxPlayer fx)
    {
        if (fx) fx.Stop();
        fx = null;
    }
}
