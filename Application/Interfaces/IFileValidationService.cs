using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IFileValidationService
    {
        (bool IsValid, string ErrorMessage) ValidateFile(Stream fileStream, string fileName, long fileSize);
    }
}
