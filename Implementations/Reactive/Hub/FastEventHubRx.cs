using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Rx-обёртка FastEventHub: Receive → Where/Take/Subscribe (struct/class).</summary>
    public static class FastEventHubRx
    {
        /// <summary>Поток sync-событий хаба для операторов и подписки (TContainer — любой struct/class).</summary>
        public static ISubscribable<TContainer> Receive<TContainer>()
        {
            return new HubObservable<TContainer>();
        }

        /// <summary>Подписка на синхронный кэш хаба для одного типа.</summary>
        private class HubObservable<TContainer> : ISubscribable<TContainer>
        {
            public IDisposable Subscribe(Action<TContainer> action)
            {
                if (action == null) throw new ArgumentNullException(nameof(action));
                HubSyncCache<TContainer>.Add(action);
                return Subscription.Create(() => HubSyncCache<TContainer>.Remove(action));
            }
        }
    }
}
