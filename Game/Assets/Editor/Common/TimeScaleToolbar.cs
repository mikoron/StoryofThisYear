#if UNITY_EDITOR
//------------------------------------
// TimeScaleToolbar.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEditor.Toolbars;
using UnityEngine;

/// <summary>
/// Time.timeScaleを調整するためのツールバーを作成します。
/// </summary>
public static class TimeScaleToolbar
{
    private const string SLIDER_PATH = "MEE Create/Time Scale";
    private const string RESET_PATH = "MEE Create/Time Scale Reset";

    private const float MIN_TIME_SCALE = 0f;
    private const float MAX_TIME_SCALE = 3f;
    private const float DEFAULT_TIME_SCALE = 1f;

    // スライダーを作成
    [MainToolbarElement( SLIDER_PATH, defaultDockPosition = MainToolbarDockPosition.Middle)]
    private static MainToolbarElement CreateTimeScaleSlider()
    {
        var content = new MainToolbarContent(
            "Time Scale",
            $"現在のTime Scale: {Time.timeScale:F1}");

        return new MainToolbarSlider(
            content,
            Time.timeScale,
            MIN_TIME_SCALE,
            MAX_TIME_SCALE,
            OnTimeScaleChanged);
    }

    // リセットボタンを作成
    [MainToolbarElement(RESET_PATH, defaultDockPosition = MainToolbarDockPosition.Middle)]
    private static MainToolbarElement CreateResetButton()
    {
        var content = new MainToolbarContent("x1", "Time Scaleを1に戻します");
        return new MainToolbarButton(content, ResetTimeScale);
    }

    // スライダーの値が変更されたときに呼び出されるコールバック
    private static void OnTimeScaleChanged(float value)
    {
        Time.timeScale = value;
    }

    // リセットボタンが押されたときに呼び出されるコールバック
    private static void ResetTimeScale()
    {
        Time.timeScale = DEFAULT_TIME_SCALE;

        // スライダーの表示値を更新
        MainToolbar.Refresh(SLIDER_PATH);
    }
}

#endif