using Application.Features.Files.Commands.CreateFolder;
using Application.Features.Files.Commands.UpdateFolder;
using Application.Features.Files.Commands.DeleteFolder;
using Application.Features.Files.Queries.GetFolderTree;
using Application.Features.Files.Commands.MoveFolder;
using Application.Features.Files.Queries.GetFolders;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Common;

namespace WebAPI.Controllers
{
    public class CreateFolderRequest
    {
        public string Folder_Name { get; set; } = null!;
        public int Company_Id { get; set; }
        public int? Parent_Folder_Id { get; set; }
    }
    public class UpdateFolderRequest
    {
        public string New_Folder_Name { get; set; } = null!;
        public int Company_Id { get; set; }
    }
    public class MoveFolderRequest
    {
        public int Folder_Id { get; set; }
        public int? New_Parent_Folder_Id { get; set; }
        public int Company_Id { get; set; }
    }
    [Route("api/[controller]")]
    [ApiController]
    public class FoldersController : ControllerBase
    {
        private readonly ISender _mediator;

        public FoldersController(ISender mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Creates a new directory or subdirectory (Row 12).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateFolder([FromBody] CreateFolderRequest request)
        {
            try
            {
                var command = new CreateFolderCommand(
                    Folder_Name: request.Folder_Name,
                    Company_Id: request.Company_Id,
                    Parent_Folder_Id: request.Parent_Folder_Id,
                    Created_By: "SystemUser"
                );

                int folderId = await _mediator.Send(command);

                return Ok(API_Response<int>.Success(folderId, "Folder created successfully."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(API_Response<object>.Failure(new List<string> { ex.Message }, "Folder creation failed."));
            }
        }
        /// <summary>
        /// Retrieves folders for a company at a specific directory level (Row 13).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetFolders([FromQuery] int companyId, [FromQuery] int? parentFolderId)
        {
            var query = new GetFoldersQuery(Company_Id: companyId, Parent_Folder_Id: parentFolderId);
            var result = await _mediator.Send(query);
            return Ok(API_Response<List<FolderDto>>.Success(result, "Folders retrieved successfully."));
        }
        /// <summary>
        /// Renames an existing folder directory (Row 14).
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateFolder(int id, [FromBody] UpdateFolderRequest request)
        {
            try
            {
                var command = new UpdateFolderCommand(
                    Id: id,
                    New_Folder_Name: request.New_Folder_Name,
                    Company_Id: request.Company_Id,
                    Updated_By: "SystemUser"
                );

                await _mediator.Send(command);
                return Ok(API_Response<bool>.Success(true, "Folder renamed successfully."));
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                return BadRequest(API_Response<object>.Failure(new List<string> { ex.Message }, "Folder update failed."));
            }
        }

        /// <summary>
        /// Soft deletes a folder directory from active views (Row 15).
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFolder(int id, [FromQuery] int companyId)
        {
            try
            {
                var command = new DeleteFolderCommand(Id: id, Company_Id: companyId, Deleted_By: "SystemUser");
                await _mediator.Send(command);
                return Ok(API_Response<bool>.Success(true, "Folder deleted successfully."));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(API_Response<object>.Failure(new List<string> { ex.Message }, "Folder removal failed."));
            }
        }
        /// <summary>
        /// Compiles and builds a complete nested parent-child directory tree layout (Row 16).
        /// </summary>
        [HttpGet("tree")]
        public async Task<IActionResult> GetFolderTree([FromQuery] int companyId)
        {
            var query = new GetFolderTreeQuery(Company_Id: companyId);
            var treeStructure = await _mediator.Send(query);
            return Ok(API_Response<List<FolderNodeDto>>.Success(treeStructure, "Hierarchical directory tree structure compiled successfully."));
        }
        /// <summary>
        /// Changes a directory's location or nest assignment (Row 17).
        /// </summary>
        [HttpPost("move")]
        public async Task<IActionResult> MoveFolder([FromBody] MoveFolderRequest request)
        {
            try
            {
                var command = new MoveFolderCommand(
                    Folder_Id: request.Folder_Id,
                    New_Parent_Folder_Id: request.New_Parent_Folder_Id,
                    Company_Id: request.Company_Id,
                    Updated_By: "SystemUser"
                );

                await _mediator.Send(command);
                return Ok(API_Response<bool>.Success(true, "Folder moved successfully."));
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                return BadRequest(API_Response<object>.Failure(new List<string> { ex.Message }, "Folder migration failed."));
            }
        }
    }
}
