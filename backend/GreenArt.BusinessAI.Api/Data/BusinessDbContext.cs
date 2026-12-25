using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Data;

public sealed class BusinessDbContext(DbContextOptions<BusinessDbContext> options) : DbContext(options)
{
    // Feature modules will add their mappings with the first real business entities.
}
