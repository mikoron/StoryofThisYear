//------------------------------------
// CryptoUtility.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

// 暗号化に関するユーティリティクラス
public static class CryptoUtility
{
    // AES鍵（256bit = 32文字）
    private const string _aesKey = "0123456789ABCDEF0123456789ABCDEF";

    // AES初期化ベクトル（128bit = 16文字）
    private const string _aesIv = "ABCDEF0123456789";

    // HMACキー（データ改ざん検知用）
    private const string _hmacKey = "HMAC_KEY_1234567890";

    //--------------------------------------------------------------------------
    // Encrypt: JSON → GZip → AES → HMAC付 → Base64
    //--------------------------------------------------------------------------
    public static string Encrypt(string plainText)
    {
        // JSONをバイト配列に変換
        byte[] jsonBytes = Encoding.UTF8.GetBytes(plainText);

        // GZip圧縮（データサイズ削減 & 暗号解析対策）
        byte[] compressed = Compress(jsonBytes);

        // AES暗号化
        byte[] encrypted = AesEncrypt(compressed);

        // HMAC（ハッシュによる改ざん検知）
        byte[] hmac = ComputeHmac(encrypted);

        // HMAC + 暗号データを結合
        byte[] finalData = Combine(hmac, encrypted);

        // Base64文字列化（保存しやすくするため）
        return Convert.ToBase64String(finalData);
    }

    //--------------------------------------------------------------------------
    // Decrypt: Base64 → HMAC確認 → AES復号 → GZip解凍 → JSON
    //--------------------------------------------------------------------------
    public static string Decrypt(string encryptedBase64)
    {
        // Base64 → バイト配列
        byte[] fullData = Convert.FromBase64String(encryptedBase64);

        // 先頭32バイトをHMAC、残りをAESデータと判断（SHA256=32byte固定）
        byte[] hmac = new byte[32];
        Array.Copy(fullData, 0, hmac, 0, 32);

        byte[] encrypted = new byte[fullData.Length - 32];
        Array.Copy(fullData, 32, encrypted, 0, encrypted.Length);

        // HMAC再計算 → 一致しなければ改ざん
        byte[] newHmac = ComputeHmac(encrypted);
        if (!CompareBytes(hmac, newHmac))
        {
            throw new CryptographicException("セーブデータが改ざんされています");
        }

        // AES復号
        byte[] decrypted = AesDecrypt(encrypted);

        // GZip解凍 → JSON文字列へ
        byte[] decompressed = Decompress(decrypted);
        return Encoding.UTF8.GetString(decompressed);
    }

    //--------------------------------------------------------------------------
    // AES暗号化
    //--------------------------------------------------------------------------
    private static byte[] AesEncrypt(byte[] data)
    {
        using Aes aes = Aes.Create();
        aes.Key = Encoding.UTF8.GetBytes(_aesKey);
        aes.IV = Encoding.UTF8.GetBytes(_aesIv);

        using MemoryStream ms = new();
        using CryptoStream cs = new(ms, aes.CreateEncryptor(), CryptoStreamMode.Write);
        cs.Write(data, 0, data.Length);
        cs.Close(); // Flush & Finish encryption

        return ms.ToArray();
    }

    //--------------------------------------------------------------------------
    // AES復号
    //--------------------------------------------------------------------------
    private static byte[] AesDecrypt(byte[] data)
    {
        using Aes aes = Aes.Create();
        aes.Key = Encoding.UTF8.GetBytes(_aesKey);
        aes.IV = Encoding.UTF8.GetBytes(_aesIv);

        using MemoryStream ms = new(data);
        using CryptoStream cs = new(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
        using MemoryStream output = new();
        cs.CopyTo(output);
        return output.ToArray();
    }

    //--------------------------------------------------------------------------
    // HMAC SHA256（改ざん検知）
    //--------------------------------------------------------------------------
    private static byte[] ComputeHmac(byte[] data)
    {
        using HMACSHA256 hmac = new(Encoding.UTF8.GetBytes(_hmacKey));
        return hmac.ComputeHash(data); // 32バイト固定
    }

    //--------------------------------------------------------------------------
    // GZip圧縮
    //--------------------------------------------------------------------------
    private static byte[] Compress(byte[] data)
    {
        using MemoryStream output = new();
        using (GZipStream gzip = new(output, CompressionLevel.Optimal))
        {
            gzip.Write(data, 0, data.Length);
        }
        return output.ToArray();
    }

    //--------------------------------------------------------------------------
    // GZip解凍
    //--------------------------------------------------------------------------
    private static byte[] Decompress(byte[] data)
    {
        using MemoryStream input = new(data);
        using GZipStream gzip = new(input, CompressionMode.Decompress);
        using MemoryStream output = new();
        gzip.CopyTo(output);
        return output.ToArray();
    }

    //--------------------------------------------------------------------------
    // Utility: 配列結合
    //--------------------------------------------------------------------------
    private static byte[] Combine(byte[] a, byte[] b)
    {
        byte[] result = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, result, 0, a.Length);
        Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
        return result;
    }

    //--------------------------------------------------------------------------
    // Utility: バイト配列比較（タイミング攻撃対策は簡略）
    //--------------------------------------------------------------------------
    private static bool CompareBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }
}
