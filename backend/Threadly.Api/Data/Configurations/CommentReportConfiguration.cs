using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Threadly.Api.Models;

namespace Threadly.Api.Data.Configurations;

public sealed class CommentReportConfiguration : IEntityTypeConfiguration<CommentReport>
{
    public const string PendingReportIndex = "IX_CommentReports_CommentId_ReporterId";

    public void Configure(EntityTypeBuilder<CommentReport> builder)
    {
        builder.Property(r => r.Reason).HasMaxLength(500).IsRequired();
        builder.HasOne(r => r.Comment).WithMany().HasForeignKey(r => r.CommentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.ReporterId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.DismissedById)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(r => new { r.CommentId, r.ReporterId })
            .HasDatabaseName(PendingReportIndex).IsUnique().HasFilter(""" "DismissedAt" IS NULL """);
    }
}
