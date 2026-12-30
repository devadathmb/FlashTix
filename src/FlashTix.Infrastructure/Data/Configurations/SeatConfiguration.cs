

using FlashTix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlashTix.Infrastructure.Data.Configurations
{
    public class SeatConfiguration : IEntityTypeConfiguration<Seat>
    {
        public void Configure(EntityTypeBuilder<Seat> builder)
        {
            builder.Property(s => s.Label).IsRequired().HasMaxLength(20);
            builder.Property(s => s.Price).IsRequired().HasPrecision(10, 2);
            builder.HasIndex(s => new { s.EventId, s.Label }).IsUnique();
            builder.HasOne(s => s.Event)
                    .WithMany(s => s.Seats)
                    .HasForeignKey(s => s.EventId)
                    .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
