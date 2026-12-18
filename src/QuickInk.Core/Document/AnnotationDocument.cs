using QuickInk.Core.Models;

namespace QuickInk.Core.Document;

/// <summary>
/// Holds all active annotations, undo/redo history, and ephemeral laser strokes.
/// Thread-safe for UI read/mutation via standard dispatcher or explicit lock.
/// </summary>
public sealed class AnnotationDocument
{
    private interface IDocumentCommand
    {
        void Execute(List<AnnotationElement> elements);
        void Undo(List<AnnotationElement> elements);
    }

    private sealed record AddCommand(AnnotationElement Element) : IDocumentCommand
    {
        public void Execute(List<AnnotationElement> elements) => elements.Add(Element);
        public void Undo(List<AnnotationElement> elements) => elements.Remove(Element);
    }

    private sealed record RemoveCommand(AnnotationElement Element, int Index) : IDocumentCommand
    {
        public void Execute(List<AnnotationElement> elements) => elements.Remove(Element);

        public void Undo(List<AnnotationElement> elements)
        {
            var insertIndex = Math.Clamp(Index, 0, elements.Count);
            elements.Insert(insertIndex, Element);
        }
    }

    private sealed record ClearCommand(IReadOnlyList<AnnotationElement> Snapshot) : IDocumentCommand
    {
        public void Execute(List<AnnotationElement> elements) => elements.Clear();

        public void Undo(List<AnnotationElement> elements)
        {
            elements.Clear();
            elements.AddRange(Snapshot);
        }
    }

    private readonly List<AnnotationElement> _elements = [];
    private readonly List<LaserStroke> _laserStrokes = [];
    private readonly Stack<IDocumentCommand> _undoStack = [];
    private readonly Stack<IDocumentCommand> _redoStack = [];

    public event EventHandler? Changed;

    public IReadOnlyList<AnnotationElement> Elements => _elements;
    public IReadOnlyList<LaserStroke> LaserStrokes => _laserStrokes;
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;
    public bool HasAnnotations => _elements.Count > 0 || _laserStrokes.Count > 0;

    public void AddElement(AnnotationElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var cmd = new AddCommand(element);
        cmd.Execute(_elements);
        _undoStack.Push(cmd);
        _redoStack.Clear();
        OnChanged();
    }

    public bool RemoveElement(AnnotationElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var idx = _elements.IndexOf(element);
        if (idx < 0)
            return false;

        var cmd = new RemoveCommand(element, idx);
        cmd.Execute(_elements);
        _undoStack.Push(cmd);
        _redoStack.Clear();
        OnChanged();
        return true;
    }

    public bool Undo()
    {
        if (_undoStack.Count == 0)
            return false;

        var cmd = _undoStack.Pop();
        cmd.Undo(_elements);
        _redoStack.Push(cmd);
        OnChanged();
        return true;
    }

    public bool Redo()
    {
        if (_redoStack.Count == 0)
            return false;

        var cmd = _redoStack.Pop();
        cmd.Execute(_elements);
        _undoStack.Push(cmd);
        OnChanged();
        return true;
    }

    /// <summary>
    /// Clears all elements in an undoable manner (e.g. pressing 'C' while drawing).
    /// </summary>
    public bool ClearUndoable()
    {
        if (_elements.Count == 0 && _laserStrokes.Count == 0)
            return false;

        _laserStrokes.Clear();
        if (_elements.Count > 0)
        {
            var cmd = new ClearCommand([.. _elements]);
            cmd.Execute(_elements);
            _undoStack.Push(cmd);
            _redoStack.Clear();
        }
        OnChanged();
        return true;
    }

    /// <summary>
    /// Completely resets the document and clears undo/redo history (used on 2nd hotkey press exit).
    /// </summary>
    public void ResetAll()
    {
        var hadContent = _elements.Count > 0 || _laserStrokes.Count > 0 || _undoStack.Count > 0 || _redoStack.Count > 0;
        _elements.Clear();
        _laserStrokes.Clear();
        _undoStack.Clear();
        _redoStack.Clear();
        if (hadContent)
            OnChanged();
    }

    public void AddLaserStroke(LaserStroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        _laserStrokes.Add(stroke);
        OnChanged();
    }

    public void ClearLaserStrokes()
    {
        if (_laserStrokes.Count == 0)
            return;

        _laserStrokes.Clear();
        OnChanged();
    }

    public int PruneExpiredLaserStrokes(DateTimeOffset nowUtc, TimeSpan fadeDuration)
    {
        var removed = _laserStrokes.RemoveAll(s => s.IsExpired(nowUtc, fadeDuration));
        if (removed > 0)
            OnChanged();
        return removed;
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
