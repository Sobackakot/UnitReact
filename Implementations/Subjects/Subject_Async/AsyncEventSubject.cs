using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный Subject: PublishAsync и cooldown-gate (struct/class).</summary>
    public class AsyncEventSubject : IAsyncEventSubject
    {
        private readonly AsyncGatedSubject _engine = new();

        /// <summary>Подписывает наблюдателя на тип события.</summary>
        public void Subscribe(Type eventType, IObserver observer) => _engine.Subscribe(eventType, observer);

        /// <summary>Отписывает наблюдателя от типа события.</summary>
        public void Unsubscribe(Type eventType, IObserver observer) => _engine.Unsubscribe(eventType, observer);

        /// <summary>Регистрирует ожидаемую сигнатуру для типа события.</summary>
        public void RegisterSignature(Type eventType, Type delegateType) => _engine.RegisterSignature(eventType, delegateType);

        /// <summary>Включает async-gate для <typeparamref name="TContainer"/>.</summary>
        public void ConfigureAsyncGate<TContainer>(float cooldownSeconds, bool skipIfRunning) =>
            _engine.ConfigureAsyncGate<TContainer>(cooldownSeconds, skipIfRunning);

        /// <summary>Доставляет событие всем async-наблюдателям и ждёт завершения.</summary>
        /// <param name="container">Экземпляр события.</param>
        public async UniTask PublishAsync<TContainer>(TContainer container)
        {
            Type eventType = typeof(TContainer);
            Type signatureType = typeof(Func<TContainer, CancellationToken, UniTask>);
            _engine.Validate(eventType, signatureType);

            if (!_engine.TryEnterAsyncGate(eventType, out CancellationToken token))
                return;

            try
            {
                var live = _engine.SnapshotAsyncObserver(eventType);
                var tasks = ListPool<UniTask>.Rent();
                try
                {
                    foreach (var o in live)
                        tasks.Add(SafeReactAsync(o, container, token));

                    await UniTask.WhenAll(tasks).AttachExternalCancellation(token);
                }
                finally
                {
                    ListPool<UniTask>.Return(tasks);
                    ListPool<AsyncObserverContext>.Return(live);
                }
            }
            finally
            {
                _engine.ExitAsyncGate(eventType);
            }
        }

        private static async UniTask SafeReactAsync<TContainer>(
            AsyncObserverContext observer,
            TContainer container,
            CancellationToken token)
        {
            try
            {
                await observer.ReactAsync(container, token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
