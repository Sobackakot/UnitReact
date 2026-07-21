using System;
using System.Collections.Generic;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Внутренний канал для MessageBroker. Снаружи используйте MessageBroker / *EventSubject.</summary>
    internal class Subject<T> : ISubscribable<T>, IDisposable
    {
        private readonly List<Action<T>> _observers = new();

        /// <summary>Публикует значение всем подписчикам.</summary>
        /// <param name="eventData">Данные события.</param>
        public void Publish(T eventData)
        {
            for (int i = _observers.Count - 1; i >= 0; i--)
            {
                try
                {
                    _observers[i](eventData);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            }
        }

        /// <summary>Подписка. Dispose — отписка.</summary>
        /// <param name="action">Колбэк при Publish.</param>
        public IDisposable Subscribe(Action<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            _observers.Add(action);

            return Subscription.Create(() => _observers.Remove(action));
        }

        /// <summary>Снимает всех подписчиков.</summary>
        public void Clear() => _observers.Clear();

        /// <summary>То же, что <see cref="Clear"/>.</summary>
        public void Dispose() => Clear();
    }
}
