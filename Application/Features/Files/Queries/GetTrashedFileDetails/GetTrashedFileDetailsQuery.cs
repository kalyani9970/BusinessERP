using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetTrashedFileDetails
{
    public record TrashedFileDetailDto(
        int Id,
        int? Folder_Id,
        string? Folder_Name,
        string File_Name,
        string Original_Name,
        string Extension,
        string Mime_Type,
        long File_Size,
        string Storage_Type,
        string Path,             // Storage path — useful if admin needs to verify physical file
        string Deleted_By,
        DateTime? Deleted_Date,
        string Created_By,
        DateTime Created_Date,
        int Company_Id,
        // Trash-tracker metadata
        int Trash_Record_Id,
        DateTime Trash_Created_Date
    );

    public record GetTrashedFileDetailsQuery(
        int File_Id,
        int Company_Id
    ) : IRequest<TrashedFileDetailDto>;
}
