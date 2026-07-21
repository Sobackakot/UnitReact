using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Внутренняя регистрация сигнатур. Снаружи достаточно Sync/Async/Rx.</summary>
    internal static class FastEventHub
    {
        internal static void RegisterSignature(Type eventType, Type delegateType)
        {
            HubSignatureValidator.RegisterSignature(eventType, delegateType);
        }
    }
}
