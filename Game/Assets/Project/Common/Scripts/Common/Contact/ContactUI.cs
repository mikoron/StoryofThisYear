//------------------------------------
// ContactUI.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// 問い合わせ画面のUI処理
//-----------------------------------
public class ContactUI : MonoBehaviour
{
    [SerializeField] private DiscordFeedbackSender sender;

    [SerializeField] private UISlideEffect effect;

    [SerializeField] private TMP_Dropdown dropdown;     // ドロップダウン
    [SerializeField] TMP_InputField messageField;       // メッセージ
    [SerializeField] private Button sendButton;         // ボタン

    [SerializeField] private SimpleDialogWindow simpleDialog;

    private void Start()
    {
        // 初期状態
        UpdateSendButton();

        // 入力変化イベント登録
        messageField.onValueChanged.AddListener(_ => UpdateSendButton());
    }

    public void Init()
    {
        gameObject.SetActive(true);

        dropdown.value = 0;
        if(messageField) messageField.text = "";

        string url = "Error: Webhook URL not found";
        sender.SetWebhookUrl(url);

        SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);

        UpdateSendButton();

        // ドロップダウンの内容を修正(ローカライズ対応のため
        dropdown.ClearOptions();

        var options = new List<string>();

        foreach(ContactCategoryType type in System.Enum.GetValues(typeof(ContactCategoryType)))
        {
            options.Add(KeyStringCommon.GetText(GetDisplayName(type)));
        }

        dropdown.AddOptions(options);
#if false
        // フォントを言語によって切り替え
        var font = FontManager.GetFont(TextManager.CurrentLanguage);

        if(dropdown.captionText != null)
            dropdown.captionText.font = font;

        if(dropdown.itemText != null)
            dropdown.itemText.font = font;
#endif
    }

    // カテゴリー名を取得
    private KeyStringCommonName GetDisplayName(ContactCategoryType type)
    {
        return type switch
        {
            ContactCategoryType.Bug     => KeyStringCommonName.KEY_SETTING_CONTACT_CATEGORY_01,
            ContactCategoryType.Request => KeyStringCommonName.KEY_SETTING_CONTACT_CATEGORY_02,
            ContactCategoryType.Other   => KeyStringCommonName.KEY_SETTING_CONTACT_CATEGORY_03,
            _                           => KeyStringCommonName.KEY_SETTING_CONTACT_CATEGORY_01
        };
    }

    // 画面を閉じる
    public async void OnClose()
    {
        if(effect)
        {
            await effect.OnPlayEffect(() =>
            {
                SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
            });
        }
        gameObject.SetActive(false);
    }

    // 送信
    public async void OnClickSend()
    {
        string message = messageField.text;

        if(string.IsNullOrWhiteSpace(message))
        {
            // 空入力ダイアログ
            return;
        }

        // 効果音を再生
        SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);

        // 入力禁止
        sendButton.interactable = false;
        simpleDialog?.ShowLoading(KeyStringCommon.GetText(KeyStringCommonName.KEY_SETTING_CONTACT_SEND_01));     // 送信中...

        // 送信
        ContactCategoryType type = (ContactCategoryType)dropdown.value;
        bool success = await sender.SendFeedback(type, message);

        await simpleDialog.HideAsync(); // 一度非表示

        // 送信に成功したか
        if(success)
        {
            messageField.text = "";
            await simpleDialog.ShowMessageAsync(KeyStringCommon.GetText(KeyStringCommonName.KEY_SETTING_CONTACT_SEND_02));   // 送信完了！
        }
        else
        {
            await simpleDialog.ShowMessageAsync(KeyStringCommon.GetText(KeyStringCommonName.KEY_SETTING_CONTACT_SEND_03));   // 送信に失敗しました...<br>もう一度お試しください
        }

        UpdateSendButton();
    }

    // 送信ボタンの入力状態を更新
    private void UpdateSendButton()
    {
        bool hasText = !string.IsNullOrWhiteSpace(messageField.text);
        sendButton.interactable = hasText;
    }
}