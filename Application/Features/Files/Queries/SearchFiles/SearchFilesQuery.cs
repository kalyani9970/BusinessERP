using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.SearchFiles
{
    // The lightweight data structure returned back to your frontend grid/list
    public record FileSearchResultDto(
        int Id,
        string File_Name,
        long File_Size,
        string Extension,
        string Mime_Type,
        int? Folder_Id,
        string Created_By,
        DateTime Created_Date
    );

    // The query contract matching your sheet requirements: name, type, date, user
    public record SearchFilesQuery(
        int Company_Id,
        string? SearchTerm = null,   // Search by name
        string? Extension = null,    // Filter by type (e.g., ".pdf")
        string? Created_By = null,   // Filter by user
        DateTime? FromDate = null,   // Filter by date range start
        DateTime? ToDate = null,     // Filter by date range end
        int? Folder_Id = null        // Optional: Filter inside a specific folder
    ) : IRequest<List<FileSearchResultDto>>;
}
