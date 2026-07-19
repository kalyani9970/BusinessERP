using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RestoreFiles
{
    public record RestoreFileResult(
        int File_Id,
        bool Success,
        string? Error       // null on success
    );

    public record RestoreFilesCommand(
        List<int> File_Ids,
        int Company_Id,
        string Restored_By
    ) : IRequest<List<RestoreFileResult>>;
}
