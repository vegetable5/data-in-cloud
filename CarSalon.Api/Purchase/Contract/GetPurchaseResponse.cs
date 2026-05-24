namespace CarSalon.Api.Purchase.Contract;

public class GetPurchaseResponse
{
    public Guid CustomerId { get; set; }
    public int CarId { get; set; }
    public DateTime PurchaseDate { get; set; }
    public decimal Price { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}
