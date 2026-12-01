//------------------------------------
// StoryTextPresentation.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Threading;
using System.Threading.Tasks;
using CustomEventScript;

namespace StoryYear.Game
{
    //------------------------------------
    // Runner の本文を EventTextWindow に出す
    //------------------------------------
    public sealed class StoryTextPresentation : IEventPresentation
    {
        private readonly EventTextWindow window;

        public StoryTextPresentation(EventTextWindow window)
        {
            this.window = window;
        }

        // クリックで読み終わるまで待つ
        public Task ShowTextAsync(EventCommand command, CancellationToken cancellationToken)
        {
            return window.ShowAsync(command.Text, "", cancellationToken);
        }

        public void Hide()
        {
            if(window != null) window.Hide();
        }
    }
}
