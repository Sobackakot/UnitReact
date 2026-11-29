using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Оператор Select: ленивое преобразование каждого элемента потока.</summary>
    internal class SelectObservable<TSource, TResult> : ISubscribable<TResult>
    {
        private readonly ISubscribable<TSource> _source;
        private readonly Func<TSource, TResult> _selector;

        /// <summary>Создаёт оператор для <paramref name="source"/> с функцией <paramref name="selector"/>.</summary>
        internal SelectObservable(ISubscribable<TSource> source, Func<TSource, TResult> selector)
        {
            _source = source;
            _selector = selector;
        }

        /// <summary>Подписывается на источник и передаёт в <paramref name="action"/> преобразованное значение.</summary>
        public IDisposable Subscribe(Action<TResult> action)
        { 
            return _source.Subscribe(data =>
            {
                action(_selector(data));
            });
        }
    }
}