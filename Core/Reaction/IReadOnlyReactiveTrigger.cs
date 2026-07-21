using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Только чтение триггера: подписка на сигнал без данных (<see cref="Unit"/>).</summary>
    public interface IReadOnlyReactiveTrigger : ISubscribable<Unit>, IDisposable
    {
    }
}
