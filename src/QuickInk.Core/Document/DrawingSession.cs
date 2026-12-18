namespace QuickInk.Core.Document;

/// <summary>
/// Manages multi-page annotation documents and a single-level stash of the previous cleared session.
/// </summary>
public sealed class DrawingSession
{
    private List<AnnotationDocument> _pages = [new()];
    private List<AnnotationDocument>? _stash;
    private int _stashIndex;

    public IReadOnlyList<AnnotationDocument> Pages => _pages;
    public int CurrentIndex { get; private set; }
    public AnnotationDocument Current => _pages[CurrentIndex];
    public bool IsEmpty => _pages.All(p => p.Elements.Count == 0);
    public bool HasStash => _stash is not null;

    public event EventHandler? CurrentPageChanged;

    public bool GoToNext()
    {
        if (CurrentIndex == _pages.Count - 1)
        {
            if (Current.Elements.Count == 0)
                return false;

            _pages.Add(new AnnotationDocument());
        }

        CurrentIndex++;
        CurrentPageChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool GoToPrevious()
    {
        if (CurrentIndex == 0)
            return false;

        CurrentIndex--;
        CurrentPageChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void ResetAndStash()
    {
        if (!IsEmpty)
        {
            foreach (var page in _pages)
                page.ClearLaserStrokes();

            _stash = _pages;
            _stashIndex = CurrentIndex;
        }

        _pages = [new()];
        CurrentIndex = 0;
        CurrentPageChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool TryRestoreStash()
    {
        if (_stash is null || !IsEmpty)
            return false;

        _pages = _stash;
        CurrentIndex = Math.Clamp(_stashIndex, 0, _pages.Count - 1);
        _stash = null;
        CurrentPageChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
