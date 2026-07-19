using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.UploadChunk
{
    // The contract tracking pieces of the large file assembly puzzle
    public record UploadChunkCommand(
        Stream ChunkStream,
        int ChunkNumber,    // e.g., 1, 2, 3...
        int TotalChunks,    // Total pieces to expect
        string UploadGuid,  // Unique string from UI grouping this specific file upload session
        string FileName,
        string ContentType,
        long TotalFileSize,
        int Company_Id,
        int? Folder_Id,
        string Created_By
    ) : IRequest<int?>; // Returns null while collecting chunks, returns the database File ID when final merge is complete!
}
