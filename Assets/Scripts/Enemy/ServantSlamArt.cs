using System;
using System.Collections.Generic;
using UnityEngine;

sealed class ServantSlamArt : IDisposable
{
    const float PixelsPerUnit = 32f;
    static readonly Vector2 FeetPivot = new(64f, 6f);
    public static Vector2 SouthContactOffset => new(1f / PixelsPerUnit, -2f / PixelsPerUnit);
    static readonly Vector2[] GlintAnchors =
    {
        new(60, 76), new(62, 81), new(62, 77), new(61, 66),
        new(64, 64), new(64, 64), new(64, 64), new(64, 64)
    };

    readonly SpriteRenderer[] glints, absorption, moons;
    readonly List<Sprite> generated = new();
    readonly Sprite[] slam, absorb, waterGlint, earthGlint, absorbFx, floorBreakFx;
    readonly Dictionary<(Sprite, float), Sprite> scaledSprites = new();
    readonly Sprite[] moon = new Sprite[6];

    public ServantSlamArt(SpriteRenderer glint, SpriteRenderer cloneGlint, SpriteRenderer fx,
        SpriteRenderer cloneFx, SpriteRenderer moonView, SpriteRenderer cloneMoon)
    {
        glints = new[] { glint, cloneGlint };
        absorption = new[] { fx, cloneFx };
        moons = new[] { moonView, cloneMoon };
        slam = LoadSheet("boss_servant19_overhead_slam_s128", 128, 128, FeetPivot, 21);
        absorb = LoadSheet("boss_servant19_slam_absorb_s128", 128, 128, FeetPivot, 7);
        waterGlint = LoadSheet("fx_servant19_eye_glint_water", 17, 17, new Vector2(8, 9), 8);
        earthGlint = LoadSheet("fx_servant19_eye_glint_earth", 17, 17, new Vector2(8, 9), 8);
        absorbFx = LoadSheet("fx_servant19_absorb_water", 96, 48, new Vector2(48, 14), 8);
        floorBreakFx = LoadSheet("fx_servant19_floor_break", 128, 64, new Vector2(64, 24), 9);
        for (int i = 0; i < moon.Length; i++)
            moon[i] = AssetLibrary.LoadSprite($"moon_fill_n_{i}");
    }

    Sprite[] LoadSheet(string name, int width, int height, Vector2 pivot, int count)
    {
        var texture = AssetLibrary.LoadTexture(name);
        if (!texture || texture.width % width != 0 || texture.height % height != 0)
            return Array.Empty<Sprite>();
        int columns = texture.width / width;
        if (columns * (texture.height / height) < count) return Array.Empty<Sprite>();

        var frames = new Sprite[count];
        Vector2 normalizedPivot = new(pivot.x / width, pivot.y / height);
        for (int i = 0; i < count; i++)
        {
            int x = i % columns * width;
            int y = texture.height - (i / columns + 1) * height;
            frames[i] = Sprite.Create(texture, new Rect(x, y, width, height), normalizedPivot,
                PixelsPerUnit, 0, SpriteMeshType.FullRect);
            generated.Add(frames[i]);
        }
        return frames;
    }

    public void Draw(SpriteRenderer actor, bool clone, bool showMoon, bool slamming, int frame,
        int absorbFrame, int floorBreakFrame, bool targetsWater, Vector2 impact, int moonFill)
    {
        int index = clone ? 1 : 0;
        var glint = glints[index];
        var fx = absorption[index];
        var moonView = moons[index];
        glint.enabled = fx.enabled = moonView.enabled = false;
        if (!actor.enabled) return;

        Vector3 actorPosition = actor.transform.position;
        if (showMoon)
            Set(moonView, moon[moonFill], actorPosition);

        if (!slamming) return;
        Sprite groundFx = absorbFrame >= 0 ? At(absorbFx, absorbFrame) : At(floorBreakFx, floorBreakFrame);
        Set(fx, groundFx, impact);
        var sprite = absorbFrame >= 0 ? At(absorb, absorbFrame) ?? At(slam, 16) : At(slam, frame);
        if (!sprite) return;

        // Keep the body's existing scale without scaling the new art's pixel offsets.
        float scale = Mathf.Max(0.0001f, Mathf.Abs(actor.transform.lossyScale.x));
        if (!scaledSprites.TryGetValue((sprite, scale), out var bodyFrame))
        {
            bodyFrame = Sprite.Create(sprite.texture, sprite.rect, sprite.pivot / sprite.rect.size,
                PixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
            scaledSprites.Add((sprite, scale), bodyFrame);
            generated.Add(bodyFrame);
        }
        actor.sprite = bodyFrame;
        actor.flipX = false;

        int glintFrame = frame - 2;
        if (glintFrame < 0 || glintFrame >= GlintAnchors.Length) return;
        Vector2 anchor = GlintAnchors[glintFrame];
        Vector2 offset = new(anchor.x - FeetPivot.x, 128f - anchor.y - FeetPivot.y);
        Set(glint, At(targetsWater ? earthGlint : waterGlint, glintFrame),
            actorPosition + (Vector3)(offset / PixelsPerUnit));
    }

    static Sprite At(Sprite[] frames, int index) => index >= 0 && index < frames.Length ? frames[index] : null;

    static void Set(SpriteRenderer view, Sprite sprite, Vector3 position)
    {
        if (!sprite) return;
        view.sprite = sprite;
        view.transform.position = position;
        view.enabled = true;
    }

    public void Dispose()
    {
        foreach (var view in glints) UnityEngine.Object.Destroy(view.gameObject);
        foreach (var view in absorption) UnityEngine.Object.Destroy(view.gameObject);
        foreach (var view in moons) UnityEngine.Object.Destroy(view.gameObject);
        foreach (var sprite in generated) UnityEngine.Object.Destroy(sprite);
    }
}
