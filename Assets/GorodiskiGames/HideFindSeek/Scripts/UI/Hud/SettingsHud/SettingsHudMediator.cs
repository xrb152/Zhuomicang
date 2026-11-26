using Game.Core.UI;
using Game.Managers;
using Injection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.UI.Hud
{
    public sealed class SettingsHudMediator : Mediator<SettingsHudView>
    {
        private const int _cashAmount = 10000;

        [Inject] private GameManager _gameManager;
        [Inject] private GameView _gameView;
        [Inject] private VibrateManager _vibrateManager;

        protected override void Show()
        {
            // 设置面板是模态层：提到同级最上层，避免被主菜单的齿轮/金币等元素压住导致按钮点不到
            _view.transform.SetAsLastSibling();

            var isDebugBuild = GameConstants.IsDebugBuild();
            _view.ResetButton.gameObject.SetActive(isDebugBuild);
            _view.AddCashButton.gameObject.SetActive(isDebugBuild);

            VibrationToggleVisibility();
            JoystickVisibilityToggleVisibility();

            _view.CloseButton.onClick.AddListener(OnCloseButtonClick);
            _view.VibrationToggle.onValueChanged.AddListener(OnVibrationToggleClick);
            _view.JoystickVisibilityToggle.onValueChanged.AddListener(OnJoystickVisibilityToggleClick);

            _view.ResetButton.onClick.AddListener(ResetButtonClick);
            _view.AddCashButton.onClick.AddListener(AddCashButtonClick);
        }

        protected override void Hide()
        {
            _view.CloseButton.onClick.RemoveListener(OnCloseButtonClick);
            _view.VibrationToggle.onValueChanged.RemoveListener(OnVibrationToggleClick);
            _view.JoystickVisibilityToggle.onValueChanged.RemoveListener(OnJoystickVisibilityToggleClick);

            _view.ResetButton.onClick.RemoveListener(ResetButtonClick);
            _view.AddCashButton.onClick.RemoveListener(AddCashButtonClick);
        }

        private void AddCashButtonClick()
        {
            _gameManager.Model.Cash += _cashAmount;
            _gameManager.Model.Save();
            _gameManager.Model.SetChanged();
        }

        private void OnCloseButtonClick()
        {
            InternalHide();
        }

        private void VibrationToggleVisibility()
        {
            var isVibration = _gameManager.Model.IsVibration;
            _view.VibrationToggle.isOn = isVibration;
        }

        private void OnVibrationToggleClick(bool value)
        {
            _gameManager.Model.IsVibration = value;
            _gameManager.Model.Save();

            _vibrateManager.SetVibration(value);
            if (value == true)
                _vibrateManager.Vibrate();

            VibrationToggleVisibility();
        }

        private void ResetButtonClick()
        {
            _gameManager.Model.Remove();
            SceneManager.LoadScene(0, LoadSceneMode.Single);
        }

        private void OnJoystickVisibilityToggleClick(bool value)
        {
            _gameManager.Model.JoystickVisibility = value;
            _gameManager.Model.Save();

            _gameView.Joystick.JoystickVisibility(value);

            JoystickVisibilityToggleVisibility();
        }

        private void JoystickVisibilityToggleVisibility()
        {
            _view.JoystickVisibilityToggle.isOn = _gameManager.Model.JoystickVisibility;
        }
    }
}

