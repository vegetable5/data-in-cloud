using CarSalon.Dal.Car;
using Microsoft.EntityFrameworkCore;

namespace CarSalon.Dal;

public class SqlDbContext : DbContext
{
    public SqlDbContext(DbContextOptions<SqlDbContext> options) : base(options)
    {
    }

    public DbSet<CarDao> Cars => Set<CarDao>();
}
