using System.ComponentModel.DataAnnotations;

namespace CarSalon.Api.Customer.Contract;

public class UpdateCustomerRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(100, MinimumLength = 5)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\+?[1-9]\d{6,14}$")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Range(typeof(DateTime), "1900-01-01", "2010-01-01", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public DateTime BirthDate { get; set; }
}
