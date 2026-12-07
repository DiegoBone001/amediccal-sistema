using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Data;

public sealed class AmediccalDbContext : DbContext
{
    public AmediccalDbContext(DbContextOptions<AmediccalDbContext> options)
        : base(options)
    {
    }
}
