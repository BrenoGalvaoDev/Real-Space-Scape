using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceScape.Services
{
    public enum ControlMode
    {
        FixedJoystick = 0,
        DynamicJoystick = 1,
        DirectDrag = 2
    }

    [Serializable]
    public sealed class PlayerSettingsData
    {
        public ControlMode controlMode = ControlMode.DynamicJoystick;
        [Range(0.1f, 3f)] public float sensitivity = 1f;
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.7f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        public string languageCode = "pt-BR";
    }

    [Serializable]
    public sealed class SeasonProgressData
    {
        public int seasonId = 0;
        public int level = 1;
        public int xp = 0;
        public bool premiumUnlocked = false;
        public List<string> claimedFreeRewardIds = new List<string>();
        public List<string> claimedPremiumRewardIds = new List<string>();
    }

    /// <summary>
    /// Dados persistentes do jogador. Todos os campos sao serializaveis pelo JsonUtility.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfileData
    {
        public int schemaVersion = 2;
        public string localPlayerId = string.Empty;
        public string googlePlayerId = string.Empty;
        public string displayName = "Guest";
        public bool isGuest = true;

        public long coins = 0L;
        public int totalRuns = 0;
        public long bestScore = 0L;
        public float totalPlayTimeSeconds = 0f;
        public long savedAtUtcTicks = 0L;
        public long pendingLeaderboardScore = 0L;

        public PlayerSettingsData settings = new PlayerSettingsData();
        public SeasonProgressData season = new SeasonProgressData();

        public List<string> ownedItemIds = new List<string>();
        public string equippedShipSkinId = "ship_default";
        public string equippedAsteroidSkinId = "asteroid_default";
        public string equippedBackgroundId = "background_default";
    }

    /// <summary>
    /// Mantem uma copia do perfil em memoria e centraliza as regras de negocio.
    /// Nao acessa arquivos nem APIs externas.
    /// </summary>
    public sealed class PlayerProfileService
    {
        public event Action Changed;

        public PlayerProfileData Data { get; private set; }

        public PlayerProfileService()
        {
            Data = CreateNewData();
        }

        public static PlayerProfileData CreateNewData()
        {
            return new PlayerProfileData
            {
                localPlayerId = Guid.NewGuid().ToString("N"),
                googlePlayerId = string.Empty,
                displayName = "Guest",
                isGuest = true,
                settings = new PlayerSettingsData(),
                season = new SeasonProgressData(),
                ownedItemIds = new List<string>
                {
                    "ship_default",
                    "asteroid_default",
                    "background_default"
                },
                equippedShipSkinId = "ship_default",
                equippedAsteroidSkinId = "asteroid_default",
                equippedBackgroundId = "background_default"
            };
        }

        public void Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                Data = CreateNewData();
                return;
            }

            try
            {
                PlayerProfileData loaded = JsonUtility.FromJson<PlayerProfileData>(json);
                Data = loaded ?? CreateNewData();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[PlayerProfileService] Save local invalido. Criando perfil novo. {exception.Message}");
                Data = CreateNewData();
            }

            EnsureDefaults();
        }

        public void Replace(PlayerProfileData data)
        {
            Data = data ?? CreateNewData();
            EnsureDefaults();
            Changed?.Invoke();
        }

        public string Serialize()
        {
            Data.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            return JsonUtility.ToJson(Data);
        }

        public void SetGoogleIdentity(string playerId, string displayName)
        {
            if (string.IsNullOrWhiteSpace(playerId))
            {
                return;
            }

            Data.googlePlayerId = playerId;
            Data.isGuest = false;

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                Data.displayName = displayName;
            }

            MarkChanged();
        }

        public void SetGuestIdentity()
        {
            Data.isGuest = true;
            Data.googlePlayerId = string.Empty;
            Data.displayName = "Guest";
            MarkChanged();
        }

        public void AddCoins(long amount)
        {
            if (amount <= 0L)
            {
                return;
            }

            Data.coins = Math.Max(0L, Data.coins + amount);
            MarkChanged();
        }

        public bool TrySpendCoins(long amount)
        {
            if (amount < 0L || Data.coins < amount)
            {
                return false;
            }

            Data.coins -= amount;
            MarkChanged();
            return true;
        }

        public void RegisterRun(RunResult result)
        {
            Data.totalRuns++;
            Data.bestScore = Math.Max(Data.bestScore, result.Score);
            Data.totalPlayTimeSeconds += Mathf.Max(0f, result.DurationSeconds);

            if (result.CoinsEarned > 0)
            {
                Data.coins = Math.Max(0L, Data.coins + result.CoinsEarned);
            }

            MarkChanged();
        }

        public void UpdateSettings(PlayerSettingsData settings)
        {
            Data.settings = settings ?? new PlayerSettingsData();
            EnsureDefaults();
            MarkChanged();
        }

        public bool OwnsItem(string itemId)
        {
            return !string.IsNullOrWhiteSpace(itemId) && Data.ownedItemIds.Contains(itemId);
        }

        public void EnsureOwnedItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || Data.ownedItemIds.Contains(itemId))
            {
                return;
            }

            Data.ownedItemIds.Add(itemId);
            MarkChanged();
        }

        public void EquipShipSkin(string itemId)
        {
            if (!OwnsItem(itemId))
            {
                return;
            }

            Data.equippedShipSkinId = itemId;
            MarkChanged();
        }

        public void EquipAsteroidSkin(string itemId)
        {
            if (!OwnsItem(itemId))
            {
                return;
            }

            Data.equippedAsteroidSkinId = itemId;
            MarkChanged();
        }

        public void EquipBackground(string itemId)
        {
            if (!OwnsItem(itemId))
            {
                return;
            }

            Data.equippedBackgroundId = itemId;
            MarkChanged();
        }

        public void SetPendingLeaderboardScore(long score)
        {
            Data.pendingLeaderboardScore = Math.Max(Data.pendingLeaderboardScore, Math.Max(0L, score));
            MarkChanged();
        }

        public void ClearPendingLeaderboardScore()
        {
            if (Data.pendingLeaderboardScore == 0L)
            {
                return;
            }

            Data.pendingLeaderboardScore = 0L;
            MarkChanged();
        }

        public bool HasMeaningfulProgress()
        {
            bool ownsNonDefaultItem = Data.ownedItemIds.Exists(itemId =>
                itemId != "ship_default"
                && itemId != "asteroid_default"
                && itemId != "background_default");

            return Data.totalRuns > 0
                   || Data.bestScore > 0L
                   || Data.coins > 0L
                   || ownsNonDefaultItem
                   || Data.season.premiumUnlocked;
        }

        public void MarkChanged()
        {
            Changed?.Invoke();
        }

        private void EnsureDefaults()
        {
            if (Data.schemaVersion <= 0)
            {
                Data.schemaVersion = 1;
            }

            if (string.IsNullOrWhiteSpace(Data.localPlayerId))
            {
                Data.localPlayerId = Guid.NewGuid().ToString("N");
            }

            if (string.IsNullOrWhiteSpace(Data.googlePlayerId))
            {
                Data.googlePlayerId = string.Empty;
            }

            if (string.IsNullOrWhiteSpace(Data.displayName))
            {
                Data.displayName = Data.isGuest ? "Guest" : "Player";
            }

            Data.settings = Data.settings ?? new PlayerSettingsData();

            if (Data.schemaVersion < 2)
            {
                Data.settings.masterVolume = 1f;

                if (string.IsNullOrWhiteSpace(Data.settings.languageCode))
                {
                    Data.settings.languageCode = "pt-BR";
                }

                Data.schemaVersion = 2;
            }

            Data.settings.sensitivity = Mathf.Clamp(Data.settings.sensitivity, 0.1f, 3f);
            Data.settings.masterVolume = Mathf.Clamp01(Data.settings.masterVolume);
            Data.settings.musicVolume = Mathf.Clamp01(Data.settings.musicVolume);
            Data.settings.sfxVolume = Mathf.Clamp01(Data.settings.sfxVolume);

            if (string.IsNullOrWhiteSpace(Data.settings.languageCode))
            {
                Data.settings.languageCode = "pt-BR";
            }

            Data.season = Data.season ?? new SeasonProgressData();
            Data.ownedItemIds = Data.ownedItemIds ?? new List<string>();

            if (!Data.ownedItemIds.Contains("ship_default"))
            {
                Data.ownedItemIds.Add("ship_default");
            }

            if (!Data.ownedItemIds.Contains("asteroid_default"))
            {
                Data.ownedItemIds.Add("asteroid_default");
            }

            if (!Data.ownedItemIds.Contains("background_default"))
            {
                Data.ownedItemIds.Add("background_default");
            }

            Data.season.claimedFreeRewardIds = Data.season.claimedFreeRewardIds ?? new List<string>();
            Data.season.claimedPremiumRewardIds = Data.season.claimedPremiumRewardIds ?? new List<string>();

            if (string.IsNullOrWhiteSpace(Data.equippedShipSkinId))
            {
                Data.equippedShipSkinId = "ship_default";
            }

            if (string.IsNullOrWhiteSpace(Data.equippedAsteroidSkinId))
            {
                Data.equippedAsteroidSkinId = "asteroid_default";
            }

            if (string.IsNullOrWhiteSpace(Data.equippedBackgroundId))
            {
                Data.equippedBackgroundId = "background_default";
            }
        }
    }
}
