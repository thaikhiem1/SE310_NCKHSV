using NckhManagement.Api.Models.DTOs.DefenseScheduling;

namespace NckhManagement.Api.Services.DefenseScheduling;

public interface IDefenseSchedulingService
{
    Task<IReadOnlyList<ScheduleDto>> ListAsync(int roundId, CancellationToken ct);
    Task<SchedulePreviewResult> CreateDraftAsync(CreateDraftScheduleRequest request, int actorId,
        CancellationToken ct);
    Task<AutoDraftSchedulesResult> CreateAutoDraftsAsync(int roundId, int actorId,
        CancellationToken ct);
    Task<ScheduleDto> UpdateAsync(int scheduleId, UpdateScheduleRequest request, int actorId,
        CancellationToken ct);
    Task DeleteDraftAsync(int scheduleId, int actorId, CancellationToken ct);
    Task<ApproveSchedulesResult> ApproveAsync(int roundId, int actorId, CancellationToken ct);
    Task<ScheduleHistoryPageDto> HistoryAsync(int roundId, int page, CancellationToken ct);
}
