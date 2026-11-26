using System;
using Game.Config;
using Game.Core;
using Injection;

namespace Game.Managers
{
    public enum AdsProviderType
    {
        Fake,
        AdMob,
        /// <summary>抖音小游戏（走 AdSDK 的 TikTokPlatform 激励视频）</summary>
        Douyin
    }

    public enum AdsPlacement
    {
        Default,
        CashForAds,
        CashForAdsEquipmentHud,
        EquipmentForAds
    }

    public sealed class AdsManager : IDisposable
    {
        public Action ON_INTERSTITIAL_SHOW;
        public Action ON_INTERSTITIAL_WATCHED;
        public Action ON_INTERSTITIAL_LOADED;
        public Action ON_INTERSTITIAL_FAILED_TO_LOAD;

        public Action ON_REWARDED_WATCHED;
        public Action<string> ON_REWARDED_FAILED;

        [Inject] private Timer _timer;

        private BaseAdsProxy _adsProxy;
        private GameConfig _config;

        private bool _isNoAds;

        private bool _isRewardedShowing;
        private Action _rewardedSuccess;
        private Action<string> _rewardedFail;

        // ---- 插屏节奏控制（游戏层，叠加在抖音平台自带的 15s / 30s 硬限制之上）----
        /// <summary>每打满多少局才允许弹一次插屏</summary>
        private const int _gamesPerInterstitial = 3;
        /// <summary>两次插屏的最小间隔（真实秒），避免连输时反复弹</summary>
        private const float _interstitialMinInterval = 45f;
        /// <summary>对局结束后延迟多久再弹，让胜负面板先出现</summary>
        private const float _interstitialGameOverDelay = 0.6f;

        private int _gameOverCount;
        private float _lastInterstitialTime = float.NegativeInfinity;
        /// <summary>大于等于 0 表示已排好队、等待到点展示</summary>
        private float _interstitialShowAt = -1f;

        public void Initialize(bool isNoAds, GameConfig config)
        {
            _isNoAds = isNoAds;
            _config = config;

            _adsProxy = CreateProxy(config);

            _adsProxy.ON_REWARDED_WATCHED += OnRewardedWatched;
            _adsProxy.ON_REWARDED_FAILED += OnRewardedFailed;

            _adsProxy.ON_INTERSTITIAL_WATCHED += OnInterstitialWatched;
            _adsProxy.ON_INTERSTITIAL_SHOW += OnInterstitialShow;

            _adsProxy.INITIALIZED += OnInitialized;
            _adsProxy.Initialize();

            // 延时弹插屏靠 Timer 驱动：它不受 timeScale 影响，暂停时也能到点触发
            _timer.TICK += OnTick;
        }

        private BaseAdsProxy CreateProxy(GameConfig config)
        {
#if UNITY_EDITOR
            // 编辑器里默认用假广告，方便一次点击就跑通「看广告 → 发奖励」的完整链路
            if (config.AdsProviderEditor == AdsProviderType.Fake)
                return new FakeAdsProxy(_timer);
            if (config.AdsProviderEditor == AdsProviderType.Douyin)
                return new DouyinAdsProxy(_timer, config);
            return new GoogleAdMobProxy(_timer);
#else
            if (config.AdsProvider == AdsProviderType.AdMob)
                return new GoogleAdMobProxy(_timer);
            if (config.AdsProvider == AdsProviderType.Douyin)
                return new DouyinAdsProxy(_timer, config);
            return new FakeAdsProxy(_timer);
#endif
        }

        public void Dispose()
        {
            _timer.TICK -= OnTick;
            _interstitialShowAt = -1f;

            _adsProxy.UnloadBanner();

            _adsProxy.ON_REWARDED_WATCHED -= OnRewardedWatched;
            _adsProxy.ON_REWARDED_FAILED -= OnRewardedFailed;

            _adsProxy.ON_INTERSTITIAL_WATCHED -= OnInterstitialWatched;
            _adsProxy.ON_INTERSTITIAL_SHOW -= OnInterstitialShow;

            _adsProxy.INITIALIZED -= OnInitialized;
            _adsProxy.Dispose();
        }

        private void OnInitialized()
        {
            _adsProxy.LoadRewarded();
            _adsProxy.LoadInterstitial();
            _adsProxy.LoadBanner();

            ShowBanner();
        }

        public void ShowInterstitial()
        {
            if (_isNoAds)
                return;

            try
            {
                _adsProxy.ShowInterstitial();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
        }

        /// <summary>
        /// 对局结束（赢/输）时调用。相比直接 ShowInterstitial 多做两件事：
        /// 1. 按游戏层节奏节流——每 <see cref="_gamesPerInterstitial"/> 局最多一次，且两次间隔不小于
        ///    <see cref="_interstitialMinInterval"/> 秒，避免连输时反复弹；
        /// 2. 延迟 <see cref="_interstitialGameOverDelay"/> 秒再弹，让胜负面板先出现，玩家先看到结果。
        /// 抖音平台自身还有「广告模块启动 15 秒内不展示、两次间隔 ≥30 秒、未加载完则跳过」的硬限制，
        /// 这里的节流是叠加在平台规则之上的，最终是否真的弹出仍由平台决定。
        /// </summary>
        public void ShowInterstitialOnGameOver()
        {
            if (_isNoAds)
                return;

            _gameOverCount++;

            if (_gameOverCount < _gamesPerInterstitial)
                return;

            if (UnityEngine.Time.unscaledTime - _lastInterstitialTime < _interstitialMinInterval)
                return;

            // 已经排过队就不用再排，防止重复调用叠加出两次展示
            if (_interstitialShowAt >= 0f)
                return;

            _gameOverCount = 0;
            _interstitialShowAt = UnityEngine.Time.unscaledTime + _interstitialGameOverDelay;

            Log.Info($"[广告] 插屏已排队，{_interstitialGameOverDelay:F1} 秒后展示");
        }

        private void OnTick()
        {
            if (_interstitialShowAt < 0f)
                return;

            if (UnityEngine.Time.unscaledTime < _interstitialShowAt)
                return;

            _interstitialShowAt = -1f;
            _lastInterstitialTime = UnityEngine.Time.unscaledTime;

            Log.Info("[广告] 到点展示插屏");
            ShowInterstitial();
        }

        /// <summary>
        /// 播放激励视频（兼容旧调用方式：只看 ON_REWARDED_WATCHED 事件）。
        /// </summary>
        public void ShowRewarded()
        {
            ShowRewarded(null, null);
        }

        /// <summary>
        /// 播放激励视频。只有完整看完才会回调 onSuccess，中途关闭/加载失败都会回调 onFail。
        /// 用回调而不是全局事件，避免商店和「领取奖励」按钮同时监听导致重复发奖。
        /// </summary>
        public void ShowRewarded(Action onSuccess, Action<string> onFail = null)
        {
            if (_isRewardedShowing)
            {
                Log.Warning("上一段激励视频还没结束，忽略本次请求");
                onFail?.Invoke("上一段激励视频还没结束");
                return;
            }

            _isRewardedShowing = true;
            _rewardedSuccess = onSuccess;
            _rewardedFail = onFail;

            try
            {
                _adsProxy.ShowRewarded();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
                ResetRewarded();
                onFail?.Invoke(exception.Message);
            }
        }

        public void ShowBanner()
        {
            if (_isNoAds)
                return;

            try
            {
                _adsProxy.ShowBanner();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
        }

        public void HideBanner()
        {
            try
            {
                _adsProxy.HideBanner();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
        }

        private void OnRewardedWatched()
        {
            Log.Info($"Rewarded watched");

            var success = _rewardedSuccess;
            ResetRewarded();

            ON_REWARDED_WATCHED?.Invoke();
            success?.Invoke();
        }

        private void OnRewardedFailed(string error)
        {
            Log.Warning($"Rewarded failed: {error}");

            var fail = _rewardedFail;
            ResetRewarded();

            ON_REWARDED_FAILED?.Invoke(error);
            fail?.Invoke(error);
        }

        private void ResetRewarded()
        {
            _isRewardedShowing = false;
            _rewardedSuccess = null;
            _rewardedFail = null;
        }

        private void OnInterstitialWatched()
        {
            Log.Info($"Interstitial watched");
            ON_INTERSTITIAL_WATCHED?.Invoke();
        }

        private void OnInterstitialShow()
        {
            Log.Info($"Interstitial show");
            ON_INTERSTITIAL_SHOW?.Invoke();
        }

        public void SetNoAds()
        {
            _isNoAds = true;
            HideBanner();
        }
    }
}

