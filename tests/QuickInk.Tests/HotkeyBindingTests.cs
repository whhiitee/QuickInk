using QuickInk.Core.Models;

namespace QuickInk.Tests;

public sealed class HotkeyBindingTests
{
    [Fact]
    public void DefaultBinding_IsSingleKeyF9()
    {
        var binding = HotkeyBinding.Default;
        Assert.Equal(HotkeyModifiers.None, binding.Modifiers);
        Assert.Equal(0x78, binding.VirtualKey);
        Assert.Equal("F9", binding.ToDisplayString());
    }

    [Theory]
    [InlineData("F9", HotkeyModifiers.None, 0x78, "F9")]
    [InlineData("Pause", HotkeyModifiers.None, 0x13, "Pause")]
    [InlineData("Ctrl+Shift+D", HotkeyModifiers.Control | HotkeyModifiers.Shift, 'D', "Ctrl+Shift+D")]
    [InlineData("alt + control + a", HotkeyModifiers.Alt | HotkeyModifiers.Control, 'A', "Ctrl+Alt+A")]
    [InlineData("Win+F12", HotkeyModifiers.Win, 0x7B, "Win+F12")]
    public void TryParse_ValidHotkeys_ParsesAndFormatsCanonically(
        string input, HotkeyModifiers expectedMods, int expectedVk, string expectedDisplay)
    {
        var ok = HotkeyBinding.TryParse(input, out var binding);

        Assert.True(ok);
        Assert.Equal(expectedMods, binding.Modifiers);
        Assert.Equal(expectedVk, binding.VirtualKey);
        Assert.Equal(expectedDisplay, binding.ToDisplayString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+A+B")]
    [InlineData("NonExistentKey")]
    public void TryParse_InvalidHotkeys_ReturnsFalse(string? input)
    {
        var ok = HotkeyBinding.TryParse(input, out _);
        Assert.False(ok);
    }
}
