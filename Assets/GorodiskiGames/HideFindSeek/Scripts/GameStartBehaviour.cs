using Game.Core;
using Game.Managers;
using Game.States;
using Injection;
using System;
using UnityEngine;

namespace Game
{
    public sealed class GameStartBehaviour : MonoBehaviour
    {
        private Timer _timer;
        public Context Context { get; private set; }

        private void Start()
        {
            _timer = new Timer();

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Application.runInBackground = true;

            var context = new Context();

            context.Install(
                new Injector(context),
                new GameStateManager(),
                new HudManager(),
                new ResourcesManager(),
                new AdsManager(),
                new iOSAuthorizationTrackingManager(),
                new IAPManager(),
                new VibrateManager()
            );

            context.Install(GetComponents<Component>());
            context.Install(_timer);

            // 兜底：GetComponents 在个别构建环境下可能拿不到 GameView（脚本挂载被判定为缺失），
            // 显式补一次，保证 HudManager 的 [Inject] GameView 有来源。
            var gameView = GetComponent<GameView>();
            if (null == gameView)
            {
                gameView = FindObjectOfType<GameView>();
            }

            if (null != gameView)
            {
                context.InstallByType(gameView, typeof(GameView));
            }
            else
            {
                Log.Error("[Boot] 场景里找不到 GameView，HUD / 相机 / 摇杆都会取不到。");
            }

            try
            {
                context.ApplyInstall();
            }
            catch (Exception exception)
            {
                // 注入失败不能让启动流程中断，否则 SwitchToState 不执行，
                // 状态机停住、所有 Hud 保持未激活，表现就是卡在初始画面。
                Log.Exception(exception);
            }

            context.Get<GameStateManager>().SwitchToState(typeof(GameInitializeState));

            Context = context;
        }

        public void Reload()
        {
            Context.Get<GameStateManager>().Dispose();
            Context.Dispose();
            Start();
        }

        private void Update()
        {
            _timer.Update();
        }

        private void LateUpdate()
        {
            _timer.LateUpdate();
        }

        private void FixedUpdate()
        {
            _timer.FixedUpdate();
        }
    }
}