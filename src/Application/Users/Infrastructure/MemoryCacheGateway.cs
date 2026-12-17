using Deskizr.Application.Users.Domain;
using Microsoft.Extensions.Caching.Memory;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary>Every entry of the API's memory cache removed, as the original's restart empties its <c>MemoryCache.Default</c>.</summary>
public sealed class MemoryCacheGateway(IMemoryCache cache) : IMemoryCacheGateway
{
    public void Clear() => ((MemoryCache)cache).Clear();
}
