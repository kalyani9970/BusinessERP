using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RestoreFromTrash
{
    public record RestoreFromTrashCommand(int File_Id, int Company_Id, string Restored_By) : IRequest<bool>;
}
