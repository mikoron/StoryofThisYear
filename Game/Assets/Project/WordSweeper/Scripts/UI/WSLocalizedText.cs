using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// 共通APIで取得した文字列を表示し、ゲーム固有のヒントと言語変更
/// </summary>
[DisallowMultipleComponent]
public sealed class WSLocalizedText : MonoBehaviour
{
    private TMP_Text target;
    private const string TableName = "string_table_ws";
    private string key;
    private KeyStringWsName? hintKey;
    private object[] arguments;
    private bool configured;
    private int requestVersion;

    public static void Set(TMP_Text text, KeyStringWsName key, params object[] arguments)
    {
        Set(text, key.ToString(), arguments);
    }

    // 非公開モード等のキーも、生成ファイルを変更せず同じテーブルから参照する。
    public static void Set(TMP_Text text, string key, params object[] arguments)
    {
        if(text == null) return;

        var binding = GetBinding(text);
        binding.key = key;
        binding.arguments = arguments == null ? Array.Empty<object>() : (object[])arguments.Clone();
        binding.hintKey = null;
        binding.configured = true;
        binding.Refresh();
    }

    public static void SetHint(TMP_Text text, string hint, WSQuestionData question)
    {
        if(text == null) return;

        if(string.IsNullOrEmpty(hint))
        {
            Clear(text);
            return;
        }

        KeyStringWsName? typeKey = null;

        if(question != null && !question.HasCustomHint)
        {
            typeKey = question.CharacterType switch
            {
                WSCharacterType.Hiragana => KeyStringWsName.KEY_WS_HINT_HIRAGANA,
                WSCharacterType.Katakana => KeyStringWsName.KEY_WS_HINT_KATAKANA,
                WSCharacterType.Kanji => KeyStringWsName.KEY_WS_HINT_KANJI,
                _ => null
            };
        }

        var binding = GetBinding(text);
        binding.key = KeyStringWsName.KEY_WS_HINT_FORMAT.ToString();
        binding.arguments = new object[] { hint };
        binding.hintKey = typeKey;
        binding.configured = true;
        binding.Refresh();
    }

    public static void Clear(TMP_Text text)
    {
        SetLiteral(text, string.Empty);
    }

    // 個別ヒントや診断メッセージなど、翻訳対象外の文字列を直接表示する。
    public static void SetLiteral(TMP_Text text, string value)
    {
        if(text == null) return;

        var binding = GetBinding(text);
        binding.requestVersion++;
        binding.configured = false;
        text.SetText(value);
    }

    private static WSLocalizedText GetBinding(TMP_Text text)
    {
        var oldBinding = text.GetComponent<LocalizeText>();

        if(oldBinding != null)
        {
            oldBinding.enabled = false;
        }

        var binding = text.GetComponent<WSLocalizedText>();

        if(binding == null)
        {
            binding = text.gameObject.AddComponent<WSLocalizedText>();
        }

        binding.target = text;
        return binding;
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        requestVersion++;
    }

    private void OnLocaleChanged(Locale locale)
    {
        Refresh();
    }

    private bool IsCurrent(int version)
    {
        return this != null && target != null && isActiveAndEnabled && requestVersion == version;
    }

    // async voidの例外はここで受け、イベントから安全に呼び出せるようにする。
    private async void Refresh()
    {
        int version = ++requestVersion;

        if(!configured || !isActiveAndEnabled || target == null) return;

        string requestedKey = key;
        KeyStringWsName? requestedHintKey = hintKey;
        object[] requestedArguments = arguments;

        try
        {
            if(requestedHintKey.HasValue)
            {
                string hint = await TextManager.GetTextAsync(requestedHintKey.Value);

                if(!IsCurrent(version)) return;

                requestedArguments = new object[] { hint };
            }

            string value = await TextManager.GetTextAsync(TableName, requestedKey, requestedArguments);

            // 新しい文言への変更・クリア・非表示後に、古い取得結果を反映しない。
            if(!IsCurrent(version)) return;

            target.SetText(value);
        }
        catch(Exception exception)
        {
            if(!IsCurrent(version)) return;

            Debug.LogException(exception, this);
        }
    }
}
