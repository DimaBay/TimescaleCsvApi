using Microsoft.EntityFrameworkCore;
using TimescaleCsvApi.Domain;

namespace TimescaleCsvApi.Infrastructure;

public sealed class AppDbContext : DbContext
{
	public DbSet<ValueEntity> Values => Set<ValueEntity>();
	public DbSet<ResultEntity> Results => Set<ResultEntity>();

	public AppDbContext(DbContextOptions<AppDbContext> options)
		: base(options)
	{
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ValueEntity>()
			.HasIndex(x => new { x.FileName, x.Date });

		modelBuilder.Entity<ResultEntity>()
			.HasIndex(x => x.FileName)
			.IsUnique();
	}
}
