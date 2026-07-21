using System;
using System.Collections.Generic;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Локальный сигнал без данных (клик UI, выстрел). Значение не хранит; подписка не вызывается сразу.</summary>
    public class ReactiveTrigger : IReadOnlyReactiveTrigger
    {
        private readonly List<Action<Unit>> _observers = new();
        private SyncEventGate _gate;

        /// <summary>Включает cooldown-gate (анти-даблклик). Возвращает this для цепочки.</summary>
        /// <param name="cooldownSeconds">Пауза между срабатываниями.</param>
        /// <param name="skipIfRunning">true — игнорировать вызов во время cooldown.</param>
        public ReactiveTrigger WithGate(float cooldownSeconds, bool skipIfRunning = true)
        {
            _gate = new SyncEventGate(cooldownSeconds, skipIfRunning);
            return this;
        }

        /// <summary>Посылает сигнал всем подписчикам.</summary>
        public void Invoke()
        {
            if (_gate != null && !_gate.TryEnter())
                return;

            try
            {
                for (int i = _observers.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        _observers[i](Unit.Default);
                    }
                    catch (Exception e)
                    {
                        UnityEngine.Debug.LogException(e);
                    }
                }
            }
            finally
            {
                _gate?.Exit();
            }
        }

        /// <summary>Подписка на сигнал. Dispose — отписка.</summary>
        /// <param name="action">Колбэк при Invoke.</param>
        public IDisposable Subscribe(Action<Unit> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            _observers.Add(action);
            return Subscription.Create(() => _observers.Remove(action));
        }

        /// <summary>Снимает всех подписчиков.</summary>
        public void Clear() => _observers.Clear();

        /// <summary>То же, что <see cref="Clear"/>.</summary>
        public void Dispose() => Clear();
    }
}
