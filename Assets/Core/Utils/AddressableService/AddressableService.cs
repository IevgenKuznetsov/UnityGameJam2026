using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Utils
{
    /// <summary>
    /// Loads Addressable assets asynchronously, caches handles to avoid duplicate loads,
    /// and supports releasing assets individually or by named scope.
    ///
    /// Scope rules:
    ///   - An asset can be registered under multiple scopes.
    ///   - ReleaseScope releases every asset that was tracked under that scope
    ///     and removes them from ALL scope registrations.
    ///   - Callers that share assets across scopes should ensure only one scope
    ///     owns the lifetime of each asset.
    /// </summary>
    public sealed class AddressableService : IAddressableService
    {
        // address → loaded handle
        private readonly Dictionary<string, AsyncOperationHandle> _cache = new();

        // scope name → set of addresses belonging to it
        private readonly Dictionary<string, HashSet<string>> _scopeToKeys = new();

        // -------------------------------------------------------------------------
        // Load
        // -------------------------------------------------------------------------

        public UniTask<T> LoadAsync<T>(AssetReference assetReference, string scope = null) where T : class
        {
            return LoadAsync<T>(assetReference.RuntimeKey.ToString(), scope);
        }

        public async UniTask<T> LoadAsync<T>(string address, string scope = null) where T : class
        {
            if (!_cache.TryGetValue(address, out var handle))
            {
                // Store immediately so concurrent requests for the same address
                // await the same handle instead of issuing duplicate loads.
                handle = Addressables.LoadAssetAsync<T>(address);
                _cache[address] = handle;
            }

            if (scope != null)
                AddToScope(scope, address);

            await handle.ToUniTask();

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[AddressableService] Failed to load asset at address '{address}'.");
                _cache.Remove(address);
                RemoveKeyFromAllScopes(address);
                return null;
            }

            return (T)handle.Result;
        }

        // -------------------------------------------------------------------------
        // Release
        // -------------------------------------------------------------------------

        public void Release(AssetReference assetReference)
        {
            Release(assetReference.RuntimeKey.ToString());
        }

        public void Release(string address)
        {
            ReleaseKey(address);
        }

        public void ReleaseScope(string scope)
        {
            if (!_scopeToKeys.TryGetValue(scope, out var keys))
                return;

            // Copy to avoid modifying the set while iterating.
            foreach (var key in new HashSet<string>(keys))
            {
                ReleaseHandleForKey(key);
                RemoveKeyFromAllScopes(key);
            }

            _scopeToKeys.Remove(scope);
        }

        public void ReleaseAll()
        {
            foreach (var handle in _cache.Values)
                Addressables.Release(handle);

            _cache.Clear();
            _scopeToKeys.Clear();
        }

        // -------------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------------

        private void AddToScope(string scope, string key)
        {
            if (!_scopeToKeys.TryGetValue(scope, out var keys))
            {
                keys = new HashSet<string>();
                _scopeToKeys[scope] = keys;
            }

            keys.Add(key);
        }

        private void ReleaseKey(string key)
        {
            ReleaseHandleForKey(key);
            RemoveKeyFromAllScopes(key);
        }

        private void ReleaseHandleForKey(string key)
        {
            if (!_cache.TryGetValue(key, out var handle))
                return;

            Addressables.Release(handle);
            _cache.Remove(key);
        }

        private void RemoveKeyFromAllScopes(string key)
        {
            foreach (var keys in _scopeToKeys.Values)
                keys.Remove(key);
        }
    }
}
