namespace Lucky38.UnitReact.Core
{
   
    public interface IPoolableEvent
    {
        void Release();
    }

    internal interface IStandardEvent { }
}
