using System.ComponentModel.DataAnnotations;

namespace CarSalon.Api.Car.Contract;

public class CreateCarRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Brand { get; set; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Model { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[A-HJ-NPR-Z0-9]{17}$")] // 17 chars, no I/O/Q
    public string Vin { get; set; } = string.Empty;

    [Range(1900, 2100)]
    public int Year { get; set; }

    [Range(typeof(decimal), "0.01", "10000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Price { get; set; }

    [Range(0, 2_000_000)]
    public int Mileage { get; set; }
}
