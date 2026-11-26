namespace Game.Managers
{
    public sealed class VibrateManager
    {
        private bool _isVibration;

        public void Initialize(bool isVibration)
        {
            Vibration.Init();

            SetVibration(isVibration);
        }

        public void SetVibration(bool isVibration)
        {
            _isVibration = isVibration;
        }

        public void Vibrate()
        {
            if (!_isVibration)
                return;

            Log.Info("Vibrate");

#if UNITY_ANDROID && !UNITY_EDITOR
            Vibration.VibrateAndroid(5);
#elif UNITY_IOS && !UNITY_EDITOR
            Vibration.VibrateIOS(ImpactFeedbackStyle.Light);
#elif UNITY_WEBGL && !UNITY_EDITOR
            // 抖音小游戏（WebGL）：走 tt.vibrateShort
            Vibration.VibrateShort();
#endif
        }
    }
}

