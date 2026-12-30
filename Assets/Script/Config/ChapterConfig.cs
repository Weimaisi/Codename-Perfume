using UnityEngine;

[CreateAssetMenu(menuName = "Perfume/Chapter Config", fileName = "Chapter")]
public sealed class ChapterConfig : ScriptableObject
{
    [System.Serializable]
    internal sealed class LevelEntry
    {
        public Level levelPrefab;
        [Min(1), Tooltip("从起点到触发通关的最少有效移动步数，不计起点。")]
        public int minimumSteps = 1;
        [Tooltip("留空表示本关无奖励；仅首次通关获得。")]
        public RewardConfig reward;
    }

    [SerializeField] private string chapterName;
    [SerializeField] private LevelEntry[] levels = new LevelEntry[0];

    internal string ChapterName => chapterName;
    internal int Count => levels.Length;
    internal LevelEntry this[int index] => levels[index];
    internal bool HasValidLevels => levels != null && levels.Length > 0 &&
        System.Array.TrueForAll(levels, entry => entry != null && entry.levelPrefab != null && entry.minimumSteps > 0);
}
