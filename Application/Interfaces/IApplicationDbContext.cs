using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<FileEntity> Files { get; }
        DbSet<Folder> Folders { get; }
        DbSet<StorageConfig> StorageConfigs { get; }
        DbSet<FileLog> FileLogs { get; set; }
        DbSet<FilePermission> FilePermissions { get; set; }
        DbSet<ShareLink> ShareLinks { get; set; }
        DbSet<FileVersion> FileVersions { get; set; }
        DbSet<DeleteFiles> DeleteFiles { get; set; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
