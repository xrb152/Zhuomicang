using Game.Core.UI;
using Game.Managers;
using Game.States;
using Injection;

namespace Game.UI.Hud
{
    public sealed class GameMenuHudMediator : Mediator<GameMenuHudView>
    {
        private const string _levelPattern = "{0} {1}";
        private const string _arenaWord = "竞技场";

        [Inject] private GameStateManager _gameStateManager;
        [Inject] private GameManager _gameManager;
        [Inject] private HudManager _hudManager;

        protected override void Show()
        {
            if (null == _view)
            {
                Log.Error("[HUD] 主菜单视图为空，无法显示");
                return;
            }

            int level = null != _gameManager ? _gameManager.Model.Level : 0;

            if (null != _view.LevelLabetText)
                _view.LevelLabetText.text = string.Format(_levelPattern, _arenaWord, level);

            if (null != _gameManager)
                _view.Model = _gameManager.Model;

            // 逐个判空：任意一个引用丢失都只影响对应按钮，不会让整个 Show() 中断
            //（Show() 中途抛异常会导致菜单已经亮着却没进 HUD 列表，再也关不掉）
            if (null != _view.SettingsButton)
                _view.SettingsButton.onClick.AddListener(OnSettingsButtonClicked);
            if (null != _view.PlayButton)
                _view.PlayButton.onClick.AddListener(OnPlayButtonClicked);
            if (null != _view.ShopButton)
                _view.ShopButton.onClick.AddListener(OnShopButtonClicked);

            Log.Info("[HUD] 主菜单显示，竞技场 " + level + "，开始按钮 " + (null != _view.PlayButton ? "已绑定" : "缺失"));
        }

        protected override void Hide()
        {
            if (null == _view)
                return;

            if (null != _view.SettingsButton)
                _view.SettingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            if (null != _view.PlayButton)
                _view.PlayButton.onClick.RemoveListener(OnPlayButtonClicked);
            if (null != _view.ShopButton)
                _view.ShopButton.onClick.RemoveListener(OnShopButtonClicked);
        }

        private void OnShopButtonClicked()
        {
            _hudManager.ShowAdditional<ShopHudMediator>();
        }

        private void OnPlayButtonClicked()
        {
            Log.Info("[HUD] 点击开始，准备进入对局");

            if (null == _gameStateManager)
            {
                Log.Error("[HUD] 状态机为空，无法开始游戏");
                return;
            }

            if(_gameManager.Model.IsSeek)
                _gameStateManager.SwitchToState(typeof(GamePlaySeekState));
            else
                _gameStateManager.SwitchToState(typeof(GamePlayHideState));
        }

        private void OnSettingsButtonClicked()
        {
            _hudManager.ShowAdditional<SettingsHudMediator>();
        }
    }
}