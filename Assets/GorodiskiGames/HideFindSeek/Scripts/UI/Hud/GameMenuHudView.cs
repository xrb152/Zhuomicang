using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utilities;

namespace Game.UI.Hud
{
    public sealed class GameMenuHudView : BaseHudWithModel<GameModel>
    {
        [SerializeField] private Button _settingsButton;
        [SerializeField] private TMP_Text _cashText;
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private TMP_Text _levelLabetText;

        public Button SettingsButton => _settingsButton;
        public Button PlayButton => _playButton;
        public Button ShopButton => _shopButton;
        public TMP_Text LevelLabetText => _levelLabetText;

        protected override void OnEnable()
        {

        }

        protected override void OnDisable()
        {
            
        }

        protected override void OnModelChanged(GameModel model)
        {
            // 引用偶尔会丢（脚本/字段在打包环节被改动时会变 null），
            // 判空避免一个文本刷新把整个 HUD 显示流程打断。
            if (null == _cashText || null == model)
                return;

            _cashText.text = MathUtil.NiceCash(model.Cash);
        }
    }
}