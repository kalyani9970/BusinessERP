using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Common
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public int Company_Id { get; set; }
        public string Created_By { get; set; } = string.Empty;
        public DateTime Created_Date { get; set; } = DateTime.Now;
        public string? Updated_By { get; set; }
        public DateTime? Updated_Date { get; set; }
        public bool Is_Deleted { get; set; } = false;
    }
}
