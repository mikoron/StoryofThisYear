//------------------------------------
// string_table_credit.cs
//
// Auto-generated. Do not edit by hand.
//------------------------------------

public static class KeyStringCredit
{
    public static string GetText(KeyStringCreditName key, params object[] args)
    {
        return TextManager.GetText(key, args);
    }

}

[LocalizeTable("string_table_credit")]
public enum KeyStringCreditName
{
    KEY_CREDIT_NONE,    // 
    KEY_CREDIT_CREATOR,    // 制作
    KEY_CREDIT_CREDITS,    // クレジット
    KEY_CREDIT_MY_PROFILE,    // 企画/制作
    KEY_CREDIT_TEXT_SPECIAL_THANKS,    // Special Thanks
    KEY_CREDIT_TEXT_ASSET,    // Assets
    KEY_CREDIT_TEXT_MUSIC,    // Music
}
