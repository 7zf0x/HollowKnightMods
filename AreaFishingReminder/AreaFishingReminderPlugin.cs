using System;
using BepInEx;
using BepInEx.Configuration;
using GlobalEnums;
using UnityEngine;

namespace AreaFishingReminder;

[BepInAutoPlugin(id: "AreaFishingReminder")]
public partial class AreaFishingReminderPlugin : BaseUnityPlugin
{
    private const float InventoryPaneRefreshSeconds = 0.25f;

    private ConfigEntry<bool> _enabled = null!;
    private ConfigEntry<float> _proximityDistance = null!;
    private ConfigEntry<int> _fontSize = null!;
    private ConfigEntry<float> _opacity = null!;
    private ConfigEntry<bool> _showSpecialLureHint = null!;
    private ConfigEntry<KeyboardShortcut> _toggleOverlayKey = null!;

    private FishingSpotScanner _scanner = null!;
    private FishingSpotOverlay _overlay = null!;
    private FishingSpotInfo? _currentSpot;
    private float _nextScanTime;
    private bool _hiddenByHotkey;
    private bool _preloadRequested;
    private bool _gameMenuOpen;
    private InventoryPaneBase[] _inventoryPanes = Array.Empty<InventoryPaneBase>();
    private float _nextInventoryPaneRefreshTime;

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

        _showSpecialLureHint = Config.Bind(
            "UI",
            "ShowLureRequirement",
            true,
            "Show original in-game special lure icons after fish names and a titled legend when present.");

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

        _gameMenuOpen = IsGameMenuOpen();
        if (_gameMenuOpen)
        {
            _overlay.Release();
        }

        _overlay.Tick(Time.unscaledDeltaTime, _showSpecialLureHint.Value);

        if (_gameMenuOpen || Time.unscaledTime < _nextScanTime)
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
        if (!_enabled.Value || _hiddenByHotkey || _gameMenuOpen || !_overlay.IsActive)
        {
            return;
        }

        _overlay.Draw(
            _fontSize.Value,
            _opacity.Value,
            _showSpecialLureHint.Value);
    }

    private bool IsGameMenuOpen()
    {
        UIManager? uiManager = UIManager.instance;
        if (uiManager != null
            && (uiManager.uiState == UIState.PAUSED || uiManager.uiState == UIState.OPTIONS))
        {
            return true;
        }

        GameManager? gameManager = GameManager.SilentInstance;
        if (gameManager != null && gameManager.IsGamePaused())
        {
            return true;
        }

        return IsInventoryPaneOpen();
    }

    private bool IsInventoryPaneOpen()
    {
        if (Time.unscaledTime >= _nextInventoryPaneRefreshTime)
        {
            _inventoryPanes = UnityEngine.Object.FindObjectsByType<InventoryPaneBase>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            _nextInventoryPaneRefreshTime = Time.unscaledTime + InventoryPaneRefreshSeconds;
        }

        for (int i = 0; i < _inventoryPanes.Length; i++)
        {
            InventoryPaneBase pane = _inventoryPanes[i];
            if (pane != null && pane.isActiveAndEnabled && pane.IsPaneActive)
            {
                return true;
            }
        }

        return false;
    }

    private void OnDestroy()
    {
        _overlay?.Dispose();
    }
}
