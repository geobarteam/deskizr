using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Deskizr.Application.Users.Domain;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary>A token is 32 bytes of the cryptographic generator, in base64url; it is stored as the hex of its SHA-256 hash.</summary>
public sealed class SessionTokenGateway : ISessionTokenGateway
{
    public string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public string HashOf(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
