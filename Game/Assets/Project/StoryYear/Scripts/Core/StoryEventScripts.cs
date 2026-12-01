//------------------------------------
// StoryEventScripts.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CustomEventScript;

namespace StoryYear.Core
{
    // 独自コマンドの演出をする側（ゲーム画面）
    public interface IStoryStage
    {
        Task ChangeSeasonAsync(Season season, string monthRange, CancellationToken token);
        Task RevealKanjiAsync(string kanji, CancellationToken token);
    }

    //------------------------------------
    // 組み立てた章を、イベントのプラグイン（com.custom.eventscript）のスクリプトにする
    //------------------------------------
    public static class StoryEventScripts
    {
        // 独自コマンド（1000以上はゲーム用）
        public const int CommandRevealKanji = 1000; // 引数1：墨で出す字
        public const int CommandSeason = 1001;      // 引数1：季節（春夏秋冬） 引数2：月の範囲

        private const int CommandStart = 1;
        private const int CommandSystemText = 3;
        private const int CommandEnd = 9;

        // 取り込み時も実行時も同じ登録を使う。stage が null なら検証だけに使える
        public static EventCommandRegistry CreateCommands(IStoryStage stage)
        {
            var commands = EventCommandRegistry.CreateDefault();
            commands.Register(CommandSeason, new SeasonHandler(stage));
            commands.Register(CommandRevealKanji, new RevealKanjiHandler(stage));
            return commands;
        }

        // 章 → CSV（行ID,コマンド,引数1,引数2,引数3,引数4,本文）
        public static string ToCsv(StoryChapter chapter)
        {
            var csv = new StringBuilder();
            csv.Append("行ID,コマンド,引数1,引数2,引数3,引数4,本文\n");
            int row = 0;
            void Row(int command, string arg1 = "", string arg2 = "", string text = "")
            {
                row++;
                csv.Append(row).Append(',').Append(command).Append(',')
                   .Append(Quote(arg1)).Append(',').Append(Quote(arg2)).Append(",,,")
                   .Append(Quote(text)).Append('\n');
            }

            Row(CommandStart);
            Row(CommandSeason, StoryTerms.NameOf(chapter.Season), StoryTerms.MonthRangeOf(chapter.Season));
            foreach(var page in chapter.Pages)
            {
                if(page.RevealKanji != null) Row(CommandRevealKanji, page.RevealKanji);
                Row(CommandSystemText, text: page.Text);
            }
            Row(CommandEnd);
            return csv.ToString();
        }

        public static EventScript ToScript(StoryChapter chapter, EventCommandRegistry commands)
        {
            return EventScriptReader.Read(ToCsv(chapter), commands);
        }

        private static string Quote(string value)
        {
            if(string.IsNullOrEmpty(value)) return "";
            if(value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        //------------------------------------
        // 独自コマンド
        //------------------------------------
        private static void RequireNoText(EventCommand command)
        {
            if(command.Text != "") throw new FormatException($"行{command.Id}：本文は空にしてください");
        }

        private static void RequireEmptyArgs(EventCommand command, int from)
        {
            for(int i = from; i < command.Arguments.Count; i++)
            {
                if(command.Arguments[i] != "") throw new FormatException($"行{command.Id}：引数{i + 1}は空にしてください");
            }
        }

        private sealed class SeasonHandler : IEventCommandHandler
        {
            private readonly IStoryStage stage;
            public SeasonHandler(IStoryStage stage) { this.stage = stage; }

            public void Validate(EventCommand command, EventScript script)
            {
                if(!StoryTerms.TryParseSeason(command.Arguments[0], out _))
                    throw new FormatException($"行{command.Id}：季節「{command.Arguments[0]}」は 春／夏／秋／冬 で書いてください");
                RequireEmptyArgs(command, 2);
                RequireNoText(command);
            }

            public async Task<EventCommandResult> ExecuteAsync(EventCommand command, EventExecutionContext context, CancellationToken token)
            {
                StoryTerms.TryParseSeason(command.Arguments[0], out var season);
                context.Presentation.Hide();
                if(stage != null) await stage.ChangeSeasonAsync(season, command.Arguments[1], token);
                return EventCommandResult.Next;
            }
        }

        private sealed class RevealKanjiHandler : IEventCommandHandler
        {
            private readonly IStoryStage stage;
            public RevealKanjiHandler(IStoryStage stage) { this.stage = stage; }

            public void Validate(EventCommand command, EventScript script)
            {
                if(string.IsNullOrEmpty(command.Arguments[0])) throw new FormatException($"行{command.Id}：字がありません");
                RequireEmptyArgs(command, 1);
                RequireNoText(command);
            }

            public async Task<EventCommandResult> ExecuteAsync(EventCommand command, EventExecutionContext context, CancellationToken token)
            {
                context.Presentation.Hide();
                if(stage != null) await stage.RevealKanjiAsync(command.Arguments[0], token);
                return EventCommandResult.Next;
            }
        }
    }
}
