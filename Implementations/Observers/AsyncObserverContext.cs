using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный observer: RegisterAsync → SubscribeAll → ReactAsync (struct/class).</summary>
    public abstract class AsyncObserverContext : IObserver
    {
        private readonly ISubscriptionRouter _router;
        private readonly IActionSignatureRegistry _registry;
        private readonly CompositeDisposable _externalSubscriptions = new();

        /// <summary>Глобальный режим (FastEventHub).</summary>
        protected AsyncObserverContext()
        {
            _router = new GlobalEventRouter();
        }

        /// <summary>Локальный Subject.</summary>
        public AsyncObserverContext(IEventSubjectCore subject, IActionSignatureRegistry registry)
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

        /// <summary>Регистрирует async-обработчик. После — SubscribeAll.</summary>
        /// <param name="handler">Async-действие при публикации.</param>
        public void RegisterAsync<TContainer>(Func<TContainer, CancellationToken, UniTask> handler)
        {
            var type = typeof(TContainer);
            if (_registry != null)
                _registry.RegisterSignature(type, typeof(Func<TContainer, CancellationToken, UniTask>));
            else
                HubSignatureValidator.RegisterSignature(type, typeof(Func<TContainer, CancellationToken, UniTask>));

            _router.RegisterAsync(handler);
        }

        /// <summary>Вызывается Subject'ом. Не вызывайте из игрового кода.</summary>
        /// <param name="evt">Экземпляр события.</param>
        /// <param name="token">Токен отмены.</param>
        public async UniTask ReactAsync<TContainer>(TContainer evt, CancellationToken token)
        {
            var type = typeof(TContainer);
            if (!_router.TryGetHandlers(type, out var delegates))
                throw new InvalidOperationException($"No async handler registered for {type.Name}");

            for (int i = 0; i < delegates.Count; i++)
            {
                if (delegates[i] is not Func<TContainer, CancellationToken, UniTask> taskHandler)
                    continue;

                try
                {
                    await taskHandler.Invoke(evt, token);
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
}
