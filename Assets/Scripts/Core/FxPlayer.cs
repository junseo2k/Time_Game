using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// pixelfx 이펙트 시트 재생. 그림·정보: Resources/Art/FX/<이름>.png(프레임별로 잘림) + .json(fps·반복)
// 가져오기: 메뉴 Tools/pixelfx/이펙트 가져오기. 1회 이펙트는 끝나면 스스로 사라진다
[RequireComponent(typeof(SpriteRenderer))]
public class FxPlayer : MonoBehaviour
{
    [Serializable] class Info { public Meta meta; }
    [Serializable] class Meta { public Fx pixelfx; }
    [Serializable] class Fx { public int fps; public bool loop; }

    static readonly Dictionary<string, (Sprite[] frames, float fps, bool loop)> cache = new();

    Sprite[] frames;
    float fps;
    bool loop;
    float time;
    SpriteRenderer sr;

    public static bool Exists(string name) => Load(name).frames.Length > 0;

    // OnGUI 화면처럼 월드 밖에서 직접 그릴 때: 프레임 순서대로, 없으면 빈 배열
    public static Sprite[] Sheet(string name, out float fps)
    {
        var data = Load(name);
        fps = data.fps;
        return data.frames;
    }

    // 없는 이펙트면 null (게임은 이펙트 없이 계속)
    public static FxPlayer Spawn(string name, Vector3 position, bool flipX = false, int sortingOrder = 50)
    {
        var data = Load(name);
        if (data.frames.Length == 0) return null;
        var go = new GameObject("FX " + name);
        go.transform.position = position;
        var fx = go.AddComponent<FxPlayer>();
        fx.sr = go.GetComponent<SpriteRenderer>(); // 에디터(플레이 전)에선 Awake가 안 불린다
        fx.frames = data.frames;
        fx.fps = data.fps;
        fx.loop = data.loop;
        fx.sr.flipX = flipX;
        fx.sr.sortingOrder = sortingOrder;
        fx.sr.sprite = data.frames[0];
        return fx;
    }

    static (Sprite[] frames, float fps, bool loop) Load(string name)
    {
        if (cache.TryGetValue(name, out var data)) return data;
        // 프레임 이름: <이름>_<번호>. LoadAll은 순서를 보장하지 않아 번호로 정렬
        var frames = Resources.LoadAll<Sprite>("Art/FX/" + name)
            .OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out var i) ? i : 0)
            .ToArray();
        var json = Resources.Load<TextAsset>("Art/FX/" + name);
        var fx = json ? JsonUtility.FromJson<Info>(json.text)?.meta?.pixelfx : null;
        return cache[name] = (frames, fx != null && fx.fps > 0 ? fx.fps : 30f, fx?.loop ?? false);
    }

    void Awake() => sr = GetComponent<SpriteRenderer>();

    void Update()
    {
        time += Time.deltaTime;
        int i = Mathf.FloorToInt(time * fps);
        if (i >= frames.Length)
        {
            if (!loop) { Destroy(gameObject); return; }
            i %= frames.Length;
        }
        sr.sprite = frames[i];
    }

    // 반복 이펙트를 끝낼 때
    public void Stop() => Destroy(gameObject);
}
