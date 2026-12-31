using UnityEngine;

public sealed class GameplayAnimationConfig : ScriptableObject
{
    [System.Serializable]
    public sealed class Growth
    {
        [Min(0)] public float growthDuration = 0.18f;
        public AnimationCurve growthCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    }

    [System.Serializable]
    public sealed class Ink
    {
        [Min(0f), Tooltip("消耗和撤回的过渡秒数，设为 0 立即更新")]
        public float transitionDuration = 0.15f;
        [Min(0f), Tooltip("数字放大再回落的总秒数，设为 0 关闭")]
        public float pulseDuration = 0.16f;
        [Min(1f)] public float pulseScale = 1.15f;
        [Min(0f), Tooltip("进度条换行秒数，设为 0 立即补位")]
        public float rowMoveDuration = 0.18f;
    }

    [System.Serializable]
    public sealed class NodeRing
    {
        [Min(0.01f)] public float entranceDuration = 0.65f;
        [Min(0.01f)] public float lightDuration = 0.45f;
        [Min(1f)] public float punchScale = 1.3f;
    }

    [System.Serializable]
    public sealed class Complete
    {
        [Min(0f)] public float winDelay = 0.8f;
        [Min(0.01f)] public float fadeDuration = 0.3f;
        [Min(0f), Tooltip("从背景开始淡入到显示结算内容的间隔")]
        public float contentDelay = 0.2f;
        [Min(0f), Tooltip("相对入场动画起点的秒数")]
        public float progressStart = 3f;
        [Min(0.01f)] public float riseDuration = 0.1f;
        [Min(0.01f)] public float fallDuration = 0.15f;
        [Min(1f)] public float peakScale = 1.5f;
    }

    public Growth growth = new Growth();
    public Ink ink = new Ink();
    public NodeRing nodeRing = new NodeRing();
    public Complete complete = new Complete();
}
