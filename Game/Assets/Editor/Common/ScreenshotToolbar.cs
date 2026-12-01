#if UNITY_EDITOR
//------------------------------------
// ScreenshotToolbar.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// スクリーンショットを撮影するためのツールバーを作成します。
/// </summary>
public static class ScreenshotToolbar
{
    private const string CAPTURE_BUTTON_PATH = "MEE Create/Screenshot/Capture";
    private const string SCALE_DROPDOWN_PATH = "MEE Create/Screenshot/Scale";
    private const string SCREENSHOT_DIRECTORY ="Screenshots";
    private const string SCALE_EDITOR_PREFS_KEY = "MEECreate.ScreenshotToolbar.Scale";

    private const int DEFAULT_SCALE = 1;

    // キャプチャボタンを作成
    [MainToolbarElement(CAPTURE_BUTTON_PATH, defaultDockPosition = MainToolbarDockPosition.Middle)]
    private static MainToolbarElement CreateCaptureButton()
    {
        var content = new MainToolbarContent(
            "Capture",
            "現在選択中の倍率でGameビューを撮影します");

        return new MainToolbarButton(
            content,
            CaptureCurrentScale);
    }

    // ドロップダウンメニューを作成
    [MainToolbarElement(SCALE_DROPDOWN_PATH, defaultDockPosition = MainToolbarDockPosition.Middle)]
    private static MainToolbarElement CreateScaleDropdown()
    {
        int currentScale = GetCurrentScale();

        var content = new MainToolbarContent(
            $"{currentScale}x",
            "スクリーンショットの倍率を選択します");

        return new MainToolbarDropdown(
            content,
            ShowDropdownMenu);
    }

    // ドロップダウンメニューを表示
    private static void ShowDropdownMenu(Rect dropdownRect)
    {
        int currentScale = GetCurrentScale();
        var menu = new GenericMenu();

        // ドロップダウンメニューに倍率の選択肢を追加
        menu.AddItem(new GUIContent("Normal (1x)"), currentScale == 1, () => SetScale(1));
        menu.AddItem(new GUIContent("2x"), currentScale == 2, () => SetScale(2));
        menu.AddItem(new GUIContent("4x"), currentScale == 4, () => SetScale(4));

        menu.AddSeparator(string.Empty);

        // 保存フォルダを開く
        menu.AddItem(new GUIContent("Open Folder"), false, OpenScreenshotFolder);

        menu.DropDown(dropdownRect);
    }

    // 現在の倍率でスクリーンショットを撮影
    private static void CaptureCurrentScale()
    {
        int currentScale = GetCurrentScale();
        CaptureScreenshot(currentScale);
    }

    // 現在の倍率をEditorPrefsに保存
    private static void SetScale(int scale)
    {
        EditorPrefs.SetInt(SCALE_EDITOR_PREFS_KEY, scale);

        // ドロップダウンの表示を「1x」「2x」「4x」に更新
        MainToolbar.Refresh(SCALE_DROPDOWN_PATH);
    }

    // 現在の倍率をEditorPrefsから取得
    private static int GetCurrentScale()
    {
        int scale = EditorPrefs.GetInt(
            SCALE_EDITOR_PREFS_KEY,
            DEFAULT_SCALE);

        return scale switch
        {
            1 => 1,
            2 => 2,
            4 => 4,
            _ => DEFAULT_SCALE
        };
    }

    // Gameビューのスクリーンショットを撮影して保存
    private static void CaptureScreenshot(int superSize)
    {
        if(!EditorApplication.isPlaying)
        {
            Debug.LogWarning("スクリーンショットはPlay Mode中に撮影してください。");
            return;
        }

        string directoryPath = GetScreenshotDirectoryPath();
        Directory.CreateDirectory(directoryPath);

        string sceneName = SceneManager.GetActiveScene().name;

        if(string.IsNullOrWhiteSpace(sceneName))
        {
            sceneName = "Untitled";
        }

        string scaleSuffix = superSize > 1
                ? $"_{superSize}x"
                : string.Empty;

        // 保存するパスを作成
        string fileName = $"{DateTime.Now:yyyyMMdd_HHmmssfff}_{sceneName}.png";
        string filePath =Path.Combine(directoryPath, fileName);
        ScreenCapture.CaptureScreenshot(filePath, superSize);

        Debug.Log($"スクリーンショットを保存しました: {filePath}");
    }

    // UnityプロジェクトのルートフォルダにあるScreenshotsフォルダをFinderで開く
    private static void OpenScreenshotFolder()
    {
        string directoryPath =GetScreenshotDirectoryPath();

        Directory.CreateDirectory(directoryPath);
        EditorUtility.RevealInFinder(directoryPath);
    }

    // UnityプロジェクトのルートフォルダにあるScreenshotsフォルダのパスを取得
    private static string GetScreenshotDirectoryPath()
    {
        DirectoryInfo projectDirectory = Directory.GetParent(Application.dataPath);

        if(projectDirectory == null)
        {
            throw new DirectoryNotFoundException("Unityプロジェクトのルートフォルダを取得できませんでした。");
        }
        return Path.Combine(projectDirectory.FullName, SCREENSHOT_DIRECTORY);
    }
}

#endif