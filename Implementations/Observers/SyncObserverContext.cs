using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный observer: Register → SubscribeAll → React (struct/class).</summary>
    public abstract class SyncObserverContext : IObserver
    {
        private readonly ISubscriptionRouter _router;
        private readonly IActionSignatureRegistry _registry;
        private readonly CompositeDisposable _externalSubscriptions = new();

        /// <summary>Глобальный режим (FastEventHub).</summary>
        protected SyncObserverContext()
        {
            _router = new GlobalEventRouter();
        }

        /// <summary>Локальный Subject.</summary>
        protected SyncObserverContext(IEventSubjectCore subject, IActionSignatureRegistry registry)
        {
            _registry = registry;
            _router = subject != null
                ? new LocalEventRouter(subject)
                : new GlobalEventRouter();
        }

        /// <summary>Подписка на внешний C# event с авто-отпиской в UnsubscribeAll.</summary>
        public IDisposable SubscribeExternal<TDelegate>(
            Action<TDelegate> addHandler,
            Action<TDelegate> removeHandler,
            TDelegate handler)
            where TDelegate : Delegate
        {
            if (addHandler == null) throw new ArgumentNullException(nameof(addHandler));
            if (removeHandler == null) throw new ArgumentNullException(nameof(removeHandler));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            try
            {
                addHandler(handler);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogException(e);
            }

            var subscription = Subscription.Create(() =>
            {
                try
                {
                    removeHandler(handler);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            });

            _externalSubscriptions.Add(subscription);
            return subscription;
        }

        /// <summary>Подписывает observer на все зарегистрированные типы событий.</summary>
        public void SubscribeAll() => _router.SubscribeAll(this);

        /// <summary>Отписка от всех событий и внешних подписок.</summary>
        public void UnsubscribeAll()
        {
            _router.UnsubscribeAll(this);
            _externalSubscriptions.Dispose();
        }

        /// <summary>Регистрирует sync-обработчик. После всех Register — SubscribeAll.</summary>
        /// <param name="handler">Действие при событии.</param>
        public void Register<TContainer>(Action<TContainer> handler)
        {
            var type = typeof(TContainer);
            if (_registry != null)
                _registry.RegisterSignature(type, typeof(Action<TContainer>));
            else
                HubSignatureValidator.RegisterSignature(type, typeof(Action<TContainer>));

            _router.RegisterSync(handler);
        }

        /// <summary>Вызывается Subject'ом. Не вызывайте из игрового кода.</summary>
        /// <param name="container">Экземпляр события.</param>
        public void React<TContainer>(in TContainer container)
        {
            var type = typeof(TContainer);
            if (!_router.TryGetHandlers(type, out var delegates))
                throw new InvalidOperationException($"No Action<{type.Name}> handler registered.");

            for (int i = 0; i < delegates.Count; i++)
            {
                if (delegates[i] is not Action<TContainer> action)
                    continue;

                try
                {
                    action.Invoke(container);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            }
        }
    }
}
