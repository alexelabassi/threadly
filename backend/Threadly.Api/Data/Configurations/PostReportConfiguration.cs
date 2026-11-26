using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Threadly.Api.Models;

namespace Threadly.Api.Data.Configurations;

public sealed class PostReportConfiguration : IEntityTypeConfiguration<PostReport>
{
    public const int ReasonLength = 500;
    public const string PendingReportIndex = "IX_PostReports_PostId_ReporterId";

    public void Configure(EntityTypeBuilder<PostReport> builder)
    {
        builder.Property(r => r.Reason).HasMaxLength(ReasonLength).IsRequired();
        builder.HasOne(r => r.Post).WithMany().HasForeignKey(r => r.PostId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.ReporterId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.DismissedById)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(r => new { r.PostId, r.ReporterId })
            .HasDatabaseName(PendingReportIndex)
            .IsUnique().HasFilter(""" "DismissedAt" IS NULL """);
    }
}
