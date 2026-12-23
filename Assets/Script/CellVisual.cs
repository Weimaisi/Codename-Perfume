using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CellVisual : MonoBehaviour
{
    [Header("染色表现")]
    [SerializeField] private SpriteRenderer ground;
    [SerializeField] private SpriteRenderer growth;
    [Header("特殊地块")]
    [SerializeField] private SpriteRenderer inkVisual;
    [SerializeField] private SpriteRenderer targetVisual;
    [SerializeField] private SpriteRenderer puzzleVisual;
    [SerializeField] private SpriteRenderer npcVisual;
    [Header("特效挂点")]
    [SerializeField] private Transform effectRoot;

    private CellVisualConfig config;
    private SpriteRenderer marker;
    private bool pickup;
    private bool isCorner;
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
        originalScale = growth.transform.localScale;
        isCorner = shape != GroundType.Normal;
        ground.flipX = shape == GroundType.TopRight || shape == GroundType.BottomRight;
        ground.flipY = shape == GroundType.BottomLeft || shape == GroundType.BottomRight;
        inkVisual.gameObject.SetActive(false);
        targetVisual.gameObject.SetActive(false);
        puzzleVisual.gameObject.SetActive(false);
        npcVisual.gameObject.SetActive(false);
        effectRoot.gameObject.SetActive(true);

        pickup = type == CellType.Ink || type == CellType.Puzzle;
        switch (type)
        {
            case CellType.Ink: Bind(inkVisual, config.GetInk(ink)); break;
            case CellType.Target: Bind(targetVisual, config.GetTarget(target)); break;
            case CellType.Puzzle: Bind(puzzleVisual, config.puzzle); break;
            case CellType.NPC: Bind(npcVisual, config.npc, customNPC); break;
        }
    }

    // 固定道具只创建一次，撤回时直接恢复挂点。
    private void Bind(SpriteRenderer node, CellVisualConfig.VisualData data, GameObject custom = null)
    {
        marker = node;
        markerEffect = data?.effect;
        GameObject prefab = custom != null ? custom : data?.prefab;
        node.sprite = prefab == null ? data?.sprite : null;
        node.enabled = node.sprite != null;
        if (prefab != null) Instantiate(prefab, node.transform, false);
    }

    internal void Refresh(InkColor? paint, bool firstVisit, bool completed)
    {
        if (marker != null) marker.gameObject.SetActive(!pickup || !paint.HasValue);
        if (!firstVisit) ClearEffects();
        StopGrowth();

        // 撤回时整盘都会刷新，未变化的格子保留原有生长物实例。
        if (!paint.HasValue || displayed != paint)
        {
            displayed = paint;
            var data = config.GetPaint(paint.GetValueOrDefault());
            ground.sprite = isCorner
                ? data?.cornerGround ?? data?.ground : data?.ground;
            ground.enabled = ground.sprite != null;
            SetGrowth(data);
            if (firstVisit)
            {
                paintEffect = PlayEffect(data?.paintEffect);
                if (pickup || completed) interactionEffect = PlayEffect(markerEffect);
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

    private GameObject PlayEffect(GameObject prefab)
    {
        if (prefab == null) return null;
        GameObject instance = Instantiate(prefab, effectRoot, false);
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
