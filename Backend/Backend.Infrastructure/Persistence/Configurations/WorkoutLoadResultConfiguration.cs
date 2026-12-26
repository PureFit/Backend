using Backend.Core.Entities.TrainingRelated;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class WorkoutLoadResultConfiguration : IEntityTypeConfiguration<WorkoutLoadResult>
{
    public void Configure(EntityTypeBuilder<WorkoutLoadResult> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ContentHash).IsRequired().HasMaxLength(64);
        builder.Property(r => r.MuscleMappingJson).HasDefaultValue("[]");
        builder.Property(r => r.Summary).HasMaxLength(200).HasDefaultValue("");
        builder.Property(r => r.Model).IsRequired().HasMaxLength(100);
        builder.Property(r => r.CalculatedAt).IsRequired();

        builder.HasIndex(r => r.TrainingSetId);
        builder.HasIndex(r => r.ContentHash);

        builder.HasOne(r => r.TrainingSet)
               .WithMany()
               .HasForeignKey(r => r.TrainingSetId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
