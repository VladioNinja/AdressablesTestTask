using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AdressablesTestTask
{
    public class AddressableRoundAssetLoader : MonoBehaviour
    {
        private const string TARGET_PREFAB_LOAD_ERROR = "Target prefab failed to load.";
        private const string FALLBACK_TEXTURE_LOAD_ERROR = "Fallback texture failed to load.";

        public GameObject TargetPrefab => _targetPrefabHandle.Result;
        public Texture2D FallbackTexture => _fallbackTextureHandle.Result;

        [SerializeField] private AssetReferenceGameObject _targetPrefab;
        [SerializeField] private AssetReferenceTexture2D _fallbackTexture;
        [SerializeField] private List<AssetReferenceTexture2D> _roundTextures = new();

        private AsyncOperationHandle<GameObject> _targetPrefabHandle;
        private AsyncOperationHandle<Texture2D> _fallbackTextureHandle;
        private AsyncOperationHandle<Texture2D> _currentTextureHandle;
        private bool _hasTargetPrefabHandle;
        private bool _hasFallbackTextureHandle;
        private bool _hasCurrentTextureHandle;
        private int _roundIndex;

        public async Task LoadStartupAssetsAsync(CancellationToken cancellationToken)
        {
            _targetPrefabHandle = _targetPrefab.LoadAssetAsync<GameObject>();
            _hasTargetPrefabHandle = true;
            await _targetPrefabHandle.Task;
            cancellationToken.ThrowIfCancellationRequested();

            if (_targetPrefabHandle.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException(TARGET_PREFAB_LOAD_ERROR);
            }

            _fallbackTextureHandle = _fallbackTexture.LoadAssetAsync<Texture2D>();
            _hasFallbackTextureHandle = true;
            await _fallbackTextureHandle.Task;
            cancellationToken.ThrowIfCancellationRequested();

            if (_fallbackTextureHandle.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException(FALLBACK_TEXTURE_LOAD_ERROR);
            }
        }

        public async Task<Texture2D> LoadNextRoundTextureAsync(CancellationToken cancellationToken)
        {
            var textureReference = GetNextTextureReference();

            if (textureReference == null)
            {
                return FallbackTexture;
            }

            var textureHandle = default(AsyncOperationHandle<Texture2D>);
            var hasTextureHandle = false;

            try
            {
                textureHandle = Addressables.LoadAssetAsync<Texture2D>(textureReference);
                hasTextureHandle = true;

                await textureHandle.Task;
                cancellationToken.ThrowIfCancellationRequested();

                if (textureHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    ReplaceCurrentTexture(textureHandle);
                    hasTextureHandle = false;
                    return textureHandle.Result;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                if (hasTextureHandle)
                {
                    Addressables.Release(textureHandle);
                }
            }

            ReleaseCurrentTexture();
            return FallbackTexture;
        }

        private AssetReferenceTexture2D GetNextTextureReference()
        {
            if (_roundTextures == null || _roundTextures.Count == 0)
            {
                return null;
            }

            var textureReference = _roundTextures[_roundIndex % _roundTextures.Count];
            _roundIndex++;
            return textureReference;
        }

        private void ReplaceCurrentTexture(AsyncOperationHandle<Texture2D> textureHandle)
        {
            ReleaseCurrentTexture();
            _currentTextureHandle = textureHandle;
            _hasCurrentTextureHandle = true;
        }

        private void ReleaseCurrentTexture()
        {
            if (!_hasCurrentTextureHandle)
            {
                return;
            }

            Addressables.Release(_currentTextureHandle);
            _hasCurrentTextureHandle = false;
        }

        private void OnDestroy()
        {
            ReleaseCurrentTexture();

            if (_hasFallbackTextureHandle)
            {
                Addressables.Release(_fallbackTextureHandle);
                _hasFallbackTextureHandle = false;
            }

            if (_hasTargetPrefabHandle)
            {
                Addressables.Release(_targetPrefabHandle);
                _hasTargetPrefabHandle = false;
            }
        }
    }
}
