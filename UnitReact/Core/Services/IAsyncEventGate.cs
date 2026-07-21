using System;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    internal interface IAsyncEventGate : IDisposable
    {
        bool TryEnter(out CancellationToken token);

        void Exit();
    }
}