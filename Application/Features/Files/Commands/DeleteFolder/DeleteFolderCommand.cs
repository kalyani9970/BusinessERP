using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.DeleteFolder
{
    public record DeleteFolderCommand(int Id, int Company_Id, string Deleted_By) : IRequest<bool>;
}
