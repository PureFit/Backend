using Backend.Application.DTOs.Plan;
using Backend.Application.Helpers;
using Backend.Application.Services;

namespace Backend.Infrastructure.Services;

public class PromptBuilder : IPromptBuilder
{
    public AIPrompt Build(GeneratePlanRequest request) =>
        PromptHelper
            .CreateBase()
            .AddUserRequest(request);
}
