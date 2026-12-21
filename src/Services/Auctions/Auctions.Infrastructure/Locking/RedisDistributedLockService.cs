using Auctions.Application.Abstractions;
using StackExchange.Redis;

namespace Auctions.Infrastructure.Locking;

public sealed class RedisDistributedLockService(IConnectionMultiplexer redis) : IDistributedLockService
{
    private const string ReleaseScript =
        """
        if redis.call("get", KEYS[1]) == ARGV[1] then
            return redis.call("del", KEYS[1])
        else
            return 0
        end
        """;

    public async Task<IAsyncDisposable?> AcquireAsync(
        string resourceKey,
        TimeSpan expiry,
        TimeSpan waitTime,
        CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        var token = Guid.NewGuid().ToString("N");
        var deadline = DateTime.UtcNow.Add(waitTime);

        while (true)
        {
            var acquired = await db.StringSetAsync(resourceKey, token, expiry, When.NotExists);
            if (acquired)
            {
                return new RedisLockHandle(db, resourceKey, token);
            }

            if (DateTime.UtcNow >= deadline)
            {
                return null;
            }

            await Task.Delay(Random.Shared.Next(25, 65), cancellationToken);
        }
    }

    private sealed class RedisLockHandle(IDatabase db, string key, string token) : IAsyncDisposable
    {
        private int _disposed;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
            {
                return;
            }

            try
            {
                await db.ScriptEvaluateAsync(ReleaseScript, [(RedisKey)key], [(RedisValue)token]);
            }
            catch
            {
                // Best-effort release; TTL guarantees eventual unlock.
            }
        }
    }
}
