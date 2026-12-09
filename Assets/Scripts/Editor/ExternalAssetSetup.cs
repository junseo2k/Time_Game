using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// 외부 무료 에셋(12/09) 가져오기 설정: Galmuri 도트 글꼴과 Torone BGM
public static class ExternalAssetSetup
{
    const string FontTtf = "Assets/Resources/Fonts/Galmuri11.ttf";
    const string FontAsset = "Assets/Resources/Fonts/Galmuri11 SDF.asset";
    static readonly string[] Bgms = { "bgm_start", "bgm_board", "bgm_ch1" };

    [MenuItem("Tools/외부 에셋/Galmuri·BGM 가져오기 설정")]
    public static void Setup()
    {
        // IMGUI용: 원래 크기 12px, 안티에일리어싱 없이
        var ttf = (TrueTypeFontImporter)AssetImporter.GetAtPath(FontTtf);
        ttf.fontSize = 12;
        ttf.fontRenderingMode = FontRenderingMode.HintedRaster;
        ttf.characterPadding = 0;
        ttf.includeFontData = true;
        ttf.SaveAndReimport();

        foreach (var name in Bgms)
        {
            var audio = (AudioImporter)AssetImporter.GetAtPath($"Assets/Resources/Audio/{name}.ogg");
            var s = audio.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            audio.defaultSampleSettings = s;
            audio.SaveAndReimport();
        }

        // TMP용: 래스터 모드는 글자가 통째로 칠해져(12/09 확인) SDF로 만든다. 글자는 실행 중 필요할 때 아틀라스에 추가
        AssetDatabase.DeleteAsset("Assets/Resources/Fonts/Galmuri11 Raster.asset");
        if (!AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAsset))
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
            var asset = TMP_FontAsset.CreateFontAsset(font, 48, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            asset.name = "Galmuri11 SDF";
            AssetDatabase.CreateAsset(asset, FontAsset);
            asset.atlasTexture.name = "Galmuri11 Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            asset.material.name = "Galmuri11 Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[ExternalAssetSetup] Galmuri·BGM 설정 완료");
    }

    [MenuItem("Tools/외부 에셋/Galmuri TMP 상태 보기")]
    public static void Inspect()
    {
        var a = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAsset);
        var t = a.atlasTexture;
        Debug.Log($"[ExternalAssetSetup] shader={a.material.shader.name} mainTex={a.material.mainTexture?.name} atlas={t?.name} {t?.width}x{t?.height} {t?.format} filter={t?.filterMode} glyphs={a.glyphTable.Count} mode={a.atlasRenderMode} subs={AssetDatabase.LoadAllAssetsAtPath(FontAsset).Length}");
    }

    // 대사·화면 글자 중 Galmuri11에 없는 글자를 찾는다
    [MenuItem("Tools/외부 에셋/Galmuri 빠진 글자 검사")]
    public static void CheckMissing()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
        var chars = new System.Collections.Generic.SortedSet<char>();
        foreach (var path in System.IO.Directory.GetFiles("Assets", "*.*", System.IO.SearchOption.AllDirectories))
        {
            if (!path.EndsWith(".cs") && !path.EndsWith(".json")) continue;
            foreach (char c in System.IO.File.ReadAllText(path))
                if (c >= 0xAC00 && c <= 0xD7A3) chars.Add(c);
        }
        var missing = new System.Text.StringBuilder();
        foreach (char c in chars)
            if (!font.HasCharacter(c)) missing.Append(c);
        Debug.Log($"[ExternalAssetSetup] 한글 {chars.Count}자 중 없는 글자 {missing.Length}개: {missing}");
    }
}
