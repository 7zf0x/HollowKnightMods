using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.U2D;

namespace AreaFishingReminder;

internal sealed class GameUiLureIcons : IDisposable
{
    private const string BundleName = "inventory_patch.spriteatlas.bundle";
    private const string LavaSpriteName = "tiny_tool_icon_cast_reel_lava";
    private const string LifebloodSpriteName = "tiny_tool_icon_cast_reel_locket";

    private static readonly string[] RequiredSprites =
    {
        LavaSpriteName,
        LifebloodSpriteName
    };

    private readonly ManualLogSource _log;
    private readonly Dictionary<string, Sprite> _sprites = new(StringComparer.Ordinal);

    private AsyncOperationHandle<IAssetBundleResource> _bundleHandle;
    private bool _hasBundleHandle;
    private bool _loadStarted;

    public GameUiLureIcons(ManualLogSource log)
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

        if (TryCollectResidentSprites())
        {
            _log.LogInfo(
                $"Loaded in-game special lure icons from resident sprites ({_sprites.Count} sprites).");
            return;
        }

        string? bundleKey = FindBundleKey();
        if (string.IsNullOrEmpty(bundleKey))
        {
            _log.LogWarning(
                $"Could not find the in-game lure icon bundle '{BundleName}' in Addressables.");
            return;
        }

        _bundleHandle = Addressables.LoadAssetAsync<IAssetBundleResource>(bundleKey);
        _hasBundleHandle = true;
        _bundleHandle.Completed += OnBundleLoaded;
    }

    public Sprite? GetSprite(Reelbug.LureTypes lureType)
    {
        EnsureLoaded();

        string spriteName = lureType switch
        {
            Reelbug.LureTypes.Lava => LavaSpriteName,
            Reelbug.LureTypes.Lifeblood => LifebloodSpriteName,
            _ => string.Empty
        };

        if (spriteName.Length == 0)
        {
            return null;
        }

        return _sprites.TryGetValue(spriteName, out Sprite? sprite) ? sprite : null;
    }

    private bool TryCollectResidentSprites()
    {
        Sprite[] loadedSprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i = 0; i < loadedSprites.Length; i++)
        {
            Sprite sprite = loadedSprites[i];
            if (IsRequiredSprite(sprite.name))
            {
                _sprites[sprite.name] = sprite;
            }
        }

        return IsReady;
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
            _log.LogWarning($"Failed to load the in-game lure icon bundle: {handle.Status}");
            return;
        }

        AssetBundle? bundle = handle.Result.GetAssetBundle();
        if (bundle == null)
        {
            _log.LogWarning("The in-game lure icon bundle handle returned no AssetBundle.");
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
                if (_sprites.ContainsKey(spriteName))
                {
                    continue;
                }

                Sprite sprite = atlas.GetSprite(spriteName);
                if (sprite != null)
                {
                    _sprites[spriteName] = sprite;
                }
            }
        }

        if (!IsReady)
        {
            Sprite[] sprites = bundle.LoadAllAssets<Sprite>();
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (IsRequiredSprite(sprite.name))
                {
                    _sprites[sprite.name] = sprite;
                }
            }
        }

        if (IsReady)
        {
            _log.LogInfo(
                $"Loaded in-game special lure icons from '{BundleName}' "
                + $"({_sprites.Count} sprites, atlas total {atlasSpriteCount}).");
        }
        else
        {
            _log.LogWarning(
                $"Addressables bundle '{BundleName}' did not expose all special lure icons "
                + $"({_sprites.Count} found, {atlases.Length} atlases, "
                + $"{atlasSpriteCount} atlas sprites, {bundle.GetAllAssetNames().Length} assets).");
        }
    }

    private static bool IsRequiredSprite(string spriteName)
    {
        return Array.IndexOf(RequiredSprites, spriteName) >= 0;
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
