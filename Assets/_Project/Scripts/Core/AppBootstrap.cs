using System;
using System.Collections;
using UnityEngine;
using SpaceScape.Services;

namespace SpaceScape.Core
{
    public sealed class CloudConflictInfo
    {
        public string LocalSummary { get; }
        public string CloudSummary { get; }
        public DateTime LocalSavedAtUtc { get; }
        public DateTime CloudSavedAtUtc { get; }

        public CloudConflictInfo(PlayerProfileData local, PlayerProfileData cloud)
        {
            LocalSummary = BuildSummary(local);
            CloudSummary = BuildSummary(cloud);
            LocalSavedAtUtc = new DateTime(local.savedAtUtcTicks, DateTimeKind.Utc);
            CloudSavedAtUtc = new DateTime(cloud.savedAtUtcTicks, DateTimeKind.Utc);
        }

        private static string BuildSummary(PlayerProfileData profile)
        {
            return $"Score: {profile.bestScore}, partidas: {profile.totalRuns}, moedas: {profile.coins}";
        }
    }

    /// <summary>
    /// Ponto unico de inicializacao do jogo. Deve ficar na cena 01_Authentication.
    /// Todos os servicos sao criados aqui e permanecem na memoria durante a sessao.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }

        [Header("Cenas")]
        [SerializeField] private string menuSceneName = "02_Menu";
        [SerializeField] private string gameplaySceneName = "03_Gameplay";
        [SerializeField] private bool autoLoadMenu = true;

        [Header("Sincronizacao")]
        [SerializeField] private float cloudSyncTimeoutSeconds = 15f;
        [SerializeField] private bool saveCloudOnPause = true;

        [Header("Leaderboards do Play Console")]
        [SerializeField] private string allTimeLeaderboardId = string.Empty;
        [SerializeField] private string dailyLeaderboardId = string.Empty;
        [SerializeField] private string weeklyLeaderboardId = string.Empty;

        public AuthenticationService Authentication { get; private set; }
        public PlayerProfileService Profile { get; private set; }
        public SaveService Save { get; private set; }
        public LeaderboardService Leaderboards { get; private set; }
        public SceneLoader SceneLoader { get; private set; }
        public GameSession GameSession { get; private set; }

        public bool IsInitialized { get; private set; }

        public event Action InitializationCompleted;
        public event Action<CloudConflictInfo> CloudConflictDetected;
        public event Action<bool> CloudConflictResolved;

        private Coroutine _initializationRoutine;
        private PlayerProfileData _pendingCloudProfile;
        private bool _isInitializing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (_initializationRoutine == null)
            {
                _initializationRoutine = StartCoroutine(InitializeRoutine());
            }
        }

        private void Update()
        {
            GameSession?.Tick(Time.deltaTime);
        }

        private IEnumerator InitializeRoutine()
        {
            _isInitializing = true;
            Save = new SaveService();
            Profile = new PlayerProfileService();

            string localJson = null;
            Save.LoadLocal(out localJson);
            Profile.Load(localJson);
            bool profileWasGuestBeforeAuthentication = Profile.Data.isGuest;
            SettingsService.InitializeFromProfile(Profile.Data.settings);
            LocalizationService.Initialize();
            Profile.Changed += OnProfileChanged;
            SettingsService.SettingsChanged += OnSettingsChanged;

            Authentication = new AuthenticationService();
            Authentication.AuthenticationChanged += OnAuthenticationChanged;

            Leaderboards = new LeaderboardService(
                Authentication,
                allTimeLeaderboardId,
                dailyLeaderboardId,
                weeklyLeaderboardId);

            SceneLoader = new SceneLoader();
            GameSession = new GameSession(10f);
            GameSession.RunCompleted += OnRunCompleted;

            AuthResult authResult = null;
            Authentication.AuthenticateAutomatically(result => authResult = result);
            yield return WaitUntil(() => authResult != null, cloudSyncTimeoutSeconds);
            ApplyAuthentication(authResult);

            if (Authentication.IsAuthenticated)
            {
                CloudReadResult cloudResult = null;
                Save.LoadCloud(result => cloudResult = result);
                yield return WaitUntil(() => cloudResult != null, cloudSyncTimeoutSeconds);
                _isInitializing = false;
                HandleCloudRead(cloudResult, profileWasGuestBeforeAuthentication);
            }

            _isInitializing = false;
            SubmitPendingLeaderboardScore();
            PersistLocal();

            IsInitialized = true;
            _initializationRoutine = null;
            InitializationCompleted?.Invoke();

            if (autoLoadMenu && !string.IsNullOrWhiteSpace(menuSceneName))
            {
                LoadMenu();
            }
        }

        private void ApplyAuthentication(AuthResult result)
        {
            if (result != null
                && result.Success
                && !result.UsedGuestFallback
                && result.Mode == AuthenticationMode.GooglePlayGames
                && !string.IsNullOrWhiteSpace(result.PlayerId))
            {
                Profile.SetGoogleIdentity(result.PlayerId, result.DisplayName);
            }
            else if (string.IsNullOrWhiteSpace(Profile.Data.googlePlayerId))
            {
                Profile.SetGuestIdentity();
            }
        }

        private void ApplyCurrentAuthenticationIdentity()
        {
            if (Authentication.IsAuthenticated && !string.IsNullOrWhiteSpace(Authentication.PlayerId))
            {
                Profile.SetGoogleIdentity(Authentication.PlayerId, Authentication.DisplayName);
            }
            else if (string.IsNullOrWhiteSpace(Profile.Data.googlePlayerId))
            {
                Profile.SetGuestIdentity();
            }
        }

        private void HandleCloudRead(CloudReadResult result, bool localWasGuest)
        {
            if (result == null || !result.Success)
            {
                if (result != null && !string.IsNullOrWhiteSpace(result.Error))
                {
                    Debug.LogWarning($"[AppBootstrap] Sincronizacao com a nuvem falhou: {result.Error}");
                }

                return;
            }

            if (!result.HasCloudSave)
            {
                SaveCloud();
                return;
            }

            PlayerProfileService cloudProfile = new PlayerProfileService();
            cloudProfile.Load(result.Json);

            bool localHasProgress = Profile.HasMeaningfulProgress();
            bool cloudHasProgress = cloudProfile.HasMeaningfulProgress();

            if (localWasGuest && localHasProgress && cloudHasProgress)
            {
                _pendingCloudProfile = cloudProfile.Data;
                CloudConflictDetected?.Invoke(new CloudConflictInfo(Profile.Data, cloudProfile.Data));
                return;
            }

            bool shouldUseCloud = !localHasProgress
                                  || cloudProfile.Data.savedAtUtcTicks > Profile.Data.savedAtUtcTicks;

            if (shouldUseCloud)
            {
                Profile.Replace(cloudProfile.Data);
                ApplyCurrentAuthenticationIdentity();
                PersistLocal();
            }
            else
            {
                SaveCloud();
            }
        }

        public void ResolveCloudConflict(bool useCloudProfile)
        {
            if (_pendingCloudProfile == null)
            {
                return;
            }

            if (useCloudProfile)
            {
                Profile.Replace(_pendingCloudProfile);
            }

            _pendingCloudProfile = null;
            ApplyCurrentAuthenticationIdentity();
            PersistLocal();
            SaveCloud();
            CloudConflictResolved?.Invoke(useCloudProfile);
        }

        private void OnAuthenticationChanged(AuthResult result)
        {
            if (Profile == null)
            {
                return;
            }

            bool profileWasGuest = Profile.Data.isGuest;
            ApplyAuthentication(result);

            if (_isInitializing)
            {
                return;
            }

            if (result != null && result.Success && !result.UsedGuestFallback)
            {
                PersistLocal();

                if (profileWasGuest)
                {
                    StartCoroutine(SyncCloudAfterAuthentication(true));
                }
                else
                {
                    SaveCloud();
                    SubmitPendingLeaderboardScore();
                }
            }
        }

        private IEnumerator SyncCloudAfterAuthentication(bool localWasGuest)
        {
            CloudReadResult cloudResult = null;
            Save.LoadCloud(result => cloudResult = result);
            yield return WaitUntil(() => cloudResult != null, cloudSyncTimeoutSeconds);
            HandleCloudRead(cloudResult, localWasGuest);
            SubmitPendingLeaderboardScore();
        }

        private void OnProfileChanged()
        {
            PersistLocal();
        }

        private void OnSettingsChanged()
        {
            if (Profile == null)
            {
                return;
            }

            Profile.Data.settings = SettingsService.ToProfileData();
            Profile.MarkChanged();
        }

        private void OnRunCompleted(RunResult result)
        {
            if (Profile == null)
            {
                return;
            }

            Profile.RegisterRun(result);

            if (result.Score > 0L)
            {
                if (Leaderboards.IsAvailable)
                {
                    Leaderboards.SubmitScore(result.Score, success =>
                    {
                        if (!success)
                        {
                            Profile.SetPendingLeaderboardScore(result.Score);
                        }
                    });
                }
                else
                {
                    Profile.SetPendingLeaderboardScore(result.Score);
                }
            }

            PersistLocal();
            SaveCloud();
        }

        private void SubmitPendingLeaderboardScore()
        {
            if (Profile == null || Leaderboards == null || !Leaderboards.IsAvailable)
            {
                return;
            }

            long pendingScore = Profile.Data.pendingLeaderboardScore;
            if (pendingScore <= 0L)
            {
                return;
            }

            Leaderboards.SubmitScore(pendingScore, success =>
            {
                if (success)
                {
                    Profile.ClearPendingLeaderboardScore();
                    PersistLocal();
                }
            });
        }

        public void LoadMenu()
        {
            if (!IsInitialized || string.IsNullOrWhiteSpace(menuSceneName))
            {
                return;
            }

            SceneLoader.LoadSceneAsync(menuSceneName);
        }

        public void LoadGameplay()
        {
            if (!IsInitialized || string.IsNullOrWhiteSpace(gameplaySceneName))
            {
                return;
            }

            StartCoroutine(LoadGameplayRoutine());
        }

        private IEnumerator LoadGameplayRoutine()
        {
            AsyncOperation operation = SceneLoader.LoadSceneAsync(gameplaySceneName);
            while (operation != null && !operation.isDone)
            {
                yield return null;
            }

            GameSession.StartRun();
        }

        public void PauseGame()
        {
            GameSession?.SetPaused(true);
        }

        public void ResumeGame()
        {
            GameSession?.SetPaused(false);
        }

        public void QuitRun()
        {
            if (GameSession != null && GameSession.IsRunning)
            {
                GameSession.EndRun();
            }

            LoadMenu();
        }

        public void PersistLocal()
        {
            if (Profile == null || Save == null)
            {
                return;
            }

            Save.SaveLocal(Profile.Serialize());
        }

        public void SaveCloud()
        {
            if (_isInitializing || Profile == null || Save == null || Authentication == null)
            {
                return;
            }

            if (!Authentication.IsAuthenticated)
            {
                return;
            }

            Save.SaveCloud(
                Profile.Serialize(),
                Profile.Data.totalPlayTimeSeconds,
                success =>
                {
                    if (!success)
                    {
                        Debug.LogWarning("[AppBootstrap] Nao foi possivel sincronizar o save com a nuvem.");
                    }
                });
        }

        private IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds)
        {
            float timeout = Time.realtimeSinceStartup + Mathf.Max(0.1f, timeoutSeconds);
            while (!condition() && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!IsInitialized)
            {
                return;
            }

            PersistLocal();

            if (paused && saveCloudOnPause)
            {
                SaveCloud();
            }
        }

        private void OnApplicationQuit()
        {
            PersistLocal();
        }

        private void OnDestroy()
        {
            if (Profile != null)
            {
                Profile.Changed -= OnProfileChanged;
            }

            SettingsService.SettingsChanged -= OnSettingsChanged;

            if (Authentication != null)
            {
                Authentication.AuthenticationChanged -= OnAuthenticationChanged;
            }

            if (GameSession != null)
            {
                GameSession.RunCompleted -= OnRunCompleted;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
