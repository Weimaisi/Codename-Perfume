using UnityEngine;

public sealed class GameplayEffectConfig : ScriptableObject
{
    [System.Serializable]
    public sealed class Complete
    {
        [Range(0f, 3f), Tooltip("模糊强度，0 显示清晰原图，1 为默认效果")]
        public float blurStrength = 0.2f;
        [Range(0f, 1f), Tooltip("背景暗度，0 不压暗，1 为纯黑")]
        public float darkness = 0.45f;
    }

    [System.Serializable]
    public sealed class Cell
    {
        [Min(0.01f), Tooltip("一次性特效的最长保留秒数")]
        public float effectLifetime = 3f;
    }

    public Complete complete = new Complete();
    public Cell cell = new Cell();
}
