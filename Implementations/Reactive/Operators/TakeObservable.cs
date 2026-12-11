using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Поток, который отдаёт первые N значений и после этого закрывает подписку.</summary>
    internal class TakeObservable<T> : ISubscribable<T>
    {
        private readonly ISubscribable<T> _source;
        private readonly int _count;

        internal TakeObservable(ISubscribable<T> source, int count)
        {
            _source = source;
            _count = count;
        }

        public IDisposable Subscribe(Action<T> action)
            => TakeSubscription<T>.Create(_source, _count, action);
    }
}
