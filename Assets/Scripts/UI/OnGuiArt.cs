using System.Collections.Generic;
using UnityEngine;

// 임시 OnGUI 화면(판·전투)에서 쓰는 스프라이트 그리기. 가로 스트립 = 정사각 프레임을 옆으로 이은 PNG
public static class OnGuiArt
{
    public const string StickLight = "obj_senet_stick_light";
    public const string StickDark = "obj_senet_stick_dark";
    public const string StickSpin = "obj_senet_stick_spin";

    static readonly Dictionary<string, Texture2D> strips = new();
    static Font pixelFont;

    public readonly struct FitScope : System.IDisposable
    {
        readonly Matrix4x4 previousMatrix;

        public FitScope(float width, float height, float viewportFill)
        {
            previousMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / width, Screen.height / height) * Mathf.Clamp01(viewportFill);
            var offset = new Vector3((Screen.width - width * scale) / 2f, (Screen.height - height * scale) / 2f, 0f);
            GUI.matrix = previousMatrix * Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        }

        public void Dispose() => GUI.matrix = previousMatrix;
    }

    // 판·전투 OnGUI 화면 글꼴을 도트 글꼴 Galmuri11(원래 크기 12px)로. 각 OnGUI 맨 앞에서 부른다
    public static void UsePixelFont()
    {
        if (!pixelFont) pixelFont = Resources.Load<Font>("Fonts/Galmuri11");
        if (pixelFont && GUI.skin.font != pixelFont) GUI.skin.font = pixelFont;
    }

    // 같은 이름의 .aseprite가 함께 있어 Resources.Load가 PNG 스트립이 아닌 텍스처를 줄 수 있다
    public static Texture2D Strip(string resource)
    {
        if (strips.TryGetValue(resource, out var cached) && cached) return cached;
        Texture2D found = null;
        foreach (var texture in Resources.LoadAll<Texture2D>("Art/" + resource))
            if (texture.height > 0 && texture.width >= texture.height && texture.width % texture.height == 0)
            {
                found = texture;
                break;
            }
        if (!found) found = AssetLibrary.LoadTexture(resource);
        if (found) found.filterMode = FilterMode.Point;
        return strips[resource] = found;
    }

    public static int FrameCount(Texture2D strip) =>
        strip && strip.height > 0 && strip.width % strip.height == 0 ? Mathf.Max(1, strip.width / strip.height) : 1;

    // 프레임 하나. 정사각이 아닌 한 장짜리 그림은 통째로
    public static void DrawFrame(Rect rect, Texture2D strip, int frame, bool flipX = false)
    {
        if (!strip) return;
        int count = FrameCount(strip);
        frame = ((frame % count) + count) % count;
        float w = 1f / count;
        var uv = flipX ? new Rect((frame + 1) * w, 0f, -w, 1f) : new Rect(frame * w, 0f, w, 1f);
        GUI.DrawTextureWithTexCoords(rect, strip, uv);
    }

    public static void DrawLoop(Rect rect, Texture2D strip, float fps, bool flipX = false) =>
        DrawFrame(rect, strip, Mathf.FloorToInt(Time.unscaledTime * fps), flipX);

    // 발밑 기준으로 정사각 프레임을 놓는 칸. footY = 프레임 안에서 발이 닿는 줄(아래에서 위로가 아니라 위에서 아래로)
    public static Rect FeetRect(Texture2D strip, Vector2 feet, float scale, int footY)
    {
        float size = (strip ? strip.height : 32) * scale;
        return new Rect(feet.x - size / 2f, feet.y - footY * scale, size, size);
    }

    // 막대기 4개: 비트 1 = 칠한 면(어두운 면), 0 = 나무 면. faceMask < 0이면 그리지 않는다
    public static void DrawSticks(Rect area, int faceMask)
    {
        if (faceMask < 0) return;
        var light = Strip(StickLight);
        var dark = Strip(StickDark);
        float h = area.height / 4f;
        for (int i = 0; i < 4; i++)
        {
            var tex = ((faceMask >> i) & 1) == 1 ? dark : light;
            var row = new Rect(area.x, area.y + i * h, area.width, h);
            if (tex) GUI.DrawTexture(row, tex, ScaleMode.ScaleToFit);
            else DrawColor(new Rect(row.x, row.y + h * 0.3f, row.width, h * 0.4f),
                ((faceMask >> i) & 1) == 1 ? new Color(0.2f, 0.2f, 0.35f) : new Color(0.9f, 0.8f, 0.6f));
        }
    }

    // 던지는 중: 막대기 4개가 저마다 다른 박자로 돈다
    public static void DrawSpinningSticks(Rect area, float time, float fps)
    {
        var spin = Strip(StickSpin);
        float h = area.height / 4f;
        for (int i = 0; i < 4; i++)
        {
            var row = new Rect(area.x, area.y + i * h - h * 0.5f, area.width, h * 2f);
            if (spin) DrawFrame(row, spin, Mathf.FloorToInt(time * fps) + i * 3);
            else DrawColor(new Rect(row.x, row.y + h * 0.8f, row.width * (0.3f + 0.7f * Mathf.Abs(Mathf.Cos(time * 9f + i))), h * 0.4f),
                new Color(0.9f, 0.8f, 0.6f));
        }
    }

    public static void DrawColor(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    public static void DrawTinted(Rect rect, Texture2D strip, int frame, Color tint, bool flipX = false)
    {
        var previous = GUI.color;
        GUI.color = tint;
        DrawFrame(rect, strip, frame, flipX);
        GUI.color = previous;
    }
}
