using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронная реакция на событие (вызывается Subject'ом).</summary>
    public interface ISyncObserverHandler : IObserver
    {
        /// <summary>Обрабатывает событие <typeparamref name="TContainer"/>.</summary>
        /// <param name="evt">Экземпляр события.</param>
        void React<TContainer>(TContainer evt) where TContainer : class;
    }
}
