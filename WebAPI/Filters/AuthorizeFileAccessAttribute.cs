using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace WebAPI.Filters
{
    [AttributeUsage(AttributeTargets.Method)]
    public class AuthorizeFileAccessAttribute : Attribute, IAsyncActionFilter
    {
        private readonly string _requiredPermission;

        public AuthorizeFileAccessAttribute(string requiredPermission)
        {
            _requiredPermission = requiredPermission;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // 1. Extract file ID from route
            if (!context.ActionArguments.TryGetValue("id", out var rawFileId) || rawFileId is not int fileId)
            {
                context.Result = new BadRequestObjectResult(new { message = "File ID is missing from route paths." });
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetService(typeof(IApplicationDbContext)) as IApplicationDbContext;
            if (dbContext == null)
            {
                context.Result = new StatusCodeResult(500);
                return;
            }

            // 2. Verify the file exists
            var file = await dbContext.Files.FirstOrDefaultAsync(f => f.Id == fileId && f.Status == "Active");
            if (file == null)
            {
                context.Result = new NotFoundObjectResult(new { message = "Requested file asset could not be located." });
                return;
            }

            var subClaim = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? context.HttpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (!int.TryParse(subClaim, out int userId))
            {
                // Fallback: header-based identity (dev/testing)
                if (context.HttpContext.Request.Headers.TryGetValue("X-User-Id", out var headerUserId))
                    int.TryParse(headerUserId, out userId);
            }

            // No auth configured — allow through (dev / open mode)
            if (userId == 0)
            {
                await next();
                return;
            }

            // 3. Owners bypass the permissions table
            bool isOwner = file.Created_By == userId.ToString();
            if (isOwner)
            {
                await next();
                return;
            }

            // 4. Check granular permissions for non-owners
            var permission = await dbContext.FilePermissions
                .FirstOrDefaultAsync(p => p.File_Id == fileId && p.User_Id == userId);

            bool isAuthorized = _requiredPermission switch
            {
                "View" => permission?.Can_View ?? false,
                "Download" => permission?.Can_Download ?? false,
                "Edit" => permission?.Can_Edit ?? false,
                "Delete" => permission?.Can_Delete ?? false,
                _ => false
            };

            if (!isAuthorized)
            {
                context.Result = new ObjectResult(new { message = $"Access Denied: You do not possess '{_requiredPermission}' clearance for this file asset." })
                {
                    StatusCode = 403
                };
                return;
            }

            await next();
        }
    }
}