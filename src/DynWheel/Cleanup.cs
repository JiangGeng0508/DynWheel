namespace DynWheel;

// Drain every owner even when user-defined unload hooks or decoders fail.
internal sealed class Cleanup
{
    private List<Exception>? _errors;

    internal void Try(Action action)
    {
        try { action(); }
        catch (Exception error) { (_errors ??= []).Add(error); }
    }

    internal void Finish(string message, Exception? original = null)
    {
        if (_errors is null) return;
        if (original is not null) _errors.Insert(0, original);
        throw new AggregateException(message, _errors);
    }
}
