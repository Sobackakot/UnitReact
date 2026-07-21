using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Реестр сигнатур: какой делегат допустим для типа события.</summary>
    public interface IActionSignatureRegistry
    {
        /// <summary>Регистрирует ожидаемую сигнатуру. Повтор с другой сигнатурой — ошибка.</summary>
        /// <param name="eventType">Тип события.</param>
        /// <param name="delegateType">Тип делегата (например Action&lt;T&gt;).</param>
        void RegisterSignature(Type eventType, Type delegateType);
    }
}
