namespace MangaTranslator.Infrastructure.Reading;

/// <summary>A model that is loaded when it is first needed and can be removed from memory until it is needed again.</summary>
/// <remarks>Must not be released while another thread uses the model. Pages are processed one at a time.</remarks>
public sealed class ReleasableModel<T>(Func<T> load) : IDisposable
    where T : class, IDisposable
{
    private readonly Lock _lock = new();
    private T? _model;

    public T Value
    {
        get
        {
            lock (_lock)
            {
                return _model ??= load();
            }
        }
    }

    public void Release()
    {
        lock (_lock)
        {
            _model?.Dispose();
            _model = null;
        }
    }

    public void Dispose() => Release();
}
