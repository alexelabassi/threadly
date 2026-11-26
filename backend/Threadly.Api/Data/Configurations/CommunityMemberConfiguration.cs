using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Threadly.Api.Models;

namespace Threadly.Api.Data.Configurations;

public sealed class CommunityMemberConfiguration : IEntityTypeConfiguration<CommunityMember>
{
    public void Configure(EntityTypeBuilder<CommunityMember> builder)
    {
        builder.HasKey(m => new { m.CommunityId, m.UserId });
        builder.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
    }
}
