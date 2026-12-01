using System.Text;

/// <summary>
/// ヒントの表示ルール
/// </summary>
public static class WSHintRules
{
    /// <summary>
    /// 文字列の種類を取得
    /// </summary>
    public static string GetCharacterType(string character)
    {
        if(string.IsNullOrEmpty(character)) return "";

        int code = char.ConvertToUtf32(character.Normalize(NormalizationForm.FormKC), 0);
        if(code >= 0x3041 && code <= 0x309F)
        {
            return "ひらがな";
        }

        if(code >= 0x30A0 && code <= 0x30FF || code >= 0x31F0 && code <= 0x31FF)
        {
            return "カタカナ";
        }

        if(code >= 0x3400 && code <= 0x4DBF || code >= 0x4E00 && code <= 0x9FFF || code >= 0xF900 && code <= 0xFAFF || code >= 0x20000 && code <= 0x323AF)
        {
            return "漢字";
        }

        return "";
    }
}
