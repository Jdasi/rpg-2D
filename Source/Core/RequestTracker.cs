
namespace RPG.Core;

internal class RequestTracker
{
    /// <summary>
    /// Fires when the overall state of the tracker changes.
    /// E.g. when the first request is added or the last is removed.
    /// </summary>
    public event Action? Toggled;

    /// <summary>
    /// Returns TRUE if any requests are being tracked, otherwise FALSE.
    /// </summary>
    public bool Any => _sources != null;

    /// <summary>
    /// Number of tracked requests.
    /// </summary>
    public int Count => _sources?.Count ?? 0;

    private HashSet<TrackedRequestSources>? _sources;

    public bool Contains(TrackedRequestSources source)
    {
        if (_sources == null)
        {
            return false;
        }

        return _sources.Contains(source);
    }

    public bool Add(TrackedRequestSources source)
    {
        _sources ??= [];

        if (_sources.Count == 0)
        {
            Toggled?.Invoke();
        }

        return _sources.Add(source);
    }

    public bool Remove(TrackedRequestSources source)
    {
        if (_sources == null)
        {
            return false;
        }

        if (!_sources.Remove(source))
        {
            return false;
        }

        if (_sources.Count == 0)
        {
            Clear();
        }

        return true;
    }

    public bool Set(TrackedRequestSources source, bool value)
    {
        if (value)
        {
            return Add(source);
        }
        else
        {
            return Remove(source);
        }
    }

    public void Clear()
    {
        if (_sources == null)
        {
            return;
        }

        _sources = null;
        Toggled?.Invoke();
    }
}
