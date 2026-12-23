using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ConveyorScada.Web.Data;

// IdentityDbContext додає таблиці користувачів, ролей і входів (ASP.NET Core Identity)
public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<SensorSample> SensorSamples => Set<SensorSample>();
    public DbSet<LoginEvent> LoginEvents => Set<LoginEvent>();
}
