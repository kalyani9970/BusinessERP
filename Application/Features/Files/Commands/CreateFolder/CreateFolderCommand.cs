using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.CreateFolder
{
    public record CreateFolderCommand(
        string Folder_Name,
        int Company_Id,
        int? Parent_Folder_Id, // Null means it's a root folder
        string Created_By
    ) : IRequest<int>;
}
