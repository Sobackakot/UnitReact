using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Хранит sync-gate хаба по типу события и решает, пропускать ли Publish.</summary>
    internal static class HubSyncGateManager
    {
        /// <summary>Gate синхронного хаба для одного типа события.</summary>
        private static class Cache<TContainer>
        {
            public static SyncEventGate Gate;
        }

        public static void Configure<TContainer>(float cooldownSeconds, bool skipIfRunning)
        {
            Cache<TContainer>.Gate = new SyncEventGate(cooldownSeconds, skipIfRunning);
        }

        public static bool TryPass<TContainer>(out SyncEventGate gate)
        {
            gate = Cache<TContainer>.Gate;
            if (gate != null)
                return gate.TryEnter();
            return true;
        }
    }
}
