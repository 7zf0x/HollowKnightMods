using System;
using System.Collections.Generic;
using BepInEx.Logging;
using GlobalSettings;
using UnityEngine;

namespace AreaFishingReminder;

internal sealed class FishEntry
{
    public FishEntry(string displayName, Reelbug.LureTypes lureType, bool collected, Sprite? icon)
    {
        DisplayName = displayName;
        LureType = lureType;
        Collected = collected;
        Icon = icon;
    }

    public string DisplayName { get; }

    public Reelbug.LureTypes LureType { get; }

    public bool Collected { get; }

    public Sprite? Icon { get; }
}

internal sealed class FishingSpotInfo
{
    public FishingSpotInfo(ReelbugSource source, float distance, List<FishEntry> fish)
    {
        Source = source;
        Distance = distance;
        Fish = fish;

        int collectedCount = 0;
        for (int i = 0; i < fish.Count; i++)
        {
            if (fish[i].Collected)
            {
                collectedCount++;
            }
        }

        CollectedCount = collectedCount;
    }

    public ReelbugSource Source { get; }

    public float Distance { get; }

    public List<FishEntry> Fish { get; }

    public int CollectedCount { get; }
}

internal sealed class FishingSpotScanner
{
    private const float CurrentSpotExtraRange = 1.5f;
    private const float CurrentSpotPreference = 1.25f;

    private readonly ManualLogSource _log;
    private string? _lastError;

    public FishingSpotScanner(ManualLogSource log)
    {
        _log = log;
    }

    public FishingSpotInfo? Scan(FishingSpotInfo? currentSpot, float maxDistance)
    {
        try
        {
            GameManager? gameManager = GameManager.SilentInstance;
            if (gameManager == null || PlayerData.instance == null)
            {
                _lastError = null;
                return null;
            }

            string sceneName = gameManager.sceneName;
            if (IsNonGameplayScene(sceneName))
            {
                _lastError = null;
                return null;
            }

            HeroController? hero = HeroController.instance;
            if (hero == null)
            {
                hero = HeroController.SilentInstance;
            }

            if (hero == null)
            {
                _lastError = null;
                return null;
            }

            Vector3 heroPosition = hero.transform.position;
            ReelbugSource[] sources = UnityEngine.Object.FindObjectsByType<ReelbugSource>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            ReelbugGroup? fallbackGroup = null;
            bool fallbackResolved = false;
            FishingSpotInfo? bestSpot = null;
            float bestRank = float.PositiveInfinity;

            for (int i = 0; i < sources.Length; i++)
            {
                ReelbugSource source = sources[i];
                if (source == null || !source.isActiveAndEnabled || !source.CanCatchReelbug)
                {
                    continue;
                }

                bool isCurrent = currentSpot != null && ReferenceEquals(currentSpot.Source, source);
                float distance = DistanceToSource(source, heroPosition);
                float allowedDistance = maxDistance + (isCurrent ? CurrentSpotExtraRange : 0f);
                if (distance > allowedDistance)
                {
                    continue;
                }

                if (!fallbackResolved)
                {
                    fallbackGroup = ResolveFallbackGroup(gameManager);
                    fallbackResolved = true;
                }

                List<FishEntry> fish = BuildFishList(source, fallbackGroup);
                if (fish.Count == 0)
                {
                    continue;
                }

                float rank = distance - (isCurrent ? CurrentSpotPreference : 0f);
                if (bestSpot == null || rank < bestRank)
                {
                    bestSpot = new FishingSpotInfo(source, distance, fish);
                    bestRank = rank;
                }
            }

            _lastError = null;
            return bestSpot;
        }
        catch (Exception exception)
        {
            string error = exception.ToString();
            if (_lastError != error)
            {
                _lastError = error;
                _log.LogError($"Failed to scan nearby fishing spots: {exception}");
            }

            return null;
        }
    }

    private static bool IsNonGameplayScene(string? sceneName)
    {
        return string.IsNullOrEmpty(sceneName)
            || sceneName == "Menu_Title"
            || sceneName == "Quit_To_Menu"
            || sceneName.StartsWith("Pre_Menu", StringComparison.Ordinal);
    }

    private static ReelbugGroup? ResolveFallbackGroup(GameManager gameManager)
    {
        if (gameManager.gameMap == null)
        {
            return null;
        }

        return Reelbugs.GetGroupForMapZone(gameManager.gameMap.GetCurrentMapZone());
    }

    private static float DistanceToSource(ReelbugSource source, Vector3 heroPosition)
    {
        float bestDistance = float.PositiveInfinity;
        bool foundCollider = false;

        Collider2D[] colliders = source.GetComponentsInChildren<Collider2D>(false);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D collider = colliders[i];
            if (collider == null || !collider.enabled)
            {
                continue;
            }

            float distance = collider.bounds.SqrDistance(heroPosition);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                foundCollider = true;
            }
        }

        if (foundCollider)
        {
            return Mathf.Sqrt(bestDistance);
        }

        return Vector3.Distance(source.transform.position, heroPosition);
    }

    private static List<FishEntry> BuildFishList(ReelbugSource source, ReelbugGroup? fallbackGroup)
    {
        var fish = new List<FishEntry>();
        var seenReelbugs = new HashSet<Reelbug>();

        AddGroupFish(source.reelbugGroupPersistent, fish, seenReelbugs);
        if (source.reelbugGroup != null)
        {
            AddGroupFish(source.reelbugGroup, fish, seenReelbugs);
        }
        else
        {
            AddGroupFish(fallbackGroup, fish, seenReelbugs);
        }

        SortFishByDisplayNameLength(fish);
        return fish;
    }

    private static void SortFishByDisplayNameLength(List<FishEntry> fish)
    {
        for (int i = 1; i < fish.Count; i++)
        {
            FishEntry current = fish[i];
            int currentLength = current.DisplayName.Length;
            int insertIndex = i;
            while (insertIndex > 0 && fish[insertIndex - 1].DisplayName.Length > currentLength)
            {
                fish[insertIndex] = fish[insertIndex - 1];
                insertIndex--;
            }

            fish[insertIndex] = current;
        }
    }

    private static void AddGroupFish(
        ReelbugGroup? group,
        List<FishEntry> destination,
        HashSet<Reelbug> seenReelbugs)
    {
        if (group == null)
        {
            return;
        }

        ReelbugGroup.ReelbugProbability[]? probabilities = group.reelbugGroup;
        if (probabilities == null)
        {
            return;
        }

        for (int i = 0; i < probabilities.Length; i++)
        {
            ReelbugGroup.ReelbugProbability probability = probabilities[i];
            if (probability == null)
            {
                continue;
            }

            Reelbug? reelbug = probability.Reelbug;
            if (reelbug == null || !reelbug.ShowInCollection || !seenReelbugs.Add(reelbug))
            {
                continue;
            }

            CollectableItemReelbug? collectible = reelbug.GetCollectibleReelbug();
            if (collectible == null)
            {
                continue;
            }

            string displayName = collectible.GetDisplayName(CollectableItem.ReadSource.Inventory);
            if (string.IsNullOrWhiteSpace(displayName)
                || displayName.StartsWith("!!", StringComparison.Ordinal))
            {
                displayName = collectible.name;
            }

            bool collected = collectible.IsListedInCollection() || collectible.CollectedAmount > 0;
            destination.Add(new FishEntry(
                displayName.Trim(),
                reelbug.GetRequiredLureType(),
                collected,
                collectible.GetCollectionIcon()));
        }
    }
}
