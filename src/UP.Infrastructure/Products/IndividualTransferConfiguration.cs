using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class IndividualTransferConfiguration : IEntityTypeConfiguration<IndividualTransfer>
{
    private const string TextColumnType = "hstore";

    public void Configure(EntityTypeBuilder<IndividualTransfer> builder)
    {
        builder.Property(transfer => transfer.From).HasColumnType(TextColumnType).IsRequired();
        builder.Property(transfer => transfer.To).HasColumnType(TextColumnType).IsRequired();
    }
}
