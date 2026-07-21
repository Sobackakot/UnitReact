using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Subject с буфером истории для опоздавших подписчиков.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ReplayableSubjectBase : ValidatedSubject
    {
        private protected readonly Dictionary<Type, IReplayableBuffer> _historyBuffers = new();

        /// <summary>Включает replay для непулового события.</summary>
        /// <param name="capacity">Размер буфера.</param>
        public void EnableReplay<TContainer>(int capacity = 1) where TContainer : class
        {
            ReplaceBuffer(typeof(TContainer), new StandardReplayBuffer<TContainer>(capacity));
        }

        /// <summary>Включает replay для pooled-события (копии через EventCloner).</summary>
        /// <param name="capacity">Размер буфера.</param>
        public void EnablePooledReplay<TContainer>(int capacity = 1)
            where TContainer : class, IPoolableEvent, new()
        {
            ReplaceBuffer(typeof(TContainer), new PooledReplayBuffer<TContainer>(capacity));
        }

        protected void RecordHistory<TContainer>(TContainer container) where TContainer : class
        {
            if (_historyBuffers.TryGetValue(typeof(TContainer), out var buffer) &&
                buffer is IReplayableBuffer<TContainer> bufferT)
            {
                bufferT.Add(container);
            }
        }

        private void ReplaceBuffer(Type eventType, IReplayableBuffer buffer)
        {
            if (_historyBuffers.TryGetValue(eventType, out var old))
                old.Clear();

            _historyBuffers[eventType] = buffer;
        }
    }
}
