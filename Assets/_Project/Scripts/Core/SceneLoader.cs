using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceScape.Core
{
    /// <summary>
    /// Centraliza o carregamento assincrono das cenas.
    /// </summary>
    public sealed class SceneLoader
    {
        public AsyncOperation LoadSceneAsync(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException("Nome da cena nao pode ser vazio.", nameof(sceneName));
            }

            return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        public bool IsSceneLoaded(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return false;
            }

            return SceneManager.GetSceneByName(sceneName).isLoaded;
        }
    }
}
