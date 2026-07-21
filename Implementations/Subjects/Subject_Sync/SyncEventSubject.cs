using System;
using UnityEngine;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный Subject: InvokeAction + gate/replay из базовых классов.</summary>
    public class SyncEventSubject : SyncGatedSubject, ISyncEventSubject
    {
        /// <summary>Доставляет событие всем sync-наблюдателям.</summary>
        /// <param name="container">Экземпляр события.</param>
        public void InvokeAction<TContainer>(TContainer container) where TContainer : class
        {
            Validate(typeof(TContainer), typeof(Action<TContainer>));

            if (!TryEnterGate(typeof(TContainer)))
                return;

            try
            {
                RecordHistory(container);
                var live = SnapshotSyncObserver(typeof(TContainer));
                try
                {
                    foreach (var o in live)
                    {
                        try
                        {
                            o.React(container);
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }
                }
                finally
                {
                    ListPool<ISyncObserverHandler>.Return(live);
                }
            }
            finally
            {
                ExitGate(typeof(TContainer));
            }
        }
    }
}
