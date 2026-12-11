using Cysharp.Threading.Tasks;
using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный Subject с пулом: Get → fill → InvokeAsync → Release.</summary>
    public class PooledAsyncEventSubject : AsyncEventSubject
    {
        /// <summary>Пул → заполнение → async-вызов → возврат в пул.</summary>
        /// <param name="fill">Заполнение полей события.</param>
        public async UniTask PublishPooledAsync<TContainer>(Action<TContainer> fill)
             where TContainer : class, IPoolableEvent, new()
        {
            var container = EventPool<TContainer>.Get();
            try
            {
                fill?.Invoke(container);
                await PublishAsync(container);
            }
            finally
            { 
                EventPool<TContainer>.Release(container);
            }
        }
    }
}
