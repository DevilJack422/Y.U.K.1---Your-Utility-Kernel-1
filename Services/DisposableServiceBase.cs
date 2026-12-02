namespace YUK1.Services;

public abstract class DisposableServiceBase : IDisposable
{
    private bool _isDisposed;

    public void Dispose()
    {
        if (_isDisposed) return;
        ReleaseResources();
        _isDisposed = true;
        GC.SuppressFinalize(this);
    }

    protected abstract void ReleaseResources();
}
