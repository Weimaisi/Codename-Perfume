using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CellVisual : MonoBehaviour
{
    [Header("染色表现")]
    [SerializeField] private SpriteRenderer ground;
    [SerializeField] private SpriteRenderer growth;
    [Header("特殊地块")]
    [SerializeField] private SpriteRenderer itemVisual;
    [Header("特效挂点")]
    [SerializeField] private Transform effectRoot;

    private CellVisualConfig config;
    private bool hasItem;
    private bool pickup;
    private bool canGrow;
    private bool isCorner;
    private InkColor bucket;
    private GameObject markerEffect;
    private GameObject growthInstance;
    private GameObject paintEffect;
    private GameObject interactionEffect;
    private Coroutine animationRoutine;
    private Vector3 originalScale;
    private InkColor? displayed;

    internal void Initialize(CellVisualConfig chapter, CellType type, GroundType shape,
        InkColor ink, InkColor target, GameObject customNPC)
    {
        config = chapter;
        bucket = ink;
        // 桶的方向图已按来源绘制，圆角翻转会颠倒来色方向。
        if (type == CellType.Ink) shape = GroundType.Normal;
        originalScale = growth.transform.localScale;
        isCorner = shape != GroundType.Normal;
        ground.flipX = shape == GroundType.TopRight || shape == GroundType.BottomRight;
        ground.flipY = shape == GroundType.BottomLeft || shape == GroundType.BottomRight;
        // 兼容已简化层级但尚未绑定引用的 Cell，仅在初始化时查找。
        if (itemVisual == null)
        {
            Transform item = transform.Find("ItemVisual");
            if (item != null) itemVisual = item.GetComponent<SpriteRenderer>();
        }
        if (effectRoot == null) effectRoot = transform.Find("EffectRoot");
        if (itemVisual == null || effectRoot == null)
            throw new System.InvalidOperationException($"{name} 缺少 ItemVisual 的 SpriteRenderer 或 EffectRoot 挂点。");
        itemVisual.gameObject.SetActive(false);
        effectRoot.gameObject.SetActive(true);

        pickup = type == CellType.Ink || type == CellType.Puzzle;
        // 拼图拾取后按普通格生长，颜料桶只保留地面表现。
        canGrow = type == CellType.Normal || type == CellType.Puzzle;
        switch (type)
        {
            case CellType.Ink: Bind(config.GetInk(ink)); break;
            case CellType.Target: Bind(config.GetTarget(target)); break;
            case CellType.Puzzle: Bind(config.puzzle); break;
            case CellType.NPC: Bind(config.npc, customNPC); break;
            case CellType.Wall: Bind(config.wall); break;
        }
    }

    // 固定道具只创建一次，撤回时直接恢复挂点。
    private void Bind(CellVisualConfig.VisualData data, GameObject custom = null)
    {
        hasItem = true;
        markerEffect = data?.effect;
        // 只在首次绑定时应用相对变换，撤回和重置时不重复叠加。
        Transform item = itemVisual.transform;
        if (data != null)
        {
            item.localScale *= data.scale > 0f ? data.scale : 1f;
            item.localPosition += (Vector3)data.offset;
        }

        GameObject prefab = custom != null ? custom : data?.prefab;
        itemVisual.sprite = prefab == null ? data?.sprite : null;
        itemVisual.enabled = itemVisual.sprite != null;
        if (prefab != null) Instantiate(prefab, item, false);
    }

    internal void Refresh(InkColor? paint, bool firstVisit, bool completed, Vector2Int direction)
    {
        itemVisual.gameObject.SetActive(hasItem && (!pickup || !paint.HasValue));
        if (!firstVisit && (!completed || displayed != paint)) ClearEffects();
        StopGrowth();

        // 撤回时整盘都会刷新，未变化的格子保留原有生长物实例。
        if (!paint.HasValue || displayed != paint)
        {
            displayed = paint;
            var data = config.GetPaint(paint.GetValueOrDefault());
            // 一笔画不重复入格，撤回后仍经过的桶保留首次入格时选定的图。
            ground.sprite = bucket != InkColor.None && paint.HasValue
                ? config.GetInkGround(bucket, paint.Value, direction)
                : isCorner ? data?.cornerGround ?? data?.ground : data?.ground;
            ground.enabled = ground.sprite != null;
            SetGrowth(canGrow ? data : null);
            if (firstVisit)
            {
                paintEffect = PlayEffect(data?.paintEffect);
                if (pickup || completed) interactionEffect = PlayEffect(markerEffect, completed);
                if ((growth.enabled || growthInstance != null) && config.growthDuration > 0 && isActiveAndEnabled)
                    animationRoutine = StartCoroutine(AnimateGrowth());
            }
        }
    }

    private void SetGrowth(CellVisualConfig.PaintData data)
    {
        if (growthInstance != null)
        {
            growthInstance.SetActive(false);
            Destroy(growthInstance);
            growthInstance = null;
        }
        growth.sprite = data?.growthPrefab == null ? data?.growth : null;
        growth.enabled = growth.sprite != null;
        if (data?.growthPrefab != null)
            growthInstance = Instantiate(data.growthPrefab, growth.transform, false);
    }

    private IEnumerator AnimateGrowth()
    {
        float duration = config.growthDuration;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            growth.transform.localScale = originalScale * config.growthCurve.Evaluate(t);
            yield return null;
        }
        growth.transform.localScale = originalScale;
        animationRoutine = null;
    }

    private void StopGrowth()
    {
        if (animationRoutine == null) return;
        StopCoroutine(animationRoutine);
        animationRoutine = null;
        growth.transform.localScale = originalScale;
    }

    private GameObject PlayEffect(GameObject prefab, bool targetCompleted = false)
    {
        if (prefab == null) return null;
        GameObject instance = Instantiate(prefab, effectRoot, false);
        if (targetCompleted)
        {
            // 圆环预制体保留了场景摆放坐标，按实际目标图案定位，避免叠加挂点偏移。
            instance.transform.position = itemVisual.transform.position;
            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>())
            {
                var main = particles.main;
                main.loop = false;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                // 主、子粒子都排在目标图案上方一层，避免与主角同序。
                if (particles.TryGetComponent(out ParticleSystemRenderer particleRenderer))
                {
                    particleRenderer.sortingLayerID = itemVisual.sortingLayerID;
                    particleRenderer.sortingOrder = itemVisual.sortingOrder + 1;
                }
            }
        }
        Destroy(instance, config.effectLifetime);
        return instance;
    }

    private void ClearEffects()
    {
        // 仅清理本次生成的特效，保留美术手动放入挂点的子物体。
        if (paintEffect != null) paintEffect.SetActive(false);
        if (interactionEffect != null) interactionEffect.SetActive(false);
    }

    private void OnDisable() => StopGrowth();
}
