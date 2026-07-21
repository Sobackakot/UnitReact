using System;
using System.Collections.Generic;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Хранит значение и уведомляет подписчиков при изменении. Подписка сразу получает текущее Value.</summary>
    public class ReactiveProperty<T> : IReadOnlyReactiveProperty<T>
    {
        private T _value;
        private readonly List<Action<T>> _observers = new();

        /// <summary>Создаёт свойство с начальным значением.</summary>
        /// <param name="initialValue">Стартовое значение.</param>
        public ReactiveProperty(T initialValue = default) => _value = initialValue;

        /// <summary>Текущее значение. Сеттер с тем же значением не уведомляет.</summary>
        public T Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_value, value)) return;
                _value = value;

                for (int i = _observers.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        _observers[i](_value);
                    }
                    catch (Exception e)
                    {
                        UnityEngine.Debug.LogException(e);
                    }
                }
            }
        }

        /// <summary>Подписка. Сразу вызывается с текущим Value. Dispose — отписка.</summary>
        /// <param name="action">Колбэк при изменении.</param>
        public IDisposable Subscribe(Action<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            try
            {
                action(_value);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogException(e);
            }

            _observers.Add(action);

            return Subscription.Create(() => _observers.Remove(action));
        }

        /// <summary>Снимает всех подписчиков.</summary>
        public void Dispose() => _observers.Clear();

        /// <summary>Неявное приведение к <typeparamref name="T"/> (текущее Value).</summary>
        public static implicit operator T(ReactiveProperty<T> property) => property.Value;
    }
}
