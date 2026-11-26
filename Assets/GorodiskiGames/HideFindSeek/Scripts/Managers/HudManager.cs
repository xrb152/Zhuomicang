using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.UI;
using Game.UI;
using Game.UI.Hud;
using Injection;

namespace Game.Managers
{
    public sealed class HudManager
    {
        [Inject] private GameView _gameView;
        [Inject] private Injector _injector;

        private Mediator _openedHud;
        private readonly List<Mediator> _additionalHuds;

        public HudManager()
        {
            _additionalHuds = new List<Mediator>();
        }

        public bool IsShowed<T>()
        {
            return _additionalHuds.Any(temp => temp is T) || _openedHud is T;
        }

        public T ShowSingle<T>(params object[] args) where T : Mediator
        {
            if (null != _openedHud)
            {
                HideSingle();
            }

            var hud = (Mediator)Activator.CreateInstance(typeof(T), args);
            _injector.Inject(hud);

            var hudType = hud.ViewType;
            var hudView = _gameView.AllHuds().FirstOrDefault(temp => null != temp && temp.GetType() == hudType);

            if (null == hudView)
            {
                Log.Error("[HUD] GameView 里找不到 " + hudType.Name + "，无法显示 " + typeof(T).Name);
                return (T)hud;
            }

            _openedHud = hud;
            hud.Mediate(hudView);

            try
            {
                hud.InternalShow();
            }
            catch (Exception exception)
            {
                // 视图已经激活但 Show() 内部炸了，如果不收尾就会留在屏幕上关不掉（“按钮一直常驻”）
                Log.Exception(exception);
                _openedHud = null;
                SafeHide(hud);
            }

            return (T)hud;
        }

        public void HideSingle()
        {
            if (null == _openedHud)
                return;

            var hud = _openedHud;
            _openedHud = null;
            SafeHide(hud);
        }

        public T ShowAdditional<T>(params object[] args) where T : Mediator
        {
            var hud = (Mediator)Activator.CreateInstance(typeof(T), args);
            _injector.Inject(hud);

            var hudType = hud.ViewType;
            var hudView = _gameView.AllHuds().FirstOrDefault(temp => null != temp && temp.GetType() == hudType);

            if (null == hudView)
            {
                Log.Error("[HUD] GameView 里找不到 " + hudType.Name + "，无法显示 " + typeof(T).Name);
                return (T)hud;
            }

            hud.Mediate(hudView);

            // 先记录再显示：InternalShow 会先把视图 IsActive 设成 true 再调 Show()，
            // 万一 Show() 抛异常，视图已经亮在屏幕上了。只有先进列表，HideAdditional 才能把它关掉，
            // 否则就是“开始按钮/菜单一直常驻且点不动”的幽灵 HUD。
            _additionalHuds.Add(hud);

            try
            {
                hud.InternalShow();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
                _additionalHuds.Remove(hud);
                SafeHide(hud);
            }

            return (T)hud;
        }

        public void HideAdditional<T>()
        {
            for (int i = _additionalHuds.Count - 1; i >= 0; i--)
            {
                var hud = _additionalHuds[i];

                if (!(hud is T))
                    continue;

                // 先移除引用，再做隐藏，隐藏过程中抛异常也不会让它残留在列表里
                _additionalHuds.RemoveAt(i);
                SafeHide(hud);
            }
        }

        private static void SafeHide(Mediator hud)
        {
            if (null == hud)
                return;

            try
            {
                hud.InternalHide();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }

            try
            {
                hud.Unmediate();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
        }
    }
}