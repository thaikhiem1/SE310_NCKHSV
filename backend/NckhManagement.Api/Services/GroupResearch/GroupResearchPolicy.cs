using System.Text.Json;

namespace NckhManagement.Api.Services.GroupResearch;

// Pure UC-07/11/12 rules shared by HTTP workflows and unit tests.
public static class GroupResearchPolicy
{
    // The request payload is stored as jsonb; compare the group ID structurally, not using SQL LIKE.
    public static bool RequestReferencesGroup(string? payload, int groupId)
    {
        if (string.IsNullOrWhiteSpace(payload)) return false;
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("maNhom", out var value) &&
                value.ValueKind == JsonValueKind.Number &&
                value.TryGetInt32(out var targetId) && targetId == groupId;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool MembersValid(int joined, int min, int max) =>
        min >= 1 && max >= min && joined >= min && joined <= max;

    public static bool SupervisorHasCapacity(int approved, int pending, int limit) =>
        limit > 0 && approved >= 0 && pending >= 0 && approved + pending < limit;

    // One pending request is converted to an accepted assignment atomically.
    public static bool SupervisorCanApprove(int approved, int pending, int limit) =>
        limit > 0 && pending >= 1 && approved >= 0 && approved + pending <= limit;

    public static bool NeedsDecisionReason(bool accept, decimal similarity, decimal warningThreshold) =>
        !accept || similarity >= warningThreshold;
}
