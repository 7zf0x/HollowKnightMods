using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace AreaFishingReminder;

[BepInAutoPlugin(id: "io.github.7zf0x.areafishingreminder")]
public partial class AreaFishingReminderPlugin : BaseUnityPlugin
{
    private ConfigEntry<bool> _enabled = null!;
    private ConfigEntry<float> _proximityDistance = null!;
    private ConfigEntry<int> _fontSize = null!;
    private ConfigEntry<float> _opacity = null!;
    private ConfigEntry<bool> _showLureRequirement = null!;
    private ConfigEntry<KeyboardShortcut> _toggleOverlayKey = null!;

    private FishingSpotScanner _scanner = null!;
    private FishingSpotOverlay _overlay = null!;
    private FishingSpotInfo? _currentSpot;
    private float _nextScanTime;
    private bool _hiddenByHotkey;
    private bool _preloadRequested;

    private void Awake()
    {
        _enabled = Config.Bind(
            "General",
            "Enabled",
            true,
            "Show the fishing-spot overlay when the player is near fishable water.");

        _proximityDistance = Config.Bind(
            "Detection",
            "ProximityDistance",
            8f,
            new ConfigDescription(
                "Distance in game units from the edge of a fishable water body at which the overlay appears.",
                new AcceptableValueRange<float>(1f, 30f)));

        _showLureRequirement = Config.Bind(
            "UI",
            "ShowLureRequirement",
            true,
            "Show the lure required by each fish: Basic, Lava, or Lifeblood.");

        _fontSize = Config.Bind(
            "UI",
            "FontSize",
            20,
            new ConfigDescription(
                "Base overlay font size at 1080p. The overlay scales with the game's vertical resolution.",
                new AcceptableValueRange<int>(12, 36)));

        _opacity = Config.Bind(
            "UI",
            "Opacity",
            0.88f,
            new ConfigDescription(
                "Opacity of the decorative overlay ornaments.",
                new AcceptableValueRange<float>(0.35f, 1f)));

        _toggleOverlayKey = Config.Bind(
            "Hotkeys",
            "ToggleOverlay",
            new KeyboardShortcut(KeyCode.F6),
            "Temporarily hide or show the overlay for the current session.");

        _scanner = new FishingSpotScanner(Logger);
        _overlay = new FishingSpotOverlay(Logger);

        Logger.LogInfo($"{Name} ({Id}) loaded. Press {_toggleOverlayKey.Value} to toggle the overlay.");
    }

    private void Update()
    {
        if (!_preloadRequested && Time.unscaledTime > 1f)
        {
            _preloadRequested = true;
            _overlay.Preload();
        }

        if (_toggleOverlayKey.Value.IsDown())
        {
            _hiddenByHotkey = !_hiddenByHotkey;
        }

        _overlay.Tick(Time.unscaledDeltaTime);

        if (Time.unscaledTime < _nextScanTime)
        {
            return;
        }

        _nextScanTime = Time.unscaledTime + 0.25f;
        FishingSpotInfo? nextSpot = _scanner.Scan(_currentSpot, _proximityDistance.Value);
        if (nextSpot != null)
        {
            _overlay.Acquire(nextSpot);
        }
        else if (_currentSpot != null)
        {
            _overlay.Release();
        }

        _currentSpot = nextSpot;
    }

    private void OnGUI()
    {
        if (!_enabled.Value || _hiddenByHotkey || !_overlay.IsActive)
        {
            return;
        }

        _overlay.Draw(
            _fontSize.Value,
            _opacity.Value,
            _showLureRequirement.Value);
    }

    private void OnDestroy()
    {
        _overlay?.Dispose();
    }
}
