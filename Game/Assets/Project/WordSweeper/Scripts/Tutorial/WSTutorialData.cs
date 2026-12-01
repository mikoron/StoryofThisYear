using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>ペンギンブロックのページデータ方式を基にした、説明・固定問題の設定。</summary>
[CreateAssetMenu(menuName = "WordSweeper/Tutorial Data", fileName = "WSTutorialData")]
public sealed class WSTutorialData : ScriptableObject
{
    [Serializable]
    public sealed class Page
    {
        public string titleKey;
        public string title;
        public Sprite image;
        public string bodyKey;
        [TextArea(2, 5)] public string body;
    }

    [Serializable]
    public sealed class Mission
    {
        public string key;
        public string text;
        public string instructionKey;
        public string instruction;
    }

    public Page[] pages;
    public Mission[] missions;
    public Sprite completeIcon;
    public Sprite incompleteIcon;
    public const int QuestionCount = 2;
    public string firstAnswer = "山";
    public int columns = 10;
    public int rows = 10;
    public Vector2Int firstCell = new Vector2Int(2, 4);
    public Vector2Int numberCell = new Vector2Int(4, 4);
    public Vector2Int mineCell = new Vector2Int(5, 4);
    // 旗を外す操作を要求せず、別の地雷でダメージを体験する。
    public Vector2Int damageCell = new Vector2Int(5, 6);
    public Vector2Int[] mines;

    // キーはExcelで登録した後に指定できる。未登録時はSOの文面を表示する。
    public static void SetText(TMP_Text target, string key, string fallback)
    {
        if(target == null) return;

        if(string.IsNullOrWhiteSpace(key))
        {
            WSLocalizedText.SetLiteral(target, fallback);
        }
        else
        {
            WSLocalizedText.Set(target, key);
        }
    }

    public WSMineBoard CreateBoard()
    {
        var indices = new List<int>();
        foreach(Vector2Int mine in mines)
        {
            if(mine.x < 0 || mine.x >= columns || mine.y < 0 || mine.y >= rows)
            {
                throw new ArgumentOutOfRangeException(nameof(mines));
            }

            indices.Add(mine.y * columns + mine.x);
        }

        return WSMineBoard.CreateFixed(columns, rows, indices);
    }

    /// <summary>1問目は固定、2問目は通常の「かんたん」と同じ候補から抽選する。</summary>
    public bool TryCreateQuestions(WSQuestionDatabase database, WSPlaySettings settings, out List<WSQuestionData> questions, out string error, System.Random random = null)
    {
        questions = new List<WSQuestionData>();
        error = "";
        string fixedAnswer = WSLetterQuestion.Normalize(firstAnswer);
        if(database == null || settings == null || new System.Globalization.StringInfo(fixedAnswer).LengthInTextElements != 1)
        {
            error = "チュートリアルの固定文字・出題データ・プレイ設定を確認してください。";
            return false;
        }

        var options = new WSPlayOptions(settings);
        options.Content = WSQuestionContent.SingleCharacter;
        options.Scope = WSPlayDifficulty.Easy;
        options.Format = WSPlayFormat.Normal;
        options.MaximumQuestions = 1;
        if(!WSQuestionSelector.TrySelect(database.Questions, settings, options, random ?? new System.Random(), out var selected, out error))
        {
            return false;
        }

        var type = WSCharacterType.Kanji;
        string category = WSHintRules.GetCharacterType(fixedAnswer);
        if(category == "ひらがな")
        {
            type = WSCharacterType.Hiragana;
        }
        else if(category == "カタカナ")
        {
            type = WSCharacterType.Katakana;
        }

        questions.Add(new WSQuestionData("WSTutorialFixed", fixedAnswer, type, 1, "", "", true));
        questions.Add(selected[0]);
        return true;
    }
}
