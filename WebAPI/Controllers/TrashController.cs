using Application.Common;
using Application.Features.Files.Commands.PermanentlyDeleteFiles;
using Application.Features.Files.Commands.RestoreFiles;
using Application.Features.Files.Queries.GetTrashedFileDetails;
using Application.Features.Files.Queries.GetTrashedFiles;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebAPI.Common;

namespace WebAPI.Controllers
{
    public class RestoreMultipleFilesRequest
    {
        public List<int> File_Ids { get; set; } = new();
    }

    public class PermanentDeleteMultipleRequest
    {
        public List<int> File_Ids { get; set; } = new();
    }

    [Route("api/[controller]")]
    [ApiController]
    public class TrashController : ControllerBase
    {
        private readonly ISender _mediator;

        public TrashController(ISender mediator)
        {
            _mediator = mediator;
        }

        // -----------------------------------------------------------------------
        // Identity helper — identical to FilesController.GetUserContext()
        // -----------------------------------------------------------------------

        private (string UserId, int CompanyId) GetUserContext()
        {
            var userClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? User.Identity?.Name;

            var companyClaim = User.FindFirst("CompanyId")?.Value;

            if (!string.IsNullOrEmpty(companyClaim) &&
                int.TryParse(companyClaim, out int companyId))
            {
                return (userClaim ?? "UnknownUser", companyId);
            }

            if (HttpContext.RequestServices
                    .GetRequiredService<IWebHostEnvironment>()
                    .IsDevelopment())
            {
                return ("1", 1);
            }

            throw new BadHttpRequestException(
                "Session initialization context missing valid tenant identity metadata.",
                StatusCodes.Status401Unauthorized);
        }

        [HttpGet]
        [ProducesResponseType(typeof(API_Response<PagedResult<TrashedFileDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetTrashedFiles(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? extension = null,
            [FromQuery] string? deletedBy = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null,
            [FromQuery] int? folderId = null)
        {
            if (pageNumber < 1)
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "Page number must be greater than 0." },
                    "Invalid pagination parameters."));

            if (pageSize < 1 || pageSize > 100)
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "Page size must be between 1 and 100." },
                    "Invalid pagination parameters."));

            if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "From date cannot be later than To date." },
                    "Invalid date range."));

            var (_, companyId) = GetUserContext();

            var query = new GetTrashedFilesQuery(
                Company_Id: companyId,
                PageNumber: pageNumber,
                PageSize: pageSize,
                SearchTerm: searchTerm,
                Extension: extension,
                Deleted_By: deletedBy,
                FromDate: fromDate,
                ToDate: toDate,
                Folder_Id: folderId
            );

            var result = await _mediator.Send(query);

            return Ok(API_Response<PagedResult<TrashedFileDto>>.Success(
                result,
                $"Trash contents retrieved successfully. {result.TotalCount} file(s) found."));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(API_Response<TrashedFileDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTrashedFileDetails([FromRoute] int id)
        {
            if (id <= 0)
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "File ID must be a positive integer." },
                    "Invalid request."));

            var (_, companyId) = GetUserContext();

            try
            {
                var result = await _mediator.Send(
                    new GetTrashedFileDetailsQuery(File_Id: id, Company_Id: companyId));

                return Ok(API_Response<TrashedFileDetailDto>.Success(
                    result,
                    "Trashed file details retrieved successfully."));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(
                    new List<string> { ex.Message },
                    "Trashed file not found."));
            }
        }

        [HttpPost("{id:int}/restore")]
        [ProducesResponseType(typeof(API_Response<RestoreFileResult>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RestoreFile([FromRoute] int id)
        {
            if (id <= 0)
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "File ID must be a positive integer." },
                    "Invalid request."));

            var (userId, companyId) = GetUserContext();

            var results = await _mediator.Send(new RestoreFilesCommand(
                File_Ids: new List<int> { id },
                Company_Id: companyId,
                Restored_By: userId));

            var fileResult = results.First();

            if (!fileResult.Success)
                return NotFound(API_Response<object>.Failure(
                    new List<string> { fileResult.Error ?? "Restore operation failed." },
                    "File restoration failed."));

            return Ok(API_Response<RestoreFileResult>.Success(
                fileResult,
                "File successfully restored from trash."));
        }

        [HttpPost("restore/bulk")]
        [ProducesResponseType(typeof(API_Response<List<RestoreFileResult>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RestoreMultipleFiles([FromBody] RestoreMultipleFilesRequest request)
        {
            if (request.File_Ids == null || !request.File_Ids.Any())
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "At least one File_Id must be provided." },
                    "Invalid request."));

            if (request.File_Ids.Any(id => id <= 0))
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "All File IDs must be positive integers." },
                    "Invalid request."));

            request.File_Ids = request.File_Ids.Distinct().ToList();

            var (userId, companyId) = GetUserContext();

            var results = await _mediator.Send(new RestoreFilesCommand(
                File_Ids: request.File_Ids,
                Company_Id: companyId,
                Restored_By: userId));

            int successCount = results.Count(r => r.Success);
            int failCount = results.Count(r => !r.Success);

            string message = (successCount, failCount) switch
            {
                (_, 0) => $"All {successCount} file(s) restored successfully.",
                (0, _) => $"Restore failed for all {failCount} file(s).",
                _ => $"{successCount} file(s) restored. {failCount} file(s) could not be restored."
            };

            return Ok(API_Response<List<RestoreFileResult>>.Success(results, message));
        }

        [HttpDelete("{id:int}/permanent")]
        [ProducesResponseType(typeof(API_Response<PermanentDeleteResult>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PermanentlyDeleteFile([FromRoute] int id)
        {
            if (id <= 0)
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "File ID must be a positive integer." },
                    "Invalid request."));

            var (userId, companyId) = GetUserContext();

            var results = await _mediator.Send(new PermanentlyDeleteFilesCommand(
                File_Ids: new List<int> { id },
                Company_Id: companyId,
                Performed_By: userId));

            var fileResult = results.First();

            if (!fileResult.Success)
                return NotFound(API_Response<object>.Failure(
                    new List<string> { fileResult.Error ?? "Permanent delete failed." },
                    "Permanent deletion failed."));

            return Ok(API_Response<PermanentDeleteResult>.Success(
                fileResult,
                "File permanently deleted. This action cannot be undone."));
        }

        [HttpDelete("permanent/bulk")]
        [ProducesResponseType(typeof(API_Response<List<PermanentDeleteResult>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(API_Response<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> PermanentlyDeleteMultipleFiles(
            [FromBody] PermanentDeleteMultipleRequest request)
        {
            if (request.File_Ids == null || !request.File_Ids.Any())
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "At least one File_Id must be provided." },
                    "Invalid request."));

            if (request.File_Ids.Any(id => id <= 0))
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "All File IDs must be positive integers." },
                    "Invalid request."));

            request.File_Ids = request.File_Ids.Distinct().ToList();

            var (userId, companyId) = GetUserContext();

            var results = await _mediator.Send(new PermanentlyDeleteFilesCommand(
                File_Ids: request.File_Ids,
                Company_Id: companyId,
                Performed_By: userId));

            int successCount = results.Count(r => r.Success);
            int failCount = results.Count(r => !r.Success);

            string message = (successCount, failCount) switch
            {
                (_, 0) => $"All {successCount} file(s) permanently deleted.",
                (0, _) => $"Permanent deletion failed for all {failCount} file(s).",
                _ => $"{successCount} file(s) permanently deleted. {failCount} could not be deleted."
            };

            return Ok(API_Response<List<PermanentDeleteResult>>.Success(results, message));
        }
    }
}
