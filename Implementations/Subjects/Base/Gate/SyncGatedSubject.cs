using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Lucky38.UnitReact.Core
{ 
    /// <summary>Синхронный Subject с cooldown-gate на тип события.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class SyncGatedSubject : SyncReplayableSubject
    {
        private readonly Dictionary<Type, ISyncEventGate> _gates = new();

        /// <summary>Включает gate для <typeparamref name="TContainer"/>.</summary>
        /// <param name="cooldownSeconds">Пауза между вызовами.</param>
        /// <param name="skipIfRunning">true — игнорировать Invoke во время cooldown.</param>
        public void ConfigureGate<TContainer>(float cooldownSeconds, bool skipIfRunning)
            where TContainer : class
        {
            _gates[typeof(TContainer)] = new SyncEventGate(cooldownSeconds, skipIfRunning);
        }

        protected bool TryEnterGate(Type eventType)
        {
            if (_gates.TryGetValue(eventType, out var gate))
                return gate.TryEnter();

            return true;
        }

        protected void ExitGate(Type eventType)
        {
            if (_gates.TryGetValue(eventType, out var gate))
                gate.Exit();
        }
    }
}
