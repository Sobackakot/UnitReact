using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Хранит async-gate хаба по типу события и решает, пропускать ли PublishAsync.</summary>
    internal static class HubAsyncGateManager
    {
        /// <summary>Gate асинхронного хаба для одного типа события.</summary>
        private static class Cache<TContainer>
        {
            public static HubAsyncGate Gate;
        }

        public static void Configure<TContainer>(float cooldownSeconds, bool skipIfRunning)
        {
            Cache<TContainer>.Gate = new HubAsyncGate(cooldownSeconds, skipIfRunning);
        }

        public static bool TryPass<TContainer>(out HubAsyncGate gate, out CancellationToken token)
        {
            token = CancellationToken.None;
            gate = Cache<TContainer>.Gate;
            if (gate != null)
                return gate.TryEnter(out token);
            return true;
        }
    }
}
