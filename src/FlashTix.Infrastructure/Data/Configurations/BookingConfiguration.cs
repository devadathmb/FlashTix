using FlashTix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlashTix.Infrastructure.Data.Configurations
{
    public class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.Property(b => b.UserId).IsRequired().HasMaxLength(100);
            builder.Property(b => b.IdempotencyKey).IsRequired().HasMaxLength(100);
            builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            
            builder.ToTable(t => t.HasCheckConstraint("CK_Bookings_Status", "\"Status\" IN ('Confirmed', 'Cancelled') "));

            builder.HasIndex(b => b.IdempotencyKey).IsUnique();

            builder.HasIndex(b =>  b.SeatId ).IsUnique().HasFilter("\"Status\" = 'Confirmed'");

            builder.HasOne(b => b.Seat).WithMany().HasForeignKey(b => b.SeatId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
