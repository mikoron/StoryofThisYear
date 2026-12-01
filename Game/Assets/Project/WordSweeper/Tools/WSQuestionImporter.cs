using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

/// <summary>
/// 出題文字データのインポート処理
/// </summary>
public static class WSQuestionImporter
{
#if UNITY_EDITOR
    public const string DefaultDatabasePath = "Assets/Project/WordSweeper/Data/WSQuestionDatabase.asset";
    // 行情報
    private sealed class Row
    {
        public int line;
        public List<string> values;
    }

    private static readonly string[] Headers =
    {
        "ID",
        "文字",
        "字種",
        "難易度",
        "ヒント",
        "漢検級",
        "有効",
        "音読み",
        "訓読み",
        "学習区分",
        "紛らわしい"
    };
    [MenuItem("Tools/WordSweeper/出題データ/CSVをインポート")]
    public static void Import()
    {
        string source = EditorUtility.OpenFilePanel("出題CSVを選択", Application.dataPath, "csv");
        if(string.IsNullOrEmpty(source)) return;

        if(ImportFile(source, DefaultDatabasePath))
        {
            EditorUtility.DisplayDialog("出題CSV", "インポートしました。データベースを選択しています。", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("出題CSV", "更新しませんでした。Consoleで行番号と原因を確認してください。", "OK");
        }
    }

    // importファイル
    public static bool ImportFile(string source, string destination)
    {
        string csv;
        try
        {
            csv = File.ReadAllText(source, new UTF8Encoding(false, true));
        }
        catch(System.Exception exception)
        {
            Debug.LogError("CSVの読み込みに失敗しました。UTF-8で保存してください。\n" + exception.Message);
            return false;
        }

        // CSVを解析
        if(!TryParse(csv, out var questions, out var errors, out var warnings))
        {
            Debug.LogError("出題CSVにエラーがあるため更新しません。\n" + string.Join("\n", errors));
            return false;
        }

        foreach(string warning in warnings)
        {
            Debug.LogWarning(warning);
        }

        var database = AssetDatabase.LoadAssetAtPath<WSQuestionDatabase>(destination);
        if(database == null && AssetDatabase.LoadMainAssetAtPath(destination) != null)
        {
            Debug.LogError("保存先に別種類のアセットがあります。更新しません。 " + destination);
            return false;
        }

        if(database == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            AssetDatabase.Refresh();
            database = ScriptableObject.CreateInstance<WSQuestionDatabase>();
            database.ReplaceQuestions(questions);
            AssetDatabase.CreateAsset(database, destination);
        }
        else
        {
            Undo.RecordObject(database, "Import WS questions");
            database.ReplaceQuestions(questions);
            EditorUtility.SetDirty(database);
        }

        AssetDatabase.SaveAssets();
        Selection.activeObject = database;
        Debug.Log($"出題CSV: {questions.Count}件をインポートしました。 {destination}", database);
        return true;
    }

    /// <summary>
    /// ファイルを解析
    /// </summary>
    /// <param name = "csv"></param>
    /// <param name = "questions"></param>
    /// <param name = "errors"></param>
    /// <param name = "warnings"></param>
    /// <returns></returns>
    public static bool TryParse(string csv, out List<WSQuestionData> questions, out List<string> errors, out List<string> warnings)
    {
        questions = new List<WSQuestionData>();
        errors = new List<string>();
        warnings = new List<string>();
        var rows = ReadRows((csv ?? "").TrimStart('\uFEFF'), errors);
        if(errors.Count > 0)
        {
            return false;
        }

        if(rows.Count == 0)
        {
            errors.Add("1行目: ヘッダーがありません。");
            return false;
        }

        int columnCount = rows[0].values.Count;
        if(columnCount != 7 && columnCount != 9 && columnCount != Headers.Length)
        {
            errors.Add("1行目: 基本7列、音読み・訓読みを加えた9列、または学習区分・紛らわしいを加えた11列にしてください。");
        }
        else
        {
            for(int i = 0; i < columnCount; i++)
            {
                if(rows[0].values[i].Trim() != Headers[i])
                {
                    errors.Add($"1行目: {i + 1}列目は「{Headers[i]}」にしてください。");
                }
            }
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var characters = new Dictionary<string, int>(StringComparer.Ordinal);
        for(int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            var v = row.values;
            int before = errors.Count;
            if(v.Count != columnCount || (columnCount != 7 && columnCount != 9 && columnCount != Headers.Length))
            {
                errors.Add($"{row.line}行目: ヘッダーと同じ7列・9列・11列が必要です（現在{v.Count}列）。");
                continue;
            }

            for(int i = 0; i < v.Count; i++)
            {
                v[i] = v[i].Trim();
            }

            string character = v[1].Normalize(NormalizationForm.FormC);
            if(v[0].Length == 0)
            {
                errors.Add($"{row.line}行目: IDが空欄です。");
            }
            else if(!ids.Add(v[0]))
            {
                errors.Add($"{row.line}行目: ID「{v[0]}」が重複しています。");
            }

            if(new StringInfo(character).LengthInTextElements != 1)
            {
                errors.Add($"{row.line}行目: 文字は1文字にしてください。");
            }

            bool typeValid = int.TryParse(v[2], NumberStyles.None, CultureInfo.InvariantCulture, out int type) && type >= 0 && type <= 2;
            if(!typeValid)
            {
                errors.Add($"{row.line}行目: 字種は0・1・2のいずれかです。");
            }
            else if(character.Length > 0)
            {
                string expected = "漢字";
                if(type == 0)
                {
                    expected = "ひらがな";
                }
                else if(type == 1)
                {
                    expected = "カタカナ";
                }

                if(WSHintRules.GetCharacterType(character) != expected)
                {
                    errors.Add($"{row.line}行目: 文字「{character}」と字種「{expected}」が一致しません。");
                }
            }

            if(!int.TryParse(v[3], NumberStyles.None, CultureInfo.InvariantCulture, out int difficulty) || difficulty < 1 || difficulty > 3)
            {
                errors.Add($"{row.line}行目: 判別難易度は1・2・3のいずれかです。");
            }

            if(v[6] != "0" && v[6] != "1")
            {
                errors.Add($"{row.line}行目: 有効は0または1です。");
            }

            if(character.Length > 0)
            {
                if(characters.TryGetValue(character, out int previous))
                {
                    warnings.Add($"{row.line}行目: 文字「{character}」は{previous}行目にもあります。別IDとして登録します。");
                }
                else
                {
                    characters.Add(character, row.line);
                }
            }

            int learningStage = 0;
            bool confusable = false;
            if(columnCount == 11)
            {
                if(v[9].Length > 0 && (!int.TryParse(v[9], out learningStage) || learningStage < 0 || learningStage > 3))
                {
                    errors.Add($"{row.line}行目: 学習区分は0（未分類）・1（小学校）・2（中学校）・3（高校程度）です。");
                }

                if(typeValid && type != 2 && learningStage != 0)
                {
                    errors.Add($"{row.line}行目: かなの学習区分は0にしてください。");
                }

                if(v[10].Length > 0 && v[10] != "0" && v[10] != "1")
                {
                    errors.Add($"{row.line}行目: 紛らわしいは0または1です。");
                }

                confusable = v[10] == "1";
            }

            string grade = WSQuestionSelector.NormalizeGrade(v[5]);
            if(grade.Length > 0 && Array.IndexOf(WSQuestionSelector.KankenGrades, grade) < 0)
            {
                errors.Add($"{row.line}行目: 漢検級は10〜1、準2、準1、または空欄です。");
            }

            if(columnCount < 11 && type == 2)
            {
                warnings.Add($"{row.line}行目: 学習区分がないため、この漢字は学校別モードには出題されません。");
            }

            if(errors.Count == before)
            {
                string onReading = "";
                string kunReading = "";
                if(columnCount >= 9)
                {
                    onReading = v[7];
                    kunReading = v[8];
                }

                questions.Add(new WSQuestionData(v[0], character, (WSCharacterType)type, difficulty, v[4], grade, v[6] == "1", onReading, kunReading, (WSLearningStage)learningStage, confusable));
            }
        }

        if(rows.Count == 1)
        {
            errors.Add("2行目: 問題データがありません。");
        }

        if(errors.Count > 0)
        {
            questions.Clear();
            return false;
        }

        return true;
    }

    // 行情報を読み取る
    private static List<Row> ReadRows(string csv, List<string> errors)
    {
        var rows = new List<Row>();
        var values = new List<string>();
        var field = new StringBuilder();
        bool bQuoted = false;
        bool bClosed = false;
        int line = 1;
        int start = 1;
        for(int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if(bQuoted)
            {
                if(c == '"')
                {
                    if(i + 1 < csv.Length && csv[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        bQuoted = false;
                        bClosed = true;
                    }
                }
                else
                {
                    if(c == '\r' || c == '\n')
                    {
                        if(c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                        {
                            i++;
                        }

                        field.Append('\n');
                        line++;
                    }
                    else
                    {
                        field.Append(c);
                    }
                }

                continue;
            }

            if(c == '"')
            {
                if(field.Length != 0 || bClosed)
                {
                    errors.Add($"{line}行目: 引用符の位置が不正です。");
                    return rows;
                }

                bQuoted = true;
                continue;
            }

            if(c == ',' || c == '\r' || c == '\n')
            {
                values.Add(field.ToString());
                field.Clear();
                bClosed = false;
                if(c != ',')
                {
                    if(values.Count != 1 || !string.IsNullOrWhiteSpace(values[0]))
                    {
                        rows.Add(new Row { line = start, values = values });
                    }

                    values = new List<string>();
                    if(c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                    {
                        i++;
                    }

                    line++;
                    start = line;
                }

                continue;
            }

            if(bClosed)
            {
                if(c == ' ' || c == '\t')
                {
                    continue;
                }

                errors.Add($"{line}行目: 閉じ引用符の後に文字があります。");
                return rows;
            }

            field.Append(c);
        }

        if(bQuoted)
        {
            errors.Add($"{start}行目: 引用符が閉じられていません。");
            return rows;
        }

        if(values.Count > 0 || field.Length > 0 || bClosed)
        {
            values.Add(field.ToString());
            rows.Add(new Row { line = start, values = values });
        }

        return rows;
    }
#endif
}
