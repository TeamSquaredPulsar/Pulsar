using System.Text;
using Pulsar.DataClasses;
using Pulsar.Tiles;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

namespace Pulsar.UI
{
/// <summary>
///     A panel that activates and shows the stats of a loose tile when you hover
///     your cursor over it.
///     @author Alfredo Luzardo
///     @version 1.0
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TileStatsPanel : MonoBehaviour
{
    private const float k_HiddenAlpha = 0f;

    [SerializeField]
    private CanvasGroup canvasGroup;

    [SerializeField]
    private TMP_Text tileNameText;

    [SerializeField]
    private TMP_Text statsText;

    [SerializeField]
    private Vector2 cursorOffset = new(24f, -24f);

    [SerializeField]
    [Range(0f, 1f)]
    private float visibleAlpha = 0.85f;

    private readonly StringBuilder _builder = new();
    private Canvas _canvas;
    private RectTransform _panelRect;
    private RectTransform _parentRect;
    private Tile _shownTile;

    private void Awake()
    {
        _panelRect = (RectTransform)transform;
        _parentRect = (RectTransform)transform.parent;
        _canvas = GetComponentInParent<Canvas>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        Hide();
    }

    private void Update()
    {
        // the !_shownTile.IsAttached is so that the panel hides when u attach it
        if (_shownTile && !_shownTile.IsAttached)
        {
            Refresh();
        } // If not shownTile, and panel visible, hide
        else if (canvasGroup.alpha > k_HiddenAlpha)
        {
            Hide();
        }
    }

    private void OnEnable()
    {
        PlayerCursor.LooseTileHoverChanged += OnLooseTileHoverChanged;
        CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
    }

    private void OnDisable()
    {
        PlayerCursor.LooseTileHoverChanged -= OnLooseTileHoverChanged;
        CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
    }

    private void FollowCursor()
    {
        if (canvasGroup.alpha <= k_HiddenAlpha || !CameraData.MainCamera)
        {
            return;
        }

        Vector2 screenPoint
            = CameraData.MainCamera.WorldToScreenPoint(PlayerCursor
                .CursorPosition);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _parentRect, screenPoint, _canvas.worldCamera,
            out Vector2 localPoint);

        _panelRect.localPosition = localPoint + cursorOffset;
    }

    private void OnCameraUpdated(CinemachineBrain brain) => FollowCursor();

    private void Show(Tile tile)
    {
        _shownTile = tile;
        Refresh();
        canvasGroup.alpha = visibleAlpha;
    }

    private void Hide()
    {
        _shownTile = null;
        canvasGroup.alpha = k_HiddenAlpha;
    }

    private void Refresh()
    {
        tileNameText.text = _shownTile.DisplayName;

        _builder.Clear();
        foreach ((string label, string value) in _shownTile.GetStats())
        {
            _builder.AppendLine($"{label}: {value}");
        }

        statsText.text = _builder.ToString();
    }

    private void OnLooseTileHoverChanged(Tile tile)
    {
        if (tile)
        {
            Show(tile);
        }
        else
        {
            Hide();
        }
    }
}
}
