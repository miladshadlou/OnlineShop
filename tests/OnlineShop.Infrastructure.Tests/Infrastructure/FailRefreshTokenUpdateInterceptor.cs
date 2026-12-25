using System.Data.Common;
using System.Threading;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OnlineShop.Infrastructure.Tests.Infrastructure;

public sealed class FailRefreshTokenUpdateInterceptor
    : DbCommandInterceptor
{
    private int _hasFailed;

    public override ValueTask<InterceptionResult<int>>
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        var isRefreshTokenUpdate =
            command.CommandText.Contains(
                "UPDATE",
                StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains(
                "RefreshTokens",
                StringComparison.OrdinalIgnoreCase);

        if (isRefreshTokenUpdate &&
            Interlocked.Exchange(ref _hasFailed, 1) == 0)
        {
            throw new InvalidOperationException(
                "Simulated RefreshToken database failure.");
        }

        return base.NonQueryExecutingAsync(
            command,
            eventData,
            result,
            cancellationToken);
    }
}