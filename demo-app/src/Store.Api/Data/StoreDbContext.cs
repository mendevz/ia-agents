using Microsoft.EntityFrameworkCore;

namespace Store.Api.Data;

public class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
}
