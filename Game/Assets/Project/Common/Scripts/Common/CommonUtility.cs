//------------------------------------
// CommonUtility.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

namespace IcePuzzle
{
    //------------------------------------
    // アイスパズルのピースの汎用機能
    //------------------------------------
    public static class CommonUtility
    {
        // ボードのサイズ
        public const int BoardWidth = 9;        
        public const int BoardHeight = 9;

        const long Q = 10_000_000_000_000_000; // 1京   = 10^16
        const long T = 1_000_000_000_000;      // 1兆   = 10^12
        const long B = 1_000_000_000;          // 1億?  = 10^9（※実際は10億）

#if false
        const long M = 1_000_000;              // 100万 = 10^6
        const long K = 1_000;                  // 1千   = 10^3
#endif

        // 数字を桁表記変換
        public static string FormatNum(long score)
        {
            if (score >= Q) return (score / (float)Q).ToString("0.#") + "Q"; // 京
            if (score >= T) return (score / (float)T).ToString("0.#") + "T"; // 兆
            if (score >= B) return (score / (float)B).ToString("0.#") + "B"; // 億
#if false
            if (score >= M) return (score / M).ToString("0.#") + "M";
            if (score >= K) return (score / K).ToString("0.#") + "K";
#endif
            return score.ToString("N0");
        }

    }

    //------------------------------------
    // スクリーンの汎用機能
    //------------------------------------
    public static class ScreenUtility
    {
        public const float WIDTH  = 1080.0f;     // 幅
        public const float HEIGHT = 1920.0f;     // 高さ
    }
}