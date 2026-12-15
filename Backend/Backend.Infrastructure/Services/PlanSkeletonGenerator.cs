using Backend.Application.DTOs.Plan;
using Backend.Application.Services;

namespace Backend.Infrastructure.Services;

public class PlanSkeletonGenerator : IPlanSkeletonGenerator
{
    private readonly IPromptBuilder _promptBuilder;
    private readonly ICorePromptEnricher _corePromptEnricher;
    private readonly IAIService _aiService;

    public PlanSkeletonGenerator(
        IPromptBuilder promptBuilder,
        ICorePromptEnricher corePromptEnricher,
        IAIService aiService)
    {
        _promptBuilder = promptBuilder;
        _corePromptEnricher = corePromptEnricher;
        _aiService = aiService;
    }

    public async Task<PlanSkeletonDto> GenerateAsync(GeneratePlanRequest request)
    {
        var prompt = _promptBuilder.Build(request);
        var enrichedPrompt = _corePromptEnricher.Enrich(prompt, request);
        return await _aiService.GetSkeletonAsync(enrichedPrompt);
    }
}
