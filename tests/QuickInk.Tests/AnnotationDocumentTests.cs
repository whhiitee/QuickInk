using QuickInk.Core.Document;
using QuickInk.Core.Models;

namespace QuickInk.Tests;

public sealed class AnnotationDocumentTests
{
    private static ShapeElement MakeLine(double x1 = 0, double y1 = 0, double x2 = 100, double y2 = 100) =>
        new(Guid.NewGuid(), AnnotationColor.Red, 4.0, 1.0, ToolType.Line, new(x1, y1), new(x2, y2));

    [Fact]
    public void AddUndoRedo_TracksHistoryCorrectly()
    {
        var doc = new AnnotationDocument();
        var e1 = MakeLine(0, 0, 10, 10);
        var e2 = MakeLine(20, 20, 30, 30);

        doc.AddElement(e1);
        doc.AddElement(e2);
        Assert.Equal(2, doc.Elements.Count);
        Assert.True(doc.CanUndo);
        Assert.False(doc.CanRedo);

        Assert.True(doc.Undo());
        Assert.Single(doc.Elements);
        Assert.Equal(e1, doc.Elements[0]);
        Assert.True(doc.CanRedo);

        Assert.True(doc.Redo());
        Assert.Equal(2, doc.Elements.Count);
        Assert.False(doc.CanRedo);

        // New mutation clears redo stack
        Assert.True(doc.Undo());
        doc.AddElement(MakeLine(50, 50, 60, 60));
        Assert.False(doc.CanRedo);
    }

    [Fact]
    public void ClearUndoable_CanBeUndoneToRestoreAllElements()
    {
        var doc = new AnnotationDocument();
        var e1 = MakeLine();
        var e2 = MakeLine(10, 10, 40, 40);
        doc.AddElement(e1);
        doc.AddElement(e2);

        Assert.True(doc.ClearUndoable());
        Assert.Empty(doc.Elements);
        Assert.True(doc.CanUndo);

        Assert.True(doc.Undo());
        Assert.Equal(2, doc.Elements.Count);
    }

    [Fact]
    public void ResetAll_ClearsElementsAndHistoryForCleanHotkeyExit()
    {
        var doc = new AnnotationDocument();
        doc.AddElement(MakeLine());
        doc.AddLaserStroke(new LaserStroke(
            Guid.NewGuid(),
            AnnotationColor.LaserPink,
            5.0,
            [new(0, 0), new(50, 50)],
            DateTimeOffset.UtcNow));

        doc.ResetAll();

        Assert.Empty(doc.Elements);
        Assert.Empty(doc.LaserStrokes);
        Assert.False(doc.CanUndo);
        Assert.False(doc.CanRedo);
        Assert.False(doc.HasAnnotations);
    }

    [Fact]
    public void LaserStroke_PrunesAfterFadeDuration_WithoutAffectingUndo()
    {
        var doc = new AnnotationDocument();
        var t0 = DateTimeOffset.UtcNow;
        var fade = TimeSpan.FromMilliseconds(1000);

        doc.AddLaserStroke(new LaserStroke(Guid.NewGuid(), AnnotationColor.LaserPink, 5.0, [new(0, 0), new(10, 10)], t0));

        Assert.Equal(0, doc.PruneExpiredLaserStrokes(t0.AddMilliseconds(500), fade));
        Assert.Single(doc.LaserStrokes);
        Assert.InRange(doc.LaserStrokes[0].GetOpacity(t0.AddMilliseconds(500), fade), 0.45, 0.55);

        Assert.Equal(1, doc.PruneExpiredLaserStrokes(t0.AddMilliseconds(1001), fade));
        Assert.Empty(doc.LaserStrokes);
        Assert.False(doc.CanUndo);
    }
}
