using System;
using System.IO;
using System.Text;
using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace SpaceScape.Services
{
    public enum CloudSyncStatus
    {
        NotAvailable = 0,
        Idle = 1,
        Loading = 2,
        Saving = 3,
        Success = 4,
        Failed = 5
    }

    public sealed class CloudReadResult
    {
        public bool Success;
        public bool HasCloudSave;
        public string Json;
        public string Error;

        public static CloudReadResult Ok(string json)
        {
            return new CloudReadResult
            {
                Success = true,
                HasCloudSave = !string.IsNullOrWhiteSpace(json),
                Json = json,
                Error = null
            };
        }

        public static CloudReadResult Fail(string error)
        {
            return new CloudReadResult
            {
                Success = false,
                HasCloudSave = false,
                Json = null,
                Error = error
            };
        }
    }

    /// <summary>
    /// Save local primeiro, nuvem depois. A nuvem usa o Saved Games do Play Games Services.
    /// </summary>
    public sealed class SaveService
    {
        public const string CloudFileName = "space_scape_profile_v1";
        public const string LocalFileName = "space_scape_profile.json";

        private readonly string _localPath;

        public CloudSyncStatus Status { get; private set; } = CloudSyncStatus.Idle;
        public event Action<CloudSyncStatus> StatusChanged;

        public SaveService()
        {
            _localPath = Path.Combine(Application.persistentDataPath, LocalFileName);
        }

        public bool LoadLocal(out string json)
        {
            json = null;

            try
            {
                if (!File.Exists(_localPath))
                {
                    return false;
                }

                json = File.ReadAllText(_localPath);
                return !string.IsNullOrWhiteSpace(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[SaveService] Falha ao ler save local: {exception.Message}");
                return false;
            }
        }

        public bool SaveLocal(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                string directory = Path.GetDirectoryName(_localPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string temporaryPath = _localPath + ".tmp";
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                File.Copy(temporaryPath, _localPath, true);
                File.Delete(temporaryPath);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SaveService] Falha ao salvar progresso local: {exception.Message}");
                return false;
            }
        }

        public void LoadCloud(Action<CloudReadResult> callback)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!PlayGamesPlatform.Instance.IsAuthenticated())
            {
                SetStatus(CloudSyncStatus.NotAvailable);
                callback?.Invoke(CloudReadResult.Fail("Jogador nao autenticado no Play Games Services."));
                return;
            }

            SetStatus(CloudSyncStatus.Loading);

            try
            {
                ISavedGameClient client = PlayGamesPlatform.Instance.SavedGame;
                client.OpenWithAutomaticConflictResolution(
                    CloudFileName,
                    DataSource.ReadCacheOrNetwork,
                    ConflictResolutionStrategy.UseMostRecentlySaved,
                    (openStatus, metadata) =>
                    {
                        if (openStatus != SavedGameRequestStatus.Success || metadata == null)
                        {
                            SetStatus(CloudSyncStatus.Failed);
                            callback?.Invoke(CloudReadResult.Fail($"Falha ao abrir save da nuvem: {openStatus}"));
                            return;
                        }

                        client.ReadBinaryData(metadata, (readStatus, data) =>
                        {
                            if (readStatus != SavedGameRequestStatus.Success)
                            {
                                SetStatus(CloudSyncStatus.Failed);
                                callback?.Invoke(CloudReadResult.Fail($"Falha ao ler save da nuvem: {readStatus}"));
                                return;
                            }

                            string json = data != null && data.Length > 0
                                ? Encoding.UTF8.GetString(data)
                                : null;

                            SetStatus(CloudSyncStatus.Success);
                            callback?.Invoke(CloudReadResult.Ok(json));
                        });
                    });
            }
            catch (Exception exception)
            {
                SetStatus(CloudSyncStatus.Failed);
                callback?.Invoke(CloudReadResult.Fail(exception.Message));
            }
#else
            SetStatus(CloudSyncStatus.NotAvailable);
            callback?.Invoke(CloudReadResult.Fail("Saved Games disponivel apenas em build Android autenticado."));
#endif
        }

        public void SaveCloud(string json, float totalPlayTimeSeconds, Action<bool> callback)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                callback?.Invoke(false);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!PlayGamesPlatform.Instance.IsAuthenticated())
            {
                SetStatus(CloudSyncStatus.NotAvailable);
                callback?.Invoke(false);
                return;
            }

            SetStatus(CloudSyncStatus.Saving);

            try
            {
                byte[] data = new UTF8Encoding(false).GetBytes(json);
                ISavedGameClient client = PlayGamesPlatform.Instance.SavedGame;

                client.OpenWithAutomaticConflictResolution(
                    CloudFileName,
                    DataSource.ReadCacheOrNetwork,
                    ConflictResolutionStrategy.UseMostRecentlySaved,
                    (openStatus, metadata) =>
                    {
                        if (openStatus != SavedGameRequestStatus.Success || metadata == null)
                        {
                            SetStatus(CloudSyncStatus.Failed);
                            callback?.Invoke(false);
                            return;
                        }

                        SavedGameMetadataUpdate metadataUpdate = new SavedGameMetadataUpdate.Builder()
                            .WithUpdatedDescription("Space Scape player profile")
                            .WithUpdatedPlayedTime(TimeSpan.FromSeconds(Mathf.Max(0f, totalPlayTimeSeconds)))
                            .Build();

                        client.CommitUpdate(metadata, metadataUpdate, data, (commitStatus, _) =>
                        {
                            bool success = commitStatus == SavedGameRequestStatus.Success;
                            SetStatus(success ? CloudSyncStatus.Success : CloudSyncStatus.Failed);
                            callback?.Invoke(success);
                        });
                    });
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[SaveService] Falha ao salvar na nuvem: {exception.Message}");
                SetStatus(CloudSyncStatus.Failed);
                callback?.Invoke(false);
            }
#else
            SetStatus(CloudSyncStatus.NotAvailable);
            callback?.Invoke(false);
#endif
        }

        private void SetStatus(CloudSyncStatus status)
        {
            Status = status;
            StatusChanged?.Invoke(status);
        }
    }
}
