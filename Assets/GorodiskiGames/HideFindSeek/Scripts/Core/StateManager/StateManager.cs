using System;
using System.Collections.Generic;
using Injection;

namespace Game.Core
{
    public class StateManager<T> : IDisposable where T : State
    {
        protected readonly OneListener<T> _onChangeState = new OneListener<T>();
        public event Action<T> CHANGE_STATE
        {
            add { _onChangeState.Add(value); }
            remove { _onChangeState.Remove(value); }
        }

        [Inject]
        protected Injector _injector;

        private readonly Dictionary<Type, T> _statesMap;
        protected T _state;

        public bool IsLogEnabled;

        public StateManager()
        {
            IsLogEnabled = true;
            _statesMap = new Dictionary<Type, T>(10);
            _state = null;
        }

        public void Dispose()
        {
            if (null != _state)
            {
                _state.Dispose();
            }

            _state = null;
            _statesMap.Clear();
        }

        public virtual T Current
        {
            get { return _state; }
            protected set
            {
                if (null != _state)
                {
                    // 旧状态收尾出错不能打断切换：否则 _state 不会更新，
                    // 状态机停在原地，表现就是点“开始”后菜单一直挂着、进不去对局。
                    try
                    {
                        _state.Dispose();
                    }
                    catch (Exception exception)
                    {
                        Log.Exception(exception);
                    }
                }

                _state = value;

                if (IsLogEnabled)
                {
                    Log.Info("Change state " + _state);
                }

                try
                {
                    _state.Initialize();
                }
                catch (Exception exception)
                {
                    // 初始化失败也要把状态记下来，避免下一次切换重复执行同一段坏逻辑
                    Log.Exception(exception);
                }

                _onChangeState.Invoke(_state);
            }
        }

        public void SwitchToState(T state)
        {
            _injector.Inject(state);
            this.Current = state;
        }

        public void SwitchToState<T1>()
        {
            SwitchToState(typeof(T1));
        }

        public void SwitchToState(Type type)
        {
            if (!_statesMap.ContainsKey(type))
            {
                _statesMap[type] = (T)Activator.CreateInstance(type);
            }

            var state = _statesMap[type];
            _injector.Inject(state);
            this.Current = state;
        }
    }
}