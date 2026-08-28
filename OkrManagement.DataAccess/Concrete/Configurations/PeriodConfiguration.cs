using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class PeriodConfiguration : IEntityTypeConfiguration<Period>
    {
        public void Configure(EntityTypeBuilder<Period> builder)
        {
            builder.Property(p => p.Name).IsRequired().HasMaxLength(50);

            builder.HasIndex(p => p.Name).IsUnique();

            builder.HasMany(p => p.CompanyObjectives)
                .WithOne(co => co.Period)
                .HasForeignKey(co => co.PeriodId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(p => p.OkrObjectives)
                .WithOne(o => o.Period)
                .HasForeignKey(o => o.PeriodId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
