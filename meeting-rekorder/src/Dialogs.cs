using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MeetingRekorder;

public static class Dialogs
{
    public static async Task<bool> ConfirmAsync(Window owner, string title, string text, string yes = "Ja", string? no = "Nein")
    {
        var dlg = new Window
        {
            Title = title, Width = 440, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        var yesBtn = new Button { Content = yes, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
        var noBtn = new Button { Content = no, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center, IsVisible = no != null };
        yesBtn.Click += (_, _) => dlg.Close(true);
        noBtn.Click += (_, _) => dlg.Close(false);
        dlg.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20), Spacing = 16,
            Children =
            {
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { yesBtn, noBtn },
                },
            },
        };
        return await dlg.ShowDialog<bool>(owner);
    }

    public static Task InfoAsync(Window owner, string title, string text) =>
        ConfirmAsync(owner, title, text, "OK", null);
}
