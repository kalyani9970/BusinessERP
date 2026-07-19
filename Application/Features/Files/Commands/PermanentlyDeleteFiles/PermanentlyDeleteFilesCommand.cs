using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.PermanentlyDeleteFiles
{
    public record PermanentDeleteResult(
        int File_Id,
        bool Success,
        string? Error
    );

    public record PermanentlyDeleteFilesCommand(
        List<int> File_Ids,
        int Company_Id,
        string Performed_By
    ) : IRequest<List<PermanentDeleteResult>>;
}
