using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Folder> Folders => Set<Folder>();
        public DbSet<FileEntity> Files => Set<FileEntity>();
        public DbSet<FileLog> FileLogs { get; set; }
        public DbSet<StorageConfig> StorageConfigs => Set<StorageConfig>();
        public DbSet<FilePermission> FilePermissions { get; set; }
        public DbSet<ShareLink> ShareLinks { get; set; }
        public DbSet<FileVersion> FileVersions { get; set; }
        public DbSet<DeleteFiles> DeleteFiles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Folder>().ToTable("folders");
            modelBuilder.Entity<FileEntity>().ToTable("files");
            modelBuilder.Entity<FileLog>().ToTable("file_logs");
            modelBuilder.Entity<StorageConfig>().ToTable("storage_config");
            modelBuilder.Entity<FilePermission>().ToTable("file_permissions");
            modelBuilder.Entity<ShareLink>().ToTable("share_links");
            modelBuilder.Entity<FileVersion>().ToTable("file_versions");
            modelBuilder.Entity<DeleteFiles>().ToTable("delete_files");
        }
    }
}