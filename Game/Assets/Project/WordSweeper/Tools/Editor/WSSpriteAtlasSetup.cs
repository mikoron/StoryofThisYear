using System;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>モジホリ！の小型スプライトをまとめる。ゲーム中の参照変更は不要。</summary>
public static class WSSpriteAtlasSetup
{
    private const string Root = "Assets/Project/WordSweeper";
    private const string Output = Root + "/Sprite/Atlas";

    [MenuItem("WordSweeper/Optimization/Create or Update Sprite Atlases")]
    public static void CreateOrUpdate()
    {
        EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;

        if(!AssetDatabase.IsValidFolder(Output))
        {
            AssetDatabase.CreateFolder(Root + "/Sprite", "Atlas");
        }

        CreateAtlas("WSTiles", new[]
        {
            Root + "/Sprite/Scene/Game/ws_tile.png",
            Root + "/Sprite/Scene/Game/ws_tilebg.png",
            Root + "/Sprite/Scene/Game/Numbers"
        }, 512);

        CreateAtlas("WSUI", new[]
        {
            Root + "/Sprite/Scene/Title/com-button-01-normal.png",
            Root + "/Sprite/Scene/Title/com-button-01-select.png",
            Root + "/Sprite/Scene/Title/com-button-01-highlight.png",
            Root + "/Sprite/Scene/Title/com-button-01-press.png",
            Root + "/Sprite/Scene/Title/com-button-01-disabled.png",
            Root + "/Sprite/Scene/Title/com-panel-01.png",
            Root + "/Sprite/Scene/Game/ws_resultOverlay.png",
            Root + "/Sprite/Scene/Game/UI"
        }, 2048);

        AssetDatabase.SaveAssets();
        SpriteAtlasUtility.PackAtlases(new[]
        {
            AssetDatabase.LoadAssetAtPath<SpriteAtlas>(Output + "/WSTiles.spriteatlas"),
            AssetDatabase.LoadAssetAtPath<SpriteAtlas>(Output + "/WSUI.spriteatlas")
        }, EditorUserBuildSettings.activeBuildTarget);
        Debug.Log("WS SPRITE ATLAS PASS: WSTiles / WSUI packed. Check Pack Preview and Frame Debugger.");
    }

    private static void CreateAtlas(string name, string[] paths, int maximumSize)
    {
        string path = Output + "/" + name + ".spriteatlas";
        var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);

        if(atlas != null) return;

        atlas = new SpriteAtlas();
        var packing = atlas.GetPackingSettings();
        packing.enableRotation = false;
        packing.enableTightPacking = false;
        packing.padding = 4;
        atlas.SetPackingSettings(packing);

        var texture = atlas.GetTextureSettings();
        texture.generateMipMaps = false;
        texture.readable = false;
        texture.sRGB = true;
        texture.filterMode = FilterMode.Bilinear;
        atlas.SetTextureSettings(texture);

        var platform = atlas.GetPlatformSettings("DefaultTexturePlatform");
        platform.maxTextureSize = maximumSize;
        // 初回は見た目を優先。圧縮はWebGL実機で比較してから設定する。
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        atlas.SetPlatformSettings(platform);
        atlas.SetIncludeInBuild(true);

        var objects = new UnityEngine.Object[paths.Length];

        for(int i = 0; i < paths.Length; i++)
        {
            objects[i] = AssetDatabase.LoadMainAssetAtPath(paths[i]);

            if(objects[i] == null)
            {
                throw new InvalidOperationException("Atlas source not found: " + paths[i]);
            }
        }

        atlas.Add(objects);
        AssetDatabase.CreateAsset(atlas, path);
    }
}
