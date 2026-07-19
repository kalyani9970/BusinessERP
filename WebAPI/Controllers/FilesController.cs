using Application.Features.Files.Commands.CopyFile;
using Application.Features.Files.Commands.DeleteFile;
using Application.Features.Files.Commands.GenerateShareLink;
using Application.Features.Files.Commands.MoveFile;
using Application.Features.Files.Commands.RenameFile;
using Application.Features.Files.Commands.RestoreFromTrash;
using Application.Features.Files.Commands.RestoreVersion;
using Application.Features.Files.Commands.ShareFile;
using Application.Features.Files.Commands.UploadChunk;
using Application.Features.Files.Commands.UploadFile;
using Application.Features.Files.Queries.DownloadFile;
using Application.Features.Files.Queries.GetFilePreview;
using Application.Features.Files.Queries.SearchFiles;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using WebAPI.Common;
using WebAPI.Filters;

namespace WebAPI.Controllers
{
    // --- Generalized Request Payloads (Stripped of client-provided Company_Ids for security) ---

    public class UploadFileRequest
    {
        public IFormFile File { get; set; } = null!;
        public int? Folder_Id { get; set; }
    }

    public class UploadMultipleFilesRequest
    {
        public List<IFormFile> Files { get; set; } = null!;
        public int? Folder_Id { get; set; }
    }

    public class ChunkUploadRequest
    {
        public IFormFile Chunk { get; set; } = null!;
        public int ChunkNumber { get; set; }
        public int TotalChunks { get; set; }
        public string UploadGuid { get; set; } = null!;
        public string FileName { get; set; } = null!;
        public long TotalFileSize { get; set; }
        public int? Folder_Id { get; set; }
    }

    public class MoveFileRequest
    {
        public int File_Id { get; set; }
        public int? New_Folder_Id { get; set; }
    }

    public class CopyFileRequest
    {
        public int File_Id { get; set; }
        public int? Target_Folder_Id { get; set; }
    }

    public class RenameFileRequest
    {
        public string New_File_Name { get; set; } = null!;
    }

    public class ShareFileRequest
    {
        public int User_Id { get; set; }
        public bool Can_View { get; set; } = true;
        public bool Can_Download { get; set; } = true;
        public bool Can_Edit { get; set; } = false;
        public bool Can_Delete { get; set; } = false;
    }

    public class GenerateShareLinkRequest
    {
        public int? Expires_In_Hours { get; set; }
        public string? Password { get; set; }
    }

    public class RestoreVersionRequest
    {
        public int Version_No { get; set; }
    }

    // --- Controller Implementation ---

    [Route("api/[controller]")]
    [ApiController]
    public class FilesController : ControllerBase
    {
        private readonly ISender _mediator;

        public FilesController(ISender mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Central helper method to safely extract identity context from the encrypted JWT claims.
        /// Falls back to safely check incoming query data if migration tokens aren't fully baked yet.
        /// </summary>
        private (string UserId, int CompanyId) GetUserContext()
        {
            // Try to read claims from JWT
            var userClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? User.Identity?.Name;

            var companyClaim = User.FindFirst("CompanyId")?.Value;

            // JWT is present
            if (!string.IsNullOrEmpty(companyClaim) &&
                int.TryParse(companyClaim, out int companyId))
            {
                return (userClaim ?? "UnknownUser", companyId);
            }

            // DEVELOPMENT FALLBACK
            if (HttpContext.RequestServices
                .GetRequiredService<IWebHostEnvironment>()
                .IsDevelopment())
            {
                return ("1", 1);   // Use values that exist in your database
            }

            // Production requires JWT
            if (HttpContext.RequestServices
        .GetRequiredService<IWebHostEnvironment>()
        .IsDevelopment())
            {
                // Temporary values for local development
                return ("1", 1);
            }

            throw new BadHttpRequestException(
                "Session initialization context missing valid tenant identity metadata.",
                StatusCodes.Status401Unauthorized
            );
        }

        /// <summary>
        /// Uploads a single file and records its metadata securely under the user's tenant.
        /// </summary>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadFile([FromForm] UploadFileRequest request)
        {
            var (userId, companyId) = GetUserContext();

            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "No file was uploaded or the file is empty." },
                    "Upload failed."
                ));
            }

            using var stream = request.File.OpenReadStream();

            var command = new UploadFileCommand(
                File_Stream: stream,
                File_Name: request.File.FileName,
                Content_Type: request.File.ContentType,
                Size: request.File.Length,
                Company_Id: companyId,
                Folder_Id: request.Folder_Id == 0 ? null : request.Folder_Id,
                Created_By: userId
            );

            int fileId = await _mediator.Send(command);

            return Ok(API_Response<int>.Success(fileId, "File uploaded and cataloged successfully."));
        }

        /// <summary>
        /// Uploads multiple files simultaneously and records their metadata under the user's tenant.
        /// </summary>
        [HttpPost("upload/multiple")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadMultipleFiles([FromForm] UploadMultipleFilesRequest request)
        {
            var (userId, companyId) = GetUserContext();

            if (request.Files == null || !request.Files.Any())
            {
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "No files were uploaded." },
                    "Bulk upload failed."
                ));
            }

            var fileDescriptors = new List<FileUploadDescriptor>();

            try
            {
                foreach (var file in request.Files)
                {
                    if (file.Length > 0)
                    {
                        fileDescriptors.Add(new FileUploadDescriptor(
                            File_Stream: file.OpenReadStream(),
                            File_Name: file.FileName,
                            Content_Type: file.ContentType,
                            Size: file.Length
                        ));
                    }
                }

                var command = new UploadMultipleFilesCommand(
                    Files: fileDescriptors,
                    Company_Id: companyId,
                    Folder_Id: request.Folder_Id == 0 ? null : request.Folder_Id,
                    Created_By: userId
                );

                List<int> fileIds = await _mediator.Send(command);

                return Ok(API_Response<List<int>>.Success(fileIds, "All files uploaded and cataloged successfully."));
            }
            finally
            {
                foreach (var descriptor in fileDescriptors)
                {
                    await descriptor.File_Stream.DisposeAsync();
                }
            }
        }

        /// <summary>
        /// Searches and filters company files dynamically, bounded automatically to the caller's organization.
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> SearchFiles(
            [FromQuery] int? companyId,
            [FromQuery] string? searchTerm,
            [FromQuery] string? extension,
            [FromQuery] string? createdBy,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int? folderId)
        {
            // 1. Safely extract corporate context via secure user token claims
            var (userId, tokenCompanyId) = GetUserContext();

            // 2. Use the secure token's company ID instead of trusting the client input
            var query = new SearchFilesQuery(
                Company_Id: tokenCompanyId,
                SearchTerm: searchTerm,
                Extension: extension,
                Created_By: createdBy,
                FromDate: fromDate,
                ToDate: toDate,
                Folder_Id: folderId
            );

            var results = await _mediator.Send(query);

            return Ok(API_Response<List<FileSearchResultDto>>.Success(results, "Files retrieved successfully."));
        }

        /// <summary>
        /// Soft-deletes a file record securely with multi-tenant context evaluations.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFile([FromRoute] int id)
        {
            var (userId, companyId) = GetUserContext();

            var command = new DeleteFileCommand(
                File_Id: id,
                Company_Id: companyId,
                Performed_By: userId
            );

            bool isSuccess = await _mediator.Send(command);

            if (!isSuccess)
            {
                return BadRequest(API_Response<object>.Failure(
                    new List<string> { "Target record could not be removed. You do not own this asset or lack deletion permissions." },
                    "Deletion failed."
                ));
            }

            return Ok(API_Response<bool>.Success(true, "File successfully moved to trash."));
        }

        /// <summary>
        /// Downloads a physical file securely with context claim validations.
        /// </summary>
        [HttpGet("download/{id}")]
        public async Task<IActionResult> DownloadFile([FromRoute] int id)
        {
            var (_, companyId) = GetUserContext();

            try
            {
                var query = new DownloadFileQuery(Id: id, Company_Id: companyId);
                var response = await _mediator.Send(query);

                return File(response.FileStream, response.MimeType, response.FileName);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(new List<string> { ex.Message }, "Download aborted."));
            }
        }

        /// <summary>
        /// Handles large multi-gigabyte uploads via sequential binary chunk slices.
        /// </summary>
        [HttpPost("chunk-upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadChunk([FromForm] ChunkUploadRequest request)
        {
            var (userId, companyId) = GetUserContext();

            if (request.Chunk == null || request.Chunk.Length == 0)
            {
                return BadRequest(API_Response<object>.Failure(new List<string> { "Payload slice empty." }, "Chunk rejection."));
            }

            using var chunkStream = request.Chunk.OpenReadStream();

            var command = new UploadChunkCommand(
                ChunkStream: chunkStream,
                ChunkNumber: request.ChunkNumber,
                TotalChunks: request.TotalChunks,
                UploadGuid: request.UploadGuid,
                FileName: request.FileName,
                ContentType: request.Chunk.ContentType,
                TotalFileSize: request.TotalFileSize,
                Company_Id: companyId,
                Folder_Id: request.Folder_Id,
                Created_By: userId
            );

            int? finalFileId = await _mediator.Send(command);

            if (finalFileId.HasValue)
            {
                return Ok(API_Response<int>.Success(finalFileId.Value, "All chunks merged and file cataloged successfully."));
            }

            return Ok(API_Response<object>.Success(null!, $"Chunk {request.ChunkNumber}/{request.TotalChunks} received successfully."));
        }

        /// <summary>
        /// Relocates an asset file to a completely separate target directory tree node.
        /// </summary>
        [HttpPost("move")]
        public async Task<IActionResult> MoveFile([FromBody] MoveFileRequest request)
        {
            var (userId, companyId) = GetUserContext();

            var command = new MoveFileCommand(request.File_Id, request.New_Folder_Id, companyId, userId);
            await _mediator.Send(command);

            return Ok(API_Response<bool>.Success(true, "File moved successfully."));
        }

        /// <summary>
        /// Creates a structural duplicate entry linking back to a single shared file storage block.
        /// </summary>
        [HttpPost("copy")]
        public async Task<IActionResult> CopyFile([FromBody] CopyFileRequest request)
        {
            var (userId, companyId) = GetUserContext();

            var command = new CopyFileCommand(request.File_Id, request.Target_Folder_Id, companyId, userId);
            int newFileId = await _mediator.Send(command);

            return Ok(API_Response<int>.Success(newFileId, "File cloned successfully."));
        }

        /// <summary>
        /// Renames the visual presentation label string of a mapped file asset.
        /// </summary>
        [HttpPut("{id}/rename")]
        public async Task<IActionResult> RenameFile(int id, [FromBody] RenameFileRequest request)
        {
            var (userId, companyId) = GetUserContext();

            var command = new RenameFileCommand(id, request.New_File_Name, companyId, userId);
            await _mediator.Send(command);

            return Ok(API_Response<bool>.Success(true, "File entity renamed successfully."));
        }

        /// <summary>
        /// Grants explicit granular file permissions to an internal corporate user system entity.
        /// </summary>
        [HttpPost("{id}/share")]
        public async Task<IActionResult> ShareFile(int id, [FromBody] ShareFileRequest request)
        {
            var (_, companyId) = GetUserContext();

            try
            {
                var command = new ShareFileCommand(
                    File_Id: id,
                    User_Id: request.User_Id,
                    Can_View: request.Can_View,
                    Can_Download: request.Can_Download,
                    Can_Edit: request.Can_Edit,
                    Can_Delete: request.Can_Delete,
                    Company_Id: companyId
                );

                await _mediator.Send(command);
                return Ok(API_Response<bool>.Success(true, "Internal file access metrics configured successfully."));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(new List<string> { ex.Message }, "Sharing layout failed."));
            }
        }

        /// <summary>
        /// Spins up a high-entropy cryptographically secure token link to safely share files externally.
        /// </summary>
        [HttpPost("{id}/share-link")]
        public async Task<IActionResult> GeneratePublicShareLink(int id, [FromBody] GenerateShareLinkRequest request)
        {
            var (_, companyId) = GetUserContext();

            try
            {
                var command = new GenerateShareLinkCommand(
                    File_Id: id,
                    Company_Id: companyId,
                    Expires_In_Hours: request.Expires_In_Hours,
                    Password: request.Password
                );

                string token = await _mediator.Send(command);
                string publicAccessLink = $"{Request.Scheme}://{Request.Host}/api/publicfiles/shared/{token}";

                return Ok(API_Response<string>.Success(publicAccessLink, "Secure temporary public sharing link compiled."));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(new List<string> { ex.Message }, "Link generation aborted."));
            }
        }

        /// <summary>
        /// Restores a file's state to a previous historical tracking delta snapshot backup point.
        /// </summary>
        [HttpPost("{id}/version/restore")]
        public async Task<IActionResult> RestoreFileVersion(int id, [FromBody] RestoreVersionRequest request)
        {
            var (userId, companyId) = GetUserContext();

            try
            {
                var command = new RestoreVersionCommand(id, request.Version_No, companyId, userId);
                await _mediator.Send(command);

                return Ok(API_Response<bool>.Success(true, $"File state successfully rolled back to Version {request.Version_No}."));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(new List<string> { ex.Message }, "Version rollback aborted."));
            }
        }

        /// <summary>
        /// Restores a soft-deleted file record asset back out of the recycle trash bin module collections.
        /// </summary>
        [Obsolete("Use TrashController POST /api/trash/{id}/restore instead.")]
        [HttpPost("{id}/trash/restore")]
        public async Task<IActionResult> RestoreFileFromTrash(int id)
        {
            var (userId, companyId) = GetUserContext();

            try
            {
                var command = new RestoreFromTrashCommand(File_Id: id, Company_Id: companyId, Restored_By: userId);
                await _mediator.Send(command);

                return Ok(API_Response<bool>.Success(true, "File entity successfully resurrected back to corporate file systems."));
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                return BadRequest(API_Response<object>.Failure(new List<string> { ex.Message }, "Restoration handling aborted."));
            }
        }

        /// <summary>
        /// Fetches an asset's byte stream matrix and yields inline browser sandbox presentation engines.
        /// </summary>
        [HttpGet("{id}/preview")]
        public async Task<IActionResult> GetFilePreview(int id)
        {
            var (_, companyId) = GetUserContext();

            try
            {
                var query = new GetFilePreviewQuery(File_Id: id, Company_Id: companyId);
                var result = await _mediator.Send(query);

                Response.Headers.Append("Content-Disposition", $"inline; filename=\"{result.FileName}\"");
                return File(result.FileStream, result.MimeType);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(new List<string> { ex.Message }, "Preview generation failed."));
            }
            catch (FileNotFoundException ex)
            {
                return StatusCode(500, API_Response<object>.Failure(new List<string> { ex.Message }, "Physical cloud asset missing."));
            }
        }
    }
}