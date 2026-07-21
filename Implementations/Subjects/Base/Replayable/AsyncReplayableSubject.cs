using System;
using System.ComponentModel;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Async-ветка replay: подписка с токеном для истории.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class AsyncReplayableSubject : ReplayableSubjectBase
    {
        /// <summary>Подписка async-наблюдателя с возможностью replay.</summary>
        public void SubscribeAsync(Type eventType, IAsyncObserverHandler observer, CancellationToken replayToken)
        {
            if (!TryAddObserver(eventType, observer))
                return;

            OnAfterSubscribeAsync(eventType, observer, replayToken);
        }

        protected override void OnAfterSubscribeAsync(
            Type eventType,
            IAsyncObserverHandler observer,
            CancellationToken token)
        {
            if (signatures.TryGetValue(eventType, out var sig) &&
                _historyBuffers.TryGetValue(eventType, out var buffer))
            {
                buffer.ReplayAsync(observer, sig, token);
            }
        }
    }
}
