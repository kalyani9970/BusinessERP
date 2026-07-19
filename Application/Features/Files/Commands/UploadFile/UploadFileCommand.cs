using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.UploadFile
{
    public record UploadFileCommand
    (
        Stream File_Stream,
        string File_Name,
        string Content_Type,
        long Size,
        int Company_Id,     // Changed Guid to int
        int? Folder_Id,     // Changed Guid? to int?
        string Created_By
    ) : IRequest<int>;
    public record FileUploadDescriptor(
        Stream File_Stream,
        string File_Name,
        string Content_Type,
        long Size
    );
    public record UploadMultipleFilesCommand(
        List<FileUploadDescriptor> Files,
        int Company_Id,
        int? Folder_Id,
        string Created_By
    ) : IRequest<List<int>>;
}
