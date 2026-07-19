using Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.BackgroundJobs
{
    public class FileCleanupWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;
        private readonly ILogger<FileCleanupWorker> _logger;

        public FileCleanupWorker(IServiceScopeFactory scopeFactory, IWebHostEnvironment env, IConfiguration config, ILogger<FileCleanupWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _env = env;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = int.Parse(_config["Cleanup:IntervalMinutes"] ?? "60");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                    var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();

                    var cutoff = DateTime.UtcNow.AddDays(-30);

                    // FIX: Previously only DeleteFiles tracker rows were removed, leaving orphaned
                    // FileEntity records (Status="Deleted") in the DB and physical files on disk.
                    // Now we join with Files to also hard-delete the DB record and the physical file.
                    var expiredItems = await db.DeleteFiles
                        .Where(d => d.Created_Date < cutoff)
                        .Join(db.Files, d => d.File_Id, f => f.Id, (d, f) => new { Trash = d, File = f })
                        .ToListAsync(stoppingToken);

                    foreach (var item in expiredItems)
                    {
                        // 1. Delete physical file from storage
                        try
                        {
                            if (!string.IsNullOrEmpty(item.File.Path))
                            {
                                await storage.DeleteFileAsync(item.File.Path);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not delete physical file for FileId={FileId} at path={Path}",
                                item.File.Id, item.File.Path);
                        }

                        // 2. Remove the trash tracker entry
                        db.DeleteFiles.Remove(item.Trash);

                        // 3. Hard-delete the FileEntity record
                        db.Files.Remove(item.File);
                    }

                    if (expiredItems.Count > 0)
                    {
                        await db.SaveChangesAsync(stoppingToken);
                        _logger.LogInformation("FileCleanupWorker: permanently purged {Count} expired file(s).", expiredItems.Count);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Exception running background cleanup job.");
                }
                await Task.Delay(TimeSpan.FromMinutes(interval), stoppingToken);
            }
        }
    }
}