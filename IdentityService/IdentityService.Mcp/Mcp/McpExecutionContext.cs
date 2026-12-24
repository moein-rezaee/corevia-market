using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IdentityService.Mcp.Mcp;

public sealed record McpToolRequestInput(
    IDictionary<string, JsonElement>? Arguments,
    JsonObject? Meta,
    string? DelegationToken);

public sealed record McpExecutionContext(
    string Actor,
    Guid? Subject,
    Guid? Tenant,
    string Mode,
    bool Delegated,
    ClaimsPrincipal Principal,
    IReadOnlyCollection<string> RequiredScopes,
    IReadOnlyCollection<string> PrincipalScopes,
    IReadOnlyCollection<string> EffectiveScopes,
    string ToolName,
    string ToolVersion,
    string Kind,
    string Audience,
    string Risk,
    bool ApprovalRequired,
    string CorrelationId,
    Guid? CurrentSessionId = null);

public sealed class McpAuthorizationException : Exception
{
    public McpAuthorizationException(
        string code,
        string message,
        string? actor = null,
        Guid? subject = null,
        Guid? tenant = null,
        string? mode = null)
        : base(message)
    {
        Code = code;
        Actor = actor;
        Subject = subject;
        Tenant = tenant;
        Mode = mode;
    }

    public string Code { get; }
    public string? Actor { get; }
    public Guid? Subject { get; }
    public Guid? Tenant { get; }
    public string? Mode { get; }
}

public sealed record McpApprovalVerification(
    bool IsValid,
    string Status,
    string? ApprovalId,
    string? FailureCode = null);
