using Backend.Application.DTOs.Plan;
using Backend.Application.Repositories;
using Backend.Application.Services;

namespace Backend.Infrastructure.Services;

public class ExerciseSlotResolver : IExerciseSlotResolver
{
    private readonly IEmbeddingClient _embeddingClient;
    private readonly IExerciseRepository _exerciseRepository;

    public ExerciseSlotResolver(IEmbeddingClient embeddingClient, IExerciseRepository exerciseRepository)
    {
        _embeddingClient    = embeddingClient;
        _exerciseRepository = exerciseRepository;
    }

    public async Task<PlanFullDto> ResolveAsync(PlanSkeletonDto skeleton, List<string> availableEquipment)
    {
        var weeks = new List<WeekFullDto>();

        foreach (var week in skeleton.Weeks)
        {
            var trainings = new List<TrainingFullDto>();

            foreach (var training in week.Trainings)
            {
                var blocks = new List<SetBlockFullDto>();

                foreach (var block in training.Blocks)
                {
                    var entries = new List<ExerciseEntryFullDto>();

                    foreach (var slot in block.Slots)
                        entries.Add(await ResolveSlotAsync(slot, availableEquipment));

                    blocks.Add(new SetBlockFullDto
                    {
                        Order                   = block.Order,
                        Name                    = block.Name,
                        SetsCount               = block.SetsCount,
                        RestBetweenSetsSeconds  = block.RestBetweenSetsSeconds,
                        RestAfterBlockSeconds   = block.RestAfterBlockSeconds,
                        Exercises               = entries
                    });
                }

                trainings.Add(new TrainingFullDto
                {
                    TrainingNumber           = training.TrainingNumber,
                    Name                     = training.Name,
                    Description              = training.Description,
                    EstimatedDurationMinutes = training.EstimatedDurationMinutes,
                    Blocks                   = blocks
                });
            }

            weeks.Add(new WeekFullDto
            {
                WeekNumber  = week.WeekNumber,
                Description = week.Description,
                LoadPercent = week.LoadPercent,
                Trainings   = trainings
            });
        }

        return new PlanFullDto
        {
            Name        = skeleton.Name,
            Description = skeleton.Description,
            Weeks       = weeks
        };
    }

    private async Task<ExerciseEntryFullDto> ResolveSlotAsync(ExerciseSlotDto slot, List<string> equipment)
    {
        var vec = await _embeddingClient.EmbedAsync(slot.SlotDescription, EmbeddingTaskType.RetrievalQuery);

        // Уровень 1: с фильтром по оборудованию
        var matches = await _exerciseRepository.SearchByEmbeddingAsync(vec, equipment, topN: 1);

        // Уровень 2: без фильтра по оборудованию (bodyweight / что угодно)
        if (matches.Count == 0)
            matches = await _exerciseRepository.SearchByEmbeddingAsync(vec, [], topN: 1);

        var exerciseId = matches.FirstOrDefault()?.Id
            ?? throw new InvalidOperationException($"No exercise found for slot: {slot.SlotDescription}");

        return new ExerciseEntryFullDto
        {
            Order                        = slot.Order,
            ExerciseId                   = exerciseId,
            Reps                         = slot.Reps,
            DurationSeconds              = slot.DurationSeconds,
            DistanceMeters               = slot.DistanceMeters,
            WeightKg                     = slot.WeightKg,
            SpeedKmh                     = slot.SpeedKmh,
            RestAfterCurrentEntrySeconds = slot.RestAfterCurrentEntrySeconds,
            Intervals                    = slot.Intervals.Select(i => new ExerciseIntervalFullDto
            {
                Order           = i.Order,
                Reps            = i.Reps,
                DurationSeconds = i.DurationSeconds,
                DistanceMeters  = i.DistanceMeters,
                WeightKg        = i.WeightKg,
                SpeedKmh        = i.SpeedKmh
            }).ToList(),
            Notes = slot.Notes
        };
    }
}
