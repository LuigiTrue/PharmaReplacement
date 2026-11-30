namespace RepyPharma.Services.Abstractions;

/// <summary>Estado scoped por circuito. O lease impede operações visuais concorrentes e garante liberação.</summary>
public sealed class LoadingOperationState
{
    private readonly object _sync = new();
    private Guid? _current;
    private string _message = "";
    private (int Processed, int Total)? _progress;
    public event Action? Changed;
    public bool IsProcessing { get { lock (_sync) return _current.HasValue; } }
    public string Message { get { lock (_sync) return _message; } }
    public (int Processed, int Total)? Progress { get { lock (_sync) return _progress; } }
    public Operation? TryBegin(string message)
    {
        Guid id;
        lock (_sync)
        {
            if (_current.HasValue) return null;
            id = Guid.NewGuid(); _current = id; _message = message; _progress = null;
        }
        try { Changed?.Invoke(); }
        catch { lock (_sync) { _current = null; _message = ""; } throw; }
        return new(this, id);
    }
    private void Report(Guid id, string message, (int Processed, int Total)? progress = null)
    {
        lock (_sync) { if (_current != id) return; _message = message; _progress = progress; }
        Changed?.Invoke();
    }
    private void End(Guid id)
    {
        lock (_sync) { if (_current != id) return; _current = null; _message = ""; _progress = null; }
        Changed?.Invoke();
    }
    public sealed class Operation : IDisposable
    {
        private LoadingOperationState? _owner;
        private readonly Guid _id;
        internal Operation(LoadingOperationState owner, Guid id) { _owner = owner; _id = id; }
        public void Report(string message) => _owner?.Report(_id, message);
        public void Report(string message, int processed, int total)
        {
            if (total <= 0 || processed < 0 || processed > total)
                throw new ArgumentOutOfRangeException(nameof(processed));
            _owner?.Report(_id, message, (processed, total));
        }
        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.End(_id);
    }
}
