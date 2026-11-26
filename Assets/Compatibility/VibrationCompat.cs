using UnityEngine;

/// <summary>
/// iOS 触觉反馈风格（对应原 Vibration 插件的 ImpactFeedbackStyle）。
/// 放在全局命名空间，供 VibrateManager 直接以 ImpactFeedbackStyle.Light 引用。
/// </summary>
public enum ImpactFeedbackStyle
{
    Light,
    Medium,
    Heavy,
    Rigid,
    Soft,
    Selection
}

/// <summary>
/// 轻量震动兼容层，替代 Asset Store 的 Vibration 插件。
/// 编辑器/桌面平台安全降级（Handheld.Vibrate 在无硬件时静默），
/// Android 真机走系统 Vibrator，iOS 走 Handheld.Vibrate，
/// WebGL（抖音小游戏）走 TTSDK 的 tt.vibrateShort。
/// 放在全局命名空间，匹配原插件的裸调用 Vibration.Init() 等。
/// </summary>
public static class Vibration
{
#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>
    /// WebGL / 抖音小游戏震动。TTSDK 的 UnityEngine 引用程序集里没有 Handheld，
    /// 必须走 tt.vibrateShort；非小游戏环境（如浏览器调试）调用失败只记警告。
    /// </summary>
    private static void VibrateWebGL()
    {
        try
        {
            TTSDK.TT.VibrateShort(new TTSDK.VibrateShortParam());
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[VibrationCompat] WebGL vibrate failed: " + e.Message);
        }
    }
#endif

    /// <summary>
    /// 短震动（跨平台统一入口）。WebGL 走 tt.vibrateShort，移动端走系统震动，
    /// 编辑器/桌面为无操作，供 VibrateManager 在小游戏环境调用。
    /// </summary>
    public static void VibrateShort()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        VibrateAndroid(30);
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#elif UNITY_WEBGL && !UNITY_EDITOR
        VibrateWebGL();
#endif
    }

    /// <summary>插件初始化入口，编辑器下为空实现。</summary>
    public static void Init()
    {
        // 真机按需在 VibrateAndroid/VibrateIOS 内获取系统服务，无需预初始化
    }

    /// <summary>Android 震动，milliseconds 为震动时长（毫秒）。</summary>
    public static void VibrateAndroid(long milliseconds)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null)
                    return;
                var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null)
                    return;
                if (milliseconds > 0)
                    vibrator.Call("vibrate", milliseconds);
                else
                    vibrator.Call("vibrate");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[VibrationCompat] Android vibrate failed: " + e.Message);
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        VibrateWebGL();
#else
        Handheld.Vibrate();
#endif
    }

    /// <summary>iOS 触觉反馈。真机使用 Handheld.Vibrate 触发系统震动。</summary>
    public static void VibrateIOS(ImpactFeedbackStyle style)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        VibrateWebGL();
#else
        Handheld.Vibrate();
#endif
    }
}
