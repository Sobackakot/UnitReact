using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>База observer: локальный Subject или глобальный FastEventHub.</summary>
    public abstract class ObserverContextBase : IObserver
    {
        private protected readonly ISubscriptionRouter router;
        protected readonly IActionSignatureRegistry registry;

        private readonly CompositeDisposable _externalSubscriptions = new();

        /// <summary>Глобальный режим (FastEventHub).</summary>
        protected ObserverContextBase()
        {
            router = new GlobalEventRouter();
        }

        /// <summary>Локальный Subject, если <paramref name="subject"/> задан; иначе глобальный хаб.</summary>
        /// <param name="subject">Локальный subject (или null).</param>
        /// <param name="registry">Реестр сигнатур subject'а.</param>
        protected ObserverContextBase(IEventSubjectCore subject, IActionSignatureRegistry registry)
        {
            this.registry = registry;
            router = subject != null
                ? new LocalEventRouter(subject)
                : new GlobalEventRouter();
        }

        /// <summary>Подписка на внешний C# event с авто-отпиской в UnsubscribeAll.</summary>
        /// <param name="addHandler">Добавление делегата.</param>
        /// <param name="removeHandler">Удаление делегата.</param>
        /// <param name="handler">Сам обработчик.</param>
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
        public void SubscribeAll() => router.SubscribeAll(this);

        /// <summary>Отписка от всех событий и внешних подписок.</summary>
        public void UnsubscribeAll()
        {
            router.UnsubscribeAll(this);
            _externalSubscriptions.Dispose();
        }
    }
}
