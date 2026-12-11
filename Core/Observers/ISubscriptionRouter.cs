using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Lucky38.UnitReact.Core
{
    /// <summary>
    /// Strategy: routes observer registration/subscribe to local Subject or global hub caches.
    /// </summary>
    internal interface ISubscriptionRouter
    {
        /// <summary>Запоминает синхронный обработчик типа <typeparamref name="TContainer"/>.</summary>
        void RegisterSync<TContainer>(Action<TContainer> handler);

        /// <summary>Запоминает асинхронный обработчик типа <typeparamref name="TContainer"/>.</summary>
        void RegisterAsync<TContainer>(Func<TContainer, CancellationToken, UniTask> handler);

        /// <summary>Подписывает наблюдателя на все типы, для которых уже вызван Register.</summary>
        void SubscribeAll(IObserver observer);

        /// <summary>Снимает наблюдателя со всех зарегистрированных типов.</summary>
        void UnsubscribeAll(IObserver observer);

        /// <summary>
        /// Local router only: handlers for React / ReactAsync. Global returns false.
        /// </summary>
        bool TryGetHandlers(Type eventType, out List<Delegate> handlers);
    }
}
