using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ボードの操作
public enum WSBoardAction
{
    Open, // 開く
    FlagPlaced, // 旗配置
    FlagRemoved, // 旗削除
    FlagLimitReached // 旗の設置上限
}

/// <summary>
/// 盤面ルールとタイル配置・再利用を管理
/// </summary>
public sealed class WSTileGrid : MonoBehaviour
{
    [SerializeField] private WSTile tilePrefab;
    [SerializeField] private Vector2 boardSize = new Vector2(7, 7);
    [SerializeField, Range(0, 0.3f)] private float gapRatio = 0.03f;
    [SerializeField] private Vector2 center = new Vector2(0, 1);
    [SerializeField] private WSGameController gameController;

    [Header("波状の開放演出")]
    private float revealStepInterval = 0.05f;
    private float tileRevealDuration = 0.12f;
    private float maximumRevealDuration = 1.0f;
    private float revealSoundInterval = 0.08f;

    [Header("問の開始演出")]
    private float entranceStepInterval = 0.02f;
    private float tileEntranceDuration = 0.22f;
    private float maximumEntranceDuration = 0.9f;

    [Header("選択マスの破片演出")]
    [SerializeField] private ParticleSystem breakParticles;
    [SerializeField, Min(1)] private int fragmentCount = 6;

    [Header("正解時の全開放")]
    [Min(0.01f)] private float answerRevealDuration = 0.35f;

    private Coroutine answerRevealRoutine;
    private Coroutine entranceRoutine;
    private Coroutine revealRoutine;
    private IReadOnlyList<WSMineBoard.RevealStep> revealSteps;
    public bool CanInteract => isActiveAndEnabled && gameController != null && gameController.CanInteractWithBoard;

    private readonly List<WSTile> tiles = new List<WSTile>();
    private WSMineBoard board;
    private WSPlaySettings.Level selectedBoardLevel;
    private readonly System.Random boardSizeRandom = new System.Random();
    [SerializeField] private WSLetterDirection directionPrefab;
    private WSLetterDirection letterDirection;
    private WSTile firstOpenedTile;
    private Bounds letterBounds;
    private bool hasLetterBounds;

    public void SetLetterBounds(Bounds worldBounds)
    {
        letterBounds = worldBounds;
        hasLetterBounds = true;
    }

    private void LateUpdate()
    {
        if(letterDirection == null || !letterDirection.gameObject.activeSelf) return;

        // ポップアップが開いたフレームの描画前に矢印を隠し、閉じたら復帰する。
        letterDirection.SetVisible(gameController != null && !gameController.IsInputBlocked);
    }

    private void HideLetterDirection()
    {
        if(letterDirection != null)
        {
            letterDirection.Hide();
        }
    }

    private void ShowLetterDirection()
    {
        if(firstOpenedTile == null || !hasLetterBounds) return;
        if(gameController == null || gameController.Session.State != WSGameState.Playing || gameController.IsResultAnimating) return;

        if(letterDirection == null)
        {
            if(directionPrefab == null) return;

            letterDirection = Instantiate(directionPrefab, transform);
        }

        letterDirection.Show(firstOpenedTile, letterBounds);
        letterDirection.SetVisible(!gameController.IsInputBlocked);
    }

    private WSPlaySettings Settings
    {
        get
        {
            if(gameController != null)
            {
                return gameController.PlaySettings;
            }
            else
            {
                return null;
            }
        }
    }

    private WSPlaySettings.Level Level
    {
        get
        {
            return selectedBoardLevel;
        }
    }

    private int ConfiguredColumns
    {
        get
        {
            if(Level != null)
            {
                return Level.Columns;
            }
            else
            {
                return 10;
            }
        }
    }

    private int ConfiguredRows
    {
        get
        {
            if(Level != null)
            {
                return Level.Rows;
            }
            else
            {
                return 10;
            }
        }
    }

    private int ConfiguredMineCount
    {
        get
        {
            if(Settings != null)
            {
                return Settings.GetMineCount(selectedBoardLevel, gameController.QuestionLevel, gameController.Session.CompletedQuestions + 1);
            }
            else
            {
                return 10;
            }
        }
    }

    public Bounds WorldBounds
    {
        get
        {
            Vector3 c = transform.TransformPoint(new Vector3(center.x, center.y, 0));
            return new Bounds(c, new Vector3(boardSize.x * Mathf.Abs(transform.lossyScale.x), boardSize.y * Mathf.Abs(transform.lossyScale.y), 0));
        }
    }

    public int FlagCount
    {
        get
        {
            if(board == null)
            {
                return 0;
            }
            else
            {
                return board.FlagCount;
            }
        }
    }
    public int MineCount
    {
        get
        {
            if(board == null)
            {
                return Mathf.Clamp(ConfiguredMineCount, 0, WSMineBoard.MaximumMineCount(ConfiguredColumns, ConfiguredRows));
            }
            else
            {
                return board.MineCount;
            }
        }
    }

    public event System.Action<int, int> FlagCountChanged;
    public event System.Action<WSBoardAction> ActionPerformed;
    private void OnEnable()
    {
        if(gameController != null)
        {
            gameController.QuestionStarted += OnQuestionStarted;
            gameController.GameFinished += OnGameFinished;
        }

        ActionPerformed += HandleBoardAction;
    }

    private void OnDisable()
    {
        if(gameController != null)
        {
            gameController.QuestionStarted -= OnQuestionStarted;
            gameController.GameFinished -= OnGameFinished;
        }

        CancelReveal();
        HideLetterDirection();
        ActionPerformed -= HandleBoardAction;
    }

    private void Start()
    {
        if(board == null)
        {
            Generate();
        }
    }

    // 盤面の生成をゲーム開始時に行う
    private void OnQuestionStarted(WSGameSession session) => Generate();
    private void OnGameFinished(WSGameSession session) => CancelReveal();
    // 生成
    public void Generate()
    {
        HideLetterDirection();
        firstOpenedTile = null;
        hasLetterBounds = false;
        CancelReveal();
        if(tilePrefab == null || !tilePrefab.HasValidSprite)
        {
            Debug.LogError("有効なWSTile Prefabを設定してください。", this);
            return;
        }

        if(gameController != null && gameController.IsTutorial)
        {
            board = gameController.Tutorial.CreateBoard();
        }
        else
        {
            selectedBoardLevel = null;
            if(Settings != null)
            {
                selectedBoardLevel = Settings.SelectBoardLevel(gameController.GetPlayOptions().Scope, gameController.GetQuestionData(), boardSizeRandom);
            }

            int actualMineCount = Mathf.Clamp(ConfiguredMineCount, 0, WSMineBoard.MaximumMineCount(ConfiguredColumns, ConfiguredRows));
            board = new WSMineBoard(ConfiguredColumns, ConfiguredRows, actualMineCount);
        }

        int width = board.Width, height = board.Height;
        int count = width * height;
        float cell = Mathf.Min(Mathf.Max(0.01f, boardSize.x) / width, Mathf.Max(0.01f, boardSize.y) / height);
        // 不足分だけ生成し、既存のタイルは再利用する。
        while(tiles.Count < count)
        {
            tiles.Add(Instantiate(tilePrefab, transform));
        }

        for(int i = 0; i < count; i++)
        {
            WSTile tile;
            if(i < tiles.Count)
            {
                tile = tiles[i];
            }
            else
            {
                tile = Instantiate(tilePrefab, transform);
                tiles.Add(tile);
            }

            tile.SetActive(true);
            // 座標・サイズ・表示内容を設定
            int x = i % width, y = i / width;
            // 盤面の左上を原点として、タイルの中心位置を計算
            tile.Place(new Vector2Int(x, y), new Vector2(center.x + (x - (width - 1) * 0.5f) * cell, center.y + ((height - 1) * 0.5f - y) * cell), cell * (1 - gapRatio));
            tile.Show(board[x, y]);
        }

        // 盤面を小さくした場合の余剰タイル
        for(int i = count; i < tiles.Count; i++)
        {
            tiles[i].SetActive(false);
        }

        FlagCountChanged?.Invoke(FlagCount, MineCount);
        if(isActiveAndEnabled && gameController != null && (gameController.Session.State == WSGameState.Playing || gameController.Session.State == WSGameState.QuestionResult))
        {
            gameController.SetBoardEntering(true);
            for(int i = 0; i < count; i++)
            {
                tiles[i].ShowEntering(0);
            }

            entranceRoutine = StartCoroutine(EnterBoard());
        }
    }

    // 説明用の安全なマスだけを、SE・連鎖・破片演出なしで即時開放する。
    public void OpenTutorialPracticeCells(IEnumerable<Vector2Int> coordinates)
    {
        if(board == null || gameController == null || !gameController.IsTutorial || coordinates == null) return;

        foreach(Vector2Int point in coordinates)
        {
            if(point.x < 0 || point.x >= board.Width || point.y < 0 || point.y >= board.Height) continue;

            WSMineBoard.Cell cell = board[point.x, point.y];
            if(cell.Mine || cell.Flag || cell.Open) continue;

            // 通常のRevealは使わず、指定したマスだけを開く。
            cell.Open = true;
            tiles[point.y * board.Width + point.x].Show(cell);
        }
    }

    public void OpenTutorialCellsAround(Vector2Int numberCell)
    {
        var safe = new List<Vector2Int>();
        for(int dy = -1; dy <= 1; dy++)
        {
            for(int dx = -1; dx <= 1; dx++)
            {
                safe.Add(numberCell + new Vector2Int(dx, dy));
            }
        }

        OpenTutorialPracticeCells(safe);
    }

    private IEnumerator EnterBoard()
    {
        // 次問は結果の帯が退場してから開始する。
        while(gameController.IsResultAnimating)
        {
            yield return null;
        }

        int maxDepth = board.Width + board.Height - 2;
        float maximum = Mathf.Max(0.01f, maximumEntranceDuration);
        float duration = Mathf.Min(maximum, Mathf.Max(0.01f, tileEntranceDuration));
        float interval = maxDepth == 0 ? 0 : Mathf.Min(Mathf.Max(0, entranceStepInterval), (maximum - duration) / maxDepth);
        float elapsed = 0;
        int lastSoundDepth = -1;
        float lastSoundTime = -Mathf.Max(0.01f, revealSoundInterval);
        while(true)
        {
            int startedDepth = lastSoundDepth;
            for(int y = 0; y < board.Height; y++)
            {
                for(int x = 0; x < board.Width; x++)
                {
                    int depth = x + y;
                    float progress = (elapsed - depth * interval) / duration;
                    if(progress < 0)
                    {
                        continue;
                    }

                    startedDepth = Mathf.Max(startedDepth, depth);
                    tiles[y * board.Width + x].ShowEntering(progress);
                }
            }

            if(startedDepth > lastSoundDepth && elapsed - lastSoundTime >= Mathf.Max(0.01f, revealSoundInterval))
            {
                Play(AudioID.SE_WS_OPEN);
                lastSoundTime = elapsed;
            }

            lastSoundDepth = startedDepth;
            if(elapsed >= maxDepth * interval + duration)
            {
                break;
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        entranceRoutine = null;
        FinishEntrance();
    }

    private void FinishEntrance()
    {
        if(board != null)
        {
            for(int y = 0; y < board.Height; y++)
            {
                for(int x = 0; x < board.Width; x++)
                {
                    tiles[y * board.Width + x].Show(board[x, y]);
                }
            }
        }

        if(gameController != null)
        {
            gameController.SetBoardEntering(false);
        }
    }

    // ユーザーの操作に応じて盤面を更新。
    public void Act(int x, int y, bool flag)
    {
        if(board == null || !CanInteract) return;

        if(gameController.IsTutorial && !gameController.Tutorial.AllowsBoardAction(x, y, flag)) return;

        var cell = board[x, y];
        if(flag)
        {
            if(!cell.Open && !cell.Flag && board.FlagCount >= board.MineCount)
            {
                ActionPerformed?.Invoke(WSBoardAction.FlagLimitReached);
                return;
            }

            int previousFlagCount = board.FlagCount;
            board.ToggleFlag(x, y);
            if(previousFlagCount != board.FlagCount)
            {
                tiles[y * board.Width + x].Show(cell);
                FlagCountChanged?.Invoke(FlagCount, MineCount);
                ActionPerformed?.Invoke(board.FlagCount > previousFlagCount ? WSBoardAction.FlagPlaced : WSBoardAction.FlagRemoved);
            }

            return;
        }

        if(cell.Open || cell.Flag) return;

        gameController.BeginTiming();
        var opened = board.Reveal(x, y);
        if(board.HitMine)
        {
            tiles[y * board.Width + x].Show(cell);
            gameController.OnMineHit();
            return;
        }

        if(opened.Count == 0) return;

        if(firstOpenedTile == null)
        {
            firstOpenedTile = tiles[y * board.Width + x];
        }

        PlayFragments(tiles[y * board.Width + x]);
        revealSteps = opened;
        gameController.SetBoardAnimating(true);
        // 最初の開放音を鳴らし、連鎖中は波の進行に合わせて追加する。
        ActionPerformed?.Invoke(WSBoardAction.Open);
        revealRoutine = StartCoroutine(RevealWave());
    }

    private IEnumerator RevealWave()
    {
        // 段数が多いときは間隔を詰め、演出全体の上限を守る。
        int maxDepth = revealSteps[revealSteps.Count - 1].Depth;
        float maximum = Mathf.Max(0.01f, maximumRevealDuration);
        float duration = Mathf.Min(maximum, Mathf.Max(0.01f, tileRevealDuration));
        float interval = maxDepth == 0 ? 0 : Mathf.Min(Mathf.Max(0, revealStepInterval), (maximum - duration) / maxDepth);
        float elapsed = 0;
        int completed = 0;
        int lastSoundDepth = 0;
        float lastSoundTime = 0;
        while(completed < revealSteps.Count && gameController != null && gameController.Session.State == WSGameState.Playing)
        {
            int startedDepth = lastSoundDepth;
            // BFSで段数順に並んでいるため、まだ開始しない段以降は調べない。
            for(int i = completed; i < revealSteps.Count; i++)
            {
                var step = revealSteps[i];
                float progress = (elapsed - step.Depth * interval) / duration;
                if(progress < 0)
                {
                    break;
                }

                startedDepth = Mathf.Max(startedDepth, step.Depth);
                var tile = tiles[step.Y * board.Width + step.X];
                tile.ShowOpening(board[step.X, step.Y], progress);
                if(progress >= 1)
                {
                    completed++;
                }
            }

            // タイル単位では鳴らさず、新しい段が開き始めたときだけ鳴らす。
            // 大きな連鎖や低フレームレートでも音が一度に重ならないよう間隔を空ける。
            if(startedDepth > lastSoundDepth && elapsed - lastSoundTime >= Mathf.Max(0.01f, revealSoundInterval))
            {
                Play(AudioID.SE_WS_OPEN);
                lastSoundTime = elapsed;
            }

            lastSoundDepth = startedDepth;
            if(completed == revealSteps.Count)
            {
                break;
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        revealRoutine = null;
        FinishReveal();
    }

    /// <summary>正解は中央から円状に消し、失敗はその場で全マスを消す。</summary>
    public void RevealAnswer(bool animated, System.Action complete = null)
    {
        CancelReveal();
        HideLetterDirection();
        if(board == null || !isActiveAndEnabled)
        {
            complete?.Invoke();
            return;
        }

        int count = board.Width * board.Height;
        for(int i = 0; i < count; i++)
        {
            tiles[i].PrepareAnswerReveal();
            if(!animated)
            {
                tiles[i].ShowAnswerReveal(1);
            }
        }

        if(animated)
        {
            answerRevealRoutine = StartCoroutine(RevealAnswerFromCenter(complete));
        }
        else
        {
            complete?.Invoke();
        }
    }

    private IEnumerator RevealAnswerFromCenter(System.Action complete)
    {
        float centerX = (board.Width - 1) * 0.5f;
        float centerY = (board.Height - 1) * 0.5f;
        float maximumDistance = Mathf.Sqrt(centerX * centerX + centerY * centerY);
        float minimumX = 0;
        float minimumY = 0;

        if(board.Width % 2 == 0)
        {
            minimumX = 0.5f;
        }

        if(board.Height % 2 == 0)
        {
            minimumY = 0.5f;
        }

        float minimumDistance = Mathf.Sqrt(minimumX * minimumX + minimumY * minimumY);
        float distanceRange = Mathf.Max(0.001f, maximumDistance - minimumDistance);
        float duration = Mathf.Max(0.01f, answerRevealDuration);
        float tileDuration = Mathf.Min(0.12f, duration);
        float spreadDuration = duration - tileDuration;
        int count = board.Width * board.Height;
        var delays = new float[count];

        for(int i = 0; i < count; i++)
        {
            float dx = i % board.Width - centerX;
            float dy = i / board.Width - centerY;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            delays[i] = Mathf.Clamp01((distance - minimumDistance) / distanceRange) * spreadDuration;
        }

        float elapsed = 0;
        while(elapsed < duration)
        {
            for(int i = 0; i < count; i++)
            {
                if(!tiles[i].IsCoverVisible) continue;

                float progress = (elapsed - delays[i]) / tileDuration;
                if(progress < 0) continue;

                tiles[i].ShowAnswerReveal(progress);
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        for(int i = 0; i < count; i++)
        {
            tiles[i].ShowAnswerReveal(1);
        }

        answerRevealRoutine = null;
        complete?.Invoke();
    }

    public void CancelAnswerReveal()
    {
        if(answerRevealRoutine != null)
        {
            StopCoroutine(answerRevealRoutine);
            answerRevealRoutine = null;
            if(board != null)
            {
                for(int y = 0; y < board.Height; y++)
                {
                    for(int x = 0; x < board.Width; x++)
                    {
                        tiles[y * board.Width + x].Show(board[x, y]);
                    }
                }
            }
        }

    }

    private void CancelReveal()
    {
        CancelAnswerReveal();
        ClearFragments();
        if(entranceRoutine != null)
        {
            StopCoroutine(entranceRoutine);
            entranceRoutine = null;
            FinishEntrance();
        }

        if(revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
        }

        revealRoutine = null;
        FinishReveal();
    }

    private void FinishReveal()
    {
        // 中断時も縮んだタイルや操作ロックを残さず、再利用できる状態に戻す。
        if(revealSteps != null && board != null)
        {
            foreach(var step in revealSteps)
            {
                int index = step.Y * board.Width + step.X;
                if(index < tiles.Count && tiles[index] != null)
                {
                    tiles[index].Show(board[step.X, step.Y]);
                }
            }
        }

        bool hadReveal = revealSteps != null;
        revealSteps = null;
        if(hadReveal && board != null && !board.HitMine)
        {
            ShowLetterDirection();
        }

        if(gameController != null)
        {
            gameController.SetBoardAnimating(false);
        }
    }

    // 共有する発生源だけを移動し、前に放出した粒はその場で動き続ける。
    private void PlayFragments(WSTile tile)
    {
        if(breakParticles == null) return;

        breakParticles.transform.position = tile.transform.position;
        if(!breakParticles.isPlaying)
        {
            breakParticles.Play(false);
        }

        breakParticles.Emit(fragmentCount);
    }

    private void ClearFragments()
    {
        if(breakParticles != null)
        {
            breakParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // ボード操作
    private void HandleBoardAction(WSBoardAction action)
    {
        switch(action)
        {
            case WSBoardAction.Open:
                Play(AudioID.SE_WS_OPEN);
                break;
            case WSBoardAction.FlagPlaced:
                Play(AudioID.SE_WS_FLAG_PLACE);
                break;
            case WSBoardAction.FlagRemoved:
                Play(AudioID.SE_WS_FLAG_REMOVE);
                break;
            case WSBoardAction.FlagLimitReached:
                Play(AudioID.SE_DISABLED);
                break;
        }
    }

    private void OnDestroy()
    {
        if(letterDirection != null)
        {
            Destroy(letterDirection.gameObject);
        }
    }

    // サウンドを再生
    private void Play(AudioID id)
    {
        var manager = SoundManager.Instance;
        if(!isActiveAndEnabled || manager == null || !manager.HasAudioClip(id)) return;

        manager.PlaySound(id);
    }
}
