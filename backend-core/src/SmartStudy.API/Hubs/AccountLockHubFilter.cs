using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartStudy.Application.Common.Interfaces;
using SmartStudy.Infrastructure;

namespace SmartStudy.API.Hubs;

/// <summary>
/// Bộ lọc SignalR kiểm tra trạng thái IsLocked trong CSDL trước mọi lệnh Hub.
/// Đảm bảo tài khoản vừa bị Admin khóa không thể gửi tin nhắn, vẽ bảng trắng hay gọi @bot ngay lập tức.
/// </summary>
public class AccountLockHubFilter : IHubFilter
{
    private readonly IServiceScopeFactory _scopeFactory;

    public AccountLockHubFilter(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var rawId = invocationContext.Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(rawId, out var userId))
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            var userStatus = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.IsLocked })
                .FirstOrDefaultAsync(invocationContext.Context.ConnectionAborted);

            if (userStatus is null || userStatus.IsLocked)
            {
                await invocationContext.Hub.Clients.Caller.SendAsync(
                    "AccountLocked",
                    new
                    {
                        userId,
                        code = DependencyInjection.AccountLockedCode,
                        message = DependencyInjection.AccountLockedMessage,
                        lockedAt = DateTime.UtcNow
                    },
                    CancellationToken.None);

                invocationContext.Context.Abort();
                throw new HubException($"{DependencyInjection.AccountLockedCode}: {DependencyInjection.AccountLockedMessage}");
            }
        }

        return await next(invocationContext);
    }
}
