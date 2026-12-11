namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный cooldown: пропуск вызова, пока не прошла пауза или канал занят.</summary>
    internal interface ISyncEventGate
    {
        /// <summary>Пытается занять gate. false — вызов нужно отбросить.</summary>
        bool TryEnter();

        /// <summary>Освобождает gate после рассылки.</summary>
        void Exit();
    }
}