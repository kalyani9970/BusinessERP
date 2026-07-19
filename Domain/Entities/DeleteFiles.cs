using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class DeleteFiles:BaseEntity
    {
        public int File_Id { get; set; }
        public FileEntity? File { get; set; } = null!;
    }
}
