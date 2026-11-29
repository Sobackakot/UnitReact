using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронная публикация событий (struct/class без пула и pooled) в глобальный хаб.</summary>
    public static class FastEventHubSync
    {
        /// <summary>Настраивает gate (cooldown) для типа события.</summary>
        /// <param name="cooldownSeconds">Пауза между публикациями.</param>
        /// <param name="skipIfRunning">true — пропускать Publish во время cooldown.</param>
        public static void ConfigureGate<TContainer>(float cooldownSeconds, bool skipIfRunning)
        {
            HubSyncGateManager.Configure<TContainer>(cooldownSeconds, skipIfRunning);
        }

        /// <summary>Публикует событие (struct или class) в глобальный хаб без пула и аллокаций.</summary>
        /// <param name="evt">Экземпляр события.</param>
        public static void Publish<TContainer>(in TContainer evt)
        {
            HubSignatureValidator.Validate(typeof(TContainer), typeof(Action<TContainer>));

            if (!HubSyncGateManager.TryPass<TContainer>(out var gate))
                return;

            try
            {
                Dispatch(in evt);
            }
            finally
            {
                gate?.Exit();
            }
        }

        /// <summary>Публикует pooled-событие: Get → setup → handlers → Release.</summary>
        /// <param name="setup">Заполнение полей события (опционально).</param>
        public static void Publish<TContainer>(Action<TContainer> setup = null)
            where TContainer : class, IPoolableEvent, new()
        {
            HubSignatureValidator.Validate(typeof(TContainer), typeof(Action<TContainer>));

            if (!HubSyncGateManager.TryPass<TContainer>(out var gate))
                return;

            var evt = EventPool<TContainer>.Get();
            setup?.Invoke(evt);

            try
            {
                Dispatch(in evt);
            }
            finally
            {
                EventPool<TContainer>.Release(evt);
                gate?.Exit();
            }
        }

        private static void Dispatch<TContainer>(in TContainer evt)
        {
            var handlers = HubSyncCache<TContainer>.Handlers;
            for (int i = handlers.Count - 1; i >= 0; i--)
            {
                try
                {
                    handlers[i].Invoke(evt);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            }
        }
    }
}
