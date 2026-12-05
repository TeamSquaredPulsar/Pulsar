using UnityEngine;

namespace Pulsar.UI
{
public class ShipTileHoverHighlight : MonoBehaviour
{
    private const int k_SortingOffset = 1;
    private const int k_OutlineSortingOffset = 2;
    private const float k_RestScale = 1f;
    private const string k_PopGameObjName = "HoverPop";
    private const string k_OutlineGameObjName = "HoverOutline";

    private static readonly int s_HalfSizeId = Shader.PropertyToID("_HalfSize");

    [SerializeField]
    private Material outlineMaterial;

    [SerializeField]
    private float popScale = 1.08f;

    [SerializeField]
    private float popSpeed = 20f;

    private SpriteRenderer _outline;
    private MaterialPropertyBlock _outlineBlock;
    private SpriteRenderer _pop;
    private float _scale = k_RestScale;
    private Tile _target;

    private void Awake()
    {
        _pop = CreateOverlay(k_PopGameObjName);
        _outline = CreateOverlay(k_OutlineGameObjName);
        _outline.sharedMaterial = outlineMaterial;
        _outlineBlock = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        if (!_pop || !_outline)
        {
            return;
        }

        if (!_target)
        {
            SetVisible(false);
            return;
        }

        _scale = Mathf.Lerp(_scale, popScale,
            1f - Mathf.Exp(-popSpeed * Time.deltaTime));

        Transform t = _target.transform;
        Vector3 worldScale = t.lossyScale * _scale;

        _pop.transform.SetPositionAndRotation(t.position, t.rotation);
        _pop.transform.localScale = worldScale;

        _target.CopyRenderStateTo(_pop);
        _pop.sortingOrder = _target.SortingOrder + k_SortingOffset;

        UpdateOutline(t, worldScale);
    }

    private void OnEnable() =>
        PlayerCursor.PlayerShipTileHoverChanged += SetTarget;

    private void OnDisable() =>
        PlayerCursor.PlayerShipTileHoverChanged -= SetTarget;

    private void UpdateOutline(Transform t, Vector3 worldScale)
    {
        _outline.transform.SetPositionAndRotation(t.position, t.rotation);
        _outline.transform.localScale = worldScale;
        _outline.sortingLayerID = _pop.sortingLayerID;
        _outline.sortingOrder = _target.SortingOrder + k_OutlineSortingOffset;

        if (_outline.sprite == _pop.sprite)
        {
            return;
        }

        _outline.sprite = _pop.sprite;
        if (!_outline.sprite)
        {
            return;
        }

        _outline.GetPropertyBlock(_outlineBlock);
        _outlineBlock.SetVector(s_HalfSizeId, _outline.sprite.bounds.extents);
        _outline.SetPropertyBlock(_outlineBlock);
    }

    private SpriteRenderer CreateOverlay(string objName)
    {
        SpriteRenderer overlay
            = new GameObject(objName).AddComponent<SpriteRenderer>();
        overlay.transform.SetParent(transform, false);
        overlay.enabled = false;
        return overlay;
    }

    private void SetVisible(bool isVisible)
    {
        if (_pop)
        {
            _pop.enabled = isVisible;
        }

        if (_outline)
        {
            _outline.enabled = isVisible;
        }
    }

    private void SetTarget(Tile tile)
    {
        _target = tile;
        _scale = k_RestScale;
        SetVisible(tile);
    }
}
}
