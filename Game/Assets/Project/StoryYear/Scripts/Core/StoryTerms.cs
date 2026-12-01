//------------------------------------
// StoryTerms.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StoryYear.Core
{
    //------------------------------------
    // Excelに書く言葉と、本文の差し替え
    //------------------------------------
    public static class StoryTerms
    {
        // シート名
        public const string SheetKanji = "漢字";
        public const string SheetRadical = "部首";
        public const string SheetTheme = "テーマ";
        public const string SheetInterpretation = "解釈";
        public const string SheetEvent = "出来事";
        public const string SheetPage = "本文";
        public const string SheetFiller = "つなぎ";
        public const string SheetLink = "絡み";
        public const string SheetPerson = "あなた";
        public const string SheetHeadline = "見出し";
        public const string SheetTitle = "称号";

        // 「あなた」の要素
        public const string ElementAge = "年代";        // 遊ぶ人が選ぶ
        public const string ElementLiving = "暮らし";   // 遊ぶ人が選ぶ
        public const string ElementPersonality = "性格"; // ゲームが決める
        public const string ElementStamina = "体力";     // ゲームが決める

        public static readonly string[] PersonElements =
        {
            ElementAge, ElementLiving, ElementPersonality, ElementStamina,
        };

        // 本文の場面
        public const string SceneIntro = "導入";
        public const string SceneSuccess = "成功";
        public const string SceneFailure = "失敗";
        public const string SceneSurprise = "意外";
        public const string SceneSpring = "春";
        public const string SceneSummer = "夏";
        public const string SceneAutumn = "秋";
        public const string SceneBody = "本文";

        // 差し替えキー
        public const string KeyKanji = "漢字";
        public const string KeyMonth = "月";

        public static readonly string[] TemplateKeys = { KeyKanji, KeyMonth };

        // eventscriptと同じ書き方 <@キー>
        private static readonly Regex KeyPattern = new Regex(@"<@([^<>]*)>", RegexOptions.Compiled);

        public static string SceneOf(StoryResult result)
        {
            switch(result)
            {
                case StoryResult.Success: return SceneSuccess;
                case StoryResult.Failure: return SceneFailure;
                default: return SceneSurprise;
            }
        }

        public static string SceneOf(Season season)
        {
            switch(season)
            {
                case Season.Spring: return SceneSpring;
                case Season.Summer: return SceneSummer;
                case Season.Autumn: return SceneAutumn;
                default: return null; // 冬は結果の場面を使う
            }
        }

        public static string NameOf(Season season)
        {
            switch(season)
            {
                case Season.Spring: return "春";
                case Season.Summer: return "夏";
                case Season.Autumn: return "秋";
                default: return "冬";
            }
        }

        // 章の頭に出す月の範囲（1月・2月は春の章の頭）
        public static string MonthRangeOf(Season season)
        {
            switch(season)
            {
                case Season.Spring: return "1月 ― 5月";
                case Season.Summer: return "6月 ― 8月";
                case Season.Autumn: return "9月 ― 11月";
                default: return "12月";
            }
        }

        public static bool TryParseResult(string text, out StoryResult result)
        {
            switch(text)
            {
                case SceneSuccess: result = StoryResult.Success; return true;
                case SceneFailure: result = StoryResult.Failure; return true;
                case SceneSurprise: result = StoryResult.Surprise; return true;
            }
            result = StoryResult.Success;
            return false;
        }

        public static bool TryParseSeason(string text, out Season season)
        {
            switch(text)
            {
                case "春": season = Season.Spring; return true;
                case "夏": season = Season.Summer; return true;
                case "秋": season = Season.Autumn; return true;
                case "冬": season = Season.Winter; return true;
            }
            season = Season.Spring;
            return false;
        }

        // 季節に入る月（1月・2月は春の章の頭なので、出来事の月には使わない）
        public static int[] MonthsOf(Season season)
        {
            switch(season)
            {
                case Season.Spring: return new[] { 3, 4, 5 };
                case Season.Summer: return new[] { 6, 7, 8 };
                case Season.Autumn: return new[] { 9, 10, 11 };
                default: return new[] { 12 };
            }
        }

        // 本文中のキーを取り出す。不正なキーはerrorsに入れる
        public static List<string> GetKeys(string text, List<string> errors = null)
        {
            var keys = new List<string>();
            if(string.IsNullOrEmpty(text)) return keys;
            foreach(Match match in KeyPattern.Matches(text))
            {
                string key = match.Groups[1].Value;
                if(Array.IndexOf(TemplateKeys, key) < 0)
                {
                    errors?.Add($"使えないキー <@{key}> があります（使えるキー：{string.Join("、", TemplateKeys)}）");
                    continue;
                }
                keys.Add(key);
            }
            return keys;
        }

        // キーを差し替える。足りないキーは例外
        public static string Resolve(string text, IReadOnlyDictionary<string, string> values)
        {
            if(string.IsNullOrEmpty(text)) return text ?? string.Empty;
            return KeyPattern.Replace(text, match =>
            {
                string key = match.Groups[1].Value;
                if(values == null || !values.TryGetValue(key, out string value) || value == null)
                {
                    throw new InvalidOperationException($"差し替えの値がありません：<@{key}>");
                }
                return value;
            });
        }
    }
}
