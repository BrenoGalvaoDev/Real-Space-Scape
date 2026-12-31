using System;
using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

namespace SpaceScape.Services
{
    public enum AuthenticationMode
    {
        Guest = 0,
        GooglePlayGames = 1
    }

    public sealed class AuthResult
    {
        public bool Success;
        public bool UsedGuestFallback;
        public AuthenticationMode Mode;
        public string PlayerId;
        public string DisplayName;
        public string Error;

        public static AuthResult Guest(string error = null)
        {
            return new AuthResult
            {
                Success = true,
                UsedGuestFallback = true,
                Mode = AuthenticationMode.Guest,
                PlayerId = null,
                DisplayName = "Guest",
                Error = error
            };
        }

        public static AuthResult Google(string playerId, string displayName)
        {
            return new AuthResult
            {
                Success = true,
                UsedGuestFallback = false,
                Mode = AuthenticationMode.GooglePlayGames,
                PlayerId = playerId,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName,
                Error = null
            };
        }

        public static AuthResult Failure(string error)
        {
            return new AuthResult
            {
                Success = false,
                UsedGuestFallback = true,
                Mode = AuthenticationMode.Guest,
                PlayerId = null,
                DisplayName = "Guest",
                Error = error
            };
        }
    }

    /// <summary>
    /// Adaptador do Play Games Services v2.
    /// No Editor ou fora de Android, o jogo funciona como convidado.
    /// </summary>
    public sealed class AuthenticationService
    {
        public event Action<AuthResult> AuthenticationChanged;

        private bool _isAuthenticating;

        public bool IsAuthenticated { get; private set; }
        public bool IsGuest { get; private set; } = true;
        public string PlayerId { get; private set; }
        public string DisplayName { get; private set; } = "Guest";

        public static bool IsGooglePlayGamesAvailable
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public void AuthenticateAutomatically(Action<AuthResult> callback)
        {
            Authenticate(callback, false);
        }

        public void ManuallyAuthenticate(Action<AuthResult> callback)
        {
            Authenticate(callback, true);
        }

        private void Authenticate(Action<AuthResult> callback, bool manual)
        {
            if (_isAuthenticating)
            {
                callback?.Invoke(AuthResult.Failure("Uma tentativa de autenticacao ja esta em andamento."));
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (PlayGamesPlatform.Instance.IsAuthenticated())
                {
                    CompleteGoogleAuthentication(callback);
                    return;
                }

                _isAuthenticating = true;

                Action<SignInStatus> onCompleted = status =>
                {
                    _isAuthenticating = false;
                    HandleSignInStatus(status, callback, manual);
                };

                if (manual)
                {
                    PlayGamesPlatform.Instance.ManuallyAuthenticate(onCompleted);
                }
                else
                {
                    PlayGamesPlatform.Instance.Authenticate(onCompleted);
                }
            }
            catch (Exception exception)
            {
                _isAuthenticating = false;
                HandleFailure(exception.Message, callback, manual);
            }
#else
            HandleFailure("Play Games Services disponivel apenas em build Android.", callback, manual);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void HandleSignInStatus(SignInStatus status, Action<AuthResult> callback, bool manual)
        {
            if (status == SignInStatus.Success)
            {
                CompleteGoogleAuthentication(callback);
                return;
            }

            HandleFailure(status.ToString(), callback, manual);
        }

        private void CompleteGoogleAuthentication(Action<AuthResult> callback)
        {
            try
            {
                IsAuthenticated = true;
                IsGuest = false;
                PlayerId = PlayGamesPlatform.Instance.GetUserId();
                DisplayName = PlayGamesPlatform.Instance.GetUserDisplayName();

                if (string.IsNullOrWhiteSpace(DisplayName))
                {
                    DisplayName = "Player";
                }

                AuthResult result = AuthResult.Google(PlayerId, DisplayName);
                AuthenticationChanged?.Invoke(result);
                callback?.Invoke(result);
            }
            catch (Exception exception)
            {
                IsAuthenticated = false;
                IsGuest = true;
                PlayerId = null;
                DisplayName = "Guest";
                HandleFailure(exception.Message, callback, false);
            }
        }
#endif

        private void HandleFailure(string error, Action<AuthResult> callback, bool manual)
        {
            IsAuthenticated = false;
            IsGuest = true;
            PlayerId = null;
            DisplayName = "Guest";

            AuthResult result = manual
                ? AuthResult.Failure(error)
                : AuthResult.Guest(error);

            AuthenticationChanged?.Invoke(result);
            callback?.Invoke(result);
        }
    }
}
