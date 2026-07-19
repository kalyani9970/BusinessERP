using Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PublicFilesController : ControllerBase
    {
        private readonly IApplicationDbContext _context;

        public PublicFilesController(IApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Resolves an external public access token to download shared files securely (Row 24).
        /// </summary>
        [HttpGet("shared/{token}")]
        public async Task<IActionResult> DownloadSharedFile(string token, [FromQuery] string? password = null)
        {
            // 1. Locate the token registry block
            var shareLink = await _context.ShareLinks
                .FirstOrDefaultAsync(sl => sl.Token == token && sl.Status == "Active");

            if (shareLink == null)
            {
                return NotFound(new { message = "This shared link is invalid or has been manually revoked." });
            }

            // 2. Enforce absolute expiration timestamps
            if (shareLink.Expiry_Date.HasValue && shareLink.Expiry_Date.Value < DateTime.UtcNow)
            {
                shareLink.Status = "Expired";
                await _context.SaveChangesAsync(default);
                return BadRequest(new { message = "This shared link has expired." });
            }

            // 3. Enforce optional access password checks
            if (!string.IsNullOrEmpty(shareLink.Password) && shareLink.Password != password)
            {
                return Unauthorized(new { message = "Secure link authentication failure: Invalid password provided." });
            }

            // 4. Extract the physical file record pathway
            var file = await _context.Files.FirstOrDefaultAsync(f => f.Id == shareLink.File_Id && f.Status == "Active");
            if (file == null)
            {
                return NotFound(new { message = "The source file asset has been removed from enterprise servers." });
            }

            if (!System.IO.File.Exists(file.Path))
            {
                return NotFound(new { message = "Physical storage file stream missing." });
            }

            // 5. Stream the file back down the network connection pipeline
            var memoryStream = new MemoryStream(await System.IO.File.ReadAllBytesAsync(file.Path));
            return File(memoryStream, file.Mime_Type, file.File_Name);
        }
    }
}
