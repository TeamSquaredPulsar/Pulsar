using System.Collections.Generic;
using Pulsar.Tiles;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pulsar.Hostile
{
/// <summary>
/// Implements enemy warp arrival visuals, including sprite stretching,
/// travel animation, and space distortion.
/// </summary>
public partial class EnemyController
{
    private static readonly int s_WarpStrength
        = Shader.PropertyToID("_WarpStrength");

    private static readonly int s_WarpProgress
        = Shader.PropertyToID("_WarpProgress");

    [SerializeField]
    private bool warpInEnabled = true;

    [Min(0.01f)]
    [SerializeField]
    private float warpInDuration = 0.65f;

    [Min(0f)]
    [SerializeField]
    private float warpInDistance = 35f;

    [Min(1f)]
    [SerializeField]
    private float warpInStretch = 6f;

    [Range(0.05f, 1f)]
    [SerializeField]
    private float warpInWidth = 0.25f;

    [SerializeField]
    private bool warpDistortionEnabled = true;

    [Range(0f, 2f)]
    [SerializeField]
    private float warpDistortionStrength = 0.5f;

    [Min(1f)]
    [SerializeField]
    private float warpDistortionSize = 1.8f;

    private Transform _warpDistortion;
    private Mesh _warpDistortionMesh;
    private MeshRenderer _warpDistortionRenderer;
    private MaterialPropertyBlock _warpDistortionProperties;

    private bool _warpPending;
    private float _warpElapsed;
    private Camera _warpCamera;
    private Transform _warpVisual;
    private Quaternion _warpRotation;
    private Vector3 _warpDirection;
    private readonly List<WarpSprite> _warpSprites = new();
    private MaterialPropertyBlock _warpProperties;
    private readonly List<WarpThruster> _warpThrusters = new();

    private struct WarpThruster
    {
        public ParticleSystemRenderer Renderer;
        public ParticleSystem Particles;
        public bool WasHidden;
    }

    private struct WarpSprite
    {
        public SpriteRenderer Source;
        public SpriteRenderer Visual;
        public bool WasHidden;
    }

    private void LateUpdate()
    {
        if (!warpInEnabled)
        {
            _warpPending = false;
            EndWarpIn();
            return;
        }

        // Distant station spawns should keep their arrival effect until the
        // gameplay camera can see it, rather than spending it offscreen.
        if (_warpPending && IsNearCamera())
        {
            BeginWarpIn();
        }

        if (!_warpVisual)
        {
            return;
        }

        float progress = Mathf.Clamp01(_warpElapsed /
                                       Mathf.Max(0.01f, warpInDuration));
        float remaining = 1f - progress;
        float travel = remaining * remaining * remaining;
        float stretch = remaining * remaining;
        _warpVisual.SetPositionAndRotation(
            transform.position - _warpDirection * (warpInDistance * travel),
            _warpRotation);
        _warpVisual.localScale = new Vector3(
            Mathf.Lerp(1f, warpInWidth, stretch),
            Mathf.Lerp(1f, warpInStretch, stretch), 1f);
        UpdateWarpDistortion(progress);

        foreach (WarpSprite sprite in _warpSprites)
        {
            if (!sprite.Source || !sprite.Visual)
            {
                if (sprite.Visual)
                {
                    sprite.Visual.enabled = false;
                }

                continue;
            }

            SpriteRenderer source = sprite.Source;
            SpriteRenderer visual = sprite.Visual;
            // A detached tile immediately resumes its own rendering.
            if (!source.transform.IsChildOf(transform))
            {
                source.forceRenderingOff = sprite.WasHidden;
                visual.enabled = false;
                continue;
            }

            visual.enabled
                = source.enabled && source.gameObject.activeInHierarchy
                                 && !sprite.WasHidden;
            visual.sprite = source.sprite;
            visual.color = source.color;
            visual.flipX = source.flipX;
            visual.flipY = source.flipY;
            source.GetPropertyBlock(_warpProperties);
            visual.SetPropertyBlock(_warpProperties);

            // Only the temporary renderers are stretched. Tile transforms,
            // rigidbodies, joints and colliders retain their original geometry.
            Transform visualTransform = visual.transform;
            visualTransform.localPosition = Quaternion.Inverse(_warpRotation) *
                                            (source.transform.position -
                                             transform.position);
            visualTransform.localRotation = Quaternion.Inverse(_warpRotation) *
                                            source.transform.rotation;
            visualTransform.localScale = source.transform.lossyScale;
        }

        _warpElapsed += Time.deltaTime;
        if (progress >= 1f)
        {
            EndWarpIn();
        }
    }

    private bool IsNearCamera()
    {
        if (!_warpCamera)
        {
            _warpCamera = Camera.main;
        }

        if (!_warpCamera)
        {
            return false;
        }

        Vector3 viewport = _warpCamera.WorldToViewportPoint(transform.position);
        Vector3 edge = _warpCamera.WorldToViewportPoint(transform.position +
            _warpCamera.transform.up * (Radius + 2f));
        float marginY = Mathf.Abs(edge.y - viewport.y);
        float marginX = marginY / _warpCamera.aspect;
        return viewport.z > 0f && viewport.x >= -marginX &&
               viewport.x <= 1f + marginX && viewport.y >= -marginY &&
               viewport.y <= 1f + marginY;
    }

    private void BeginWarpIn()
    {
        _warpPending = false;
        _warpElapsed = 0f;
        Vector2 direction = _playerTransform
            ? _playerTransform.position - transform.position
            : (Vector2)transform.up;
        _warpDirection = direction.sqrMagnitude > k_MinDistance * k_MinDistance
            ? direction.normalized
            : transform.up;
        _warpRotation = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(_warpDirection.y, _warpDirection.x) * Mathf.Rad2Deg -
            90f);

        // Capture the sources before adding copies beneath this ship.
        SpriteRenderer[]
            sources = GetComponentsInChildren<SpriteRenderer>(true);
        _warpVisual = new GameObject("Warp arrival visuals").transform;
        _warpVisual.SetParent(transform, false);
        CreateWarpDistortion();
        foreach (SpriteRenderer source in sources)
        {
            GameObject copy = new("Warp sprite")
            {
                layer = source.gameObject.layer,
            };
            copy.transform.SetParent(_warpVisual, false);
            SpriteRenderer visual = copy.AddComponent<SpriteRenderer>();
            visual.sharedMaterials = source.sharedMaterials;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder;
            visual.drawMode = source.drawMode;
            visual.size = source.size;
            visual.maskInteraction = source.maskInteraction;
            _warpSprites.Add(new WarpSprite
            {
                Source = source,
                Visual = visual,
                WasHidden = source.forceRenderingOff,
            });
            source.forceRenderingOff = true;
        }
    }

    private void HideWarpThrusters()
    {
        // Hide from Awake, including the wait offscreen: thrust can already
        // be active before the sprite's visual arrival begins.
        foreach (ThrusterTile thruster in
                 GetComponentsInChildren<ThrusterTile>(true))
        {
            foreach (ParticleSystemRenderer particleRenderer in
                     thruster.GetComponentsInChildren<ParticleSystemRenderer>(
                         true))
            {
                _warpThrusters.Add(new WarpThruster
                {
                    Renderer = particleRenderer,
                    Particles = particleRenderer.GetComponent<ParticleSystem>(),
                    WasHidden = particleRenderer.forceRenderingOff,
                });
                particleRenderer.forceRenderingOff = true;
            }
        }
    }

    private void EndWarpIn()
    {
        DestroyWarpDistortion();
        foreach (WarpThruster thruster in _warpThrusters)
        {
            // Discard exhaust emitted at the physical ship while its sprites
            // were elsewhere. Fresh exhaust now starts at the visible nozzle.
            if (thruster.Particles)
            {
                thruster.Particles.Clear(false);
            }

            if (thruster.Renderer)
            {
                thruster.Renderer.forceRenderingOff = thruster.WasHidden;
            }
        }

        _warpThrusters.Clear();

        foreach (WarpSprite sprite in _warpSprites)
        {
            if (sprite.Source)
            {
                sprite.Source.forceRenderingOff = sprite.WasHidden;
            }
        }

        _warpSprites.Clear();
        if (_warpVisual)
        {
            _warpVisual.gameObject.SetActive(false);
            Destroy(_warpVisual.gameObject);
            _warpVisual = null;
        }
    }

    private void CreateWarpDistortion()
    {
        if (!warpDistortionEnabled)
        {
            return;
        }

        // A Resources material keeps the shader referenced in player builds.
        Material material = Resources.Load<Material>("WarpSpaceDistortion");
        if (!material)
        {
            Debug.LogWarning("WarpSpaceDistortion material is missing.", this);
            return;
        }

        GameObject ripple = new("Warp space distortion")
        {
            layer = gameObject.layer,
        };
        _warpDistortion = ripple.transform;
        _warpDistortion.SetParent(transform, false);
        _warpDistortionMesh = new Mesh
        {
            name = "Warp ripple quad",
            vertices = new[]
            {
                new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f),
                new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f),
            },
            uv = new[]
                { Vector2.zero, Vector2.right, Vector2.up, Vector2.one, },
            triangles = new[] { 0, 2, 1, 2, 3, 1, },
        };
        _warpDistortionMesh.RecalculateBounds();
        ripple.AddComponent<MeshFilter>().sharedMesh = _warpDistortionMesh;
        _warpDistortionRenderer = ripple.AddComponent<MeshRenderer>();
        _warpDistortionRenderer.sharedMaterial = material;
        // Renderer2D captures through 3NearBackground. Draw immediately after
        // that capture, before tutorial graphics, gameplay sprites and UI.
        _warpDistortionRenderer.sortingLayerName = "Tutorial";
        _warpDistortionRenderer.sortingOrder = short.MinValue;
        _warpDistortionRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _warpDistortionRenderer.receiveShadows = false;
        _warpDistortionRenderer.lightProbeUsage = LightProbeUsage.Off;
        _warpDistortionProperties = new MaterialPropertyBlock();
    }

    private void UpdateWarpDistortion(float progress)
    {
        if (!_warpDistortion)
        {
            return;
        }

        _warpDistortionRenderer.enabled = warpDistortionEnabled;
        _warpDistortion.SetPositionAndRotation(_warpVisual.position,
            _warpRotation);
        float diameter = Mathf.Max(1f, Radius) * 2f * warpDistortionSize;
        float length = Mathf.Lerp(1f, 1.8f, 1f - progress);
        Vector3 parentScale = transform.lossyScale;
        _warpDistortion.localScale = new Vector3(
            diameter / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
            diameter * length / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)),
            1f);
        _warpDistortionProperties.SetFloat(s_WarpStrength,
            warpDistortionStrength);
        _warpDistortionProperties.SetFloat(s_WarpProgress, progress);
        _warpDistortionRenderer.SetPropertyBlock(_warpDistortionProperties);
    }

    private void DestroyWarpDistortion()
    {
        if (_warpDistortion)
        {
            _warpDistortion.gameObject.SetActive(false);
            Destroy(_warpDistortion.gameObject);
            _warpDistortion = null;
        }

        if (_warpDistortionMesh)
        {
            Destroy(_warpDistortionMesh);
            _warpDistortionMesh = null;
        }
    }
}
}
