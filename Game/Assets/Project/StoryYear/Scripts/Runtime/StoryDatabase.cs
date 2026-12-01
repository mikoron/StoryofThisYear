//------------------------------------
// StoryDatabase.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using StoryYear.Core;
using UnityEngine;

namespace StoryYear
{
    //------------------------------------
    // 物語データ.xlsx を取り込んだもの（直接編集しない）
    //------------------------------------
    [CreateAssetMenu(menuName = "ことしの物語/物語データベース", fileName = "StoryDatabase")]
    public sealed class StoryDatabase : ScriptableObject
    {
        [SerializeField] private StoryData data = new StoryData();

        public StoryData Data => data;

        public void SetData(StoryData newData)
        {
            data = newData ?? new StoryData();
        }
    }
}
