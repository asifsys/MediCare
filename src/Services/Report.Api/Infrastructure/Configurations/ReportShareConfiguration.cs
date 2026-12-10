using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Report.Api.Domain;

namespace Report.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for shares. A unique index on report and user means a report can be shared with the same
/// person only once.
/// </summary>
public sealed class ReportShareConfiguration : IEntityTypeConfiguration<ReportShare>
{
    public void Configure(EntityTypeBuilder<ReportShare> b)
    {
        b.ToTable("ReportShares");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ReportId, x.SharedWithUserId }).IsUnique();
        b.HasIndex(x => x.SharedWithUserId);
        b.Property(x => x.RowVersion).IsRowVersion();
    }
}