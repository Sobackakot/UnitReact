using Cysharp.Threading.Tasks;
using System;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронная публикация событий (struct/class без пула и pooled) в глобальный хаб.</summary>
    public static class FastEventHubAsync
    {
        /// <summary>Настраивает async-gate для типа события.</summary>
        /// <param name="cooldownSeconds">Пауза между публикациями.</param>
        /// <param name="skipIfRunning">true — пропускать PublishAsync во время cooldown.</param>
        public static void ConfigureGate<TContainer>(float cooldownSeconds, bool skipIfRunning)
        {
            HubAsyncGateManager.Configure<TContainer>(cooldownSeconds, skipIfRunning);
        }

        /// <summary>Подписка на async-канал. Dispose — отписка.</summary>
        /// <param name="handler">Async-обработчик.</param>
        public static IDisposable Subscribe<TContainer>(Func<TContainer, CancellationToken, UniTask> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            HubSignatureValidator.RegisterSignature(typeof(TContainer), typeof(Func<TContainer, CancellationToken, UniTask>));
            HubAsyncCache<TContainer>.Add(handler);
            return Subscription.Create(() => HubAsyncCache<TContainer>.Remove(handler));
        }

        /// <summary>Публикует событие (struct или class) и ждёт все async-обработчики.</summary>
        /// <param name="evt">Экземпляр события.</param>
        public static async UniTask PublishAsync<TContainer>(TContainer evt)
        {
            HubSignatureValidator.Validate(typeof(TContainer), typeof(Func<TContainer, CancellationToken, UniTask>));

            if (!HubAsyncGateManager.TryPass<TContainer>(out var gate, out var token))
                return;

            try
            {
                await DispatchAsync(evt, token);
            }
            finally
            {
                gate?.Complete();
            }
        }

        /// <summary>Публикует pooled-событие и ждёт все async-обработчики.</summary>
        /// <param name="setup">Заполнение полей события (опционально).</param>
        public static async UniTask PublishAsync<TContainer>(Action<TContainer> setup = null)
            where TContainer : class, IPoolableEvent, new()
        {
            HubSignatureValidator.Validate(typeof(TContainer), typeof(Func<TContainer, CancellationToken, UniTask>));

            if (!HubAsyncGateManager.TryPass<TContainer>(out var gate, out var token))
                return;

            var evt = EventPool<TContainer>.Get();
            setup?.Invoke(evt);

            try
            {
                await DispatchAsync(evt, token);
            }
            finally
            {
                EventPool<TContainer>.Release(evt);
                gate?.Complete();
            }
        }

        private static async UniTask DispatchAsync<TContainer>(TContainer evt, CancellationToken token)
        {
            var handlers = HubAsyncCache<TContainer>.Handlers;
            int count = handlers.Count;

            if (count == 1)
            {
                await SafeInvokeAsync(handlers[0], evt, token);
            }
            else if (count > 1)
            {
                var tasks = ListPool<UniTask>.Rent();
                for (int i = count - 1; i >= 0; i--)
                {
                    tasks.Add(SafeInvokeAsync(handlers[i], evt, token));
                }
                await UniTask.WhenAll(tasks);
                ListPool<UniTask>.Return(tasks);
            }
        }

        private static async UniTask SafeInvokeAsync<TContainer>(
            Func<TContainer, CancellationToken, UniTask> handler,
            TContainer evt,
            CancellationToken token)
        {
            try
            {
                await handler.Invoke(evt, token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogException(e);
            }
        }
    }
}
