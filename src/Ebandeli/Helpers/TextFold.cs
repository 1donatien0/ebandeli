using System.Globalization;
using System.Text;

namespace Ebandeli.Helpers;

internal static class TextFold
{
    public static string Fold(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";
        var form = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(form.Length);
        foreach (var c in form)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
