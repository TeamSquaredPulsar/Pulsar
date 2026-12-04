using UnityEngine;
using UnityEngine.UI;

namespace Pulsar.UI
{
/// <summary>
/// A thin UI ring (the radar's ripples). The line stays the same thickness at
/// any size, unlike a stretched ring sprite. Its size is the RectTransform's
/// (the smaller side is the diameter); its colour is the Graphic colour.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class RadarRing : MaskableGraphic
{
    [Tooltip("Line thickness, in UI pixels.")]
    [Min(0.1f)]
    [SerializeField]
    private float thickness = 1.5f;

    [Tooltip("Straight pieces the ring is made of (more = rounder).")]
    [Range(8, 128)]
    [SerializeField]
    private int segments = 64;

    public float Thickness
    {
        get => thickness;
        set
        {
            thickness = Mathf.Max(0.1f, value);
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        float outer = Mathf.Min(rect.width, rect.height) / 2f;
        if (outer <= 0f)
        {
            return;
        }

        float inner = Mathf.Max(0f, outer - thickness);
        Vector2 centre = rect.center;

        // Two vertices (outer, inner) per step around the circle.
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            vh.AddVert(centre + direction * outer, color, Vector4.zero);
            vh.AddVert(centre + direction * inner, color, Vector4.zero);
        }

        for (int i = 0; i < segments; i++)
        {
            int o0 = i * 2;
            int i0 = o0 + 1;
            int o1 = o0 + 2;
            int i1 = o0 + 3;
            vh.AddTriangle(o0, o1, i0);
            vh.AddTriangle(i0, o1, i1);
        }
    }
}
}
