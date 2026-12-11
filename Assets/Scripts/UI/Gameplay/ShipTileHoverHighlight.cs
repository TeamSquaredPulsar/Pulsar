using Pulsar.Tiles;
using UnityEngine;

namespace Pulsar.UI
{
/// <summary>
/// Outlines the player ship tile under the cursor.
/// @author Alfredo Luzardo
/// @version 1.0
/// </summary>
public class ShipTileHoverHighlight : MonoBehaviour
{
    private const int k_SortingOffset = 1;

    private static readonly int s_UVRectId = Shader.PropertyToID("_UVRect");

    [SerializeField]
    private Material outlineMaterial;

    private SpriteRenderer _outline;

    private void OnEnable() =>
        PlayerCursor.PlayerShipTileHoverChanged += OnHoverChanged;

    private void OnDisable()
    {
        PlayerCursor.PlayerShipTileHoverChanged -= OnHoverChanged;
        RemoveOutline();
    }

    private void OnHoverChanged(Tile tile)
    {
        RemoveOutline();
        if (tile)
        {
            AddOutline(tile.MainRenderer);
        }
    }

    private void AddOutline(SpriteRenderer source)
    {
        if (!source || !source.sprite)
        {
            return;
        }

        _outline
            = new GameObject("HoverOutline").AddComponent<SpriteRenderer>();
        _outline.transform.SetParent(source.transform, false);

        _outline.sprite = source.sprite;
        _outline.flipX = source.flipX;
        _outline.flipY = source.flipY;
        _outline.sharedMaterial = outlineMaterial;
        _outline.sortingLayerID = source.sortingLayerID;
        _outline.sortingOrder = source.sortingOrder + k_SortingOffset;

        SetUVRect(_outline);
    }

    private void RemoveOutline()
    {
        if (_outline)
        {
            Destroy(_outline.gameObject);
        }

        _outline = null;
    }

    private static void SetUVRect(SpriteRenderer renderer)
    {
        Vector2 min = Vector2.one;
        Vector2 max = Vector2.zero;
        foreach (Vector2 uv in renderer.sprite.uv)
        {
            min = Vector2.Min(min, uv);
            max = Vector2.Max(max, uv);
        }

        MaterialPropertyBlock block = new();
        block.SetVector(s_UVRectId, new Vector4(min.x, min.y, max.x, max.y));
        renderer.SetPropertyBlock(block);
    }
}
}
