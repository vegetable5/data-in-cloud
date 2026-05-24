using CarSalon.Dal.Customer;
using Microsoft.EntityFrameworkCore;

namespace CarSalon.Dal;

public class CosmosDbContext : DbContext
{
    public CosmosDbContext(DbContextOptions<CosmosDbContext> options) : base(options)
    {
    }

    public DbSet<CustomerDao> Customers => Set<CustomerDao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CustomerDao>().HasKey(c => c.Id);
        modelBuilder.Entity<CustomerDao>().HasPartitionKey(c => c.Id);
        modelBuilder.Entity<CustomerDao>().Property(c => c.Id).ToJsonProperty("id");
        modelBuilder.HasDefaultContainer("customers");
    }
}
