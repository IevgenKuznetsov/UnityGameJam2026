using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;

namespace Core.Utils
{
    public interface IAddressableService
    {
        /// <summary>Loads an asset by AssetReference and caches it. Optionally tracks it under a scope.</summary>
        UniTask<T> LoadAsync<T>(AssetReference assetReference, string scope = null) where T : class;

        /// <summary>Loads an asset by address string and caches it. Optionally tracks it under a scope.</summary>
        UniTask<T> LoadAsync<T>(string address, string scope = null) where T : class;

        /// <summary>Releases a single cached asset by AssetReference.</summary>
        void Release(AssetReference assetReference);

        /// <summary>Releases a single cached asset by address string.</summary>
        void Release(string address);

        /// <summary>Releases all assets that were loaded under the given scope.</summary>
        void ReleaseScope(string scope);

        /// <summary>Releases every cached asset regardless of scope.</summary>
        void ReleaseAll();
    }
}
