using Game.Managers;
using Injection;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 主界面浮动的「领取奖励」按钮。
    ///
    /// 流程：点按钮 → 弹出 AdConfirm 确认框（添加金币 / 看广告获得奖励）
    ///       → 玩家在弹窗里点「确认」→ 播放抖音激励视频 → 完整看完才发金币。
    /// 中途关闭广告或播放失败都不发奖，弹窗会提示。
    ///
    /// 金币发到 GameModel.Cash，并 Save + SetChanged，让顶部金币数字立刻刷新。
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

            var gameManager = context.Get<GameManager>();
            if (gameManager == null)
            {
                Debug.LogError("[奖励] GameManager 未注册，无法发奖");
                return;
            }

            _isProcessing = true;
            SetInteractable(false);

            Debug.Log($"[奖励] 打开领奖弹窗，本次奖励 {_rewardCash} 金币");

            // 弹窗里点「确认」才会播广告，看完调 GrantReward；关掉弹窗则恢复按钮
            AdConfirm.Show(
                () => GrantReward(gameManager),
                _rewardCash,
                OnConfirmClosed);
        }

        private void OnConfirmClosed()
        {
            _isProcessing = false;
            SetInteractable(true);
            Debug.Log("[奖励] 玩家关闭了领奖弹窗，不发奖励");
        }

        private void GrantReward(GameManager gameManager)
        {
            _isProcessing = false;
            SetInteractable(true);

            var model = gameManager.Model;
            if (model == null)
            {
                Debug.LogError("[奖励] GameModel 为空，无法发放金币");
                return;
            }

            int before = model.Cash;
            model.Cash = before + _rewardCash;
            model.Save();
            model.SetChanged();

            Debug.Log($"[奖励] 广告看完，发放金币 {_rewardCash}：{before} -> {model.Cash}");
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
