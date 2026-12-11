using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный список обработчиков хаба для одного типа события.</summary>
    internal static class HubAsyncCache<TContainer>
    {
        public static readonly List<Func<TContainer, CancellationToken, UniTask>> Handlers = new();

        public static void Add(Func<TContainer, CancellationToken, UniTask> handler)
        {
            if (!Handlers.Contains(handler))
                Handlers.Add(handler);
        }

        public static void Remove(Func<TContainer, CancellationToken, UniTask> handler)
        {
            Handlers.Remove(handler);
        }
    }
}
