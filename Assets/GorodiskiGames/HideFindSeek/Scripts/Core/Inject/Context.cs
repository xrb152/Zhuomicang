using System;
using System.Collections.Generic;
using UnityEngine;

namespace Injection
{
    public sealed class Context : IDisposable
    {
        private readonly Dictionary<Type, object> _objectsMap;
        private readonly HashSet<Type> _missingLogged;

        public Context()
        {
            _objectsMap = new Dictionary<Type, object>(100);
            _missingLogged = new HashSet<Type>();
            _objectsMap[typeof(Context)] = this;
        }

        public Context(Context parent)
        {
            _objectsMap = new Dictionary<Type, object>(parent._objectsMap);
            _missingLogged = new HashSet<Type>();
            _objectsMap[typeof(Context)] = this;
        }

        public void Dispose()
        {
            foreach (var item in _objectsMap)
            {
                if (this == item.Value)
                    continue;

                if (item.Value is IDisposable)
                {
                    (item.Value as IDisposable).Dispose();
                }
            }
            _objectsMap.Clear();
        }

        public void Install(params object[] objects)
        {
            foreach (object obj in objects)
            {
                // 场景里若存在 Missing 脚本，GetComponents 会返回 null 元素，
                // 直接 obj.GetType() 会抛空引用并中断整批安装，导致后面的组件全部丢失。
                if (null == obj)
                    continue;

                _objectsMap[obj.GetType()] = obj;
            }
        }

        public void InstallByType(object obj, Type type)
        {
            if (null == obj || null == type)
                return;

            _objectsMap[type] = obj;
        }

        public void ApplyInstall()
        {
            var injector = Get<Injector>();
            if (null == injector)
                return;

            var values = new List<object>(_objectsMap.Values);
            foreach (object obj in values)
            {
                injector.Inject(obj);
            }
        }

        public void Uninstall(params object[] objects)
        {
            foreach (object obj in objects)
            {
                if (null == obj)
                    continue;

                _objectsMap.Remove(obj.GetType());
            }
        }

        public T Get<T>() where T : class
        {
            object value;
            if (_objectsMap.TryGetValue(typeof(T), out value))
                return (T)value;

            LogMissing(typeof(T));
            return null;
        }

        public object Get(Type type)
        {
            if (null == type)
                return null;

            object value;
            if (_objectsMap.TryGetValue(type, out value))
                return value;

            LogMissing(type);
            return null;
        }

        public bool Contains<T>() where T : class
        {
            return _objectsMap.ContainsKey(typeof(T));
        }

        // 取不到依赖时只记录一次，不再抛异常。原来直接索引字典会抛 KeyNotFoundException，
        // 一旦发生在按钮回调里，整个点击事件就中断了（例如点“开始”进不去游戏）。
        private void LogMissing(Type type)
        {
            if (null == type)
                return;

            if (!_missingLogged.Add(type))
                return;

            Debug.LogWarning("[Inject] 容器里没有类型 " + type.FullName + "，已按 null 处理。");
        }
    }
}
