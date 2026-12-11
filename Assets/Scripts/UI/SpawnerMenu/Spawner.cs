using System.Collections.Generic;
using UnityEngine;

namespace Pulsar.UI
{
/// <summary>
/// Data class for handling the spawner logic used in the Sandbox.
/// </summary>
public class Spawner : MonoBehaviour
{
    [SerializeField]
    public List<GameObject> spawnableList = new List<GameObject>();

    [Header("Overlap Prevention")]
    [SerializeField]
    private LayerMask blockingLayers = ~0;

    [SerializeField]
    private float colliderMargin = 0.04f;

    [SerializeField]
    private float fallbackSearchStep = 0.5f;

    [SerializeField]
    private int maxSearchRings = 12;

    private readonly List<Collider2D> _overlapResults = new List<Collider2D>();

    public bool CanSpawnAt(
        GameObject prefab,
        Vector2 position,
        float rotationZ = 0f)
    {
        if (!prefab)
        {
            return false;
        }

        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true,
            layerMask = blockingLayers,
        };

        Collider2D[] colliders
            = prefab.GetComponentsInChildren<Collider2D>(true);
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, rotationZ);
        bool checkedAnyCollider = false;

        foreach (Collider2D col in colliders)
        {
            if (!col.enabled || col.isTrigger)
            {
                continue;
            }

            checkedAnyCollider = true;

            Vector2 localOffset = prefab.transform.InverseTransformPoint(
                col.transform.TransformPoint(col.offset)
            );
            Vector2 worldCenter
                = position + (Vector2)(targetRotation * localOffset);
            float worldAngle = rotationZ + col.transform.localEulerAngles.z;

            Vector2 boxSize = GetColliderBoxSize(col);
            boxSize = Vector2.Max(
                Vector2.one * 0.05f,
                boxSize - Vector2.one * colliderMargin
            );

            _overlapResults.Clear();
            if (Physics2D.OverlapBox(worldCenter, boxSize, worldAngle, filter,
                    _overlapResults) > 0)
            {
                return false;
            }
        }

        if (checkedAnyCollider)
        {
            return true;
        }

        _overlapResults.Clear();
        return Physics2D.OverlapCircle(position, 0.25f, filter,
            _overlapResults) <= 0;
    }

    public bool TrySpawnObject(
        GameObject prefab,
        Vector2 position,
        out GameObject spawnedInstance,
        float rotationZ = 0f)
    {
        spawnedInstance = null;

        if (!prefab)
        {
            return false;
        }

        if (!spawnableList.Contains(prefab))
        {
            Debug.LogWarning("Attempting to spawn item not in the list: " +
                             prefab.name);
            return false;
        }

        if (!CanSpawnAt(prefab, position, rotationZ))
        {
            return false;
        }

        Vector3 spawnPos = new Vector3(position.x, position.y, 0f);
        Quaternion spawnRot = Quaternion.Euler(0f, 0f, rotationZ);
        spawnedInstance = Instantiate(prefab, spawnPos, spawnRot);
        return true;
    }

    public void SpawnObject(GameObject obj, Vector2 position)
    {
        if (!obj)
        {
            return;
        }

        if (TrySpawnObject(obj, position, out _))
        {
            return;
        }

        if (TryFindNearestFreePosition(obj, position, out Vector2 freePos))
        {
            TrySpawnObject(obj, freePos, out _);
        }
    }

    private bool TryFindNearestFreePosition(
        GameObject prefab,
        Vector2 origin,
        out Vector2 freePosition)
    {
        for (int ring = 1; ring <= maxSearchRings; ring++)
        {
            float radius = ring * fallbackSearchStep;
            int samples = 8 * ring;

            for (int i = 0; i < samples; i++)
            {
                float angle = (Mathf.PI * 2f * i) / samples;
                Vector2 candidate = origin +
                                    new Vector2(Mathf.Cos(angle),
                                        Mathf.Sin(angle)) * radius;

                if (!CanSpawnAt(prefab, candidate))
                {
                    continue;
                }

                freePosition = candidate;
                return true;
            }
        }

        freePosition = origin;
        return false;
    }

    private static Vector2 GetColliderBoxSize(Collider2D col)
    {
        Vector3 lossyScale = col.transform.lossyScale;
        Vector2 scale = new Vector2(Mathf.Abs(lossyScale.x),
            Mathf.Abs(lossyScale.y));

        if (col is BoxCollider2D box)
        {
            return Vector2.Scale(box.size, scale);
        }

        if (col is CircleCollider2D circle)
        {
            float diameter = circle.radius * 2f * Mathf.Max(scale.x, scale.y);
            return new Vector2(diameter, diameter);
        }

        if (col is CapsuleCollider2D capsule)
        {
            return Vector2.Scale(capsule.size, scale);
        }

        if (col is PolygonCollider2D poly && poly.points.Length > 0)
        {
            Vector2 min = poly.points[0];
            Vector2 max = poly.points[0];

            for (int i = 1; i < poly.points.Length; i++)
            {
                min = Vector2.Min(min, poly.points[i]);
                max = Vector2.Max(max, poly.points[i]);
            }

            return Vector2.Scale(max - min, scale);
        }

        Bounds bounds = col.bounds;
        return new Vector2(bounds.size.x, bounds.size.y);
    }
}
}
