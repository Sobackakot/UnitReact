using Cysharp.Threading.Tasks;
using System;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Регистрация асинхронных обработчиков событий.</summary>
    public interface IAsyncObserverRegistrar : IObserver
    {
        /// <summary>Регистрирует async-обработчик для <typeparamref name="TContainer"/>. После — SubscribeAll / SubscribeAllAsync.</summary>
        /// <param name="handler">Async-действие при публикации.</param>
        void RegisterAsync<TContainer>(Func<TContainer, CancellationToken, UniTask> handler)
            where TContainer : class;
    }
}
