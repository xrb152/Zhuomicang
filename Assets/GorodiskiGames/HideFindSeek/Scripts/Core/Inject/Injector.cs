using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Injection
{
    public sealed class Injector
    {
        private readonly Dictionary<Type, FieldInfo[]> _fieldsMap;
        private readonly Context _context;

        public Injector(Context context)
        {
            _context = context;
            _fieldsMap = new Dictionary<Type, FieldInfo[]>(100);
        }

        public void Inject(object value)
        {
            if (null == value)
                return;

            var type = value.GetType();
            TryToMapFields(type);

            var fields = _fieldsMap[type];
            foreach (var fieldInfo in fields)
            {
                // 单个依赖缺失或类型不匹配时不能让整次注入中断，
                // 否则这个对象上排在后面的 [Inject] 字段会全部拿不到值。
                try
                {
                    var dependency = _context.Get(fieldInfo.FieldType);
                    if (null == dependency)
                        continue;

                    fieldInfo.SetValue(value, dependency);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Inject] 注入失败 " + type.FullName + "." + fieldInfo.Name + " : " + e.Message);
                }
            }
        }

        public T Get<T>() where T : class
        {
            return _context.Get<T>();
        }

        private void TryToMapFields(Type type)
        {
            if (_fieldsMap.ContainsKey(type))
                return;

            var fields = type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
            fields = fields.Where(temp => temp.GetCustomAttributes(typeof(Inject), true).Length > 0).ToArray();

            _fieldsMap[type] = fields;
        }
    }
}
