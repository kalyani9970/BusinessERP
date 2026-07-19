using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.UpdateFolder
{
    public record UpdateFolderCommand(
        int Id,
        string New_Folder_Name,
        int Company_Id,
        string Updated_By
    ) : IRequest<bool>;
}
