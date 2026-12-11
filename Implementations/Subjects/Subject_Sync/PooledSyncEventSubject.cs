using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный Subject с пулом: Get → fill → Invoke → Release.</summary>
    public class PooledSyncEventSubject : SyncEventSubject
    {
        /// <summary>Пул → заполнение → вызов → возврат в пул.</summary>
        /// <param name="fill">Заполнение полей события.</param>
        public void PublishPooled<TContainer>(Action<TContainer> fill)
            where TContainer : class, IPoolableEvent, new()
        {
            var container = EventPool<TContainer>.Get();
            try
            {
                fill?.Invoke(container);
                Publish(in container);
            }
            finally
            {
                EventPool<TContainer>.Release(container);
            }
        }
    }
}
