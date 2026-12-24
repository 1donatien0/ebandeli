using System.Windows;

namespace Ebandeli.Tests;

// Charge le thème compilé dans ebandeli.dll, comme le fait l'application.
internal static class Theme
{
    public static ResourceDictionary Load() =>
        (ResourceDictionary)Application.LoadComponent(new Uri("/ebandeli;component/Themes/EbandeliTheme.xaml", UriKind.Relative));

    // Applique un style à un contrôle et construit son modèle, comme à l'affichage.
    public static T Styled<T>(ResourceDictionary theme, string key) where T : FrameworkElement, new()
    {
        var element = new T { Style = (Style)theme[key] };
        element.Measure(new Size(400, 400));
        element.Arrange(new Rect(0, 0, 400, 400));
        element.ApplyTemplate();
        return element;
    }
}
