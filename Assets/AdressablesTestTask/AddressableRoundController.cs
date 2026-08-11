using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AdressablesTestTask
{
    [RequireComponent(typeof(AddressableRoundAssetLoader))]
    public class AddressableRoundController : MonoBehaviour
    {
        [Header("Assets")]
        [SerializeField] private AddressableRoundAssetLoader _assetLoader;

        [Header("Scene")]
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _spawnPoint;

        [Header("UI")]
        [SerializeField] private GameHudView _hudView;

        private readonly CancellationTokenSource _destroyCancellation = new();

        private GameObject _targetInstance;
        private TargetObject _targetObject;
        private CancellationTokenSource _roundCancellation;
        private bool _isRoundLoading;
        private int _score;
        private int _roundVersion;

        private async void Start()
        {
            await InitializeAsync(_destroyCancellation.Token);
        }

        private void Update()
        {
            if (_isRoundLoading || _targetInstance == null)
            {
                return;
            }

            if (!TryGetTapPosition(out var tapPosition))
            {
                return;
            }

            if (IsTargetHit(tapPosition))
            {
                HandleCorrectSelection();
                return;
            }

            ShowIncorrectSelection();
        }

        private void OnDestroy()
        {
            _destroyCancellation.Cancel();
            _destroyCancellation.Dispose();

            CancelCurrentRound();

            if (_targetInstance != null)
            {
                Destroy(_targetInstance);
            }
        }

        private async Task InitializeAsync(CancellationToken cancellationToken)
        {
            ShowLoading();
            SetScore(0);
            ResolveReferences();

            try
            {
                await _assetLoader.LoadStartupAssetsAsync(cancellationToken);
                SpawnTargetObject();
                await StartNextRoundAsync();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ShowStartupFailed();
            }
        }

        private void ResolveReferences()
        {
            _assetLoader ??= GetComponent<AddressableRoundAssetLoader>();
            _camera ??= Camera.main;

            if (_assetLoader == null)
            {
                throw new InvalidOperationException("AddressableRoundAssetLoader is required.");
            }
        }

        private void SpawnTargetObject()
        {
            var position = _spawnPoint != null ? _spawnPoint.position : Vector3.zero;
            var rotation = _spawnPoint != null ? _spawnPoint.rotation : Quaternion.identity;

            _targetInstance = Instantiate(_assetLoader.TargetPrefab, position, rotation);
            _targetObject = _targetInstance.GetComponent<TargetObject>();

            if (_targetObject == null)
            {
                _targetObject = _targetInstance.AddComponent<TargetObject>();
            }

            _targetObject.Initialize();
        }

        private async Task StartNextRoundAsync()
        {
            CancelCurrentRound();

            _roundCancellation = CancellationTokenSource.CreateLinkedTokenSource(_destroyCancellation.Token);
            var cancellationToken = _roundCancellation.Token;
            var roundVersion = ++_roundVersion;

            _isRoundLoading = true;
            ShowLoading();

            try
            {
                var texture = await _assetLoader.LoadNextRoundTextureAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                if (roundVersion != _roundVersion)
                {
                    return;
                }

                ApplyTexture(texture);
                ShowReady();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ApplyTexture(_assetLoader.FallbackTexture);
                ShowReady();
            }
            finally
            {
                if (roundVersion == _roundVersion)
                {
                    _isRoundLoading = false;
                }
            }
        }

        private void HandleCorrectSelection()
        {
            _score++;
            SetScore(_score);
            _ = StartNextRoundAsync();
        }

        private void ShowIncorrectSelection()
        {
            ShowError();
            _ = ShowIncorrectSelectionAsync(_destroyCancellation.Token);
        }

        private async Task ShowIncorrectSelectionAsync(CancellationToken cancellationToken)
        {
            if (_targetObject == null)
            {
                return;
            }

            await _targetObject.FlashErrorAsync(cancellationToken);

            if (!_isRoundLoading)
            {
                ShowReady();
            }
        }

        private bool TryGetTapPosition(out Vector2 tapPosition)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                tapPosition = Mouse.current.position.ReadValue();
                return true;
            }

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                tapPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            tapPosition = default;
            return false;
        }

        private bool IsTargetHit(Vector2 screenPosition)
        {
            if (_camera == null || _targetObject == null)
            {
                return false;
            }

            var ray = _camera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out var hit) && _targetObject.Contains(hit.transform);
        }

        private void ApplyTexture(Texture2D texture)
        {
            if (_targetObject == null || texture == null)
            {
                return;
            }

            _targetObject.ApplyTexture(texture);
        }

        private void CancelCurrentRound()
        {
            if (_roundCancellation == null)
            {
                return;
            }

            _roundCancellation.Cancel();
            _roundCancellation.Dispose();
            _roundCancellation = null;
        }

        private void ShowLoading()
        {
            if (_hudView != null)
            {
                _hudView.ShowLoading();
            }
        }

        private void ShowReady()
        {
            if (_hudView != null)
            {
                _hudView.ShowReady();
            }
        }

        private void ShowError()
        {
            if (_hudView != null)
            {
                _hudView.ShowError();
            }
        }

        private void ShowStartupFailed()
        {
            if (_hudView != null)
            {
                _hudView.ShowStartupFailed();
            }
        }

        private void SetScore(int score)
        {
            if (_hudView != null)
            {
                _hudView.SetScore(score);
            }
        }
    }
}
