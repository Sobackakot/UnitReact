using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный Subject с пулом событий (<see cref="IPoolableEvent"/>).</summary>
    public interface IPooledSyncEventSubject : ISyncEventSubject
    {
        /// <summary>Берёт событие из пула, заполняет через <paramref name="fill"/>, вызывает обработчики, возвращает в пул.</summary>
        /// <param name="fill">Заполнение полей события перед вызовом.</param>
        void InvokePooledAction<TContainer>(Action<TContainer> fill)
            where TContainer : class, IPoolableEvent, new();
    }
}
