using System.Collections.Generic;
using Game.Config;
using Game.Core;
using UnityEngine;

namespace Game.Managers
{
    /// <summary>
    /// 抖音小游戏激励视频代理。
    ///
    /// 游戏内的 AdsManager 只管「请求一次激励视频」，真正的播放交给 AdSDK 里的
    /// AdManager（TikTokPlatform / TTSDK）。这里做三件事：
    /// 1. 场景里没有 AdManager 时按 GameConfig 里的抖音广告配置自动创建一个，避免忘记摆预制体；
    /// 2. 把 ShowRewarded 转成 AdManager.ShowRewardedVideoAd，成功/失败分别回抛；
    /// 3. 插屏走 AdManager.ShowInterstitialAd（广告模块自身有 15s / 30s 频率限制）。
    ///
    /// 非 WebGL 平台（Android/iOS）没有 TTSDK，激励视频会直接回调失败，请在 GameConfig
    /// 里把 AdsProvider 改成 AdMob，或继续用 Fake 做测试。
    /// </summary>
    public sealed class DouyinAdsProxy : BaseAdsProxy
    {
        private const string _adManagerObjectName = "[AdManager]";

        private readonly GameConfig _config;

        public DouyinAdsProxy(Timer timer, GameConfig config) : base(timer)
        {
            _config = config;
        }

        public override void Initialize()
        {
            base.Initialize();

            EnsureAdManager();

            // 抖音广告由 AdManager 自己初始化，这里直接报告「已就绪」，
            // 让 AdsManager 继续走 LoadRewarded / LoadInterstitial / LoadBanner。
            INITIALIZED?.Invoke();
        }

        public override void LoadRewarded()
        {
            EnsureAdManager();
        }

        public override void ShowRewarded()
        {
            var adManager = EnsureAdManager();
            if (adManager == null)
            {
                ON_REWARDED_FAILED?.Invoke("抖音广告组件创建失败");
                return;
            }

            adManager.ShowRewardedVideoAd(OnRewardedWatched, OnRewardedFailed);
        }

        public override void OnPostTick()
        {
        }

        public override void LoadInterstitial()
        {
        }

        public override void ShowInterstitial()
        {
            var adManager = EnsureAdManager();
            if (adManager == null)
            {
                ON_INTERSTITIAL_FAILED_TO_LOAD?.Invoke();
                return;
            }

            // 平台会自行拦掉「模块启动 15 秒内」「两次间隔 <30 秒」「广告未加载完」这几种情况，
            // 返回 false 就代表这次并没有真的弹出来，不能再误报 ON_INTERSTITIAL_SHOW。
            var shown = adManager.ShowInterstitialAd();

            if (shown)
            {
                ON_INTERSTITIAL_SHOW?.Invoke();
            }
            else
            {
                Debug.Log("[广告] 插屏本次未展示（平台频率限制或尚未加载完成），已跳过");
            }
        }

        public override void LoadBanner()
        {
            // 抖音小游戏没有 banner，保持空实现
        }

        public override void ShowBanner()
        {
        }

        public override void HideBanner()
        {
        }

        public override void UnloadBanner()
        {
        }

        private void OnRewardedWatched()
        {
            ON_REWARDED_WATCHED?.Invoke();
        }

        private void OnRewardedFailed(string error)
        {
            ON_REWARDED_FAILED?.Invoke(error);
        }

        /// <summary>
        /// 保证场景里有一个 AdSDK 的 AdManager。优先用场景里已有的，没有才按配置新建。
        /// </summary>
        private AdManager EnsureAdManager()
        {
            var adManager = AdManager.Instance;
            if (adManager != null)
                return adManager;

            var go = new GameObject(_adManagerObjectName);
            adManager = go.AddComponent<AdManager>();

            adManager.adPlatformType = AdPlatformType.TickTok;
            adManager.AppId = _config != null ? _config.DouyinAppId : string.Empty;

            var videoAdIds = new List<string>();
            if (_config != null && !string.IsNullOrEmpty(_config.DouyinRewardedVideoAdId))
                videoAdIds.Add(_config.DouyinRewardedVideoAdId);

            var interstitialAdIds = new List<string>();
            if (_config != null && !string.IsNullOrEmpty(_config.DouyinInterstitialAdId))
                interstitialAdIds.Add(_config.DouyinInterstitialAdId);

            adManager.videoAdIdList = videoAdIds;
            adManager.interAdIdList = interstitialAdIds;

            if (videoAdIds.Count == 0)
                Debug.LogWarning("[广告] GameConfig 未配置抖音激励视频广告位，将使用 AdSDK 的默认广告位");

            return adManager;
        }
    }
}
