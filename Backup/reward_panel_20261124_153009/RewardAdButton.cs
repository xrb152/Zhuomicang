using Game.Managers;
using Injection;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 主界面浮动的「领取奖励」按钮：点一下播激励视频，完整看完才发放金币。
    ///
    /// 走的是游戏内统一的 AdsManager.ShowRewarded(成功, 失败) 链路：
    /// 编辑器 / Fake 环境立即回调成功，抖音小游戏真机走 TTSDK 激励视频；
    /// 中途关闭或加载失败都不会发奖励。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class RewardAdButton : MonoBehaviour
    {
        [SerializeField] private int _rewardCash = 500;

        private Button _button;
        private GameStartBehaviour _gameStart;
        private bool _isProcessing;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (_button != null)
                _button.onClick.AddListener(OnClick);
        }

        private void OnDisable()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnClick);
        }

        private void OnClick()
        {
            if (_isProcessing)
                return;

            var context = GetContext();
            if (context == null)
            {
                Debug.LogError("[奖励] 还没找到游戏上下文，请稍后再点");
                return;
            }

            var adsManager = context.Get<AdsManager>();
            var gameManager = context.Get<GameManager>();
            if (adsManager == null || gameManager == null)
            {
                Debug.LogError("[奖励] AdsManager / GameManager 未注册，无法发奖");
                return;
            }

            _isProcessing = true;
            SetInteractable(false);

            adsManager.ShowRewarded(
                () => OnRewarded(gameManager),
                error => OnRewardedFailed(error));
        }

        private void OnRewarded(GameManager gameManager)
        {
            _isProcessing = false;
            SetInteractable(true);

            gameManager.Model.Cash += _rewardCash;
            gameManager.Model.Save();
            gameManager.Model.SetChanged();

            Debug.Log($"[奖励] 激励视频完成，发放金币 {_rewardCash}，当前金币 {gameManager.Model.Cash}");
        }

        private void OnRewardedFailed(string error)
        {
            _isProcessing = false;
            SetInteractable(true);

            Debug.LogWarning($"[奖励] 激励视频未完成，不发放金币：{error}");
        }

        private void SetInteractable(bool isInteractable)
        {
            if (_button != null)
                _button.interactable = isInteractable;
        }

        private Context GetContext()
        {
            if (_gameStart == null)
                _gameStart = FindObjectOfType<GameStartBehaviour>();

            return _gameStart != null ? _gameStart.Context : null;
        }

        /// <summary>
        /// 兜底：场景重新保存时如果这个组件被丢掉，运行到 Gameplay 场景会自动补挂到 jiliBtn，
        /// 避免「领取奖励」变成点了没反应的死按钮。已存在则跳过，不会重复监听。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallSceneHook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(
            UnityEngine.SceneManagement.Scene scene,
            UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            var target = GameObject.Find("jiliBtn");
            if (target == null || target.GetComponent<RewardAdButton>() != null)
                return;

            target.AddComponent<RewardAdButton>();
            Debug.Log("[奖励] 场景中缺少 RewardAdButton，已自动补挂到 jiliBtn");
        }
    }
}
