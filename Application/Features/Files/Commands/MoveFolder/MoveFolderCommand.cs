using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.MoveFolder
{
    public record MoveFolderCommand(
        int Folder_Id,
        int? New_Parent_Folder_Id, // Null means moving it to the root level
        int Company_Id,
        string Updated_By
    ) : IRequest<bool>;
}
