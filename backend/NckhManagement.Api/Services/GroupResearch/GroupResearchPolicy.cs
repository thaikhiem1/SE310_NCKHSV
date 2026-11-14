namespace NckhManagement.Api.Services.GroupResearch;

// Pure UC-07/11/12 rules shared by HTTP workflows and unit tests.
public static class GroupResearchPolicy
{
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
