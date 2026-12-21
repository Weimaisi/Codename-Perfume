using System.Collections.Generic;
using Perfume.Core;
using UnityEngine;

namespace Perfume.Presentation
{
    public sealed class CellView : MonoBehaviour
    {
        [SerializeField, Min(0)] private int row = 0;
        [SerializeField, Min(0)] private int column = 0;
        [SerializeField] private Transform playerAnchor = null;
        [SerializeField] private SpriteRenderer ground = null;
        [SerializeField] private SpriteRenderer paint = null;
        [SerializeField] private SpriteRenderer bucket = null;
        [SerializeField] private SpriteRenderer goal = null;
        [SerializeField] private SpriteRenderer star = null;
        [SerializeField] private TextMesh coordinateLabel = null;
        [SerializeField] private TextMesh bucketLabel = null;
        [SerializeField] private TextMesh goalLabel = null;
        [SerializeField] private Color groundColor = new Color(.22f, .27f, .32f);

        public GridPosition Position => new GridPosition(row, column);
        public Transform PlayerAnchor => playerAnchor;

        internal void ValidateReferences(LevelData level, List<string> errors)
        {
            string prefix = $"[{level.Id}] Cell {Position}";
            if (playerAnchor == null || !playerAnchor.IsChildOf(transform)) errors.Add(prefix + " 缺少本格PlayerAnchor。");
            ValidateRenderer(ground, "Ground", prefix, errors);
            ValidateRenderer(paint, "Paint", prefix, errors);
            if (level.TryGetBucket(Position, out _))
            {
                ValidateRenderer(bucket, "Bucket", prefix, errors);
                if (bucketLabel == null) errors.Add(prefix + " 缺少桶步数标签。");
            }
            if (level.TryGetGoal(Position, out _))
            {
                ValidateRenderer(goal, "Goal", prefix, errors);
                if (goalLabel == null) errors.Add(prefix + " 缺少目标状态标签。");
            }
            if (level.HasStar(Position)) ValidateRenderer(star, "Star", prefix, errors);
        }

        private void ValidateRenderer(SpriteRenderer renderer, string field, string prefix, List<string> errors)
        {
            if (renderer == null || renderer.sprite == null || !renderer.transform.IsChildOf(transform))
                errors.Add(prefix + " 缺少本格 " + field + " SpriteRenderer或Sprite。");
        }

        internal void Render(LevelState state, bool visited, ColorMask pathColor)
        {
            LevelData level = state.Level;
            bool wall = level.IsWall(Position);
            ground.color = wall ? new Color(.08f, .09f, .1f) : groundColor;
            paint.enabled = visited;
            paint.color = Color.Lerp(groundColor, LayoutColors.ForMask(pathColor), .75f);
            if (coordinateLabel != null)
                coordinateLabel.text = $"{row},{column}" + (Position == level.Start ? "  S" : "");

            bool hasBucket = level.TryGetBucket(Position, out BucketDefinition definition);
            if (bucket != null)
            {
                bucket.enabled = hasBucket && !visited;
                if (hasBucket) bucket.color = LayoutColors.ForMask((ColorMask)(1 << (int)definition.Color));
            }
            if (bucketLabel != null)
                bucketLabel.text = hasBucket && !visited ? definition.Color + " " + definition.PaintSteps : string.Empty;

            bool hasGoal = level.TryGetGoal(Position, out GoalDefinition target);
            if (goal != null)
            {
                goal.enabled = hasGoal;
                if (hasGoal) goal.color = LayoutColors.ForMask(target.Target);
            }
            if (goalLabel != null)
                goalLabel.text = hasGoal ? (state.HasReached(target.Id) ? "+" : "G") : string.Empty;
            if (star != null) star.enabled = state.IsStarAvailable(Position);
        }
    }
}
