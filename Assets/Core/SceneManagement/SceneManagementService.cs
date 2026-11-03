using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace Core.SceneManagement
{
    public sealed class SceneManagementService : ISceneManagementService
    {
        public void LoadScene(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
        {
            SceneManager.LoadScene(sceneName, mode);
        }

        public void LoadScene(int sceneBuildIndex, LoadSceneMode mode = LoadSceneMode.Single)
        {
            SceneManager.LoadScene(sceneBuildIndex, mode);
        }

        public UniTask LoadSceneAsync(
            string sceneName,
            LoadSceneMode mode = LoadSceneMode.Single,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default)
        {
            var operation = SceneManager.LoadSceneAsync(sceneName, mode);
            return TrackOperation(operation, progress, cancellationToken);
        }

        public UniTask LoadSceneAsync(
            int sceneBuildIndex,
            LoadSceneMode mode = LoadSceneMode.Single,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default)
        {
            var operation = SceneManager.LoadSceneAsync(sceneBuildIndex, mode);
            return TrackOperation(operation, progress, cancellationToken);
        }

        public UniTask UnloadSceneAsync(string sceneName, CancellationToken cancellationToken = default)
        {
            var operation = SceneManager.UnloadSceneAsync(sceneName);
            return TrackOperation(operation, progress: null, cancellationToken);
        }

        public UniTask UnloadSceneAsync(int sceneBuildIndex, CancellationToken cancellationToken = default)
        {
            var operation = SceneManager.UnloadSceneAsync(sceneBuildIndex);
            return TrackOperation(operation, progress: null, cancellationToken);
        }

        public Scene GetActiveScene() => SceneManager.GetActiveScene();

        public bool IsSceneLoaded(string sceneName)
        {
            var scene = SceneManager.GetSceneByName(sceneName);
            return scene.IsValid() && scene.isLoaded;
        }

        public async UniTask<SceneInstance> LoadAddressableSceneAsync(
            string address,
            LoadSceneMode mode = LoadSceneMode.Single,
            bool activateOnLoad = true,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default)
        {
            var handle = Addressables.LoadSceneAsync(address, mode, activateOnLoad);
            try
            {
                return await handle.ToUniTask(progress, cancellationToken: cancellationToken);
            }
            catch
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
                throw;
            }
        }

        public async UniTask UnloadAddressableSceneAsync(
            SceneInstance sceneInstance,
            CancellationToken cancellationToken = default)
        {
            var handle = Addressables.UnloadSceneAsync(sceneInstance);
            await handle.ToUniTask(cancellationToken: cancellationToken);
        }

        // -------------------------------------------------------------------------

        private static UniTask TrackOperation(
            AsyncOperation operation,
            IProgress<float> progress,
            CancellationToken cancellationToken)
        {
            if (operation == null)
                throw new InvalidOperationException(
                    "AsyncOperation is null. Check that the scene exists in Build Settings.");

            return operation.ToUniTask(progress, cancellationToken: cancellationToken);
        }
    }
}
