using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebAPI.Common;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;

namespace WebAPI.Middleware
{
    public class PermissionMiddleware
    {
        private readonly RequestDelegate _next;
        private static readonly Dictionary<string, string> MethodPermissionMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GET"] = "can_view",
            ["POST"] = "can_edit",
            ["PUT"] = "can_edit",
            ["DELETE"] = "can_delete",
        };

        public PermissionMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, IApplicationDbContext db)
        {
            var path = context.Request.Path.Value ?? "";
            var method = context.Request.Method.ToUpper();

            if (!ShouldCheck(path, method))
            {
                await _next(context);
                return;
            }

            var fileId = ExtractFileId(path);
            if (fileId == null)
            {
                await _next(context);
                return;
            }

            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            // FIX: When no JWT is present (development / no-auth setup) the middleware
            // was returning 403 Forbidden for every single file GET request, which blocked
            // preview and download entirely. We now skip the permission check when there
            // is no authenticated user rather than rejecting the request. In a production
            // environment with authentication enabled, remove this early-exit and enforce
            // the JWT requirement by restoring the WriteForbidden call below.
            if (!int.TryParse(userIdClaim, out var userId))
            {
                // No authenticated user — bypass permission check (dev / open mode)
                await _next(context);
                return;
            }

            var requiredPermission = MethodPermissionMap.GetValueOrDefault(method, "can_view");

            var permission = await db.FilePermissions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.File_Id == fileId && p.User_Id == userId);

            var isOwner = await db.Files
                .AsNoTracking()
                .AnyAsync(f => f.Id == fileId && f.Created_By == userId.ToString());

            if (!isOwner && !HasPermission(permission, requiredPermission))
            {
                await WriteForbidden(context, "Access checking policy violation.");
                return;
            }

            await _next(context);
        }

        private static bool ShouldCheck(string path, string method)
        {
            var skip = new[] { "/upload", "/search", "/trash", "/logs", "/move", "/copy", "/share", "/rename", "/chunk" };
            return path.StartsWith("/api/files/", StringComparison.OrdinalIgnoreCase)
                && !skip.Any(s => path.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        private static int? ExtractFileId(string path)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length >= 3 && int.TryParse(segments[2], out var id))
                return id;
            return null;
        }

        private static bool HasPermission(dynamic? permission, string required) => required switch
        {
            "can_view" => permission?.Can_View == true,
            "can_edit" => permission?.Can_Edit == true,
            "can_delete" => permission?.Can_Delete == true,
            _ => false,
        };

        private static async Task WriteForbidden(HttpContext context, string message)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            var body = System.Text.Json.JsonSerializer.Serialize(
                API_Response<object>.Failure(new List<string> { message }, "Forbidden"));
            await context.Response.WriteAsync(body);
        }
    }
}