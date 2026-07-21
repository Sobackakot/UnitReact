using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Общие операции FastEventHub (регистрация сигнатур).</summary>
    public static class FastEventHub
    {
        /// <summary>Регистрирует допустимую сигнатуру для типа события в хабе.</summary>
        /// <param name="eventType">Тип события.</param>
        /// <param name="delegateType">Тип делегата.</param>
        public static void RegisterSignature(Type eventType, Type delegateType)
        {
            HubSignatureValidator.RegisterSignature(eventType, delegateType);
        }
    }
}
