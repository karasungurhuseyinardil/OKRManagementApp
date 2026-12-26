using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class KeyResultConfiguration : IEntityTypeConfiguration<KeyResult>
    {
        public void Configure(EntityTypeBuilder<KeyResult> builder)
        {
            builder.Property(k => k.Title).IsRequired().HasMaxLength(300);
            builder.Property(k => k.Weight).HasDefaultValue(1);
            builder.Property(k => k.StartValue).HasPrecision(16, 4);
            builder.Property(k => k.TargetValue).HasPrecision(16, 4);
            builder.Property(k => k.CurrentValue).HasPrecision(16, 4);
            builder.Property(k => k.Unit).HasMaxLength(20);

            builder.HasOne(k => k.Owner)
                .WithMany()
                .HasForeignKey(k => k.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(k => k.OkrObjective)
                .WithMany(o => o.KeyResults)
                .HasForeignKey(k => k.OkrObjectiveId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class KeyResultOkrObjectiveConfiguration : IEntityTypeConfiguration<KeyResultOkrObjective>
    {
        public void Configure(EntityTypeBuilder<KeyResultOkrObjective> builder)
        {
            builder.HasOne(x => x.KeyResult)
                .WithMany(k => k.KeyResultOkrObjectives)
                .HasForeignKey(x => x.KeyResultId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Objective)
                .WithMany()
                .HasForeignKey(x => x.ObjectiveId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class KeyResultTransactionConfiguration : IEntityTypeConfiguration<KeyResultTransaction>
    {
        public void Configure(EntityTypeBuilder<KeyResultTransaction> builder)
        {
            builder.Property(t => t.Content).IsRequired().HasMaxLength(1000);
            builder.Property(t => t.Value).HasPrecision(16, 4);

            builder.HasOne(t => t.KeyResult)
                .WithMany(k => k.KeyResultTransactions)
                .HasForeignKey(t => t.KeyResultId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(t => t.UpdatedByUser)
                .WithMany()
                .HasForeignKey(t => t.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SuggestionConfiguration : IEntityTypeConfiguration<Suggestion>
    {
        public void Configure(EntityTypeBuilder<Suggestion> builder)
        {
            builder.HasOne(s => s.KeyResult)
                .WithMany()
                .HasForeignKey(s => s.KeyResultId)
                .OnDelete(DeleteBehavior.Cascade);

            // Two foreign keys to the same table: both need spelling out, and
            // neither may cascade, or deleting one user wipes another inbox.
            builder.HasOne(s => s.Sender)
                .WithMany()
                .HasForeignKey(s => s.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.Receiver)
                .WithMany()
                .HasForeignKey(s => s.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
