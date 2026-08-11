using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AdressablesTestTask
{
    public class TargetObject : MonoBehaviour
    {
        private const float ERROR_FLASH_DURATION = 0.2f;
        private const string RENDERER_MISSING_ERROR = "Target object must contain a Renderer.";

        [SerializeField] private Renderer _renderer;

        private Material _material;
        private Color _defaultColor;
        private bool _isInitialized;

        public void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            _renderer ??= GetComponentInChildren<Renderer>(true);

            if (_renderer == null)
            {
                throw new InvalidOperationException(RENDERER_MISSING_ERROR);
            }

            _material = _renderer.material;
            _defaultColor = _material.color;
            _isInitialized = true;
        }

        public bool Contains(Transform target)
        {
            return target != null && target.IsChildOf(transform);
        }

        public void ApplyTexture(Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            Initialize();
            _material.mainTexture = texture;
        }

        public async Task FlashErrorAsync(CancellationToken cancellationToken)
        {
            Initialize();
            _material.color = Color.red;

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(ERROR_FLASH_DURATION), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_material != null)
            {
                _material.color = _defaultColor;
            }
        }

        private void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
