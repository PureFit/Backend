using Backend.Core.Entities.TrainingRelated;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class MuscleRecoveryStateConfiguration : IEntityTypeConfiguration<MuscleRecoveryState>
{
    public void Configure(EntityTypeBuilder<MuscleRecoveryState> builder)
    {
        builder.HasKey(r => new { r.UserId, r.MuscleId });

        builder.Property(r => r.MuscleId).IsRequired().HasMaxLength(50);
        builder.Property(r => r.Fatigue).IsRequired();
        builder.Property(r => r.WorkoutEndedAt).IsRequired();
        builder.Property(r => r.FullRecoveryHours).IsRequired();
        builder.Property(r => r.CalculatedAt).IsRequired();

        builder.HasIndex(r => r.UserId);
    }
}
