//------------------------------------
// StoryData.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;

namespace StoryYear.Core
{
    // 季節
    public enum Season
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3,
    }

    // 出来事の種類
    public enum EventKind
    {
        Episode = 0, // 2位〜5位用の出来事
        Arc = 1,     // 1位用の大筋
    }

    // つなぎの種類
    public enum FillerKind
    {
        SeasonStart = 0, // 季節の始まり
        Daily = 1,       // 日常
        SeasonEnd = 2,   // 季節の終わり
    }

    // 出来事の結果
    public enum StoryResult
    {
        Success = 0,
        Failure = 1,
        Surprise = 2,
    }

    // ① 漢字
    [Serializable]
    public sealed class KanjiEntry
    {
        public string Kanji;
        public List<string> Themes = new List<string>();
        public int Order;
    }

    // ③ テーマ
    [Serializable]
    public sealed class ThemeEntry
    {
        public string Name;
        public List<string> NearThemes = new List<string>();
        public bool Generic;
    }

    // ④ 解釈
    [Serializable]
    public sealed class InterpretationEntry
    {
        public string Id;
        public string Kanji; // 空ならテーマの汎用
        public string Theme;
        public string Title;
        public List<string> Ages = new List<string>();      // 年代
        public List<string> Livings = new List<string>();   // 暮らし
        public List<string> Personalities = new List<string>();
        public int Weight = 10;
    }

    // 成功率の補正
    [Serializable]
    public sealed class RateModifier
    {
        public string Element;
        public string Value;
        public int Delta;
    }

    // ⑤ 出来事
    [Serializable]
    public sealed class EventEntry
    {
        public string Id;
        public EventKind Kind;
        public string InterpretationId;
        public List<Season> Seasons = new List<Season>();
        public int SuccessRate;
        public List<RateModifier> Modifiers = new List<RateModifier>();
        public int SurpriseRate = 30;
        public string CardSuccess;
        public string CardFailure;
        public string CardSurprise;

        public string GetCard(StoryResult result)
        {
            switch(result)
            {
                case StoryResult.Success: return CardSuccess;
                case StoryResult.Failure: return CardFailure;
                default: return CardSurprise;
            }
        }
    }

    // ⑥ 本文（1行＝1ページ）
    [Serializable]
    public sealed class PageEntry
    {
        public string PartId;
        public string Scene;
        public string Text;
    }

    // ⑦ つなぎ
    [Serializable]
    public sealed class FillerEntry
    {
        public string Id;
        public FillerKind Kind;
        public List<Season> Seasons = new List<Season>();
        public List<string> Ages = new List<string>();      // 年代
        public int Weight = 10;
    }

    // ⑧ 絡み
    [Serializable]
    public sealed class LinkEntry
    {
        public string Id;
        public string ThemeA;
        public string ThemeB;
    }

    // ⑨ あなた
    [Serializable]
    public sealed class PersonElementEntry
    {
        public string Element;
        public string Value;
        public string Adjective; // 性格の行だけ。称号に使う形（頑固な）
        public int Weight = 10;
    }

    // ⑩ 見出し
    [Serializable]
    public sealed class HeadlineEntry
    {
        public string Theme;
        public StoryResult Result;
        public string Text;
        public int Weight = 10;
    }

    // ⑪ 称号
    [Serializable]
    public sealed class TitleEntry
    {
        public string Theme;
        public string Name; // 称号の後ろ半分（挑戦者）
    }

    //------------------------------------
    // 物語データ全体
    //------------------------------------
    [Serializable]
    public sealed class StoryData
    {
        public List<KanjiEntry> Kanji = new List<KanjiEntry>();
        public List<ThemeEntry> Themes = new List<ThemeEntry>();
        public List<InterpretationEntry> Interpretations = new List<InterpretationEntry>();
        public List<EventEntry> Events = new List<EventEntry>();
        public List<PageEntry> Pages = new List<PageEntry>();
        public List<FillerEntry> Fillers = new List<FillerEntry>();
        public List<LinkEntry> Links = new List<LinkEntry>();
        public List<PersonElementEntry> PersonElements = new List<PersonElementEntry>();
        public List<HeadlineEntry> Headlines = new List<HeadlineEntry>();
        public List<TitleEntry> Titles = new List<TitleEntry>();

        // 要素の値の一覧（表の順）。年代・暮らしの選ぶ画面に使う
        public List<string> GetValues(string element)
        {
            var list = new List<string>();
            foreach(var e in PersonElements) if(e.Element == element) list.Add(e.Value);
            return list;
        }

        // 部品IDと場面からページを取り出す（表の順）
        public List<string> GetPages(string partId, string scene)
        {
            var result = new List<string>();
            foreach(var page in Pages)
            {
                if(page.PartId == partId && page.Scene == scene)
                {
                    result.Add(page.Text);
                }
            }
            return result;
        }

        public KanjiEntry FindKanji(string kanji)
        {
            return Kanji.Find(k => k.Kanji == kanji);
        }

        public InterpretationEntry FindInterpretation(string id)
        {
            return Interpretations.Find(i => i.Id == id);
        }

        // その字に使える出来事（字の専用がなければテーマの汎用）
        public List<EventEntry> GetEventsFor(string kanji, EventKind kind)
        {
            var entry = FindKanji(kanji);
            var own = new List<EventEntry>();
            var generic = new List<EventEntry>();
            foreach(var ev in Events)
            {
                if(ev.Kind != kind) continue;
                var interp = FindInterpretation(ev.InterpretationId);
                if(interp == null) continue;
                if(interp.Kanji == kanji)
                {
                    own.Add(ev);
                }
                else if(string.IsNullOrEmpty(interp.Kanji) && entry != null && entry.Themes.Contains(interp.Theme))
                {
                    generic.Add(ev);
                }
            }
            return own.Count > 0 ? own : generic;
        }

        // 1位にも2位〜5位にも使える字か
        public bool IsPlayable(string kanji)
        {
            return GetEventsFor(kanji, EventKind.Episode).Count > 0 && GetEventsFor(kanji, EventKind.Arc).Count > 0;
        }

        // 選ぶ画面に出す字（並び順→表の順）
        public List<KanjiEntry> GetPlayableKanji()
        {
            var list = Kanji.FindAll(k => IsPlayable(k.Kanji));
            var indexed = new List<(KanjiEntry entry, int index)>();
            for(int i = 0; i < list.Count; i++) indexed.Add((list[i], i));
            indexed.Sort((a, b) =>
            {
                int oa = a.entry.Order > 0 ? a.entry.Order : int.MaxValue;
                int ob = b.entry.Order > 0 ? b.entry.Order : int.MaxValue;
                return oa != ob ? oa.CompareTo(ob) : a.index.CompareTo(b.index);
            });
            return indexed.ConvertAll(x => x.entry);
        }
    }
}
