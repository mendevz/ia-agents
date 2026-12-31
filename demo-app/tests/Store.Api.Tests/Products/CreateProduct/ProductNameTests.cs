using Store.Api.Products.CreateProduct;

namespace Store.Api.Tests.Products.CreateProduct;

public class ProductNameTests
{
    [Theory]
    [InlineData("  Camión ", "CAMION")]
    [InlineData("camion", "CAMION")]
    [InlineData("Camión", "CAMION")]
    [InlineData("Pingüino", "PINGUINO")]
    public void Normalize_IgnoresCaseAndDiacritics(string name, string expected)
    {
        Assert.Equal(expected, ProductName.Normalize(name));
    }

    [Fact]
    public void Normalize_DoesNotTreatEnyeAsN()
    {
        Assert.NotEqual(ProductName.Normalize("Año"), ProductName.Normalize("Ano"));
    }

    [Fact]
    public void Normalize_IgnoresCaseOfEnye()
    {
        Assert.Equal(ProductName.Normalize("año"), ProductName.Normalize("AÑO"));
    }
}
