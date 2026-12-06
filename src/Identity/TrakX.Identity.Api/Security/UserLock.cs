namespace TrakX.Identity.Api.Security;

/// <summary>
/// Serialises password checks per user so concurrent guesses can't all pass the lockout check before failures are recorded.
/// In-process only; with several instances the rate limiter and lockout remain the backstop.
/// </summary>
public sealed class UserLock
{
    private readonly SemaphoreSlim[] _stripes = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<IDisposable> AcquireAsync(Guid userId, CancellationToken cancellationToken)
    {
        var stripe = _stripes[(uint)userId.GetHashCode() % _stripes.Length];
        await stripe.WaitAsync(cancellationToken);
        return new Releaser(stripe);
    }

    private sealed class Releaser(SemaphoreSlim stripe) : IDisposable
    {
        public void Dispose() => stripe.Release();
    }
}
