using System;
using UnityEngine;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный Subject: Publish и cooldown-gate (struct/class).</summary>
    public class SyncEventSubject : ISyncEventSubject
    {
        private readonly SyncGatedSubject _engine = new();

        /// <summary>Подписывает наблюдателя на тип события.</summary>
        public void Subscribe(Type eventType, IObserver observer) => _engine.Subscribe(eventType, observer);

        /// <summary>Отписывает наблюдателя от типа события.</summary>
        public void Unsubscribe(Type eventType, IObserver observer) => _engine.Unsubscribe(eventType, observer);

        /// <summary>Регистрирует ожидаемую сигнатуру для типа события.</summary>
        public void RegisterSignature(Type eventType, Type delegateType) => _engine.RegisterSignature(eventType, delegateType);

        /// <summary>Включает gate для <typeparamref name="TContainer"/>.</summary>
        public void ConfigureGate<TContainer>(float cooldownSeconds, bool skipIfRunning) =>
            _engine.ConfigureGate<TContainer>(cooldownSeconds, skipIfRunning);

        /// <summary>Доставляет событие всем sync-наблюдателям.</summary>
        /// <param name="container">Экземпляр события.</param>
        public void Publish<TContainer>(in TContainer container)
        {
            _engine.Validate(typeof(TContainer), typeof(Action<TContainer>));

            if (!_engine.TryEnterGate(typeof(TContainer)))
                return;

            try
            {
                var live = _engine.SnapshotSyncObserver(typeof(TContainer));
                try
                {
                    foreach (var o in live)
                    {
                        try
                        {
                            o.React(in container);
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }
                }
                finally
                {
                    ListPool<SyncObserverContext>.Return(live);
                }
            }
            finally
            {
                _engine.ExitGate(typeof(TContainer));
            }
        }
    }
}
