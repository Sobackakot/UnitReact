using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Адаптер C# event → <see cref="ISubscribable{T}"/> (любой struct/class).</summary>
    public static class EventBinding
    {
        /// <summary>Оборачивает add/remove делегата события в подписку (T — любой struct/class).</summary>
        /// <param name="add">Добавление обработчика (например e =&gt; btn.onClick += e).</param>
        /// <param name="remove">Удаление обработчика.</param>
        public static ISubscribable<T> FromEvent<T>(Action<Action<T>> add, Action<Action<T>> remove)
        {
            return new EventObservable<T>(add, remove);
        }

        /// <summary>Подписка, которая вешает обработчик на чужой C# event и снимает его в Dispose.</summary>
        private class EventObservable<T> : ISubscribable<T>
        {
            private readonly Action<Action<T>> _add;
            private readonly Action<Action<T>> _remove;

            public EventObservable(Action<Action<T>> add, Action<Action<T>> remove)
            {
                _add = add;
                _remove = remove;
            }

            public IDisposable Subscribe(Action<T> action)
            {
                _add(action);
                var remove = _remove;
                return Subscription.Create(() => remove(action));
            }
        }
    }
}
