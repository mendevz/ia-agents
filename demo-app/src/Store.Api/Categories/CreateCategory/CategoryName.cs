using System.Globalization;
using System.Text;

namespace Store.Api.Categories.CreateCategory;

internal static class CategoryName
{
    private const char CombiningTilde = '̃';

    public static bool IsLettersOnly(string name) => name.All(char.IsLetter);

    /// <summary>Uppercase and without diacritics, except the tilde of the ñ. The name is trimmed first.</summary>
    public static string Normalize(string name)
    {
        string decomposed = name.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        for (int i = 0; i < decomposed.Length; i++)
        {
            char c = decomposed[i];
            bool isEnyeTilde = c == CombiningTilde && i > 0 && decomposed[i - 1] == 'N';
            if (isEnyeTilde || CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                result.Append(c);
            }
        }

        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}
