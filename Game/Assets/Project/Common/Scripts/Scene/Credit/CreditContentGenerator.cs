using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// クレジット要素のタイプを定義するEnumをクラス外に定義します
// CSVのType列と対応します
public enum CreditElementType
{
    SPACE,
    TITLE,
    NAME,
    CREDIT, // 一般的なクレジット項目（担当名など）
    IMAGE
}

/// <summary>
/// CSVデータを基にクレジットコンテンツ（テキスト、空白、画像）を自動生成する
/// </summary>
public class CreditContentGenerator : MonoBehaviour
{
    // CSVファイルパスの設定をprivateに変更（ユーザー提示コードのパスを反映）
    private const string CSV_FOLDER_PATH = "Data/Scene/Credit/"; // Resourcesフォルダ内のパス
    private const string CSV_FILE_NAME = "CreditsData"; // ファイル名（拡張子なし）

    [SerializeField]
    private Transform parentTrans;

    [Header("UI要素のプレハブ")]
    public GameObject titleTextPrefab;      // タイトル
    public GameObject normalTextPrefab;     // クレジット名/役割用
    public GameObject imagePrefab;          // 画像
    public GameObject spacePrefab;          // 空白

    [Header("フォントと色")]
    public TMP_FontAsset defaultFont;
    public Color defaultColor = Color.white;

    private RectTransform contentRect;
    private List<RectTransform> generatedItems = new List<RectTransform>();

    void Start()
    {
        contentRect = GetComponent<RectTransform>();
        if(contentRect == null)
        {
            Debug.LogError("このスクリプトはRectTransformにアタッチする必要があります。");
            return;
        }
        
        // 初期化: コンテンツをクリアし、Y位置をリセット
        foreach(Transform child in parentTrans)
        {
            Destroy(child.gameObject);
        }

        GenerateCredits();
    }

    // CSVファイルを読み込み、コンテンツを生成する
    private void GenerateCredits()
    {
        // CSVファイルの読み込み (Resourcesフォルダ内からのフルパスを使用)
        string fullPath = CSV_FOLDER_PATH + CSV_FILE_NAME;
        TextAsset csvData = Resources.Load<TextAsset>(fullPath);

        if(csvData == null)
        {
            Debug.LogError($"CSVファイル '{fullPath}' が見つかりません。Assets/Resourcesフォルダ内に配置してください。");
            return;
        }

        string[] lines = csvData.text.Split('\n');

        // 最初の行（ヘッダー）はスキップ
        for(int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if(string.IsNullOrEmpty(line)) continue;

            // 各行をカンマで分割（シンプルなCSV読み込み）
            string[] fields = line.Split(',');

            if(fields.Length >= 4)
            {
                // Enumへの安全な変換 (Enum.TryParseを使用)
                string typeStr = fields[0].Trim();
                if(!System.Enum.TryParse(typeStr.ToUpper(), out CreditElementType type))
                {
                    Debug.LogWarning($"不明なクレジットタイプがCSVで検出されました: {typeStr}. 行番号: {i + 1}。この行はスキップされます。");
                    continue; // Enumに変換できない場合はスキップ
                }

                string data = fields[1].Trim();
                string sizeStr = fields[2].Trim();
                string alignStr = fields[3].Trim().ToUpper();

                // 型に応じてコンテンツを生成
                switch(type)
                {
                    case CreditElementType.SPACE:
                        if(float.TryParse(data, out float spaceHeight))
                        {
                            AddSpace(spaceHeight);
                        }
                        break;
                    case CreditElementType.TITLE:
                    case CreditElementType.NAME:
                    case CreditElementType.CREDIT:
                        GenerateText(type, data, sizeStr, alignStr);
                        break;
                    case CreditElementType.IMAGE:
                        GenerateImage(data, sizeStr, alignStr);
                        break;
                }
            }
        }
    }

    // 指定された高さの空白を追加する
    private void AddSpace(float height)
    {
        GameObject spacer = Instantiate(spacePrefab, parentTrans);
        RectTransform spacerRect = spacer.GetComponent<RectTransform>();
        spacerRect.sizeDelta = new Vector2(contentRect.rect.width, height);

        // Y座標を更新
        generatedItems.Add(spacerRect);
    }

    // テキスト要素を生成する
    private void GenerateText(CreditElementType type, string text, string sizeStr, string alignStr)
    {
        GameObject prefab;
        // Enumを使ってプレハブを判断
        if(type == CreditElementType.TITLE)
        {
            prefab = titleTextPrefab;
        }
        else // NAME, CREDIT
        {
            prefab = normalTextPrefab;
        }

        if(prefab == null)
        {
            Debug.LogWarning($"テキストプレハブが設定されていません。Type: {type}");
            return;
        }

        GameObject textObject = Instantiate(prefab, parentTrans);
        TextMeshProUGUI tmp = textObject.GetComponent<TextMeshProUGUI>();
        RectTransform textRect = textObject.GetComponent<RectTransform>();

        if(tmp != null)
        {
            tmp.text = text;
            tmp.color = defaultColor;
            if(defaultFont != null) tmp.font = defaultFont;

            // フォントサイズの設定
            if(float.TryParse(sizeStr, out float fontSize))
            {
                tmp.fontSize = fontSize;
            }

            // テキストの配置と高さ調整
            TextAlignmentOptions alignment = TextAlignmentOptions.Center;
            if(alignStr == "LEFT") alignment = TextAlignmentOptions.Left;
            else if(alignStr == "RIGHT") alignment = TextAlignmentOptions.Right;
            tmp.alignment = alignment; // TextAlignmentOptionsに修正

            // 推定高さ (フォントサイズに少しマージンを追加)
            float estimatedHeight = tmp.fontSize * 1.5f;
            textRect.sizeDelta = new Vector2(contentRect.rect.width, estimatedHeight);

            // Y座標を更新
            generatedItems.Add(textRect);
        }
    }

    // 画像要素を生成する
    private void GenerateImage(string spriteName, string sizeStr, string alignStr)
    {
        if(imagePrefab == null)
        {
            Debug.LogWarning("Imageプレハブが設定されていません。");
            return;
        }

        GameObject imageObject = Instantiate(imagePrefab, parentTrans);
        Image imageComp = imageObject.GetComponent<Image>();
        RectTransform imageRect = imageObject.GetComponent<RectTransform>();

        // スプライトの読み込み (Resources/Spritesフォルダなどに配置を想定)
        Sprite sprite = Resources.Load<Sprite>("Sprites/" + spriteName);
        if(sprite != null && imageComp != null)
        {
            imageComp.sprite = sprite;
            imageComp.SetNativeSize();
        }

        // サイズ設定 (例: 200x200)
        float width = 200f;
        float height = 200f;
        string[] sizes = sizeStr.Split('x');
        if(sizes.Length == 2)
        {
            float.TryParse(sizes[0], out width);
            float.TryParse(sizes[1], out height);
        }

        // RectTransformの設定
        imageRect.sizeDelta = new Vector2(width, height);

        // Y座標を更新
        generatedItems.Add(imageRect);
    }

    // すべての要素を生成した後、ContentのRectTransformの高さを更新する
    private void ResizeContentRect()
    {       
        Debug.Log($"クレジットコンテンツの生成が完了しました。総高さ: {contentRect.rect.height}");
    }
}