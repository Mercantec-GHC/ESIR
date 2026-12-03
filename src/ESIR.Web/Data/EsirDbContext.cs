using ESIR.Web.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ESIR.Web.Data;

/// <summary>The one database context: the robots, and the user accounts from ASP.NET Core Identity.</summary>
public class EsirDbContext(DbContextOptions<EsirDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
	public DbSet<ESIRArduino> Robots => Set<ESIRArduino>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder); // Identity's tables first

		// RequireUniqueEmail only checks in the application. This unique index makes the database itself
		// refuse a second account with the same email, even if two registrations arrive at the same moment.
		// NormalizedEmail is the upper-cased email, so the check ignores upper and lower case.
		modelBuilder.Entity<ApplicationUser>()
			.HasIndex(u => u.NormalizedEmail)
			.HasDatabaseName("EmailIndex")
			.IsUnique();

		modelBuilder.Entity<ESIRArduino>(robot =>
		{
			robot.HasKey(r => r.Id);
			robot.Property(r => r.Id).HasMaxLength(50);
			robot.Property(r => r.Name).HasMaxLength(100).IsRequired();
			robot.Property(r => r.KeyHash).HasMaxLength(64).IsRequired();
		});
	}
}