using System;
using System.Collections.Generic;
using Pulsar.Hostile;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pulsar.UI
{
/// <summary>
/// The HUD radar: a see-through screen in a slate outline with a RADAR tab, north
/// up, the player in the middle and thin rings rippling out from them, plus a
/// readout of the current wave underneath. Shows every RadarBlip around the player:
/// <list type="bullet">
/// <item>
///     <description>
///         the active station (the one sending enemies) big, in its own colour,
///         pinned to the screen's edge when it's out of range so it always points the way;
///     </description>
/// </item>
/// <item>
///     <description>
///         enemies as small red dots, only while they're in range (no clutter);
///     </description>
/// </item>
/// <item>
///     <description>
///         quiet stations from earlier waves as faint dots, only in range.
///     </description>
/// </item>
/// </list>
/// It builds its own pictures and text when the game starts; this object only
/// needs a RectTransform (the radar's size and place), the sprites and the font.
/// Any detail sprite left empty is just left out.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class RadarUI : MonoBehaviour
{
    [Header("Pictures")]
    [Tooltip("The outline with the RADAR tab and the readout line. A sliced " +
             "sprite (its border set in the Sprite Editor).")]
    [SerializeField]
    private Sprite frameSprite;

    [Tooltip("The player, pointing up (turned to match the ship).")]
    [SerializeField]
    private Sprite playerSprite;

    [Tooltip("Stations. White, so it takes each station's colour.")]
    [SerializeField]
    private Sprite stationSprite;

    [Tooltip("Enemies. White, so it takes the enemy colour. Empty = a square.")]
    [SerializeField]
    private Sprite enemySprite;

    [Header("Details (tiled or small; empty = left out)")]
    [SerializeField]
    private Sprite gridTile;

    [SerializeField]
    private Sprite scanlineTile;

    [Tooltip("Tick marks down the left edge (tiled).")]
    [SerializeField]
    private Sprite rulerTile;

    [Tooltip(
        "One corner bracket, top-left way round (flipped for the others).")]
    [SerializeField]
    private Sprite bracketSprite;

    [SerializeField]
    private Sprite northSprite;

    [Tooltip("Ticks around the player.")]
    [SerializeField]
    private Sprite crosshairSprite;

    [Tooltip("Signal bars and status light, top right.")]
    [SerializeField]
    private Sprite signalSprite;

    [Header("Text")]
    [Tooltip("Font for the RADAR label and the wave readout (the HUD's font).")]
    [SerializeField]
    private TMP_FontAsset font;

    [SerializeField]
    private Color textColour = new(0.83f, 0.79f, 0.72f, 1f);

    [Tooltip("Colour of the quieter words in the readout (WAVE 3, NEXT WAVE).")]
    [SerializeField]
    private Color dimTextColour = new(0.41f, 0.38f, 0.33f, 1f);

    [Tooltip(
        "The RADAR tab's place, from the radar's top-left corner: x, y = " +
        "offset right and down, z, w = width and height.")]
    [SerializeField]
    private Vector4 labelArea = new(8f, 2f, 84f, 22f);

    [Tooltip("Height of the readout strip at the bottom, under its line.")]
    [Min(0f)]
    [SerializeField]
    private float readoutHeight = 30f;

    [Tooltip("Width of the timer box on the readout's right (the wave text " +
             "never runs into it).")]
    [Min(0f)]
    [SerializeField]
    private float readoutRightWidth = 64f;

    [Tooltip(
        "Largest readout text size; it shrinks to fit, never grows past this.")]
    [Min(1f)]
    [SerializeField]
    private float readoutMaxFontSize = 18f;

    [Tooltip("Extra space between readout letters (TMP character spacing).")]
    [SerializeField]
    private float readoutLetterSpacing = 4f;

    [Header("Screen")]
    [Tooltip(
        "Where the screen sits inside the tablet, in UI pixels from each " +
        "edge: x = left, y = top, z = right, w = bottom. Blips and ripples " +
        "stay inside it.")]
    [SerializeField]
    private Vector4 screenPadding = new(16f, 34f, 10f, 40f);

    [Tooltip(
        "World units from the player to the screen's nearer edges (top and " +
        "bottom on a wide screen; you see a bit further sideways).")]
    [Min(1f)]
    [SerializeField]
    private float range = 80f;

    [Tooltip(
        "UI pixels between the screen's edge and the furthest a blip goes.")]
    [Min(0f)]
    [SerializeField]
    private float edgeInset = 6f;

    [Header("Blips")]
    [SerializeField]
    private Color playerColour = new(0.93f, 0.9f, 0.85f, 1f);

    [SerializeField]
    private Color enemyColour = new(0.9f, 0.35f, 0.35f, 1f);

    [SerializeField]
    private Color quietStationColour = new(0.6f, 0.6f, 0.6f, 0.45f);

    [Min(1f)]
    [SerializeField]
    private float playerSize = 18f;

    [Min(1f)]
    [SerializeField]
    private float activeStationSize = 18f;

    [Min(1f)]
    [SerializeField]
    private float quietStationSize = 10f;

    [Min(1f)]
    [SerializeField]
    private float enemySize = 6f;

    [Min(1f)]
    [SerializeField]
    private float eliteSize = 10f;

    [Tooltip("Seconds a newly active station pulses, so the eye finds it.")]
    [Min(0f)]
    [SerializeField]
    private float pulseSeconds = 3f;

    [Header("Ripples")]
    [Tooltip("A new ring leaves the player this often, in seconds.")]
    [Min(0.1f)]
    [SerializeField]
    private float rippleInterval = 1.4f;

    [Tooltip(
        "Seconds a ring takes to grow to the screen's far edge and fade out.")]
    [Min(0.1f)]
    [SerializeField]
    private float rippleLifetime = 2.8f;

    [Tooltip(
        "Ring colour when it leaves the player; it fades to clear as it grows.")]
    [SerializeField]
    private Color rippleColour = new(0.73f, 0.68f, 0.6f, 0.55f);

    [Tooltip("Ring line thickness, in UI pixels.")]
    [Min(0.1f)]
    [SerializeField]
    private float rippleThickness = 1.5f;

    private RectTransform _screen;
    private TMP_Text _readoutLeft;
    private TMP_Text _readoutRight;
    private WaveManager _waves;

    // What the readout shows now (rebuilt only when one of these changes).
    private WaveManager.WavePhase _shownPhase = (WaveManager.WavePhase)(-1);
    private int _shownWave = -1;
    private int _shownNumber = -1;
    private RectTransform _rippleLayer;
    private RectTransform _blipLayer;
    private RectTransform _playerIcon;
    private Transform _player;

    // Blip pictures, reused frame to frame (only as many as were ever needed).
    private readonly List<Image> _icons = new();
    private int _iconsUsed;

    // Ripple rings and when each one left the player.
    private readonly List<RadarRing> _rings = new();
    private readonly List<float> _ringBornAt = new();
    private float _nextRippleAt;

    private void Awake()
    {
        RectTransform box = (RectTransform)transform;

        Image frame = MakeImage("Frame", box, frameSprite, Color.white);
        frame.type = frameSprite && frameSprite.border != Vector4.zero
            ? Image.Type.Sliced
            : Image.Type.Simple;
        Stretch(frame.rectTransform);

        // The screen clips what's drawn on it (ripples never spill onto the frame).
        _screen = MakeLayer("Screen", box);
        _screen.offsetMin = new Vector2(screenPadding.x, screenPadding.w);
        _screen.offsetMax = new Vector2(-screenPadding.z, -screenPadding.y);
        _screen.gameObject.AddComponent<RectMask2D>();

        MakeTiled("Grid", _screen, gridTile);
        _rippleLayer = MakeLayer("Ripples", _screen);
        MakeTiled("Scanlines", _screen, scanlineTile);
        MakeBrackets();
        MakeSmall("North", _screen, northSprite, new Vector2(0.5f, 1f),
            new Vector2(0f, -4f));
        MakeSmall("Crosshair", _screen, crosshairSprite,
            new Vector2(0.5f, 0.5f), Vector2.zero);
        _blipLayer = MakeLayer("Blips", _screen);

        Image player = MakeImage("Player", _screen, playerSprite, playerColour);
        _playerIcon = player.rectTransform;
        _playerIcon.sizeDelta = new Vector2(playerSize, playerSize);

        // Outside the screen: ruler ticks down the left, signal top right, text.
        if (rulerTile)
        {
            Image ruler = MakeImage("Ruler", box, rulerTile, Color.white);
            ruler.type = Image.Type.Tiled;
            RectTransform rect = ruler.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = new Vector2(4f, screenPadding.w);
            rect.offsetMax
                = new Vector2(4f + rulerTile.rect.width, -screenPadding.y);
        }

        MakeSmall("Signal", box, signalSprite, new Vector2(1f, 1f),
            new Vector2(-8f, -5f));

        TMP_Text label
            = MakeText("Label", box, TextAlignmentOptions.MidlineLeft);
        label.text = "RADAR";
        label.color = textColour;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(0f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(labelArea.x, -labelArea.y);
        labelRect.sizeDelta = new Vector2(labelArea.z, labelArea.w);

        // Right: the timer in its own box. Left: the wave text, stopping short of it.
        const float gap = 8f;
        const float leftEdge = 12f;
        const float rightEdge = 16f;
        _readoutRight = MakeReadout("ReadoutRight", box,
            TextAlignmentOptions.MidlineRight,
            new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-rightEdge - readoutRightWidth, 2f),
            new Vector2(-rightEdge, readoutHeight - 2f));
        _readoutLeft = MakeReadout("ReadoutLeft", box,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(leftEdge, 2f),
            new Vector2(-rightEdge - readoutRightWidth - gap,
                readoutHeight - 2f));
    }

    private void LateUpdate()
    {
        UpdateReadout();
        _iconsUsed = 0;
        if (!FindPlayer())
        {
            HideUnusedIcons();
            HideRings();
            return;
        }

        Vector2 centre = _player.position;
        Vector2 half = _screen.rect.size / 2f -
                       new Vector2(edgeInset, edgeInset);

        // The same scale both ways, so distances aren't squashed on a wide screen.
        float pixelsPerUnit = Mathf.Min(half.x, half.y) / range;

        _playerIcon.anchoredPosition = Vector2.zero;
        _playerIcon.localRotation
            = Quaternion.Euler(0f, 0f, _player.eulerAngles.z);

        UpdateRipples(Mathf.Max(half.x, half.y) + edgeInset);

        // Enemies and quiet stations first, active stations last (drawn on top).
        DrawBlips(centre, half, pixelsPerUnit, activeStations: false);
        DrawBlips(centre, half, pixelsPerUnit, activeStations: true);
        HideUnusedIcons();
    }

    private void DrawBlips(
        Vector2 centre,
        Vector2 half,
        float pixelsPerUnit,
        bool activeStations)
    {
        foreach (RadarBlip blip in RadarBlip.All)
        {
            bool isActiveStation
                = blip.Kind == RadarBlipKind.Station && blip.Active;
            if (isActiveStation != activeStations)
            {
                continue;
            }

            Vector2 offset = ((Vector2)blip.transform.position - centre) *
                             pixelsPerUnit;
            bool inRange = Mathf.Abs(offset.x) <= half.x &&
                           Mathf.Abs(offset.y) <= half.y;
            if (!inRange)
            {
                if (!isActiveStation)
                {
                    continue;
                }

                // Out of range: slide it back along its direction to the edge.
                offset *= Mathf.Min(half.x / Mathf.Abs(offset.x),
                    half.y / Mathf.Abs(offset.y));
            }

            Image icon = NextIcon();
            icon.rectTransform.anchoredPosition = offset;
            Style(icon, blip);
        }
    }

    private void Style(Image icon, RadarBlip blip)
    {
        float size;
        switch (blip.Kind)
        {
            case RadarBlipKind.Station when blip.Active:
                icon.sprite = stationSprite;
                icon.color = blip.Colour;
                size = activeStationSize * Pulse(blip);
                break;
            case RadarBlipKind.Station:
                icon.sprite = stationSprite;
                icon.color = quietStationColour;
                size = quietStationSize;
                break;
            case RadarBlipKind.Elite:
                icon.sprite = enemySprite;
                icon.color = enemyColour;
                size = eliteSize;
                break;
            default:
                icon.sprite = enemySprite;
                icon.color = enemyColour;
                size = enemySize;
                break;
        }

        icon.rectTransform.sizeDelta = new Vector2(size, size);
    }

    // Grows and shrinks for pulseSeconds after the station becomes active.
    private float Pulse(RadarBlip blip)
    {
        float age = Time.time - blip.ActiveSince;
        if (age >= pulseSeconds)
        {
            return 1f;
        }

        return 1f + 0.35f * Mathf.Abs(Mathf.Sin(age * Mathf.PI * 2f));
    }

    // Starts a ring every rippleInterval; each grows from the player to maxRadius
    // over rippleLifetime, fading as it goes.
    private void UpdateRipples(float maxRadius)
    {
        if (Time.time >= _nextRippleAt)
        {
            _nextRippleAt = Time.time + rippleInterval;
            StartRing();
        }

        for (int i = 0; i < _rings.Count; i++)
        {
            RadarRing ring = _rings[i];
            float age = (Time.time - _ringBornAt[i]) / rippleLifetime;
            if (age >= 1f)
            {
                ring.gameObject.SetActive(false);
                continue;
            }

            float diameter = 2f * maxRadius * age;
            ring.rectTransform.sizeDelta = new Vector2(diameter, diameter);
            Color colour = rippleColour;
            colour.a *= 1f - age;
            ring.color = colour;
        }
    }

    private void StartRing()
    {
        int free = _rings.FindIndex(ring => !ring.gameObject.activeSelf);
        if (free < 0)
        {
            GameObject go = new("Ring", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(RadarRing));
            go.transform.SetParent(_rippleLayer, false);
            RadarRing ring = go.GetComponent<RadarRing>();
            ring.raycastTarget = false;
            _rings.Add(ring);
            _ringBornAt.Add(0f);
            free = _rings.Count - 1;
        }

        _rings[free].Thickness = rippleThickness;
        _rings[free].gameObject.SetActive(true);
        _ringBornAt[free] = Time.time;
    }

    private void HideRings()
    {
        foreach (RadarRing ring in _rings)
        {
            ring.gameObject.SetActive(false);
        }
    }

    private bool FindPlayer()
    {
        if (!_player)
        {
            GameObject player = GameObject.FindWithTag("Player");
            _player = player ? player.transform : null;
        }

        _playerIcon.gameObject.SetActive(_player);
        return _player;
    }

    private Image NextIcon()
    {
        if (_iconsUsed == _icons.Count)
        {
            _icons.Add(MakeImage("Blip", _blipLayer, null, Color.white));
        }

        Image icon = _icons[_iconsUsed++];
        icon.gameObject.SetActive(true);
        return icon;
    }

    private void HideUnusedIcons()
    {
        for (int i = _iconsUsed; i < _icons.Count; i++)
        {
            _icons[i].gameObject.SetActive(false);
        }
    }

    // The readout under the screen: what the waves are doing now.
    private void UpdateReadout()
    {
        if (!_readoutLeft)
        {
            return;
        }

        if (!_waves)
        {
            _waves = FindAnyObjectByType<WaveManager>();
        }

        if (!_waves)
        {
            throw new ArgumentException("Could not find Wave Manager!");
        }

        WaveManager.WavePhase phase
            = _waves ? _waves.Phase : WaveManager.WavePhase.NotStarted;
        int wave = _waves ? _waves.WaveNumber : 0;
        int number = phase switch
        {
            WaveManager.WavePhase.Waiting or WaveManager.WavePhase.Spawning =>
                _waves.SecondsLeft,
            WaveManager.WavePhase.Clearing => _waves.EnemiesLeft,
            _                              => 0,
        };

        if (phase == _shownPhase && wave == _shownWave &&
            number == _shownNumber)
        {
            return;
        }

        _shownPhase = phase;
        _shownWave = wave;
        _shownNumber = number;

        string dim = ColorUtility.ToHtmlStringRGBA(dimTextColour);
        string waveTag = $"<color=#{dim}>WAVE {wave}</color>";
        string waveName = _waves && _waves.CurrentWaveName != null
            ? _waves.CurrentWaveName.ToUpperInvariant()
            : string.Empty;

        (string left, string right) = phase switch
        {
            WaveManager.WavePhase.Waiting => (
                $"<color=#{dim}>NEXT WAVE</color>", Clock(number)),
            WaveManager.WavePhase.Spawning => ($"{waveTag}<space=10>{waveName}",
                Clock(number)),
            WaveManager.WavePhase.Clearing => ($"{waveTag}<space=10>CLEAR",
                $"{number} LEFT"),
            WaveManager.WavePhase.AllCleared => ("ALL WAVES CLEAR",
                string.Empty),
            _ => ($"<color=#{dim}>STANDBY</color>", string.Empty),
        };

        _readoutLeft.text = left;
        _readoutRight.text = right;
    }

    private static string Clock(int seconds) =>
        $"{seconds / 60}:{seconds % 60:00}";

    // The four corner brackets just inside the screen.
    private void MakeBrackets()
    {
        if (!bracketSprite)
        {
            return;
        }

        Vector2[] corners =
            { new(0f, 1f), new(1f, 1f), new(0f, 0f), new(1f, 0f), };
        foreach (Vector2 corner in corners)
        {
            Image bracket = MakeImage("Bracket", _screen, bracketSprite,
                Color.white);
            RectTransform rect = bracket.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = bracketSprite.rect.size;
            rect.anchoredPosition = new Vector2(corner.x < 0.5f ? 3f : -3f,
                corner.y > 0.5f ? -3f : 3f);
            // The sprite is the top-left one: mirror it for the other corners.
            rect.localScale = new Vector3(corner.x < 0.5f ? 1f : -1f,
                corner.y > 0.5f ? 1f : -1f, 1f);
        }
    }

    private TMP_Text MakeReadout(
        string objectName,
        RectTransform box,
        TextAlignmentOptions alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        TMP_Text text = MakeText(objectName, box, alignment);
        text.color = textColour;
        text.fontSizeMax = readoutMaxFontSize;
        text.characterSpacing = readoutLetterSpacing;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return text;
    }

    private TMP_Text MakeText(
        string objectName,
        Transform parent,
        TextAlignmentOptions alignment)
    {
        GameObject go = new(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font)
        {
            text.font = font;
        }

        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = 22f;
        text.raycastTarget = false;
        return text;
    }

    private static void MakeTiled(
        string objectName,
        RectTransform parent,
        Sprite tile)
    {
        if (!tile)
        {
            return;
        }

        Image image = MakeImage(objectName, parent, tile, Color.white);
        image.type = Image.Type.Tiled;
        Stretch(image.rectTransform);
    }

    private static void MakeSmall(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Vector2 anchor,
        Vector2 position)
    {
        if (!sprite)
        {
            return;
        }

        Image image = MakeImage(objectName, parent, sprite, Color.white);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = sprite.rect.size;
    }

    private static RectTransform MakeLayer(string objectName, Transform parent)
    {
        RectTransform layer = new GameObject(objectName, typeof(RectTransform))
            .GetComponent<RectTransform>();
        layer.SetParent(parent, false);
        Stretch(layer);
        return layer;
    }

    private static Image MakeImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Color colour)
    {
        GameObject go = new(objectName, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
}
