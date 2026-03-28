using System;
using System.Collections.Concurrent;

namespace GymHome_Demo.Services
{
    public static class TokenService
    {
        private class TokenInfo
        {
            public int MemberId { get; set; }
            public DateTime ExpireAt { get; set; }
        public string? Payload { get; set; }
        }

        private static readonly ConcurrentDictionary<string, TokenInfo> _tokens = new();

        public static string CreateToken(int memberId, TimeSpan ttl, string? payload = null)
        {
            var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()).Replace("=", "").Replace("+", "-").Replace("/", "_");
            var info = new TokenInfo { MemberId = memberId, ExpireAt = DateTime.UtcNow.Add(ttl), Payload = payload };
            _tokens[token] = info;
            return token;
        }

        public static int? ValidateToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            if (!_tokens.TryGetValue(token, out var info)) return null;
            if (info.ExpireAt < DateTime.UtcNow)
            {
                _tokens.TryRemove(token, out _);
                return null;
            }
            return info.MemberId;
        }

        // Validate and return memberId and optional payload
        public static (int? MemberId, string? Payload) ValidateTokenWithPayload(string token)
        {
            if (string.IsNullOrEmpty(token)) return (null, null);
            if (!_tokens.TryGetValue(token, out var info)) return (null, null);
            if (info.ExpireAt < DateTime.UtcNow)
            {
                _tokens.TryRemove(token, out _);
                return (null, null);
            }
            return (info.MemberId, info.Payload);
        }

        public static void InvalidateToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return;
            _tokens.TryRemove(token, out _);
        }
    }
}
