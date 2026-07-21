using System;
using System.Collections.Generic;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Контейнер подписок: Dispose снимает все сразу (lifecycle).</summary>
    public class CompositeDisposable : IDisposable
    {
        private readonly List<IDisposable> _disposables = new();

        /// <summary>Добавляет подписку в контейнер.</summary>
        /// <param name="d">IDisposable от Subscribe / AddTo.</param>
        public void Add(IDisposable d) => _disposables.Add(d);

        /// <summary>Вызывает Dispose у всех и очищает список.</summary>
        public void Dispose()
        {
            foreach (var d in _disposables)
            {
                if (d != null)
                {
                    try
                    {
                        d.Dispose();
                    }
                    catch (Exception e)
                    {
                        UnityEngine.Debug.LogException(e);
                    }
                }
            }
            _disposables.Clear();
        }
    }
}
