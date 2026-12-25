using csharpDialog.Core;

namespace csharpDialog.Core.Tests;

public class DialogLaunchTests
{
    private static DialogLaunch.Surface Choose(bool interactive, bool redirected, params string[] args) =>
        DialogLaunch.Choose(CommandLineParser.ParseArguments(args), interactive, redirected);

    [Fact]
    public void A_window_is_the_default_even_with_redirected_input()
    {
        Assert.Equal(DialogLaunch.Surface.Window, Choose(true, true, "--title", "Hello"));
    }

    [Fact]
    public void Nothing_is_started_when_nobody_could_answer()
    {
        Assert.Equal(DialogLaunch.Surface.Refused, Choose(false, true, "--title", "Hello"));
        Assert.Equal(DialogLaunch.Surface.Refused, Choose(true, true, "--interactive"));
    }

    [Fact]
    public void The_console_menu_has_to_be_asked_for()
    {
        Assert.Equal(DialogLaunch.Surface.Console, Choose(true, false, "--interactive"));
    }

    [Fact]
    public void An_explicit_window_flag_is_honoured_without_a_desktop()
    {
        Assert.Equal(DialogLaunch.Surface.Window, Choose(false, true, "--window"));
    }

    [Theory]
    [InlineData("ok", 0)]
    [InlineData("button1", 0)]
    [InlineData("button2", 2)]
    [InlineData("timeout", 1)]
    [InlineData("closed", 1)]
    public void Exit_codes_tell_the_buttons_apart(string pressed, int code)
    {
        Assert.Equal(code, DialogLaunch.ExitCodeFor(pressed));
    }
}
