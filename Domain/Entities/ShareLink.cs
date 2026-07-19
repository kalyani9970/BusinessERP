using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class ShareLink
    {
        public int Id { get; set; }
        public int File_Id { get; set; }
        public string Token { get; set; } = null!;
        public DateTime? Expiry_Date { get; set; }
        public string? Password { get; set; } // Optional secure link verification
        public string Status { get; set; } = "Active"; // Active, Expired, Revoked
    }
}
