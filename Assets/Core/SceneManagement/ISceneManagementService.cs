using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace Core.SceneManagement
{
    public interface ISceneManagementService
    {
        /// <summary>
        /// Loads a scene synchronously. Blocks until the scene is fully loaded.
        /// </summary>
        void LoadScene(string sceneName, LoadSceneMode mode = LoadSceneMode.Single);

        /// <summary>
        /// Loads a scene synchronously by build index. Blocks until the scene is fully loaded.
        /// </summary>
        void LoadScene(int sceneBuildIndex, LoadSceneMode mode = LoadSceneMode.Single);

        /// <summary>
        /// Loads a scene asynchronously. Reports progress via optional <paramref name="progress"/> callback.
        /// </summary>
        UniTask LoadSceneAsync(
            string sceneName,
            LoadSceneMode mode = LoadSceneMode.Single,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Loads a scene asynchronously by build index. Reports progress via optional <paramref name="progress"/> callback.
        /// </summary>
        UniTask LoadSceneAsync(
            int sceneBuildIndex,
            LoadSceneMode mode = LoadSceneMode.Single,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Unloads a scene asynchronously.
        /// </summary>
        UniTask UnloadSceneAsync(string sceneName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Unloads a scene asynchronously by build index.
        /// </summary>
        UniTask UnloadSceneAsync(int sceneBuildIndex, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the currently active scene.
        /// </summary>
        Scene GetActiveScene();

        /// <summary>
        /// Returns true if a scene with the given name is currently loaded.
        /// </summary>
        bool IsSceneLoaded(string sceneName);

        /// <summary>
        /// Loads a scene from Addressables by address or label.
        /// The returned <see cref="SceneInstance"/> must be passed to <see cref="UnloadAddressableSceneAsync"/> to release the asset.
        /// </summary>
        UniTask<SceneInstance> LoadAddressableSceneAsync(
            string address,
            LoadSceneMode mode = LoadSceneMode.Single,
            bool activateOnLoad = true,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Unloads a scene that was loaded via Addressables and releases its handle.
        /// </summary>
        UniTask UnloadAddressableSceneAsync(
            SceneInstance sceneInstance,
            CancellationToken cancellationToken = default);
    }
}
