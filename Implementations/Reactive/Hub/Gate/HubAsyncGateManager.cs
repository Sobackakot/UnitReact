using System.Threading;

namespace Lucky38.UnitReact.Core
{
    internal static class HubAsyncGateManager
    {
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
