using Backend.Application.DTOs.Plan;

namespace Backend.Application.Services;

public interface IPromptBuilder
{
    /// <summary>
    /// Строит промпт для генерации скелета плана: профиль пользователя + параметры плана.
    /// </summary>
    AIPrompt Build(GeneratePlanRequest request);
}
