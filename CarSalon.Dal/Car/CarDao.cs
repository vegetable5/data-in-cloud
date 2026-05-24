using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarSalon.Dal.Car;

[Table("cars", Schema = "dbo")]
public class CarDao
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Column("brand")]
    [MaxLength(50)]
    public string Brand { get; set; } = string.Empty;

    [Column("model")]
    [MaxLength(50)]
    public string Model { get; set; } = string.Empty;

    [Column("vin")]
    [MaxLength(17)]
    public string Vin { get; set; } = string.Empty;

    [Column("year")]
    public int Year { get; set; }

    [Column("price", TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Column("mileage")]
    public int Mileage { get; set; }

    [Column("added_at_utc")]
    public DateTime AddedAt { get; set; }
}
