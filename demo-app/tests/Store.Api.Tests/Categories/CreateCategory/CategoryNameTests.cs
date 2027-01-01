using Store.Api.Categories.CreateCategory;

namespace Store.Api.Tests.Categories.CreateCategory;

public class CategoryNameTests
{
    [Theory]
    [InlineData("  Hogar ", "HOGAR")]
    [InlineData("hogar", "HOGAR")]
    [InlineData("Electrónica", "ELECTRONICA")]
    [InlineData("electronica", "ELECTRONICA")]
    [InlineData("Pingüino", "PINGUINO")]
    public void Normalize_IgnoresCaseAndDiacritics(string name, string expected)
    {
        Assert.Equal(expected, CategoryName.Normalize(name));
    }

    [Fact]
    public void Normalize_DoesNotTreatEnyeAsN()
    {
        Assert.NotEqual(CategoryName.Normalize("Año"), CategoryName.Normalize("Ano"));
    }

    [Fact]
    public void Normalize_IgnoresCaseOfEnye()
    {
        Assert.Equal(CategoryName.Normalize("año"), CategoryName.Normalize("AÑO"));
    }

    [Theory]
    [InlineData("Hogar", true)]
    [InlineData("Baño", true)]
    [InlineData("Pingüino", true)]
    [InlineData("Ropa Niño", false)]
    [InlineData("Ropa-Niño", false)]
    [InlineData("Ropa1", false)]
    [InlineData("Ropa!", false)]
    public void IsLettersOnly_AcceptsOnlyLetters(string name, bool expected)
    {
        Assert.Equal(expected, CategoryName.IsLettersOnly(name));
    }
}
