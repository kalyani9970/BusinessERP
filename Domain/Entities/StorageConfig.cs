using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class StorageConfig:BaseEntity
    {
        public string Provider { get; set; } = "Local"; // Local, AWS, Azure
        public string? Access_Key { get; set; } = string.Empty;
        public string? Bucket_Name { get; set; } = string.Empty;
        public string? Region { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
    }
}
