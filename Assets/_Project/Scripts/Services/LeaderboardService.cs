using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using UnityEngine.SocialPlatforms;
#endif

namespace SpaceScape.Services
{
    public enum LeaderboardPeriod
    {
        AllTime = 0,
        Daily = 1,
        Weekly = 2
    }

    public readonly struct LeaderboardEntry
    {
        public readonly int Rank;
        public readonly long Score;
        public readonly string PlayerId;
        public readonly string PlayerName;

        public LeaderboardEntry(int rank, long score, string playerId, string playerName)
        {
            Rank = rank;
            Score = score;
            PlayerId = playerId;
            PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName;
        }
    }

    /// <summary>
    /// Adaptador dos leaderboards do Play Games Services.
    /// Os IDs sao configurados no Inspector do AppBootstrap.
    /// </summary>
    public sealed class LeaderboardService
    {
        private readonly AuthenticationService _authentication;
        private readonly string _allTimeLeaderboardId;
        private readonly string _dailyLeaderboardId;
        private readonly string _weeklyLeaderboardId;

        public LeaderboardService(
            AuthenticationService authentication,
            string allTimeLeaderboardId,
            string dailyLeaderboardId,
            string weeklyLeaderboardId)
        {
            _authentication = authentication;
            _allTimeLeaderboardId = allTimeLeaderboardId;
            _dailyLeaderboardId = dailyLeaderboardId;
            _weeklyLeaderboardId = weeklyLeaderboardId;
        }

        public bool IsAvailable => _authentication != null && _authentication.IsAuthenticated;

        public void SubmitScore(long score, Action<bool> callback = null)
        {
            if (score <= 0L)
            {
                callback?.Invoke(false);
                return;
            }

            if (!IsAvailable)
            {
                callback?.Invoke(false);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            List<string> configuredIds = GetConfiguredIds();
            if (configuredIds.Count == 0)
            {
                Debug.LogWarning("[LeaderboardService] Nenhum leaderboard ID foi configurado.");
                callback?.Invoke(false);
                return;
            }

            int pending = configuredIds.Count;
            int failures = 0;

            Action<bool> onBoardCompleted = success =>
            {
                pending--;
                if (!success)
                {
                    failures++;
                }

                if (pending == 0)
                {
                    callback?.Invoke(failures == 0);
                }
            };

            foreach (string leaderboardId in configuredIds)
            {
                try
                {
                    PlayGamesPlatform.Instance.ReportScore(score, leaderboardId, onBoardCompleted);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"[LeaderboardService] Falha ao enviar score: {exception.Message}");
                    onBoardCompleted(false);
                }
            }
#else
            callback?.Invoke(false);
#endif
        }

        public void ShowAllLeaderboardsUI()
        {
            if (!IsAvailable)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            PlayGamesPlatform.Instance.ShowLeaderboardUI();
#endif
        }

        public void ShowLeaderboardUI(LeaderboardPeriod period)
        {
            if (!IsAvailable)
            {
                return;
            }

            string leaderboardId = GetLeaderboardId(period);
            if (string.IsNullOrWhiteSpace(leaderboardId))
            {
                Debug.LogWarning($"[LeaderboardService] Leaderboard {period} nao configurado.");
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            PlayGamesPlatform.Instance.ShowLeaderboardUI(leaderboardId);
#endif
        }

        public void LoadTopScores(LeaderboardPeriod period, int rowCount, Action<LeaderboardEntry[]> callback)
        {
            if (!IsAvailable)
            {
                callback?.Invoke(new LeaderboardEntry[0]);
                return;
            }

            string leaderboardId = GetLeaderboardId(period);
            if (string.IsNullOrWhiteSpace(leaderboardId))
            {
                callback?.Invoke(new LeaderboardEntry[0]);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                PlayGamesPlatform.Instance.LoadScores(
                    leaderboardId,
                    LeaderboardStart.TopScores,
                    Mathf.Clamp(rowCount, 1, 25),
                    LeaderboardCollection.Public,
                    GetTimeSpan(period),
                    data =>
                    {
                        if (data == null || !data.Valid || data.Scores == null || data.Scores.Length == 0)
                        {
                            callback?.Invoke(new LeaderboardEntry[0]);
                            return;
                        }

                        string[] userIds = new string[data.Scores.Length];
                        for (int i = 0; i < data.Scores.Length; i++)
                        {
                            userIds[i] = data.Scores[i].userID;
                        }

                        PlayGamesPlatform.Instance.LoadUsers(userIds, profiles =>
                        {
                            Dictionary<string, string> namesById = new Dictionary<string, string>();
                            if (profiles != null)
                            {
                                foreach (IUserProfile profile in profiles)
                                {
                                    if (profile != null && !string.IsNullOrEmpty(profile.id))
                                    {
                                        namesById[profile.id] = profile.userName;
                                    }
                                }
                            }

                            LeaderboardEntry[] entries = new LeaderboardEntry[data.Scores.Length];
                            for (int i = 0; i < data.Scores.Length; i++)
                            {
                                IScore score = data.Scores[i];
                                string playerName = namesById.TryGetValue(score.userID, out string name)
                                    ? name
                                    : "Player";

                                entries[i] = new LeaderboardEntry(
                                    score.rank,
                                    score.value,
                                    score.userID,
                                    playerName);
                            }

                            callback?.Invoke(entries);
                        });
                    });
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[LeaderboardService] Falha ao carregar ranking: {exception.Message}");
                callback?.Invoke(new LeaderboardEntry[0]);
            }
#else
            callback?.Invoke(new LeaderboardEntry[0]);
#endif
        }

        public string GetLeaderboardId(LeaderboardPeriod period)
        {
            switch (period)
            {
                case LeaderboardPeriod.Daily:
                    return _dailyLeaderboardId;
                case LeaderboardPeriod.Weekly:
                    return _weeklyLeaderboardId;
                default:
                    return _allTimeLeaderboardId;
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private LeaderboardTimeSpan GetTimeSpan(LeaderboardPeriod period)
        {
            switch (period)
            {
                case LeaderboardPeriod.Daily:
                    return LeaderboardTimeSpan.Daily;
                case LeaderboardPeriod.Weekly:
                    return LeaderboardTimeSpan.Weekly;
                default:
                    return LeaderboardTimeSpan.AllTime;
            }
        }
#endif

        private List<string> GetConfiguredIds()
        {
            List<string> ids = new List<string>();

            AddIfConfigured(ids, _allTimeLeaderboardId);
            AddIfConfigured(ids, _dailyLeaderboardId);
            AddIfConfigured(ids, _weeklyLeaderboardId);

            return ids;
        }

        private static void AddIfConfigured(List<string> ids, string id)
        {
            if (!string.IsNullOrWhiteSpace(id) && !ids.Contains(id))
            {
                ids.Add(id);
            }
        }
    }
}
