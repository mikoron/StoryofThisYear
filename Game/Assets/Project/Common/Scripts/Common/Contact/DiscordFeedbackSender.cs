//------------------------------------
// DiscordFeedbackSender.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// 問い合わせのカテゴリーの種類
public enum ContactCategoryType
{
    Bug,            // バグ
    Request,        // 要望
    Other           // その他
}

//-----------------------------------
// ディスコードに問い合わせデータを送信
//-----------------------------------
public class DiscordFeedbackSender : MonoBehaviour
{
    private string webhookUrl = "";
    public void SetWebhookUrl(string url)
    {
        webhookUrl = url;
    }

    // 送信データ
    public async UniTask<bool> SendFeedback(ContactCategoryType categoryType, string message)
    {
        // メッセージ内容があるか
        if(string.IsNullOrWhiteSpace(message) || string.IsNullOrWhiteSpace(webhookUrl))
        {
            Debug.LogWarning("フィードバック内容が空です");
            return false;
        }

        // ゲームのバージョン
        string gameVersion = Application.version;

        // カテゴリ名
        string categoryName = GetCategoryName(categoryType);

        // スレッド名
        string threadName = $"[{categoryName}] ver.{gameVersion}";

        // 本文
        string content =
            "## お問い合わせ\n\n" +
            $"**■ カテゴリ**\n{categoryName}\n\n" +
            $"**■ バージョン**\n{gameVersion}\n\n" +
            $"**■ 内容**\n{message}\n";

        string json = JsonUtility.ToJson(new DiscordWebhookPayload
        {
            content = content,
            thread_name = threadName
        });

        using UnityWebRequest request = new UnityWebRequest(webhookUrl, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        await request.SendWebRequest().ToUniTask();

        if(request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"送信失敗: {request.error}");
            Debug.LogError(request.downloadHandler.text);

            return false;
        }

        return true;
    }

    // カテゴリー名を取得
    private string GetCategoryName(ContactCategoryType type)
    {
        return type switch
        {
            ContactCategoryType.Bug => "バグ",
            ContactCategoryType.Request => "要望・質問",
            ContactCategoryType.Other => "その他",
            _ => "その他"
        };
    }

    // ディスコードに送信するデータ
    [System.Serializable]
    private class DiscordWebhookPayload
    {
        public string content;
        public string thread_name;
    }
}