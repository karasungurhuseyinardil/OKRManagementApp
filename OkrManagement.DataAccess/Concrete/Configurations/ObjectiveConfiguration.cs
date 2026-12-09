using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Configurations
{
    public class CompanyObjectiveConfiguration : IEntityTypeConfiguration<CompanyObjective>
    {
        public void Configure(EntityTypeBuilder<CompanyObjective> builder)
        {
            builder.Property(c => c.Title).IsRequired().HasMaxLength(300);

            // Restrict: a company is never removed with its people still in it.
            builder.HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Status)
                .WithMany(s => s.CompanyObjectives)
                .HasForeignKey(c => c.StatusId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class OkrObjectiveConfiguration : IEntityTypeConfiguration<OkrObjective>
    {
        public void Configure(EntityTypeBuilder<OkrObjective> builder)
        {
            builder.Property(o => o.Title).IsRequired().HasMaxLength(300);

            // Restrict: a company is never removed with its people still in it.
            builder.HasOne(o => o.Company)
                .WithMany()
                .HasForeignKey(o => o.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Status)
                .WithMany()
                .HasForeignKey(o => o.StatusId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    /// <summary>Links a company objective to the OKR objectives that roll up into it.</summary>
    public class CompanyObjectiveOkrObjectiveConfiguration : IEntityTypeConfiguration<CompanyObjectiveOkrObjective>
    {
        public void Configure(EntityTypeBuilder<CompanyObjectiveOkrObjective> builder)
        {
            builder.HasOne(x => x.CompanyObjective)
                .WithMany(c => c.CompanyObjectiveOkrObjectives)
                .HasForeignKey(x => x.CompanyObjectiveId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Objective)
                .WithMany(o => o.CompanyObjectiveOkrObjectives)
                .HasForeignKey(x => x.ObjectiveId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => new { x.CompanyObjectiveId, x.ObjectiveId }).IsUnique();
        }
    }

    /// <summary>Assigns an OKR objective to a user.</summary>
    public class OkrObjectiveUserConfiguration : IEntityTypeConfiguration<OkrObjectiveUser>
    {
        public void Configure(EntityTypeBuilder<OkrObjectiveUser> builder)
        {
            builder.HasOne(x => x.Objective)
                .WithMany(o => o.OkrObjectiveUsers)
                .HasForeignKey(x => x.OkrObjectiveId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.User)
                .WithMany(u => u.OkrObjectiveUsers)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class OkrObjectiveTransactionConfiguration : IEntityTypeConfiguration<OkrObjectiveTransaction>
    {
        public void Configure(EntityTypeBuilder<OkrObjectiveTransaction> builder)
        {
            builder.Property(t => t.Content).IsRequired().HasMaxLength(1000);

            builder.HasOne(t => t.Objective)
                .WithMany(o => o.OkrObjectiveTransactions)
                .HasForeignKey(t => t.OkrObjectiveId)
                .OnDelete(DeleteBehavior.Cascade);

            // History must survive the user who wrote it.
            builder.HasOne(t => t.UpdatedByUser)
                .WithMany()
                .HasForeignKey(t => t.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
