// Google Mobile Ads 兼容占位实现
// 让 GoogleAdMobProxy 无需修改即可编译。编辑器环境 AdsManager 默认走 FakeAdsProxy，
// 本占位仅在切换到 AdMob 时提供安全的降级行为（不加载/不展示真实广告，绝不抛异常）。
// 如需真实广告，请移除本文件并接入官方 Google Mobile Ads Unity 插件。
#if !GOOGLE_ADMOB_PRESENT
using System;

namespace GoogleMobileAds.Api
{
    public enum AdPosition { Top, Bottom, Center }

    public sealed class AdSize
    {
        public static readonly AdSize Banner = new AdSize(320, 50);
        public static readonly AdSize MediumRectangle = new AdSize(300, 250);
        public int Width { get; private set; }
        public int Height { get; private set; }
        public AdSize(int width, int height) { Width = width; Height = height; }
    }

    public sealed class AdRequest { }

    public sealed class AdError
    {
        public string Message = string.Empty;
        public override string ToString() { return Message; }
    }

    public sealed class LoadAdError
    {
        public string Message = string.Empty;
        public override string ToString() { return Message; }
    }

    public sealed class AdValue
    {
        public long Value;
        public string CurrencyCode = string.Empty;
    }

    public sealed class Reward
    {
        public double Amount;
        public string Type = string.Empty;
    }

    public sealed class InitializationStatus { }

    public static class MobileAds
    {
        // 对应 MobileAds.Initialize(initStatus => { ... })
        public static void Initialize(Action<InitializationStatus> callback)
        {
            if (callback != null) callback(new InitializationStatus());
        }
    }

    // 广告基类：提供事件与响应信息，行为安全降级
    public abstract class AdBase
    {
        public event Action<AdValue> OnAdPaid;
        public event Action OnAdImpressionRecorded;
        public event Action OnAdClicked;
        public event Action OnAdFullScreenContentOpened;
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;

        public string GetResponseInfo() { return "Compat placeholder"; }

        internal void RaisePaid(AdValue v) { if (OnAdPaid != null) OnAdPaid(v); }
        internal void RaiseImpression() { if (OnAdImpressionRecorded != null) OnAdImpressionRecorded(); }
        internal void RaiseClicked() { if (OnAdClicked != null) OnAdClicked(); }
        internal void RaiseOpened() { if (OnAdFullScreenContentOpened != null) OnAdFullScreenContentOpened(); }
        internal void RaiseClosed() { if (OnAdFullScreenContentClosed != null) OnAdFullScreenContentClosed(); }
        internal void RaiseFailed(AdError e) { if (OnAdFullScreenContentFailed != null) OnAdFullScreenContentFailed(e); }
    }

    public sealed class BannerView
    {
        public BannerView(string adUnitId, AdSize adSize, AdPosition position) { }
        public void LoadAd(AdRequest request) { }
        public void Show() { }
        public void Hide() { }
        public void Destroy() { }
    }

    public sealed class InterstitialAd : AdBase
    {
        public static void Load(string adUnitId, AdRequest request, Action<InterstitialAd, LoadAdError> callback)
        {
            // 占位：始终返回加载失败，由业务的失败回调安排重试
            if (callback != null) callback(null, new LoadAdError { Message = "Compat placeholder: ad not available" });
        }

        public bool CanShowAd() { return false; }
        public void Show() { }
        public void Destroy() { }
    }

    public sealed class RewardedAd : AdBase
    {
        public static void Load(string adUnitId, AdRequest request, Action<RewardedAd, LoadAdError> callback)
        {
            if (callback != null) callback(null, new LoadAdError { Message = "Compat placeholder: ad not available" });
        }

        public bool CanShowAd() { return false; }
        public void Show(Action<Reward> callback) { }
        public void Destroy() { }
    }
}
#endif
