using System;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Буфер истории для опоздавших подписчиков.</summary>
    internal interface IReplayableBuffer
    {
        void Clear();
        void ReplaySync(ISyncObserverHandler observer, Type signature);
        void ReplayAsync(IAsyncObserverHandler observer, Type signature, CancellationToken token);
    }

    /// <summary>Типизированный буфер истории.</summary>
    internal interface IReplayableBuffer<TContainer> : IReplayableBuffer where TContainer : class
    {
        void Add(TContainer item);
    }
}
