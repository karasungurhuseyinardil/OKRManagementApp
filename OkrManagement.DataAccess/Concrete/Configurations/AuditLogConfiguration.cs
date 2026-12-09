using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.Property(a => a.EntityType).IsRequired().HasMaxLength(50);
            builder.Property(a => a.Summary).IsRequired().HasMaxLength(500);
            builder.Property(a => a.SummaryKey).HasMaxLength(100);
            builder.Property(a => a.SummaryArgs).HasMaxLength(1000);
            builder.Property(a => a.ActorEmail).HasMaxLength(256);
            builder.Property(a => a.NormalizedSearch).IsRequired().HasMaxLength(1000);

            // The log is read newest first, sometimes narrowed to one action.
            builder.HasIndex(a => a.CreatedDate);
            builder.HasIndex(a => a.Action);
            builder.HasIndex(a => a.CompanyId);

            // No navigation to User on purpose: a deleted account must not take
            // the record of what it did with it. ActorEmail is the snapshot.
        }
    }
}
