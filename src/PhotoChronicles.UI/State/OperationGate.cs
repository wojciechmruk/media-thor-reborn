namespace PhotoChronicles.UI.State;

/// <summary>Lets only one long operation run at a time, also across windows and browser tabs.</summary>
public sealed class OperationGate
{
    private int _isBusy;

    public bool IsBusy => Volatile.Read(ref _isBusy) == 1;

    /// <summary>Raised when an operation starts or ends, so buttons can follow. May come from any thread.</summary>
    public event Action? Changed;

    /// <summary>Returns null when another operation is running. Dispose the result to finish.</summary>
    public IDisposable? TryEnter()
    {
        if (Interlocked.CompareExchange(ref _isBusy, 1, 0) != 0)
        {
            return null;
        }

        Changed?.Invoke();
        return new Pass(this);
    }

    private sealed class Pass(OperationGate gate) : IDisposable
    {
        private int _isDisposed;

        // A second call must not release the gate taken by someone else in the meantime.
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
            {
                Volatile.Write(ref gate._isBusy, 0);
                gate.Changed?.Invoke();
            }
        }
    }
}
