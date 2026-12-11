using System.Collections.Generic;
using System.Linq;
using Pulsar.Settings.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Pulsar.UI
{
/// <summary>
/// Handles interactions with the SpawnerMenu in the Sandbox.
/// Processes the requests and passes the data along to the required spawner.
/// </summary>
public class SpawnerMenuUI : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Input")]
    [SerializeField]
    private InputReader inputReader;

    [SerializeField]
    private float rotationStepDegrees = 90f;

    [Header("Spawners")]
    [SerializeField]
    private Spawner enemySpawner;

    [SerializeField]
    private Spawner partSpawner;

    [Header("UI Containers")]
    [SerializeField]
    private Transform enemySpawnerContent;

    [SerializeField]
    private Transform partSpawnerContent;

    [SerializeField]
    private GameObject spawnButton;

    [Header("Cursor Placement")]
    [SerializeField]
    private Camera worldCamera;

    [SerializeField]
    private Color validPlacementColor = new Color(0.45f, 1f, 0.55f, 0.75f);

    [SerializeField]
    private Color invalidPlacementColor = new Color(1f, 0.35f, 0.35f, 0.75f);

    private Spawner _activeSpawner;
    private GameObject _selectedPrefab;
    private GameObject _previewRoot;
    private bool _overUI;

    private readonly List<SpriteRenderer> _previewRenderers
        = new List<SpriteRenderer>();

    private Vector2 _cursorScreenPos;
    private Vector2 _cursorWorldPos;
    private float _previewRotationZ;
    private bool _canPlaceCurrent;

    private void Awake()
    {
        if (!worldCamera)
        {
            worldCamera = Camera.main;
        }

        PopulateContent(enemySpawner, enemySpawnerContent);
        PopulateContent(partSpawner, partSpawnerContent);
    }

    private void OnEnable()
    {
        if (!inputReader)
        {
            return;
        }

        inputReader.MoveCursorEvent += HandleMoveCursor;
        inputReader.PlaceObjectEvent += HandlePlaceObject;
        inputReader.CancelPlacementEvent += CancelPlacement;
        inputReader.RotateSelectedTileEvent += HandleRotatePreview;
    }

    private void OnDisable()
    {
        if (inputReader)
        {
            inputReader.MoveCursorEvent -= HandleMoveCursor;
            inputReader.PlaceObjectEvent -= HandlePlaceObject;
            inputReader.CancelPlacementEvent -= CancelPlacement;
            inputReader.RotateSelectedTileEvent -= HandleRotatePreview;
        }

        CancelPlacement();
    }

    private void Update()
    {
        if (!_selectedPrefab || !_activeSpawner)
        {
            return;
        }

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelPlacement();
            return;
        }

        UpdatePreviewTransformAndValidity();
    }

    private void HandleMoveCursor(Vector2 screenPosition)
    {
        _cursorScreenPos = screenPosition;
    }

    private void HandleRotatePreview(int direction)
    {
        if (!_selectedPrefab)
        {
            return;
        }

        _previewRotationZ
            = Mathf.Repeat(
                _previewRotationZ - (direction * rotationStepDegrees), 360f);
        UpdatePreviewTransformAndValidity();
    }

    private void HandlePlaceObject()
    {
        if (!_selectedPrefab || !_activeSpawner)
        {
            return;
        }

        UpdatePreviewTransformAndValidity();

        if (!_canPlaceCurrent)
        {
            return;
        }

        _activeSpawner.TrySpawnObject(_selectedPrefab, _cursorWorldPos, out _,
            _previewRotationZ);
        UpdatePreviewTransformAndValidity();
    }

    private void UpdatePreviewTransformAndValidity()
    {
        Camera cam = worldCamera ? worldCamera : Camera.main;
        if (!cam)
        {
            return;
        }

        float zDistance = Mathf.Abs(cam.transform.position.z);
        Vector3 worldPoint = cam.ScreenToWorldPoint(
            new Vector3(_cursorScreenPos.x, _cursorScreenPos.y, zDistance)
        );
        _cursorWorldPos = new Vector2(worldPoint.x, worldPoint.y);

        if (_previewRoot)
        {
            _previewRoot.transform.SetPositionAndRotation(
                new Vector3(_cursorWorldPos.x, _cursorWorldPos.y, 0f),
                Quaternion.Euler(0f, 0f, _previewRotationZ)
            );
        }

        _canPlaceCurrent = !_overUI &&
                           _activeSpawner.CanSpawnAt(_selectedPrefab,
                               _cursorWorldPos, _previewRotationZ);

        UpdatePreviewTint(_canPlaceCurrent
            ? validPlacementColor
            : invalidPlacementColor);
    }

    private void PopulateContent(Spawner spawner, Transform content)
    {
        if (!spawner || !content || !spawnButton)
        {
            return;
        }

        foreach (GameObject obj in spawner.spawnableList)
        {
            if (!obj)
            {
                continue;
            }

            GameObject buttonObj = Instantiate(spawnButton, content);

            if (buttonObj.TryGetComponent(out Button button))
            {
                GameObject targetObj = obj;
                button.onClick.AddListener(() =>
                    BeginPlacement(spawner, targetObj));
            }

            Image buttonImage = buttonObj.GetComponent<Image>();
            SpriteRenderer prefabSpriteRenderer =
                obj.GetComponentInChildren<SpriteRenderer>();

            if (buttonImage && prefabSpriteRenderer &&
                prefabSpriteRenderer.sprite)
            {
                buttonImage.sprite = prefabSpriteRenderer.sprite;
                buttonImage.preserveAspect = true;
            }

            TMP_Text label = buttonObj.GetComponentInChildren<TMP_Text>();
            if (label)
            {
                label.text = obj.name;
            }
        }
    }

    private void BeginPlacement(Spawner spawner, GameObject prefab)
    {
        _activeSpawner = spawner;
        _selectedPrefab = prefab;
        _previewRotationZ = 0f;

        if (Mouse.current != null)
        {
            _cursorScreenPos = Mouse.current.position.ReadValue();
        }

        if (inputReader)
        {
            inputReader.IsPlacementModeActive = true;
        }

        BuildPreview(prefab);
        UpdatePreviewTransformAndValidity();
    }

    private void CancelPlacement()
    {
        _activeSpawner = null;
        _selectedPrefab = null;
        _canPlaceCurrent = false;
        _previewRenderers.Clear();

        if (inputReader)
        {
            inputReader.IsPlacementModeActive = false;
        }

        if (_previewRoot)
        {
            Destroy(_previewRoot);
            _previewRoot = null;
        }
    }

    private void BuildPreview(GameObject prefab)
    {
        if (_previewRoot)
        {
            Destroy(_previewRoot);
        }

        _previewRenderers.Clear();
        _previewRoot = new GameObject("SpawnPreview");

        SpriteRenderer[] renderers
            = prefab.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer source in renderers)
        {
            if (!source.enabled || !source.sprite)
            {
                continue;
            }

            GameObject child = new GameObject(source.name);
            child.transform.SetParent(_previewRoot.transform, false);

            Matrix4x4 relative =
                prefab.transform.worldToLocalMatrix *
                source.transform.localToWorldMatrix;
            child.transform.localPosition = relative.GetColumn(3);
            child.transform.localRotation = relative.rotation;
            child.transform.localScale = relative.lossyScale;

            SpriteRenderer copy = child.AddComponent<SpriteRenderer>();
            copy.sprite = source.sprite;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder + 50;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;

            _previewRenderers.Add(copy);
        }
    }

    private void UpdatePreviewTint(Color tint)
    {
        foreach (SpriteRenderer spriteRenderer in
                 _previewRenderers.Where(spriteRenderer => spriteRenderer))
        {
            spriteRenderer.color = tint;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _overUI = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _overUI = false;
    }
}
}
