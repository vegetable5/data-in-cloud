using System.ComponentModel.DataAnnotations;

namespace CarSalon.Api.Purchase.Contract;

public class UpdatePurchaseRequest
{
    [Range(typeof(DateTime), "2000-01-01", "2100-01-01", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public DateTime PurchaseDate { get; set; }

    [Range(typeof(decimal), "0.01", "10000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Price { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
