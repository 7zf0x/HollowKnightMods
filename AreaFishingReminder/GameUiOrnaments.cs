using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.U2D;

namespace AreaFishingReminder;

internal sealed class GameUiOrnaments : IDisposable
{
    private const string BundleName = "titlefleurs.spriteatlas.bundle";
    private const string TopOrnamentPrefix = "pause_top_fleur";
    private const string BottomOrnamentPrefix = "bottom_fleur";
    private const int OrnamentFrameCount = 9;

    private static readonly string[] RequiredSprites = CreateRequiredSprites();

    private readonly ManualLogSource _log;
    private readonly Dictionary<string, Sprite> _sprites = new(StringComparer.Ordinal);

    private AsyncOperationHandle<IAssetBundleResource> _bundleHandle;
    private bool _hasBundleHandle;
    private bool _loadStarted;

    public GameUiOrnaments(ManualLogSource log)
    {
        _log = log;
    }

    public bool IsReady => _sprites.Count == RequiredSprites.Length;

    public void EnsureLoaded()
    {
        if (IsReady || _loadStarted)
        {
            return;
        }

        _loadStarted = true;

        if (TryUseLoadedSprites())
        {
            return;
        }

        string? bundleKey = FindBundleKey();
        if (string.IsNullOrEmpty(bundleKey))
        {
            _log.LogWarning(
                $"Could not find the in-game pause-menu ornament bundle '{BundleName}' in Addressables.");
            return;
        }

        _bundleHandle = Addressables.LoadAssetAsync<IAssetBundleResource>(bundleKey);
        _hasBundleHandle = true;
        _bundleHandle.Completed += OnBundleLoaded;
    }

    public bool TryGet(string spriteName, out Sprite? sprite)
    {
        EnsureLoaded();
        return _sprites.TryGetValue(spriteName, out sprite);
    }

    private bool TryUseLoadedSprites()
    {
        Sprite[] loadedSprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i = 0; i < loadedSprites.Length; i++)
        {
            Sprite sprite = loadedSprites[i];
            if (!IsRequiredSprite(sprite.name) || _sprites.ContainsKey(sprite.name))
            {
                continue;
            }

            _sprites[sprite.name] = sprite;
        }

        if (!IsReady)
        {
            _sprites.Clear();
            return false;
        }

        _log.LogInfo(
            $"Loaded in-game pause-menu ornaments from resident sprites ({_sprites.Count} sprites).");
        return true;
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
                if (internalId.IndexOf(BundleName, StringComparison.OrdinalIgnoreCase) >= 0)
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
            _log.LogWarning($"Failed to load the in-game pause-menu ornament bundle: {handle.Status}");
            return;
        }

        AssetBundle? bundle = handle.Result.GetAssetBundle();
        if (bundle == null)
        {
            _log.LogWarning("The in-game pause-menu ornament bundle handle returned no AssetBundle.");
            return;
        }

        SpriteAtlas[] atlases = bundle.LoadAllAssets<SpriteAtlas>();
        int atlasSpriteCount = 0;
        for (int i = 0; i < atlases.Length; i++)
        {
            SpriteAtlas atlas = atlases[i];
            atlasSpriteCount += atlas.spriteCount;
            for (int spriteIndex = 0; spriteIndex < RequiredSprites.Length; spriteIndex++)
            {
                string spriteName = RequiredSprites[spriteIndex];
                Sprite sprite = atlas.GetSprite(spriteName);
                if (sprite != null)
                {
                    _sprites[spriteName] = sprite;
                }
            }
        }

        if (IsReady)
        {
            _log.LogInfo(
                $"Loaded in-game pause-menu ornaments from '{BundleName}' "
                + $"({_sprites.Count} sprites, atlas total {atlasSpriteCount}).");
        }
        else
        {
            _log.LogWarning(
                $"Addressables bundle '{BundleName}' did not expose both pause-menu ornaments "
                + $"({_sprites.Count} found, {atlases.Length} atlases, "
                + $"{atlasSpriteCount} atlas sprites, {bundle.GetAllAssetNames().Length} assets).");
        }
    }

    private static bool IsRequiredSprite(string spriteName)
    {
        return Array.IndexOf(RequiredSprites, spriteName) >= 0;
    }

    private static string[] CreateRequiredSprites()
    {
        var sprites = new string[OrnamentFrameCount * 2];
        for (int i = 0; i < OrnamentFrameCount; i++)
        {
            sprites[i] = $"{TopOrnamentPrefix}{i:0000}";
            sprites[OrnamentFrameCount + i] = $"{BottomOrnamentPrefix}{i:0000}";
        }

        return sprites;
    }

    public void Dispose()
    {
        _sprites.Clear();

        if (_hasBundleHandle)
        {
            _hasBundleHandle = false;
            Addressables.Release(_bundleHandle);
        }
    }
}
