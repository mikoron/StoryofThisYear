//------------------------------------
// StoryDataImporter.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using StoryYear.Core;
using UnityEditor;
using UnityEngine;

namespace StoryYear.Editor
{
    //------------------------------------
    // 物語データ.xlsx → StoryDatabase.asset
    //------------------------------------
    public static class StoryDataImporter
    {
        public const string DefaultSourcePath = "Assets/Project/StoryYear/Data/物語データ.xlsx";
        public const string DefaultDatabasePath = "Assets/Project/StoryYear/Data/StoryDatabase.asset";

        [MenuItem("Tools/ことしの物語/物語データを取り込む")]
        public static void ImportFromMenu()
        {
            if(Import(DefaultSourcePath, DefaultDatabasePath, out var result))
            {
                EditorUtility.DisplayDialog("物語データ", $"取り込みました。\n警告：{result.Warnings.Count}件（Consoleを確認）", "OK");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<StoryDatabase>(DefaultDatabasePath);
            }
            else
            {
                EditorUtility.DisplayDialog("物語データ", "取り込みませんでした。Consoleでシート名と行番号を確認してください。", "OK");
            }
        }

        // コマンドラインから： -executeMethod StoryYear.Editor.StoryDataImporter.ImportFromCommandLine
        public static void ImportFromCommandLine()
        {
            bool ok = Import(DefaultSourcePath, DefaultDatabasePath, out _);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Import(string sourcePath, string databasePath, out StoryParseResult result)
        {
            result = null;
            Dictionary<string, SheetTable> sheets;
            try
            {
                sheets = LoadSheets(sourcePath);
            }
            catch(Exception exception)
            {
                Debug.LogError($"[物語データ] {sourcePath} を読めませんでした。Excelで開いたままになっていないか確認してください。\n{exception.Message}");
                return false;
            }

            result = StoryDataParser.Parse(sheets);
            foreach(string warning in result.Warnings) Debug.LogWarning("[物語データ] " + warning);
            if(!result.Success)
            {
                Debug.LogError($"[物語データ] エラーが{result.Errors.Count}件あるため取り込みません。\n" + string.Join("\n", result.Errors));
                return false;
            }

            var database = AssetDatabase.LoadAssetAtPath<StoryDatabase>(databasePath);
            if(database == null)
            {
                database = ScriptableObject.CreateInstance<StoryDatabase>();
                database.SetData(result.Data);
                AssetDatabase.CreateAsset(database, databasePath);
            }
            else
            {
                database.SetData(result.Data);
                EditorUtility.SetDirty(database);
            }
            AssetDatabase.SaveAssets();

            Debug.Log($"[物語データ] 取り込みました：漢字{result.Data.Kanji.Count}字（選べる字{result.Data.GetPlayableKanji().Count}字）、" +
                      $"出来事{result.Data.Events.Count}、ページ{result.Data.Pages.Count}、つなぎ{result.Data.Fillers.Count}");
            return true;
        }

        // xlsxをシートごとの表にする（行番号はExcelの行番号のまま）
        public static Dictionary<string, SheetTable> LoadSheets(string path)
        {
            var book = SimpleXlsxReader.Load(Path.GetFullPath(path));
            var sheets = new Dictionary<string, SheetTable>();
            foreach(var sheet in book.Sheets)
            {
                var headers = sheet.GetRow(1);
                var rows = new List<SheetRow>();
                for(int r = 2; r <= sheet.RowCount; r++)
                {
                    var cells = new Dictionary<string, string>();
                    bool hasValue = false;
                    for(int c = 1; c <= headers.Count; c++)
                    {
                        string header = headers[c - 1];
                        if(string.IsNullOrWhiteSpace(header)) continue;
                        string value = sheet.GetCell(r, c);
                        if(!string.IsNullOrWhiteSpace(value)) hasValue = true;
                        cells[header.Trim()] = value;
                    }
                    if(hasValue) rows.Add(new SheetRow(r, cells));
                }
                var columns = headers.FindAll(h => !string.IsNullOrWhiteSpace(h)).ConvertAll(h => h.Trim());
                sheets[sheet.Name] = new SheetTable(sheet.Name, columns, rows);
            }
            return sheets;
        }
    }
}
