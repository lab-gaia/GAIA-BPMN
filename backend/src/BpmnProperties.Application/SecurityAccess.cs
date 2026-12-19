using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BpmnProperties.Domain;

namespace BpmnProperties.Application;

public static class LoginLockout
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);
    public const string LockedDetail = "Muitas tentativas de login. Tente novamente em 1 hora.";
}

public static class SecurityAccess
{
    public static bool TokensMatch(string? expected, string? received)
    {
        if (string.IsNullOrEmpty(expected)) return false;
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var receivedBytes = Encoding.UTF8.GetBytes(received ?? string.Empty);
        if (expectedBytes.Length != receivedBytes.Length)
        {
            CryptographicOperations.FixedTimeEquals(expectedBytes, expectedBytes);
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expectedBytes, receivedBytes);
    }

    public static string? NormalizeIp(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var candidate = value.Split(',')[0].Trim();
        if (candidate.Length == 0) return null;
        if (!IPAddress.TryParse(candidate, out var address)) return null;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        return address.ToString();
    }

    public static string? HttpStatusLabel(int? code)
    {
        if (code is null) return null;
        if (!Enum.IsDefined(typeof(HttpStatusCode), code.Value)) return $"{code.Value} -- Unknown";
        var phrase = Regex.Replace(((HttpStatusCode)code.Value).ToString(), "([a-z])([A-Z])", "$1 $2");
        return $"{code.Value} -- {phrase}";
    }

    public static IQueryable<LoginAttempt> FilterLoginAttempts(
        this IQueryable<LoginAttempt> query, string? username, string? ip, bool? success, int? httpStatus)
    {
        if (!string.IsNullOrWhiteSpace(username))
        {
            var term = username.Trim().ToLowerInvariant();
            query = query.Where(x => x.Username.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(ip))
        {
            var term = ip.Trim().ToLowerInvariant();
            query = query.Where(x => x.Ip != null && x.Ip.ToLower().Contains(term));
        }

        if (success.HasValue) query = query.Where(x => x.Success == success.Value);
        if (httpStatus.HasValue) query = query.Where(x => x.HttpStatus == httpStatus.Value);
        return query;
    }

    public static IQueryable<LoginAttempt> OrderLoginAttempts(this IQueryable<LoginAttempt> query, string? ordering)
    {
        var (field, desc) = ParseOrdering(ordering, "occurredAt");
        return (field, desc) switch
        {
            ("id", true) => query.OrderByDescending(x => x.Id),
            ("id", false) => query.OrderBy(x => x.Id),
            ("ip", true) => query.OrderByDescending(x => x.Ip),
            ("ip", false) => query.OrderBy(x => x.Ip),
            ("username" or "login", true) => query.OrderByDescending(x => x.Username),
            ("username" or "login", false) => query.OrderBy(x => x.Username),
            ("success" or "sucesso", true) => query.OrderByDescending(x => x.Success),
            ("success" or "sucesso", false) => query.OrderBy(x => x.Success),
            ("httpstatus", true) => query.OrderByDescending(x => x.HttpStatus),
            ("httpstatus", false) => query.OrderBy(x => x.HttpStatus),
            ("occurredat" or "horario", false) => query.OrderBy(x => x.OccurredAt),
            _ => query.OrderByDescending(x => x.OccurredAt)
        };
    }

    public static IQueryable<BlockedIp> FilterBlockedIps(this IQueryable<BlockedIp> query, string? ip, string? source)
    {
        if (!string.IsNullOrWhiteSpace(ip))
        {
            var term = ip.Trim().ToLowerInvariant();
            query = query.Where(x => x.Ip.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(source))
        {
            var term = source.Trim().ToLowerInvariant();
            query = query.Where(x => x.Source == term);
        }

        return query;
    }

    public static IQueryable<BlockedIp> OrderBlockedIps(this IQueryable<BlockedIp> query, string? ordering)
    {
        var (field, desc) = ParseOrdering(ordering, "lastSeenAt");
        return (field, desc) switch
        {
            ("id", true) => query.OrderByDescending(x => x.Id),
            ("id", false) => query.OrderBy(x => x.Id),
            ("ip", true) => query.OrderByDescending(x => x.Ip),
            ("ip", false) => query.OrderBy(x => x.Ip),
            ("source" or "origem", true) => query.OrderByDescending(x => x.Source),
            ("source" or "origem", false) => query.OrderBy(x => x.Source),
            ("hitcount" or "tentativas", true) => query.OrderByDescending(x => x.HitCount),
            ("hitcount" or "tentativas", false) => query.OrderBy(x => x.HitCount),
            ("firstseenat" or "primeirovisto", true) => query.OrderByDescending(x => x.FirstSeenAt),
            ("firstseenat" or "primeirovisto", false) => query.OrderBy(x => x.FirstSeenAt),
            ("lasturi" or "ultimauri", true) => query.OrderByDescending(x => x.LastUri),
            ("lasturi" or "ultimauri", false) => query.OrderBy(x => x.LastUri),
            ("lastseenat" or "ultimovisto", false) => query.OrderBy(x => x.LastSeenAt),
            _ => query.OrderByDescending(x => x.LastSeenAt)
        };
    }

    public static (int Page, int PageSize) ClampPaging(int? page, int? pageSize)
    {
        var resolvedPage = Math.Max(page ?? 1, 1);
        var resolvedSize = Math.Clamp(pageSize ?? 20, 1, 100);
        return (resolvedPage, resolvedSize);
    }

    private static (string Field, bool Desc) ParseOrdering(string? ordering, string fallback)
    {
        var part = string.IsNullOrWhiteSpace(ordering) ? fallback : ordering.Split(',')[0].Trim();
        var desc = part.StartsWith('-');
        var field = (desc ? part[1..] : part).Trim().Replace("_", "").ToLowerInvariant();
        return (field, desc);
    }
}
