using UnityEngine;

namespace Pulsar.UI
{
/// <summary>
/// Draws the elliptical build scan zone and calculates positions and angles along its outline.
/// </summary>
[RequireComponent(typeof(LineRenderer), typeof(SpriteRenderer))]
public class RadialMenu : MonoBehaviour
{
    private const int k_Segments = 64;
    private const int k_ScanZoneSortingOrder = -10;

    // cached oval params
    private Vector3 _center;
    private Vector2 _radius;
    private Quaternion _rotation;

    [Header("Scan zone")]
    [SerializeField]
    private SpriteRenderer scanZoneSr;

    [SerializeField]
    private Color scanZoneColor = new(0f, 1f, 0f, 0.10f);

    [Header("Outline"), SerializeField,]
    private LineRenderer outline;

    [SerializeField]
    private float outlineWidthMultiplier = 0.05f;

    [SerializeField]
    private Color outlineColor = Color.white;

    private void Awake()
    {
        scanZoneSr.color = scanZoneColor;
        scanZoneSr.sortingOrder = k_ScanZoneSortingOrder;

        outline.widthMultiplier = outlineWidthMultiplier;
        outline.startColor = outlineColor;
        outline.endColor = outlineColor;
        outline.sortingLayerID = scanZoneSr.sortingLayerID;
        outline.sortingOrder = k_ScanZoneSortingOrder + 1;
        outline.useWorldSpace = true;
        outline.loop = true;
        outline.positionCount = k_Segments;
    }

    public void UpdateShape(
        Vector3 worldCenter,
        Vector2 radius,
        Quaternion rotation)
    {
        _center = worldCenter;
        _radius = radius;
        _rotation = rotation;

        transform.SetPositionAndRotation(worldCenter, rotation);

        // The sprite size is a diameter; PointOnOutline uses radii.
        Vector2 spriteSize = scanZoneSr.sprite
            ? scanZoneSr.sprite.bounds.size
            : Vector2.one;
        scanZoneSr.transform.localScale = new Vector3(
            2f * _radius.x / Mathf.Max(0.0001f, spriteSize.x),
            2f * _radius.y / Mathf.Max(0.0001f, spriteSize.y), 1f);

        // each segment angle
        for (int i = 0; i < k_Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / k_Segments;
            outline.SetPosition(i, PointOnOutline(angle));
        }
    }

    // From angle to point on ellipse
    public Vector3 PointOnOutline(float angle) =>
        _center + _rotation * new Vector3(
            Mathf.Cos(angle) * _radius.x, Mathf.Sin(angle) * _radius.y, 0f);

    // Intersect the ray from the core through the tile with the ellipse
    public float GetOutlineAngleFromTileToCore(Vector3 core, Vector3 tile)
    {
        const float minMagnitude = 0.0001f;
        //Ray: P(t) = origin + t * direction
        Vector2 origin = Quaternion.Inverse(_rotation) * (core - _center);
        Vector2 direction = Quaternion.Inverse(_rotation) * (tile - core);

        if (direction.sqrMagnitude < minMagnitude)
        {
            direction = Vector3.right;
        }

        // Px = ox + t*dx
        // Py = oy + t*dy
        // Px^2/rx^2 + Py^2/ry^2 = 1
        // Solve for t (at^2 + bt + c = 0)

        Vector2 directionSquared = direction * direction;
        Vector2 radiusSquared = _radius * _radius;
        Vector2 originSquared = origin * origin;

        float a = directionSquared.x / radiusSquared.x
                  + directionSquared.y / radiusSquared.y;
        float b = 2f * (
            origin.x * direction.x / radiusSquared.x
            + origin.y * direction.y / radiusSquared.y
        );
        float c = originSquared.x / radiusSquared.x
            + originSquared.y / radiusSquared.y - 1f;
        float distance
            = PositiveQuadraticFormula(a, b, c); // get the positive only
        Vector2 point = origin + direction * distance;
        return Mathf.Atan2(point.y / _radius.y, point.x / _radius.x);
    }

    private static float PositiveQuadraticFormula(float a, float b, float c)
    {
        float bSquared = b * b;
        float discriminant = bSquared - 4f * a * c;
        float numerator = -b + Mathf.Sqrt(Mathf.Max(0f, discriminant));
        float denominator = (2f * a);
        return numerator / denominator;
    }

    public void Show()
    {
        scanZoneSr.enabled = true;
        outline.enabled = true;
    }

    public void Hide()
    {
        outline.enabled = false;
        scanZoneSr.enabled = false;
    }
}
}
