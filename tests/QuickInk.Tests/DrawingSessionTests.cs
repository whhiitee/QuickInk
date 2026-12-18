using QuickInk.Core.Document;
using QuickInk.Core.Models;

namespace QuickInk.Tests;

public sealed class DrawingSessionTests
{
    private static ShapeElement MakeLine() =>
        new(Guid.NewGuid(), AnnotationColor.Red, 4.0, 1.0, ToolType.Line, new(0, 0), new(50, 50));

    [Fact]
    public void NavigationAndPageCreation_FollowsNonEmptyLastPageRule()
    {
        var session = new DrawingSession();
        Assert.Single(session.Pages);
        Assert.Equal(0, session.CurrentIndex);
        Assert.True(session.IsEmpty);

        // Cannot advance from empty last page
        Assert.False(session.GoToNext());
        Assert.Single(session.Pages);

        session.Current.AddElement(MakeLine());
        Assert.False(session.IsEmpty);

        Assert.True(session.GoToNext());
        Assert.Equal(2, session.Pages.Count);
        Assert.Equal(1, session.CurrentIndex);

        Assert.True(session.GoToPrevious());
        Assert.Equal(0, session.CurrentIndex);
        Assert.False(session.GoToPrevious());
    }

    [Fact]
    public void ResetAndStash_PreservesAndRestoresPreviousSessionSafely()
    {
        var session = new DrawingSession();
        session.Current.AddElement(MakeLine());
        session.GoToNext();
        session.Current.AddElement(MakeLine());

        session.ResetAndStash();
        Assert.True(session.IsEmpty);
        Assert.True(session.HasStash);
        Assert.Single(session.Pages);

        // Second reset on empty session must NOT overwrite existing stash
        session.ResetAndStash();
        Assert.True(session.HasStash);

        // If current session already has elements, restore returns false and keeps stash
        session.Current.AddElement(MakeLine());
        Assert.False(session.TryRestoreStash());
        Assert.True(session.HasStash);

        // Clear current page back to empty via undo, then restore stash
        session.Current.Undo();
        Assert.True(session.TryRestoreStash());
        Assert.False(session.HasStash);
        Assert.Equal(2, session.Pages.Count);
        Assert.Equal(1, session.CurrentIndex);
    }
}
