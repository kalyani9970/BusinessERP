using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetFolders
{
    public record FolderDto(int Id, string Folder_Name, int? Parent_Folder_Id);
    // Queries folders for a company. If Parent_Folder_Id is null, it pulls root-level folders.
    public record GetFoldersQuery(int Company_Id, int? Parent_Folder_Id = null) : IRequest<List<FolderDto>>;
}
