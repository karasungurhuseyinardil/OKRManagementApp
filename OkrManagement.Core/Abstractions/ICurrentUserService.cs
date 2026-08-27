namespace OkrManagement.Core.Abstractions
{
    /// <summary>
    /// Read-only view of the caller for the business layer.
    /// Keeps HTTP concerns (IHttpContextAccessor) out of managers.
    /// </summary>
    public interface ICurrentUserService
    {
        /// <summary>Authenticated user id, or 0 when there is no authenticated caller.</summary>
        int UserId { get; }

        string? Email { get; }

        bool IsAuthenticated { get; }

        bool IsInRole(string role);

        bool HasPermission(string permission);
    }
}
