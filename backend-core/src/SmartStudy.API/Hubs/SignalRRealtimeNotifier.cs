using Microsoft.AspNetCore.SignalR;
using SmartStudy.Application.Common.Interfaces;
using SmartStudy.Infrastructure;

namespace SmartStudy.API.Hubs;

/// <summary>
/// Thực thi IStudyRoomRealtimeNotifier để bắn sự kiện WorkspaceResourceUpdated khi có tài nguyên mới
/// và sự kiện cưỡng chế đăng xuất AccountLocked ngay lập tức khi Quản trị viên khóa tài khoản.
/// </summary>
public class SignalRRealtimeNotifier : IStudyRoomRealtimeNotifier
{
    private readonly IHubContext<StudyRoomHub> _hubContext;
    private readonly PresenceTracker _presenceTracker;

    public SignalRRealtimeNotifier(
        IHubContext<StudyRoomHub> hubContext,
        PresenceTracker presenceTracker)
    {
        _hubContext = hubContext;
        _presenceTracker = presenceTracker;
    }

    public async Task NotifyWorkspaceResourceUpdatedAsync(
        int roomId,
        string resourceType,
        string resourceTitle,
        string actorName,
        CancellationToken cancellationToken = default)
    {
        var groupName = StudyRoomHub.GetRoomGroupName(roomId);
        await _hubContext.Clients.Group(groupName).SendAsync(
            "WorkspaceResourceUpdated",
            new
            {
                roomId,
                resourceType,
                resourceTitle,
                actorName,
                timestamp = DateTime.UtcNow
            },
            cancellationToken);
    }

    public async Task NotifyUserAccountLockedAsync(
        int userId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var userGroup = StudyRoomHub.GetUserGroupName(userId);
        await _hubContext.Clients.Group(userGroup).SendAsync(
            "AccountLocked",
            new
            {
                userId,
                code = DependencyInjection.AccountLockedCode,
                message = reason,
                lockedAt = DateTime.UtcNow
            },
            cancellationToken);

        // Xóa người dùng khỏi danh sách Online của mọi phòng học & cưỡng chế ngắt WebSocket sau 350ms
        var (affectedRooms, abortActions) = _presenceTracker.EvictUserSessions(userId);
        foreach (var (roomId, onlineUsers) in affectedRooms)
        {
            await _hubContext.Clients.Group(StudyRoomHub.GetRoomGroupName(roomId)).SendAsync(
                "OnlineUsersUpdated",
                new
                {
                    roomId,
                    onlineUsers
                },
                cancellationToken);
        }

        if (abortActions.Count > 0)
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(350);
                foreach (var abort in abortActions)
                {
                    try
                    {
                        abort();
                    }
                    catch
                    {
                        // Bỏ qua nếu client đã tự đóng kết nối sau khi nhận sự kiện AccountLocked
                    }
                }
            });
        }
    }
}
