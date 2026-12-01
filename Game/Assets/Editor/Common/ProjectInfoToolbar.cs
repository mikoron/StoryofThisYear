#if UNITY_EDITOR
//------------------------------------
// ProjectInfoToolbar.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

/// <summary>
/// Unityエディタのツールバーにプロジェクト情報を表示するためのクラス
/// </summary>
public static class ProjectInfoToolbar
{
    private const string TOOLBAR_PATH =
        "MEE Create/Project Info";

    private const string UNKNOWN_BRANCH = "No Git";
    private const string UNKNOWN_COMMIT = "-------";

    // プロジェクト情報のドロップダウンを作成
    [MainToolbarElement(TOOLBAR_PATH, defaultDockPosition = MainToolbarDockPosition.Left)]
    private static MainToolbarElement CreateProjectInfoDropdown()
    {
        GitInfo gitInfo = GitInfoReader.Read();

        string version = GetVersion();
        string label = $"{gitInfo.Branch} / ver.{version}";

        // ドロップダウンの内容を作成
        var content = new MainToolbarContent(label, CreateTooltip(gitInfo, version));
        return new MainToolbarDropdown(content, rect => ShowMenu(rect, gitInfo, version));
    }

    // ドロップダウンメニューを表示
    private static void ShowMenu(Rect dropdownRect, GitInfo gitInfo, string version)
    {
        var menu = new GenericMenu();

        // 無効化されたメニュー項目を追加
        menu.AddDisabledItem(new GUIContent($"Branch: {gitInfo.Branch}"));
        menu.AddDisabledItem(new GUIContent($"Version: {version}"));
        menu.AddDisabledItem(new GUIContent($"Commit: {gitInfo.ShortCommitHash}"));

        menu.AddSeparator(string.Empty);

        // ビルド情報をコピーするメニュー項目を追加
        menu.AddItem(new GUIContent("Copy Build Info"), false, () => CopyBuildInfo(gitInfo, version));
        menu.AddItem(new GUIContent("Refresh"), false, Refresh);

        menu.DropDown(dropdownRect);
    }

    // バージョン番号を取得
    private static string GetVersion()
    {
        string version = PlayerSettings.bundleVersion;
        return string.IsNullOrWhiteSpace(version)
            ? "0.0.0"
            : version;
    }

    // ツールチップの内容を作成
    private static string CreateTooltip(GitInfo gitInfo, string version)
    {
        return
            $"Branch: {gitInfo.Branch}\n" +
            $"Version: {version}\n" +
            $"Commit: {gitInfo.ShortCommitHash}";
    }

    // ビルド情報をコピー
    private static void CopyBuildInfo(GitInfo gitInfo, string version)
    {
        string buildInfo =
            $"Version: {version}\n" +
            $"Branch: {gitInfo.Branch}\n" +
            $"Commit: {gitInfo.CommitHash}\n" +
            $"Unity: {Application.unityVersion}";

        EditorGUIUtility.systemCopyBuffer = buildInfo;
        Debug.Log($"ビルド情報をコピーしました。\n{buildInfo}");
    }

    // ツールバーを更新
    private static void Refresh()
    {
        MainToolbar.Refresh(TOOLBAR_PATH);
    }

    /// <summary>
    /// Git情報を保持する構造体
    /// </summary>
    private readonly struct GitInfo
    {
        public string Branch { get; }
        public string CommitHash { get; }

        public string ShortCommitHash => CommitHash.Length >= 7 ? CommitHash[..7] : CommitHash;

        public GitInfo(string branch, string commitHash)
        {
            Branch = branch;
            CommitHash = commitHash;
        }
    }

    /// <summary>
    /// Git情報を読み取るためのユーティリティクラス
    /// </summary>
    private static class GitInfoReader
    {
        public static GitInfo Read()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName;

            if(string.IsNullOrWhiteSpace(projectRoot))
            {
                return CreateUnknown();
            }

            // Gitディレクトリを探索
            string gitPath = FindGitDirectory(Directory.GetCurrentDirectory());
            string gitDirectory = ResolveGitDirectory(gitPath);

            if(string.IsNullOrWhiteSpace(gitDirectory))
            {
                return CreateUnknown();
            }

            // HEADファイルのパスを作成
            string headPath = Path.Combine(gitDirectory, "HEAD");
            if(!File.Exists(headPath))
            {
                return CreateUnknown();
            }

            try
            {
                string head = File.ReadAllText(headPath).Trim();

                if(head.StartsWith("ref:", StringComparison.Ordinal))
                {
                    return ReadBranchReference(gitDirectory, head);
                }

                // Detached HEAD
                return new GitInfo("Detached", head);
            }
            catch(Exception exception)
            {
                Debug.LogWarning($"Git情報の読み込みに失敗しました。\n{exception.Message}");
                return CreateUnknown();
            }
        }

        // ブランチ参照を読み取る
        private static GitInfo ReadBranchReference(string gitDirectory, string head)
        {
            string referencePath = head["ref:".Length..].Trim();

            string branch = referencePath.StartsWith(
                    "refs/heads/",
                    StringComparison.Ordinal)
                    ? referencePath["refs/heads/".Length..]
                    : referencePath;

            string commitHash = ReadCommitHash(gitDirectory, referencePath);
            return new GitInfo(branch, commitHash);
        }

        // コミットハッシュを読み取る
        private static string ReadCommitHash(string gitDirectory, string referencePath)
        {
            string looseReferencePath = Path.Combine(gitDirectory, referencePath.Replace('/', Path.DirectorySeparatorChar));

            if(File.Exists(looseReferencePath))
            {
                return File.ReadAllText(looseReferencePath).Trim();
            }

            string packedRefsPath = Path.Combine(gitDirectory, "packed-refs");
            if(!File.Exists(packedRefsPath))
            {
                return UNKNOWN_COMMIT;
            }

            foreach(string line in File.ReadLines(packedRefsPath))
            {
                if(string.IsNullOrWhiteSpace(line) || line.StartsWith("#") || line.StartsWith("^"))
                {
                    continue;
                }

                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if(parts.Length == 2 && parts[1] == referencePath)
                {
                    return parts[0];
                }
            }

            return UNKNOWN_COMMIT;
        }

        // Gitディレクトリを探索
        private static string FindGitDirectory(string startDirectory)
        {
            DirectoryInfo directory = new DirectoryInfo(startDirectory);

            while(directory != null)
            {
                string gitPath = Path.Combine(directory.FullName, ".git");

                if(Directory.Exists(gitPath) || File.Exists(gitPath))
                {
                    return gitPath;
                }

                directory = directory.Parent;
            }

            return null;
        }

        // Gitディレクトリのパスを解決
        private static string ResolveGitDirectory(string gitPath)
        {
            if(Directory.Exists(gitPath))
            {
                return gitPath;
            }

            // Git WorktreeやSubmoduleでは、
            // .gitがディレクトリではなくファイルになる
            if(!File.Exists(gitPath))
            {
                return null;
            }

            string content = File.ReadAllText(gitPath).Trim();

            const string prefix = "gitdir:";

            if(!content.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string directory = content[prefix.Length..].Trim();

            if(Path.IsPathRooted(directory))
            {
                return Path.GetFullPath(directory);
            }

            string parentDirectory = Path.GetDirectoryName(gitPath);

            return string.IsNullOrWhiteSpace(parentDirectory) 
                ? null
                : Path.GetFullPath(Path.Combine(parentDirectory,directory));
        }

        // Git情報が取得できなかった場合のデフォルト値を返す
        private static GitInfo CreateUnknown()
        {
            return new GitInfo(UNKNOWN_BRANCH, UNKNOWN_COMMIT);
        }
    }
}

#endif