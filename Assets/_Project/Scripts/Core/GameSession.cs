using System;
using UnityEngine;

namespace SpaceScape.Core
{
    /// <summary>
    /// Resultado imutavel de uma partida.
    /// </summary>
    public readonly struct RunResult
    {
        public readonly long Score;
        public readonly float DurationSeconds;
        public readonly int CoinsEarned;
        public readonly int NearMissBonuses;

        public RunResult(long score, float durationSeconds, int coinsEarned, int nearMissBonuses)
        {
            Score = score;
            DurationSeconds = durationSeconds;
            CoinsEarned = coinsEarned;
            NearMissBonuses = nearMissBonuses;
        }
    }

    /// <summary>
    /// Controla o estado de uma partida sem depender da cena de gameplay.
    /// O AppBootstrap chama Tick todos os frames.
    /// </summary>
    public sealed class GameSession
    {
        public event Action<RunResult> RunCompleted;
        public event Action<bool> PauseChanged;

        private readonly float _pointsPerSecond;
        private float _elapsedSeconds;
        private float _scoreAccumulator;
        private long _bonusScore;
        private int _coinsEarned;
        private int _nearMissBonuses;
        private float _multiplier = 1f;
        private float _multiplierRemainingSeconds;
        private float _timeScaleBeforePause = 1f;
        private long _finalScore;

        public GameSession(float pointsPerSecond)
        {
            _pointsPerSecond = Mathf.Max(0f, pointsPerSecond);
        }

        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }
        public float ElapsedSeconds => _elapsedSeconds;
        public float Multiplier => _multiplier;
        public float MultiplierRemainingSeconds => _multiplierRemainingSeconds;
        public int CoinsEarned => _coinsEarned;
        public int NearMissBonuses => _nearMissBonuses;

        /// <summary>
        /// Pontuacao atual. O bonus por proximidade e somado imediatamente.
        /// </summary>
        public long Score
        {
            get
            {
                if (!IsRunning)
                {
                    return _finalScore;
                }

                return (long)_scoreAccumulator + _bonusScore;
            }
        }

        public void StartRun()
        {
            _elapsedSeconds = 0f;
            _scoreAccumulator = 0f;
            _bonusScore = 0L;
            _coinsEarned = 0;
            _nearMissBonuses = 0;
            _multiplier = 1f;
            _multiplierRemainingSeconds = 0f;
            _finalScore = 0L;
            _timeScaleBeforePause = 1f;

            IsRunning = true;
            IsPaused = false;
            Time.timeScale = 1f;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning || IsPaused || deltaTime <= 0f)
            {
                return;
            }

            _elapsedSeconds += deltaTime;
            _scoreAccumulator += deltaTime * _pointsPerSecond * _multiplier;

            if (_multiplierRemainingSeconds > 0f)
            {
                _multiplierRemainingSeconds -= deltaTime;

                if (_multiplierRemainingSeconds <= 0f)
                {
                    _multiplierRemainingSeconds = 0f;
                    _multiplier = 1f;
                }
            }
        }

        /// <summary>
        /// Bonus por passar perto de um asteroide ou objeto inimigo.
        /// </summary>
        public void AddNearMissBonus(int points)
        {
            if (!IsRunning || IsPaused || points <= 0)
            {
                return;
            }

            _bonusScore += points;
            _nearMissBonuses++;
        }

        /// <summary>
        /// Moedas conquistadas durante a partida.
        /// </summary>
        public void AddCoins(int amount)
        {
            if (!IsRunning || IsPaused || amount <= 0)
            {
                return;
            }

            _coinsEarned += amount;
        }

        /// <summary>
        /// Aplica um multiplicador temporario sem alterar retroativamente a pontuacao.
        /// </summary>
        public void ApplyMultiplier(float multiplier, float durationSeconds)
        {
            if (!IsRunning || IsPaused || multiplier <= 0f || durationSeconds <= 0f)
            {
                return;
            }

            _multiplier = multiplier;
            _multiplierRemainingSeconds = durationSeconds;
        }

        public void SetPaused(bool paused)
        {
            if (!IsRunning || IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;

            if (paused)
            {
                _timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = _timeScaleBeforePause;
            }

            PauseChanged?.Invoke(IsPaused);
        }

        public void EndRun()
        {
            if (!IsRunning)
            {
                return;
            }

            _finalScore = (long)_scoreAccumulator + _bonusScore;

            if (IsPaused)
            {
                Time.timeScale = _timeScaleBeforePause;
            }
            else
            {
                Time.timeScale = 1f;
            }

            IsRunning = false;
            IsPaused = false;

            RunCompleted?.Invoke(new RunResult(
                _finalScore,
                _elapsedSeconds,
                _coinsEarned,
                _nearMissBonuses));
        }
    }
}
