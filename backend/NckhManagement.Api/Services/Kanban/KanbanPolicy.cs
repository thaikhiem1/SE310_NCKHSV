using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Kanban;

/// <summary>Vai trò của người dùng đối với bảng Kanban của một đề tài.</summary>
public enum KanbanRole
{
    None,
    /// <summary>Nhóm trưởng (chủ nhiệm).</summary>
    Leader,
    /// <summary>Thành viên đã vào nhóm.</summary>
    Member,
    /// <summary>Giảng viên hướng dẫn.</summary>
    Supervisor
}

/// <summary>
/// Kết quả kiểm tra một thao tác: <c>Error</c> là thông báo cho người dùng nếu bị từ chối,
/// <c>Status</c> là mã HTTP tương ứng (409 sai trạng thái, 403 không có quyền, 422 thiếu dữ liệu).
/// </summary>
public sealed record KanbanCheck(bool Allowed, string? Error = null, int Status = 409)
{
    public static readonly KanbanCheck Ok = new(true);
    /// <summary>Từ chối vì trạng thái hiện tại không cho phép (409).</summary>
    public static KanbanCheck Deny(string error) => new(false, error);
    /// <summary>Từ chối vì người thực hiện không có quyền (403).</summary>
    public static KanbanCheck Forbid(string error) => new(false, error, 403);
    /// <summary>Từ chối vì thiếu hoặc sai dữ liệu đầu vào (422).</summary>
    public static KanbanCheck Invalid(string error) => new(false, error, 422);
}

/// <summary>
/// Luật nghiệp vụ của Kanban (milestone, sprint, task). Thuần logic, không dùng cơ sở dữ liệu, để kiểm thử độc lập.
/// <code>
/// Đề tài -> Milestone (tùy chọn) -> Sprint -> Task
/// Task:      CanLam -> DangLam -> ChoDuyet -> HoanThanh (GVHD duyệt); GVHD có thể trả ChoDuyet về DangLam
/// Sprint:    ChuaBatDau -> DangChay -> DaKetThuc (chỉ một sprint DangChay mỗi đề tài)
/// Milestone: Mo -> DaChot
/// </code>
/// </summary>
public static class KanbanPolicy
{
    public const string TaskTodo = "CanLam";
    public const string TaskDoing = "DangLam";
    public const string TaskReview = "ChoDuyet";
    public const string TaskDone = "HoanThanh";

    private static readonly string[] StudentColumns = [TaskTodo, TaskDoing, TaskReview];

    // ----- Điều kiện mở bảng -----

    public static bool BoardIsOpen(string? topicStatus, bool cancelled) =>
        !cancelled && topicStatus == TrangThaiDeTai.DangThucHien;

    // ----- Quyền theo vai trò -----

    public static bool CanManageMilestone(KanbanRole role) => role == KanbanRole.Supervisor;
    public static bool CanManageSprint(KanbanRole role) => role == KanbanRole.Leader;
    public static bool CanCreateTask(KanbanRole role) => role is KanbanRole.Leader or KanbanRole.Member;
    public static bool CanAssignOthers(KanbanRole role) => role == KanbanRole.Leader;
    public static bool CanComment(KanbanRole role) => role != KanbanRole.None;

    // ----- Milestone -----

    /// <summary>Milestone đã chốt thì không sửa, không xóa.</summary>
    public static KanbanCheck CanEditMilestone(string status) =>
        status == TrangThaiGiaiDoan.DaChot ? KanbanCheck.Deny("Milestone đã chốt, không thể sửa.") : KanbanCheck.Ok;

    public static KanbanCheck CanDeleteMilestone(string status, int activeChildSprints)
    {
        if (status == TrangThaiGiaiDoan.DaChot) return KanbanCheck.Deny("Milestone đã chốt, không thể xóa.");
        if (activeChildSprints > 0) return KanbanCheck.Deny("Milestone còn sprint con. Hãy chuyển hoặc xóa các sprint đó trước.");
        return KanbanCheck.Ok;
    }

    /// <summary>Chốt khi có ít nhất một sprint con, mọi sprint con đã kết thúc và mọi task của chúng đã hoàn thành.</summary>
    public static KanbanCheck CanCloseMilestone(string status, int childSprints, int unfinishedSprints, int unfinishedTasks)
    {
        if (status == TrangThaiGiaiDoan.DaChot) return KanbanCheck.Deny("Milestone đã được chốt.");
        if (childSprints == 0) return KanbanCheck.Deny("Milestone chưa có sprint nào để chốt.");
        if (unfinishedSprints > 0) return KanbanCheck.Deny("Còn sprint chưa kết thúc.");
        if (unfinishedTasks > 0) return KanbanCheck.Deny("Còn task chưa hoàn thành.");
        return KanbanCheck.Ok;
    }

    // ----- Sprint -----

    /// <summary>Sprint nằm trọn trong khoảng ngày của milestone cha (sprint lẻ không bị ràng buộc).</summary>
    public static bool SprintFitsMilestone(
        DateTimeOffset sprintStart, DateTimeOffset sprintEnd, DateTimeOffset milestoneStart, DateTimeOffset milestoneEnd) =>
        sprintStart >= milestoneStart && sprintEnd <= milestoneEnd;

    /// <summary>Sprint đã kết thúc thì không sửa nữa.</summary>
    public static KanbanCheck CanEditSprint(string status) =>
        status == TrangThaiGiaiDoan.DaKetThuc ? KanbanCheck.Deny("Sprint đã kết thúc, không thể sửa.") : KanbanCheck.Ok;

    public static KanbanCheck CanStartSprint(string status, bool anotherRunning)
    {
        if (status != TrangThaiGiaiDoan.ChuaBatDau) return KanbanCheck.Deny("Sprint này không ở trạng thái chưa bắt đầu.");
        if (anotherRunning) return KanbanCheck.Deny("Đang có một sprint khác chạy. Hãy kết thúc sprint đó trước.");
        return KanbanCheck.Ok;
    }

    public static KanbanCheck CanEndSprint(string status) =>
        status == TrangThaiGiaiDoan.DangChay ? KanbanCheck.Ok : KanbanCheck.Deny("Chỉ kết thúc được sprint đang chạy.");

    /// <summary>Chỉ xóa được sprint chưa bắt đầu và chưa có task.</summary>
    public static KanbanCheck CanDeleteSprint(string status, int activeTasks)
    {
        if (status != TrangThaiGiaiDoan.ChuaBatDau) return KanbanCheck.Deny("Chỉ xóa được sprint chưa bắt đầu.");
        if (activeTasks > 0) return KanbanCheck.Deny("Sprint còn task. Hãy xóa các task trước.");
        return KanbanCheck.Ok;
    }

    // ----- Task -----

    /// <summary>Tạo task trong sprint chưa bắt đầu hoặc đang chạy.</summary>
    public static KanbanCheck CanCreateTaskIn(string sprintStatus) =>
        sprintStatus == TrangThaiGiaiDoan.DaKetThuc ? KanbanCheck.Deny("Sprint đã kết thúc, không thể thêm task.") : KanbanCheck.Ok;

    /// <summary>Task chỉ chuyển cột được khi sprint đang chạy.</summary>
    public static KanbanCheck CanMoveIn(string sprintStatus) => sprintStatus switch
    {
        TrangThaiGiaiDoan.DangChay => KanbanCheck.Ok,
        TrangThaiGiaiDoan.ChuaBatDau => KanbanCheck.Deny("Sprint chưa bắt đầu."),
        _ => KanbanCheck.Deny("Sprint đã kết thúc.")
    };

    /// <summary>
    /// Kiểm tra việc chuyển task sang cột khác. Nhóm trưởng và thành viên chuyển giữa CanLam, DangLam, ChoDuyet
    /// (thành viên chỉ chuyển task của mình, liền kề trừ khi đợt cho phép bỏ qua bước). Chỉ GVHD đưa ChoDuyet sang
    /// HoanThanh hoặc trả về DangLam (bắt buộc lý do).
    /// </summary>
    /// <param name="isMine">Task giao cho tôi, hoặc chưa giao và do tôi tạo.</param>
    public static KanbanCheck CheckMove(
        KanbanRole role, bool isMine, string from, string to, bool allowSkip, string? reason)
    {
        if (role == KanbanRole.None) return KanbanCheck.Forbid("Bạn không có quyền với bảng này.");
        if (from == to) return KanbanCheck.Deny("Task đã ở cột này.");

        if (role == KanbanRole.Supervisor)
        {
            if (from == TaskReview && to == TaskDone) return KanbanCheck.Ok;
            if (from == TaskReview && to == TaskDoing)
                return string.IsNullOrWhiteSpace(reason) ? KanbanCheck.Invalid("Cần nhập lý do khi trả task về.") : KanbanCheck.Ok;
            return KanbanCheck.Forbid("Giảng viên hướng dẫn chỉ duyệt hoặc trả về các task đang chờ duyệt.");
        }

        if (to == TaskDone) return KanbanCheck.Forbid("Chỉ giảng viên hướng dẫn mới đưa task sang Hoàn thành.");
        if (from == TaskDone) return KanbanCheck.Deny("Task đã hoàn thành, không thể chuyển lại.");
        if (role == KanbanRole.Member && !isMine) return KanbanCheck.Forbid("Bạn chỉ chuyển được task của mình.");
        if (!allowSkip && Math.Abs(Array.IndexOf(StudentColumns, to) - Array.IndexOf(StudentColumns, from)) > 1)
            return KanbanCheck.Deny("Chỉ chuyển sang cột liền kề.");
        return KanbanCheck.Ok;
    }

    /// <summary>Sửa nội dung task: nhóm trưởng sửa mọi task, thành viên chỉ sửa task của mình.</summary>
    public static bool CanEditTask(KanbanRole role, bool isMine) =>
        role == KanbanRole.Leader || (role == KanbanRole.Member && isMine);

    /// <summary>Xóa mềm task: nhóm trưởng hoặc người tạo (thành viên), không xóa task đã hoàn thành.</summary>
    public static KanbanCheck CanDeleteTask(KanbanRole role, bool isCreator, string status)
    {
        if (status == TaskDone) return KanbanCheck.Deny("Task đã hoàn thành, không thể xóa.");
        if (role == KanbanRole.Leader || (role == KanbanRole.Member && isCreator)) return KanbanCheck.Ok;
        return KanbanCheck.Forbid("Chỉ nhóm trưởng hoặc người tạo task mới xóa được.");
    }

    /// <summary>Tiến độ phần trăm: số task hoàn thành trên tổng số task (0 nếu chưa có task).</summary>
    public static int Progress(int done, int total) => total <= 0 ? 0 : (int)Math.Round(done * 100.0 / total);
}
