using Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetTrashedFiles
{
    public record TrashedFileDto(
        int Id,
        int? Folder_Id,
        string? Folder_Name,
        string File_Name,
        string Original_Name,
        string Extension,
        string Mime_Type,
        long File_Size,
        string Storage_Type,
        string Deleted_By,       // FileEntity.Updated_By at deletion time
        DateTime? Deleted_Date,    // FileEntity.Updated_Date at deletion time
        string Created_By,
        DateTime Created_Date
    );

    public record GetTrashedFilesQuery(
        int Company_Id,
        int PageNumber = 1,
        int PageSize = 20,
        string? SearchTerm = null,   // Partial match on File_Name / Original_Name
        string? Extension = null,   // e.g. ".pdf" or "pdf" — normalised in handler
        string? Deleted_By = null,   // Filter by deleting user
        DateTime? FromDate = null,   // Deletion-date lower bound (inclusive)
        DateTime? ToDate = null,   // Deletion-date upper bound (inclusive, end-of-day)
        int? Folder_Id = null    // Filter by originating folder
    ) : IRequest<PagedResult<TrashedFileDto>>;
}
