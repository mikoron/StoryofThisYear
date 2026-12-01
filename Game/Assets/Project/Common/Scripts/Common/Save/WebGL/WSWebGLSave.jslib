mergeInto(LibraryManager.library, {
    $WSSaveSync: {
        busy: false,
        queue: [],
        run: function () {
            if (WSSaveSync.busy || WSSaveSync.queue.length === 0) return;

            WSSaveSync.busy = true;
            var request = WSSaveSync.queue.shift();
            var finish = function (error) {
                WSSaveSync.busy = false;
                if (error) console.error("WordSweeper: IndexedDB save failed", error);
                try {
                    var callback = request.callback;
                    {{{ makeDynCall('vii', 'callback') }}}(request.id, error ? 0 : 1);
                } finally {
                    WSSaveSync.run();
                }
            };
            try {
                FS.syncfs(false, finish);
            } catch (error) {
                finish(error);
            }
        }
    },
    WS_SaveSync__deps: ['$WSSaveSync', '$FS'],
    WS_SaveSync: function (requestId, callback) {
        WSSaveSync.queue.push({ id: requestId, callback: callback });
        WSSaveSync.run();
    }
});
