using BepInEx.Logging;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace AreaFishingReminder;

internal sealed class GameUiFont : System.IDisposable
{
    private const string FontName = "TrajanPro-Bold";
    private const string BundleName = "fonts_assets_english.bundle";

    private readonly ManualLogSource _log;

    private Font? _font;
    private AsyncOperationHandle<IAssetBundleResource> _bundleHandle;
    private bool _hasBundleHandle;
    private bool _loadStarted;

    public GameUiFont(ManualLogSource log)
    {
        _log = log;
    }

    public void EnsureLoaded()
    {
        if (_font != null || _loadStarted)
        {
            return;
        }

        _loadStarted = true;

        if (TryUseLoadedFont())
        {
            return;
        }

        string? bundleKey = FindBundleKey();
        if (string.IsNullOrEmpty(bundleKey))
        {
            _log.LogWarning(
                $"Could not find the in-game UI font bundle '{BundleName}' in Addressables.");
            return;
        }

        _bundleHandle = Addressables.LoadAssetAsync<IAssetBundleResource>(bundleKey);
        _hasBundleHandle = true;
        _bundleHandle.Completed += OnBundleLoaded;
    }

    public Font? GetFont()
    {
        EnsureLoaded();
        return _font;
    }

    private bool TryUseLoadedFont()
    {
        Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
        for (int i = 0; i < fonts.Length; i++)
        {
            Font font = fonts[i];
            if (!string.Equals(font.name, FontName, System.StringComparison.Ordinal))
            {
                continue;
            }

            _font = font;
            _log.LogInfo($"Loaded in-game UI font '{FontName}' from resident fonts.");
            return true;
        }

        return false;
    }

    private static string? FindBundleKey()
    {
        foreach (var locator in Addressables.ResourceLocators)
        {
            foreach (var location in locator.AllLocations)
            {
                if (location.ResourceType != typeof(IAssetBundleResource))
                {
                    continue;
                }

                string internalId = location.InternalId ?? string.Empty;
                if (internalId.IndexOf(BundleName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return location.PrimaryKey?.ToString();
                }
            }
        }

        return null;
    }

    private void OnBundleLoaded(AsyncOperationHandle<IAssetBundleResource> handle)
    {
        if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
        {
            _log.LogWarning($"Failed to load the in-game UI font bundle: {handle.Status}");
            return;
        }

        AssetBundle? bundle = handle.Result.GetAssetBundle();
        if (bundle == null)
        {
            _log.LogWarning("The in-game UI font bundle handle returned no AssetBundle.");
            return;
        }

        Font[] fonts = bundle.LoadAllAssets<Font>();
        for (int i = 0; i < fonts.Length; i++)
        {
            if (string.Equals(fonts[i].name, FontName, System.StringComparison.Ordinal))
            {
                _font = fonts[i];
                _log.LogInfo($"Loaded in-game UI font '{FontName}' from '{BundleName}'.");
                return;
            }
        }

        _log.LogWarning($"Addressables bundle '{BundleName}' did not contain '{FontName}'.");
    }

    public void Dispose()
    {
        _font = null;

        if (_hasBundleHandle)
        {
            _hasBundleHandle = false;
            Addressables.Release(_bundleHandle);
        }
    }
}
