namespace SmartStudy.Application.Common.Interfaces;

/// <summary>
/// Hợp đồng bắn thông báo thời gian thực qua SignalR từ các Business Services ở tầng Application
/// mà không làm tầng Application bị phụ thuộc vào thư viện Microsoft.AspNetCore.SignalR.
/// </summary>
public interface IStudyRoomRealtimeNotifier
{
    Task NotifyWorkspaceResourceUpdatedAsync(
        int roomId,
        string resourceType,
        string resourceTitle,
        string actorName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Đẩy sự kiện khóa tài khoản tức thì tới toàn bộ thiết bị/tab đang đăng nhập của người dùng
    /// và ngắt kết nối thời gian thực ngay khi Quản trị viên khóa tài khoản.
    /// </summary>
    Task NotifyUserAccountLockedAsync(
        int userId,
        string reason,
        CancellationToken cancellationToken = default);
}
