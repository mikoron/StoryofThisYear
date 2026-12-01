//------------------------------------
// StoryDataParser.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace StoryYear.Core
{
    // シートの1行
    public sealed class SheetRow
    {
        public int Line { get; }
        private readonly Dictionary<string, string> cells;

        public SheetRow(int line, Dictionary<string, string> cells)
        {
            Line = line;
            this.cells = cells ?? new Dictionary<string, string>();
        }

        public string Get(string column)
        {
            return cells.TryGetValue(column, out string value) && value != null ? value.Trim() : string.Empty;
        }
    }

    // シート1枚（1行目が列名）
    public sealed class SheetTable
    {
        public string Name { get; }
        public HashSet<string> Columns { get; }
        public List<SheetRow> Rows { get; }

        public SheetTable(string name, IEnumerable<string> columns, List<SheetRow> rows)
        {
            Name = name;
            Columns = new HashSet<string>(columns ?? Array.Empty<string>());
            Rows = rows ?? new List<SheetRow>();
        }
    }

    public sealed class StoryParseResult
    {
        public StoryData Data;
        public List<string> Errors = new List<string>();
        public List<string> Warnings = new List<string>();
        public bool Success => Errors.Count == 0;
    }

    //------------------------------------
    // シート → 物語データ（取り込み時の検査つき）
    //------------------------------------
    public static class StoryDataParser
    {
        private const int DefaultWeight = 10;
        private const int DefaultSurpriseRate = 30;
        private static readonly Regex ModifierPattern = new Regex(@"^([^:]+):([^:]+):([+-]?\d+)$");
        private static readonly Regex AgeRangePattern = new Regex(@"^(\d+)\s*-\s*(\d+)$");

        private sealed class Context
        {
            public StoryParseResult Result;
            public HashSet<string> DisabledKanji = new HashSet<string>();
            public void Error(SheetTable sheet, SheetRow row, string message)
            {
                Result.Errors.Add(row != null ? $"[{sheet.Name} {row.Line}行目] {message}" : $"[{sheet.Name}] {message}");
            }
            public void Warning(string message) => Result.Warnings.Add(message);
        }

        public static StoryParseResult Parse(IReadOnlyDictionary<string, SheetTable> sheets)
        {
            var result = new StoryParseResult { Data = new StoryData() };
            var ctx = new Context { Result = result };
            var data = result.Data;

            SheetTable Sheet(string name, bool required, params string[] requiredColumns)
            {
                if(sheets == null || !sheets.TryGetValue(name, out var sheet) || sheet == null)
                {
                    if(required) result.Errors.Add($"シート「{name}」がありません");
                    return null;
                }
                bool ok = true;
                foreach(string column in requiredColumns)
                {
                    if(!sheet.Columns.Contains(column))
                    {
                        result.Errors.Add($"[{name}] 列「{column}」がありません");
                        ok = false;
                    }
                }
                return ok ? sheet : null;
            }

            // 人物を先に読む（ほかのシートの条件の値を調べるため）
            var person = Sheet(StoryTerms.SheetPerson, true, "要素", "値");
            var headlines = Sheet(StoryTerms.SheetHeadline, true, "テーマ", "結果", "見出し");
            var titles = Sheet(StoryTerms.SheetTitle, true, "テーマ", "呼び名");
            var themes = Sheet(StoryTerms.SheetTheme, true, "テーマ");
            var kanji = Sheet(StoryTerms.SheetKanji, true, "漢字", "テーマ");
            var interps = Sheet(StoryTerms.SheetInterpretation, true, "解釈ID", "テーマ", "見出し");
            var events = Sheet(StoryTerms.SheetEvent, true, "出来事ID", "種類", "解釈ID", "成功率", "カード_成功", "カード_失敗", "カード_意外");
            var pages = Sheet(StoryTerms.SheetPage, true, "部品ID", "場面", "本文");
            var fillers = Sheet(StoryTerms.SheetFiller, true, "部品ID", "種類");
            var links = Sheet(StoryTerms.SheetLink, false, "部品ID", "テーマA", "テーマB");

            if(person != null) ReadPerson(ctx, person, data);
            var ages = Values(data, StoryTerms.ElementAge);
            var livings = Values(data, StoryTerms.ElementLiving);
            var personalities = Values(data, StoryTerms.ElementPersonality);

            if(themes != null) ReadThemes(ctx, themes, data);
            var themeNames = new HashSet<string>(data.Themes.ConvertAll(t => t.Name));
            if(themes != null) CheckNearThemes(ctx, themes, data, themeNames);
            if(kanji != null) ReadKanji(ctx, kanji, data, themeNames);
            if(interps != null) ReadInterpretations(ctx, interps, data, themeNames, ages, livings, personalities);
            if(events != null) ReadEvents(ctx, events, data);
            if(fillers != null) ReadFillers(ctx, fillers, data, ages);
            if(headlines != null) ReadHeadlines(ctx, headlines, data, themeNames);
            if(titles != null) ReadTitles(ctx, titles, data, themeNames);
            if(links != null) ReadLinks(ctx, links, data, themeNames);
            if(pages != null) ReadPages(ctx, pages, data);

            if(result.Success) CheckCompleteness(ctx, data);
            return result;
        }

        //------------------------------------
        // 各シート
        //------------------------------------
        private static void ReadPerson(Context ctx, SheetTable sheet, StoryData data)
        {
            var seen = new HashSet<string>();
            foreach(var row in sheet.Rows)
            {
                string element = row.Get("要素");
                string value = row.Get("値");
                if(Array.IndexOf(StoryTerms.PersonElements, element) < 0)
                {
                    ctx.Error(sheet, row, $"要素「{element}」は使えません（{string.Join("／", StoryTerms.PersonElements)}）");
                    continue;
                }
                if(value.Length == 0) { ctx.Error(sheet, row, "値が空です"); continue; }
                if(!seen.Add(element + ":" + value)) { ctx.Error(sheet, row, $"{element}「{value}」が重複しています"); continue; }
                string adjective = row.Get("形容");
                if(element == StoryTerms.ElementPersonality && adjective.Length == 0)
                {
                    ctx.Error(sheet, row, "性格の行には、称号に使う形容（頑固な など）が必要です");
                }
                data.PersonElements.Add(new PersonElementEntry
                {
                    Element = element,
                    Value = value,
                    Adjective = adjective,
                    Weight = ReadInt(ctx, sheet, row, "重み", DefaultWeight, 0, 10000),
                });
            }
            foreach(string element in StoryTerms.PersonElements)
            {
                if(!data.PersonElements.Exists(e => e.Element == element))
                {
                    ctx.Result.Errors.Add($"[{sheet.Name}] 要素「{element}」の行がありません");
                }
            }
        }

        private static void ReadHeadlines(Context ctx, SheetTable sheet, StoryData data, HashSet<string> themeNames)
        {
            foreach(var row in sheet.Rows)
            {
                string theme = row.Get("テーマ");
                string resultText = row.Get("結果");
                string text = row.Get("見出し");
                if(!themeNames.Contains(theme)) { ctx.Error(sheet, row, $"テーマ「{theme}」がありません"); continue; }
                if(!StoryTerms.TryParseResult(resultText, out var result)) { ctx.Error(sheet, row, $"結果「{resultText}」は 成功／失敗／意外 のどれかにしてください"); continue; }
                if(text.Length == 0) { ctx.Error(sheet, row, "見出しが空です"); continue; }
                CheckTemplate(ctx, sheet, row, text);
                data.Headlines.Add(new HeadlineEntry
                {
                    Theme = theme,
                    Result = result,
                    Text = text,
                    Weight = ReadInt(ctx, sheet, row, "重み", DefaultWeight, 0, 10000),
                });
            }
            foreach(StoryResult result in Enum.GetValues(typeof(StoryResult)))
            {
                if(!data.Headlines.Exists(h => h.Result == result))
                    ctx.Error(sheet, null, $"結果「{StoryTerms.SceneOf(result)}」の見出しが1つもありません");
            }
        }

        private static void ReadTitles(Context ctx, SheetTable sheet, StoryData data, HashSet<string> themeNames)
        {
            foreach(var row in sheet.Rows)
            {
                string theme = row.Get("テーマ");
                string name = row.Get("呼び名");
                if(!themeNames.Contains(theme)) { ctx.Error(sheet, row, $"テーマ「{theme}」がありません"); continue; }
                if(name.Length == 0) { ctx.Error(sheet, row, "呼び名が空です"); continue; }
                data.Titles.Add(new TitleEntry { Theme = theme, Name = name });
            }
        }

        private static void ReadThemes(Context ctx, SheetTable sheet, StoryData data)
        {
            var seen = new HashSet<string>();
            foreach(var row in sheet.Rows)
            {
                string name = row.Get("テーマ");
                if(name.Length == 0) { ctx.Error(sheet, row, "テーマが空です"); continue; }
                if(!seen.Add(name)) { ctx.Error(sheet, row, $"テーマ「{name}」が重複しています"); continue; }
                data.Themes.Add(new ThemeEntry
                {
                    Name = name,
                    NearThemes = Split(row.Get("近いテーマ")),
                    Generic = row.Get("汎用") == "1",
                });
            }
        }

        private static void CheckNearThemes(Context ctx, SheetTable sheet, StoryData data, HashSet<string> themeNames)
        {
            foreach(var theme in data.Themes)
            {
                foreach(string near in theme.NearThemes)
                {
                    if(!themeNames.Contains(near)) ctx.Error(sheet, null, $"テーマ「{theme.Name}」の近いテーマ「{near}」がありません");
                }
            }
        }

        private static void ReadKanji(Context ctx, SheetTable sheet, StoryData data, HashSet<string> themeNames)
        {
            var seen = new HashSet<string>();
            foreach(var row in sheet.Rows)
            {
                string kanji = row.Get("漢字");
                if(row.Get("有効") == "0") { ctx.DisabledKanji.Add(kanji); continue; }
                if(new StringInfo(kanji).LengthInTextElements != 1) { ctx.Error(sheet, row, $"漢字「{kanji}」は1文字にしてください"); continue; }
                if(!seen.Add(kanji)) { ctx.Error(sheet, row, $"漢字「{kanji}」が重複しています"); continue; }
                var list = Split(row.Get("テーマ"));
                if(list.Count == 0 || list.Count > 2) ctx.Error(sheet, row, "テーマは1〜2つにしてください");
                CheckValues(ctx, sheet, row, "テーマ", list, themeNames);
                data.Kanji.Add(new KanjiEntry
                {
                    Kanji = kanji,
                    Themes = list,
                    Order = ReadInt(ctx, sheet, row, "並び順", 0, 0, 100000),
                });
            }
        }

        private static void ReadInterpretations(Context ctx, SheetTable sheet, StoryData data, HashSet<string> themeNames,
            HashSet<string> ages, HashSet<string> livings, HashSet<string> personalities)
        {
            var seen = new HashSet<string>();
            foreach(var row in sheet.Rows)
            {
                string id = row.Get("解釈ID");
                if(id.Length == 0) { ctx.Error(sheet, row, "解釈IDが空です"); continue; }
                if(!seen.Add(id)) { ctx.Error(sheet, row, $"解釈ID「{id}」が重複しています"); continue; }
                string kanji = row.Get("漢字");
                string theme = row.Get("テーマ");
                if(kanji.Length > 0 && data.FindKanji(kanji) == null && !ctx.DisabledKanji.Contains(kanji)) ctx.Error(sheet, row, $"漢字「{kanji}」が漢字シートにありません");
                if(!themeNames.Contains(theme)) ctx.Error(sheet, row, $"テーマ「{theme}」がありません");
                if(row.Get("見出し").Length == 0) ctx.Error(sheet, row, "見出しが空です");
                var ageList = Split(row.Get("年代"));
                var livingList = Split(row.Get("暮らし"));
                var pers = Split(row.Get("性格"));
                CheckValues(ctx, sheet, row, "年代", ageList, ages);
                CheckValues(ctx, sheet, row, "暮らし", livingList, livings);
                CheckValues(ctx, sheet, row, "性格", pers, personalities);
                data.Interpretations.Add(new InterpretationEntry
                {
                    Id = id,
                    Kanji = kanji,
                    Theme = theme,
                    Title = row.Get("見出し"),
                    Ages = ageList,
                    Livings = livingList,
                    Personalities = pers,
                    Weight = ReadInt(ctx, sheet, row, "重み", DefaultWeight, 0, 10000),
                });
            }
        }

        private static void ReadEvents(Context ctx, SheetTable sheet, StoryData data)
        {
            var seen = new HashSet<string>();
            foreach(var row in sheet.Rows)
            {
                string id = row.Get("出来事ID");
                if(id.Length == 0) { ctx.Error(sheet, row, "出来事IDが空です"); continue; }
                if(!seen.Add(id)) { ctx.Error(sheet, row, $"出来事ID「{id}」が重複しています"); continue; }

                string kindText = row.Get("種類");
                EventKind kind;
                if(kindText == "出来事") kind = EventKind.Episode;
                else if(kindText == "大筋") kind = EventKind.Arc;
                else { ctx.Error(sheet, row, $"種類「{kindText}」は 出来事／大筋 のどちらかにしてください"); continue; }

                string interpId = row.Get("解釈ID");
                if(data.FindInterpretation(interpId) == null) ctx.Error(sheet, row, $"解釈ID「{interpId}」が解釈シートにありません");

                var entry = new EventEntry
                {
                    Id = id,
                    Kind = kind,
                    InterpretationId = interpId,
                    SuccessRate = ReadInt(ctx, sheet, row, "成功率", -1, 0, 100),
                    SurpriseRate = ReadInt(ctx, sheet, row, "意外率", DefaultSurpriseRate, 0, 100),
                    CardSuccess = row.Get("カード_成功"),
                    CardFailure = row.Get("カード_失敗"),
                    CardSurprise = row.Get("カード_意外"),
                };
                if(entry.SuccessRate < 0) ctx.Error(sheet, row, "成功率が空です");

                foreach(string s in Split(row.Get("季節")))
                {
                    if(StoryTerms.TryParseSeason(s, out var season)) entry.Seasons.Add(season);
                    else ctx.Error(sheet, row, $"季節「{s}」は 春／夏／秋／冬 で書いてください");
                }
                if(kind == EventKind.Arc && entry.Seasons.Count > 0) ctx.Warning($"[{sheet.Name} {row.Line}行目] 大筋の季節は使いません（{id}）");

                foreach(string m in Split(row.Get("補正")))
                {
                    var match = ModifierPattern.Match(m);
                    if(!match.Success) { ctx.Error(sheet, row, $"補正「{m}」は 性格:真面目:+15 のように書いてください"); continue; }
                    string element = match.Groups[1].Value.Trim();
                    string value = match.Groups[2].Value.Trim();
                    if(!data.PersonElements.Exists(e => e.Element == element && e.Value == value))
                    {
                        ctx.Error(sheet, row, $"補正の「{element}:{value}」があなたシートにありません");
                        continue;
                    }
                    entry.Modifiers.Add(new RateModifier
                    {
                        Element = element,
                        Value = value,
                        Delta = int.Parse(match.Groups[3].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
                    });
                }

                foreach(var (column, text) in new[] { ("カード_成功", entry.CardSuccess), ("カード_失敗", entry.CardFailure), ("カード_意外", entry.CardSurprise) })
                {
                    if(text.Length == 0) ctx.Error(sheet, row, $"{column}が空です");
                    CheckTemplate(ctx, sheet, row, text);
                }
                data.Events.Add(entry);
            }
        }

        private static void ReadFillers(Context ctx, SheetTable sheet, StoryData data, HashSet<string> ages)
        {
            var seen = new HashSet<string>(data.Events.ConvertAll(e => e.Id));
            foreach(var row in sheet.Rows)
            {
                string id = row.Get("部品ID");
                if(id.Length == 0) { ctx.Error(sheet, row, "部品IDが空です"); continue; }
                if(!seen.Add(id)) { ctx.Error(sheet, row, $"部品ID「{id}」が重複しています（出来事IDとも重ねられません）"); continue; }

                string kindText = row.Get("種類");
                FillerKind kind;
                if(kindText == "季節の始まり") kind = FillerKind.SeasonStart;
                else if(kindText == "日常") kind = FillerKind.Daily;
                else if(kindText == "季節の終わり") kind = FillerKind.SeasonEnd;
                else { ctx.Error(sheet, row, $"種類「{kindText}」は 季節の始まり／日常／季節の終わり のどれかにしてください"); continue; }

                var entry = new FillerEntry
                {
                    Id = id,
                    Kind = kind,
                    Ages = Split(row.Get("年代")),
                    Weight = ReadInt(ctx, sheet, row, "重み", DefaultWeight, 0, 10000),
                };
                CheckValues(ctx, sheet, row, "年代", entry.Ages, ages);
                foreach(string s in Split(row.Get("季節")))
                {
                    if(StoryTerms.TryParseSeason(s, out var season)) entry.Seasons.Add(season);
                    else ctx.Error(sheet, row, $"季節「{s}」は 春／夏／秋／冬 で書いてください");
                }
                data.Fillers.Add(entry);
            }
        }

        private static void ReadLinks(Context ctx, SheetTable sheet, StoryData data, HashSet<string> themeNames)
        {
            var seen = new HashSet<string>(data.Events.ConvertAll(e => e.Id));
            foreach(var f in data.Fillers) seen.Add(f.Id);
            foreach(var row in sheet.Rows)
            {
                string id = row.Get("部品ID");
                if(id.Length == 0) { ctx.Error(sheet, row, "部品IDが空です"); continue; }
                if(!seen.Add(id)) { ctx.Error(sheet, row, $"部品ID「{id}」が重複しています"); continue; }
                string a = row.Get("テーマA");
                string b = row.Get("テーマB");
                if(!themeNames.Contains(a)) ctx.Error(sheet, row, $"テーマA「{a}」がありません");
                if(!themeNames.Contains(b)) ctx.Error(sheet, row, $"テーマB「{b}」がありません");
                data.Links.Add(new LinkEntry { Id = id, ThemeA = a, ThemeB = b });
            }
        }

        private static void ReadPages(Context ctx, SheetTable sheet, StoryData data)
        {
            foreach(var row in sheet.Rows)
            {
                string partId = row.Get("部品ID");
                string scene = row.Get("場面");
                string text = row.Get("本文");
                if(text.Length == 0) { ctx.Error(sheet, row, "本文が空です"); continue; }

                var ev = data.Events.Find(e => e.Id == partId);
                bool isOther = data.Fillers.Exists(f => f.Id == partId) || data.Links.Exists(l => l.Id == partId);
                if(ev == null && !isOther) { ctx.Error(sheet, row, $"部品ID「{partId}」が出来事・つなぎ・絡みのどれにもありません"); continue; }

                string[] allowed = ev == null
                    ? new[] { StoryTerms.SceneBody }
                    : ev.Kind == EventKind.Episode
                        ? new[] { StoryTerms.SceneIntro, StoryTerms.SceneSuccess, StoryTerms.SceneFailure, StoryTerms.SceneSurprise }
                        : new[] { StoryTerms.SceneIntro, StoryTerms.SceneSpring, StoryTerms.SceneSummer, StoryTerms.SceneAutumn,
                                  StoryTerms.SceneSuccess, StoryTerms.SceneFailure, StoryTerms.SceneSurprise };
                if(Array.IndexOf(allowed, scene) < 0)
                {
                    ctx.Error(sheet, row, $"「{partId}」の場面に「{scene}」は使えません（{string.Join("／", allowed)}）");
                    continue;
                }
                CheckTemplate(ctx, sheet, row, text);
                data.Pages.Add(new PageEntry { PartId = partId, Scene = scene, Text = text });
            }
        }

        // 必要な場面がそろっているか、選べる字があるか
        private static void CheckCompleteness(Context ctx, StoryData data)
        {
            foreach(var ev in data.Events)
            {
                string[] needed = ev.Kind == EventKind.Episode
                    ? new[] { StoryTerms.SceneIntro, StoryTerms.SceneSuccess, StoryTerms.SceneFailure, StoryTerms.SceneSurprise }
                    : new[] { StoryTerms.SceneIntro, StoryTerms.SceneSpring, StoryTerms.SceneSummer, StoryTerms.SceneAutumn,
                              StoryTerms.SceneSuccess, StoryTerms.SceneFailure, StoryTerms.SceneSurprise };
                foreach(string scene in needed)
                {
                    if(data.GetPages(ev.Id, scene).Count == 0)
                        ctx.Result.Errors.Add($"[{StoryTerms.SheetPage}] 出来事「{ev.Id}」の場面「{scene}」のページがありません");
                }
            }
            foreach(var f in data.Fillers)
            {
                if(data.GetPages(f.Id, StoryTerms.SceneBody).Count == 0)
                    ctx.Result.Errors.Add($"[{StoryTerms.SheetPage}] つなぎ「{f.Id}」のページがありません");
            }
            foreach(var l in data.Links)
            {
                if(data.GetPages(l.Id, StoryTerms.SceneBody).Count == 0)
                    ctx.Result.Errors.Add($"[{StoryTerms.SheetPage}] 絡み「{l.Id}」のページがありません");
            }
            foreach(Season season in Enum.GetValues(typeof(Season)))
            {
                if(!data.Fillers.Exists(f => f.Kind == FillerKind.SeasonStart && (f.Seasons.Count == 0 || f.Seasons.Contains(season)) && f.Ages.Count == 0))
                {
                    ctx.Result.Errors.Add($"[{StoryTerms.SheetFiller}] {StoryTerms.NameOf(season)}に、年代の指定がない「季節の始まり」が1つも無いと、物語を作れない年代が出ます");
                }
            }

            int playable = 0;
            foreach(var k in data.Kanji)
            {
                if(data.IsPlayable(k.Kanji))
                {
                    playable++;
                    if(!data.Titles.Exists(t => t.Theme == k.Themes[0]))
                        ctx.Warning($"[{StoryTerms.SheetTitle}] 「{k.Kanji}」のテーマ「{k.Themes[0]}」の呼び名がありません（「{k.Themes[0]}の人」になります）");
                }
                else ctx.Warning($"[{StoryTerms.SheetKanji}] 「{k.Kanji}」は出来事か大筋が無いので、選ぶ画面に出ません");
            }
            if(playable < 5) ctx.Result.Errors.Add($"選べる字が{playable}字しかありません（5字以上必要）");
        }

        //------------------------------------
        // 共通
        //------------------------------------
        private static HashSet<string> Values(StoryData data, string element)
        {
            var set = new HashSet<string>();
            foreach(var e in data.PersonElements) if(e.Element == element) set.Add(e.Value);
            return set;
        }

        private static List<string> Split(string text)
        {
            var list = new List<string>();
            if(string.IsNullOrEmpty(text)) return list;
            foreach(string part in text.Split('|', '｜'))
            {
                string v = part.Trim();
                if(v.Length > 0) list.Add(v);
            }
            return list;
        }

        private static void CheckValues(Context ctx, SheetTable sheet, SheetRow row, string column, List<string> values, HashSet<string> allowed)
        {
            foreach(string v in values)
            {
                if(!allowed.Contains(v)) ctx.Error(sheet, row, $"{column}「{v}」がありません");
            }
        }

        private static int ReadInt(Context ctx, SheetTable sheet, SheetRow row, string column, int defaultValue, int min, int max)
        {
            string text = row.Get(column);
            if(text.Length == 0) return defaultValue;
            // Excelの数値は "60" や "60.0" で来ることがある
            if(double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && Math.Abs(d - Math.Round(d)) < 1e-9)
            {
                int v = (int)Math.Round(d);
                if(v < min || v > max) ctx.Error(sheet, row, $"{column}「{text}」は{min}〜{max}にしてください");
                return v;
            }
            ctx.Error(sheet, row, $"{column}「{text}」は整数にしてください");
            return defaultValue;
        }

        private static void CheckTemplate(Context ctx, SheetTable sheet, SheetRow row, string text)
        {
            var errors = new List<string>();
            StoryTerms.GetKeys(text, errors);
            foreach(string e in errors) ctx.Error(sheet, row, e);
        }
    }
}
