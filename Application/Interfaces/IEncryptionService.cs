using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IEncryptionService
    {
        byte[] EncryptBytes(byte[] clearBytes);
        byte[] DecryptBytes(byte[] cipherBytes);
    }
}
