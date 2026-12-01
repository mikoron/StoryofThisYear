using System;
using System.Collections.Generic;

/// <summary>
/// 地雷配置・開放ルール
/// </summary>
public sealed class WSMineBoard
{
    /// <summary>今回新たに開いたマスと、連鎖の開始位置からの段数。</summary>
    public readonly struct RevealStep
    {
        public int X { get; }
        public int Y { get; }
        public int Depth { get; }

        public RevealStep(int x, int y, int depth)
        {
            X = x;
            Y = y;
            Depth = depth;
        }
    }

    // セル情報
    public sealed class Cell
    {
        public bool Mine { get; internal set; }
        public bool Open { get; internal set; }
        public bool Flag { get; internal set; }
        public int Number { get; internal set; }
    }

    private readonly Cell[] cells;
    private readonly Random random;
    private bool placed;
    public int Width { get; }
    public int Height { get; }
    public int MineCount { get; }
    public int FlagCount { get; private set; }
    public bool HitMine { get; private set; }

    // どこを初手に選んでも、周囲を安全にできる地雷数の上限。
    public static int MaximumMineCount(int width, int height)
    {
        if(width < 1 || height < 1)
        {
            throw new ArgumentOutOfRangeException();
        }

        return checked(width * height) - Math.Min(3, width) * Math.Min(3, height);
    }

    // board情報を初期化
    public WSMineBoard(int width, int height, int mines, Random random = null)
    {
        if(width < 1 || height < 1 || mines < 0 || mines > MaximumMineCount(width, height))
        {
            throw new ArgumentOutOfRangeException(nameof(mines));
        }

        Width = width;
        Height = height;
        MineCount = mines;
        this.random = random ?? new Random();
        cells = new Cell[width * height];
        for(int i = 0; i < cells.Length; i++)
        {
            cells[i] = new Cell();
        }
    }

    /// <summary>固定問題用。通常の初手安全・ランダム配置には影響しない。</summary>
    public static WSMineBoard CreateFixed(int width, int height, IReadOnlyList<int> mineIndices)
    {
        if(mineIndices == null) throw new ArgumentNullException(nameof(mineIndices));

        var board = new WSMineBoard(width, height, mineIndices.Count);
        var unique = new HashSet<int>();
        foreach(int index in mineIndices)
        {
            if(index < 0 || index >= board.cells.Length || !unique.Add(index))
            {
                throw new ArgumentException("固定地雷の位置が不正または重複しています。", nameof(mineIndices));
            }

            board.cells[index].Mine = true;
        }

        for(int i = 0; i < board.cells.Length; i++)
        {
            foreach(int neighbor in board.Neighbors(i))
            {
                if(board.cells[neighbor].Mine)
                {
                    board.cells[i].Number++;
                }
            }
        }

        board.placed = true;
        return board;
    }

    public Cell this[int x, int y] => cells[Index(x, y)];
    // 番号を取得
    private int Index(int x, int y)
    {
        if(x < 0 || x >= Width || y < 0 || y >= Height)
        {
            throw new ArgumentOutOfRangeException(); // 範囲外ならエラーログへ
        }

        return (y * Width + x);
    }

    private IEnumerable<int> Neighbors(int index)
    {
        int x = index % Width, y = index / Width;
        for(int dy = -1; dy <= 1; dy++)
        {
            for(int dx = -1; dx <= 1; dx++)
            {
                if((dx != 0 || dy != 0) && x + dx >= 0 && x + dx < Width && y + dy >= 0 && y + dy < Height)
                {
                    yield return (y + dy) * Width + x + dx;
                }
            }
        }
    }

    // 配置
    private void Place(int safe)
    {
        var excluded = new HashSet<int>
        {
            safe
        };
        foreach(int neighbor in Neighbors(safe))
        {
            excluded.Add(neighbor);
        }

        var candidates = new List<int>();
        for(int i = 0; i < cells.Length; i++)
        {
            if(!excluded.Contains(i))
            {
                candidates.Add(i);
            }
        }

        for(int i = 0; i < MineCount; i++)
        {
            int pick = random.Next(i, candidates.Count);
            int swap = candidates[i];
            candidates[i] = candidates[pick];
            candidates[pick] = swap;
            cells[candidates[i]].Mine = true;
        }

        for(int i = 0; i < cells.Length; i++)
        {
            foreach(int neighbor in Neighbors(i))
            {
                if(cells[neighbor].Mine)
                {
                    cells[i].Number++;
                }
            }
        }

        placed = true;
    }

    // フラグを切り替え
    public void ToggleFlag(int x, int y)
    {
        Cell cell = this[x, y];
        // 上限でも既存の旗は解除できる。追加だけを止める。
        if(!cell.Flag && FlagCount >= MineCount) return;

        if(!HitMine && !cell.Open)
        {
            cell.Flag = !cell.Flag;
            FlagCount += cell.Flag ? 1 : -1;
        }
    }

    // 論理上は一度に確定し、表示側には連鎖順を返す。
    public IReadOnlyList<RevealStep> Reveal(int x, int y)
    {
        int index = Index(x, y);
        if(HitMine || cells[index].Open || cells[index].Flag) return Array.Empty<RevealStep>();

        if(!placed)
        {
            Place(index);
        }

        var revealed = new List<RevealStep>();
        if(cells[index].Mine)
        {
            cells[index].Open = true;
            HitMine = true;
            revealed.Add(new RevealStep(x, y, 0));
            return revealed;
        }

        var queue = new Queue<(int index, int depth)>();
        var queued = new HashSet<int>
        {
            index
        };
        queue.Enqueue((index, 0));
        while(queue.Count > 0)
        {
            var current = queue.Dequeue();
            Cell cell = cells[current.index];
            cell.Open = true;
            revealed.Add(new RevealStep(current.index % Width, current.index / Width, current.depth));
            // 数字のマス自身は開くが、そこから先へは連鎖しない。
            if(cell.Number != 0)
            {
                continue;
            }

            foreach(int neighbor in Neighbors(current.index))
            {
                var next = cells[neighbor];
                if(!next.Open && !next.Flag && !next.Mine && queued.Add(neighbor))
                {
                    queue.Enqueue((neighbor, current.depth + 1));
                }
            }
        }

        return revealed;
    }
}
