//------------------------------------
// StoryGenerator.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;
using System.Globalization;

namespace StoryYear.Core
{
    // 乱数（テストで差し替えられるように）
    public interface IStoryRandom
    {
        int Range(int maxExclusive);   // 0 〜 maxExclusive-1
        double Value();                // 0.0 〜 1.0未満
    }

    public sealed class SeededStoryRandom : IStoryRandom
    {
        private readonly Random random;
        public SeededStoryRandom(int seed) { random = new Random(seed); }
        public SeededStoryRandom() { random = new Random(); }
        public int Range(int maxExclusive) => random.Next(maxExclusive);
        public double Value() => random.NextDouble();
    }

    // あなた（年代・暮らしは遊ぶ人が選び、性格・体力はゲームが決める）
    public sealed class StoryPerson
    {
        public string Age;          // 年代
        public string Living;       // 暮らし
        public string Personality;
        public string PersonalityAdjective;
        public string Stamina;

        public bool Has(string element, string value)
        {
            switch(element)
            {
                case StoryTerms.ElementAge: return Age == value;
                case StoryTerms.ElementLiving: return Living == value;
                case StoryTerms.ElementPersonality: return Personality == value;
                case StoryTerms.ElementStamina: return Stamina == value;
                default: return false;
            }
        }
    }

    // 1ページ
    public sealed class StoryPage
    {
        public string Text;
        public string RevealKanji; // このページの前に墨の演出を出す字（なければnull）
        public int Month;
        public string PartId;
    }

    // 季節の章
    public sealed class StoryChapter
    {
        public Season Season;
        public List<StoryPage> Pages = new List<StoryPage>();
    }

    // 思い出カードの1行
    public sealed class MemoryCard
    {
        public int Rank;          // 1〜5
        public string Kanji;
        public int Month;
        public string Text;
        public StoryResult Result;
        public string EventId;
    }

    // 漢字ごとに選ばれた出来事
    public sealed class StoryPlacement
    {
        public int Rank;
        public string Kanji;
        public EventEntry Event;
        public InterpretationEntry Interpretation;
        public Season Season;     // 大筋は冬（結末の季節）
        public int Month;
        public StoryResult Result;
        public int FinalSuccessRate;
    }

    // 生成された1年
    public sealed class GeneratedStory
    {
        public StoryPerson Person;
        public string Headline;   // 1年の見出し
        public string Title;      // 今年のあなた（称号）
        public List<StoryPlacement> Placements = new List<StoryPlacement>();
        public List<StoryChapter> Chapters = new List<StoryChapter>();
        public List<MemoryCard> Cards = new List<MemoryCard>();
    }

    //------------------------------------
    // 5つの漢字から、あなたの1年を作る
    //------------------------------------
    public sealed class StoryGenerator
    {
        public const int KanjiCount = 5;
        public const int MaxLinks = 2;

        // 解釈の選ばれやすさの倍率
        public const double AgeMatchFactor = 3.0;
        public const double AgeMismatchFactor = 0.05;
        public const double LivingMatchFactor = 2.0;
        public const double PersonalityMatchFactor = 2.0;
        // 出来事の季節が合うときの倍率
        public const double SeasonMatchFactor = 4.0;

        private readonly StoryData data;
        private readonly IStoryRandom random;

        public StoryGenerator(StoryData data, IStoryRandom random)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public GeneratedStory Generate(IReadOnlyList<string> rankedKanji, string age, string living)
        {
            Validate(rankedKanji);

            var story = new GeneratedStory();
            story.Person = CreatePerson(age, living);

            // 1位：大筋
            var arc = ChooseEvent(rankedKanji[0], EventKind.Arc, story.Person);
            arc.Rank = 1;
            arc.Season = Season.Winter;
            arc.Month = 12;
            story.Placements.Add(arc);

            // 2位〜5位：出来事を選んでから、季節に1つずつ置く
            var episodes = new List<StoryPlacement>();
            for(int i = 1; i < KanjiCount; i++)
            {
                var p = ChooseEvent(rankedKanji[i], EventKind.Episode, story.Person);
                p.Rank = i + 1;
                episodes.Add(p);
            }
            AssignSeasons(episodes);
            foreach(var p in episodes)
            {
                var months = StoryTerms.MonthsOf(p.Season);
                p.Month = months[random.Range(months.Length)];
            }
            story.Placements.AddRange(episodes);

            // 結果
            foreach(var p in story.Placements) DecideResult(p, story.Person);

            // 絡み
            var links = ChooseLinks(arc, episodes);

            // 章
            foreach(Season season in new[] { Season.Spring, Season.Summer, Season.Autumn, Season.Winter })
            {
                var episode = episodes.Find(e => e.Season == season);
                links.TryGetValue(episode, out var link);
                story.Chapters.Add(BuildChapter(season, story.Person, arc, episode, link));
            }

            // 思い出カード（順位の順）
            var ordered = new List<StoryPlacement>(story.Placements);
            ordered.Sort((a, b) => a.Rank.CompareTo(b.Rank));
            foreach(var p in ordered)
            {
                story.Cards.Add(new MemoryCard
                {
                    Rank = p.Rank,
                    Kanji = p.Kanji,
                    Month = p.Month,
                    Result = p.Result,
                    EventId = p.Event.Id,
                    Text = StoryTerms.Resolve(p.Event.GetCard(p.Result), Values(p.Kanji, p.Month)),
                });
            }

            // 見出しと称号（1位の字のテーマと結果、性格から）
            string theme = data.FindKanji(arc.Kanji).Themes[0];
            story.Headline = StoryTerms.Resolve(ChooseHeadline(theme, arc.Result), Values(arc.Kanji, arc.Month));
            story.Title = story.Person.PersonalityAdjective + ChooseTitleName(theme);
            return story;
        }

        private void Validate(IReadOnlyList<string> rankedKanji)
        {
            if(rankedKanji == null || rankedKanji.Count != KanjiCount)
                throw new ArgumentException($"漢字は{KanjiCount}つ必要です");
            var seen = new HashSet<string>();
            foreach(string k in rankedKanji)
            {
                if(!seen.Add(k)) throw new ArgumentException($"漢字「{k}」が重複しています");
                if(!data.IsPlayable(k)) throw new ArgumentException($"漢字「{k}」の物語がありません");
            }
        }

        //------------------------------------
        // あなた
        //------------------------------------
        public StoryPerson CreatePerson(string age, string living)
        {
            if(!data.GetValues(StoryTerms.ElementAge).Contains(age)) throw new ArgumentException($"年代「{age}」がありません");
            if(!data.GetValues(StoryTerms.ElementLiving).Contains(living)) throw new ArgumentException($"暮らし「{living}」がありません");

            var personality = PickElement(StoryTerms.ElementPersonality);
            return new StoryPerson
            {
                Age = age,
                Living = living,
                Personality = personality.Value,
                PersonalityAdjective = personality.Adjective,
                Stamina = PickElement(StoryTerms.ElementStamina).Value,
            };
        }

        private PersonElementEntry PickElement(string element)
        {
            var list = data.PersonElements.FindAll(e => e.Element == element);
            if(list.Count == 0) throw new InvalidOperationException($"「あなた」の要素「{element}」がありません");
            return PickWeighted(list, e => e.Weight);
        }

        //------------------------------------
        // 出来事の選択・季節・結果
        //------------------------------------
        private StoryPlacement ChooseEvent(string kanji, EventKind kind, StoryPerson person)
        {
            var events = data.GetEventsFor(kanji, kind);
            // 解釈ごとにまとめて、解釈を重みで選ぶ
            var interps = new List<InterpretationEntry>();
            foreach(var ev in events)
            {
                var interp = data.FindInterpretation(ev.InterpretationId);
                if(!interps.Contains(interp)) interps.Add(interp);
            }
            var chosenInterp = PickWeighted(interps, i => InterpretationWeight(i, person));
            var candidates = events.FindAll(e => e.InterpretationId == chosenInterp.Id);
            return new StoryPlacement
            {
                Kanji = kanji,
                Interpretation = chosenInterp,
                Event = candidates[random.Range(candidates.Count)],
            };
        }

        public static double InterpretationWeight(InterpretationEntry interp, StoryPerson person)
        {
            double w = Math.Max(0, interp.Weight);
            if(interp.Ages.Count > 0) w *= interp.Ages.Contains(person.Age) ? AgeMatchFactor : AgeMismatchFactor;
            if(interp.Livings.Count > 0 && interp.Livings.Contains(person.Living)) w *= LivingMatchFactor;
            if(interp.Personalities.Count > 0 && interp.Personalities.Contains(person.Personality)) w *= PersonalityMatchFactor;
            return w;
        }

        // 4つの出来事を4つの季節に1つずつ。季節の指定が合う並びほど選ばれやすい
        private void AssignSeasons(List<StoryPlacement> episodes)
        {
            var seasons = new[] { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };
            var perms = new List<int[]>();
            Permute(new[] { 0, 1, 2, 3 }, 0, perms);
            var weights = new List<(int[] perm, double weight)>();
            foreach(var perm in perms)
            {
                double w = 1.0;
                for(int i = 0; i < episodes.Count; i++)
                {
                    var wanted = episodes[i].Event.Seasons;
                    if(wanted.Count > 0 && wanted.Contains(seasons[perm[i]])) w *= SeasonMatchFactor;
                }
                weights.Add((perm, w));
            }
            var chosen = PickWeighted(weights, x => x.weight).perm;
            for(int i = 0; i < episodes.Count; i++) episodes[i].Season = seasons[chosen[i]];
        }

        private static void Permute(int[] items, int start, List<int[]> output)
        {
            if(start == items.Length) { output.Add((int[])items.Clone()); return; }
            for(int i = start; i < items.Length; i++)
            {
                (items[start], items[i]) = (items[i], items[start]);
                Permute(items, start + 1, output);
                (items[start], items[i]) = (items[i], items[start]);
            }
        }

        public static int SuccessRateFor(EventEntry ev, StoryPerson person)
        {
            int rate = ev.SuccessRate;
            foreach(var m in ev.Modifiers)
            {
                if(person.Has(m.Element, m.Value)) rate += m.Delta;
            }
            return Math.Max(0, Math.Min(100, rate));
        }

        private void DecideResult(StoryPlacement p, StoryPerson person)
        {
            p.FinalSuccessRate = SuccessRateFor(p.Event, person);
            if(random.Range(100) < p.FinalSuccessRate) p.Result = StoryResult.Success;
            else p.Result = random.Range(100) < p.Event.SurpriseRate ? StoryResult.Surprise : StoryResult.Failure;
        }

        // 絡み：テーマの組み合わせが合えば、あとの方の出来事の前に差し込む
        private Dictionary<StoryPlacement, LinkEntry> ChooseLinks(StoryPlacement arc, List<StoryPlacement> episodes)
        {
            var result = new Dictionary<StoryPlacement, LinkEntry>();
            if(data.Links.Count == 0) return result;

            var all = new List<StoryPlacement> { arc };
            all.AddRange(episodes);
            var pairs = new List<(StoryPlacement target, LinkEntry link)>();
            for(int i = 0; i < all.Count; i++)
            {
                for(int j = i + 1; j < all.Count; j++)
                {
                    var a = all[i];
                    var b = all[j];
                    // 差し込む先：大筋が相手なら出来事の方、出来事同士なら季節があとの方
                    var target = a == arc ? b : (a.Season > b.Season ? a : b);
                    var themesA = data.FindKanji(a.Kanji).Themes;
                    var themesB = data.FindKanji(b.Kanji).Themes;
                    foreach(var link in data.Links)
                    {
                        bool match = (themesA.Contains(link.ThemeA) && themesB.Contains(link.ThemeB)) ||
                                     (themesA.Contains(link.ThemeB) && themesB.Contains(link.ThemeA));
                        if(match) pairs.Add((target, link));
                    }
                }
            }
            Shuffle(pairs);
            var usedLinks = new HashSet<string>();
            foreach(var (target, link) in pairs)
            {
                if(result.Count >= MaxLinks) break;
                if(result.ContainsKey(target) || usedLinks.Contains(link.Id)) continue;
                result[target] = link;
                usedLinks.Add(link.Id);
            }
            return result;
        }

        //------------------------------------
        // 見出しと称号
        //------------------------------------
        private string ChooseHeadline(string theme, StoryResult result)
        {
            var list = data.Headlines.FindAll(h => h.Theme == theme && h.Result == result);
            if(list.Count == 0) list = data.Headlines.FindAll(h => h.Result == result);
            if(list.Count == 0) list = data.Headlines;
            if(list.Count == 0) return "";
            return PickWeighted(list, h => h.Weight).Text;
        }

        private string ChooseTitleName(string theme)
        {
            var list = data.Titles.FindAll(t => t.Theme == theme);
            if(list.Count == 0) return theme + "の人";
            return list[random.Range(list.Count)].Name;
        }

        //------------------------------------
        // 章の組み立て（季節ごとに3〜4ページ）
        // 春：大筋の導入（1月）→ 季節のひとこと → 出来事 → 大筋の春
        // 夏・秋：季節のひとこと → 出来事 → 大筋の続き
        // 冬：季節のひとこと → 出来事 → 大筋の結末（12月）
        //------------------------------------
        private StoryChapter BuildChapter(Season season, StoryPerson person, StoryPlacement arc, StoryPlacement episode, LinkEntry link)
        {
            var chapter = new StoryChapter { Season = season };
            var months = StoryTerms.MonthsOf(season);

            if(season == Season.Spring)
            {
                AddPages(chapter, arc.Event.Id, StoryTerms.SceneIntro, arc.Kanji, 1, arc.Kanji);
            }

            AddSeasonStart(chapter, season, person, arc.Kanji, months[0]);

            if(link != null)
            {
                AddPages(chapter, link.Id, StoryTerms.SceneBody, episode.Kanji, episode.Month, null);
            }
            AddPages(chapter, episode.Event.Id, StoryTerms.SceneIntro, episode.Kanji, episode.Month, episode.Kanji);
            AddPages(chapter, episode.Event.Id, StoryTerms.SceneOf(episode.Result), episode.Kanji, episode.Month, null);

            if(season == Season.Winter)
            {
                AddPages(chapter, arc.Event.Id, StoryTerms.SceneOf(arc.Result), arc.Kanji, 12, null);
            }
            else
            {
                AddPages(chapter, arc.Event.Id, StoryTerms.SceneOf(season), arc.Kanji, months[random.Range(months.Length)], null);
            }
            return chapter;
        }

        private void AddPages(StoryChapter chapter, string partId, string scene, string kanji, int month, string revealKanji)
        {
            var values = Values(kanji, month);
            var texts = data.GetPages(partId, scene);
            for(int i = 0; i < texts.Count; i++)
            {
                chapter.Pages.Add(new StoryPage
                {
                    Text = StoryTerms.Resolve(texts[i], values),
                    RevealKanji = i == 0 ? revealKanji : null,
                    Month = month,
                    PartId = partId,
                });
            }
        }

        // 季節のひとこと。年代が合うものを優先する
        private void AddSeasonStart(StoryChapter chapter, Season season, StoryPerson person, string kanji, int month)
        {
            var candidates = data.Fillers.FindAll(f => f.Kind == FillerKind.SeasonStart
                && (f.Seasons.Count == 0 || f.Seasons.Contains(season))
                && (f.Ages.Count == 0 || f.Ages.Contains(person.Age)));
            if(candidates.Count == 0) return;
            var filler = PickWeighted(candidates, f => f.Ages.Count > 0 ? f.Weight * 2.0 : f.Weight);
            AddPages(chapter, filler.Id, StoryTerms.SceneBody, kanji, month, null);
        }

        private static Dictionary<string, string> Values(string kanji, int month)
        {
            return new Dictionary<string, string>
            {
                [StoryTerms.KeyKanji] = kanji,
                [StoryTerms.KeyMonth] = month.ToString(CultureInfo.InvariantCulture) + "月",
            };
        }

        //------------------------------------
        // 乱数の共通処理
        //------------------------------------
        private T PickWeighted<T>(IList<T> items, Func<T, double> weightOf)
        {
            if(items.Count == 0) throw new InvalidOperationException("選ぶ候補がありません");
            double total = 0;
            foreach(var item in items) total += Math.Max(0, weightOf(item));
            if(total <= 0) return items[random.Range(items.Count)];
            double r = random.Value() * total;
            foreach(var item in items)
            {
                r -= Math.Max(0, weightOf(item));
                if(r < 0) return item;
            }
            return items[items.Count - 1];
        }

        private void Shuffle<T>(IList<T> list)
        {
            for(int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Range(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
