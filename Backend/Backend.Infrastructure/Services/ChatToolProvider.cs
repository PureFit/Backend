using Backend.Application.DTOs.Chat;
using Backend.Application.Services;
using System.Text.Json.Nodes;

namespace Backend.Infrastructure.Services;

public class ChatToolProvider : IChatToolProvider
{
    public IReadOnlyList<ToolDefinition> GetTools() =>
    [
        new()
        {
            Name        = "get_user_profile",
            Description = "Returns the user's profile: sex, age, weight, height, and fitness level. Call this when the question requires knowledge of the user's physical characteristics.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject(),
                ["required"]   = new JsonArray()
            }
        },
        new()
        {
            Name        = "get_active_plan",
            Description = "Returns the user's active training plan: type, duration in weeks, current week, and list of upcoming trainings. Call this when the question is about the user's schedule or training plan.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject(),
                ["required"]   = new JsonArray()
            }
        },
        new()
        {
            Name        = "get_today_workout",
            Description = "Returns detailed info about the nearest upcoming (not yet completed) workout in the user's plan, including all blocks and exercises with their IDs, sets, reps, and weights. Call this when the user wants to replace or modify an exercise in their plan.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject(),
                ["required"]   = new JsonArray()
            }
        },
        new()
        {
            Name        = "get_muscle_recovery_status",
            Description = "Returns recovery status for each muscle group the user has trained. Shows hours since last training, recommended recovery window, and whether the muscle is recovered. Call this when the user asks about recovery, overtraining, or which muscles are ready to train.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject(),
                ["required"]   = new JsonArray()
            }
        },
        new()
        {
            Name        = "search_exercises",
            Description = "Search the exercise catalog by keywords, body part, muscle, or equipment. Returns exercise ID, names (EN + RU), category, and GIF URL. Call this to find alternative exercises when the user wants to replace one.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject
                {
                    ["keywords"] = new JsonObject
                    {
                        ["type"]        = "string",
                        ["description"] = "Search keywords (exercise name or movement pattern)"
                    },
                    ["body_part"] = new JsonObject
                    {
                        ["type"]        = "string",
                        ["description"] = "Filter by body part (e.g. chest, back, legs, shoulders, arms, core)"
                    },
                    ["muscle"] = new JsonObject
                    {
                        ["type"]        = "string",
                        ["description"] = "Filter by target muscle name in English (e.g. pectorals, biceps, quadriceps)"
                    },
                    ["equipment"] = new JsonObject
                    {
                        ["type"]        = "string",
                        ["description"] = "Filter by equipment (e.g. barbell, dumbbell, cable, bodyweight)"
                    }
                },
                ["required"]   = new JsonArray()
            }
        },
        new()
        {
            Name        = "get_exercise_record",
            Description = "Returns the user's personal best record for a specific exercise: best weight, best reps, and estimated 1-rep max. Call this when suggesting replacement weight or evaluating user's strength level for an exercise.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject
                {
                    ["exercise_id"] = new JsonObject
                    {
                        ["type"]        = "string",
                        ["description"] = "UUID of the exercise"
                    }
                },
                ["required"]   = new JsonArray { "exercise_id" }
            }
        },
        new()
        {
            Name        = "search_exercises_semantic",
            Description = "Semantic vector search for exercises using AI embeddings. Use this when the user asks for exercise recommendations, suggestions, or alternatives based on a description. Formulate a concise English query describing the desired movement pattern, muscle group, and optionally equipment.",
            Parameters  = new JsonObject
            {
                ["type"]       = "object",
                ["properties"] = new JsonObject
                {
                    ["query"] = new JsonObject
                    {
                        ["type"]        = "string",
                        ["description"] = "Descriptive English search query, e.g. 'compound chest push exercise with dumbbells' or 'bodyweight core stability exercise'"
                    },
                    ["equipment"] = new JsonObject
                    {
                        ["type"]        = "array",
                        ["items"]       = new JsonObject { ["type"] = "string" },
                        ["description"] = "Optional list of allowed equipment names in English (e.g. [\"dumbbell\", \"cable\"]). Omit to allow all equipment."
                    },
                    ["top_n"] = new JsonObject
                    {
                        ["type"]        = "integer",
                        ["description"] = "Number of results to return (default: 3, max: 5)"
                    }
                },
                ["required"]   = new JsonArray { "query" }
            }
        }
    ];
}
