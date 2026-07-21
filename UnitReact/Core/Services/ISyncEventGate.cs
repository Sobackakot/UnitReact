namespace Lucky38.UnitReact.Core
{
    internal interface ISyncEventGate
    {
        bool TryEnter();

        void Exit();
    }
}