using UnityEngine;

public sealed class GameplayLayoutConfig : ScriptableObject
{
    [System.Serializable]
    public sealed class Board
    {
        [Min(0.01f)] public float maxScale = 1f;
        [Min(0f), Tooltip("棋盘四边的留白，单位为世界单位")]
        public float padding = 0.15f;
    }

    [System.Serializable]
    public sealed class Ink
    {
        [Min(1)] public float stepWidth = 20f;
        [Min(1)] public float minWidth = 50f;
        [Min(1)] public float maxWidth = 600f;
        [Min(0)] public float leftPadding = 6f;
        [Min(0)] public float rightPadding = 125f;
    }

    [System.Serializable]
    public sealed class NodeRing
    {
        [Tooltip("原正交相机坐标下相对画面中心的位置")]
        public Vector2 referencePosition = new Vector2(2.89f, -2.2632f);
        [Min(0.01f)] public float referenceScale = 0.6123589f;
        [Min(0f), Tooltip("环的描边宽度，节点中心位于描边中线")]
        public float strokeWidth = 11f;
        [Range(0f, 90f)] public float angleStep = 41f;
    }

    public Board board = new Board();
    public Ink ink = new Ink();
    public NodeRing nodeRing = new NodeRing();
}
