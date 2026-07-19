using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class AmazonS3StorageService:IStorageService
    {
        private readonly IApplicationDbContext _context;

        public AmazonS3StorageService(IApplicationDbContext context)
        {
            _context = context;
        }
        private async Task<AmazonS3Client> GetS3ClientAsync(int companyId)
        {
            var config = await _context.StorageConfigs
                .FirstOrDefaultAsync(c => c.Company_Id == companyId && c.Provider == "AWS" && c.Status == "Active");
            if (config == null)
            {
                throw new InvalidOperationException($"AWS Cloud Storage configuration profile missing for Company ID {companyId}.");
            }

            var region = Amazon.RegionEndpoint.GetBySystemName(config.Region ?? "us-east-1");
            return new AmazonS3Client(config.Access_Key, config.Bucket_Name, region);
        }
        // MATCHES INTERFACE: UploadFileAsync(Stream, string, string) -> returns Task<string>
        public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string companyId)
        {
            int.TryParse(companyId, out int tenantId);
            var config = await _context.StorageConfigs
                .FirstOrDefaultAsync(c => c.Company_Id == tenantId && c.Provider == "AWS" && c.Status == "Active");
            if (config == null || string.IsNullOrEmpty(config.Bucket_Name))
            {
                throw new InvalidOperationException("Target S3 Bucket descriptor setup configuration missing.");
            }
            using var client = await GetS3ClientAsync(tenantId);
            string s3ObjectKey = $"tenants/{tenantId}/files/{Guid.NewGuid():N}_{fileName}";
            var uploadRequest = new TransferUtilityUploadRequest
            {
                InputStream = fileStream,
                Key = s3ObjectKey,
                BucketName = config.Bucket_Name,
                CannedACL = S3CannedACL.Private
            };
            using var fileTransferUtility = new TransferUtility(client);
            await fileTransferUtility.UploadAsync(uploadRequest);

            return s3ObjectKey;
        }

        // MATCHES INTERFACE: DownloadFileAsync(string, string) -> returns Task<Stream>
        public async Task<Stream> DownloadFileAsync(string storagePath, string companyId)
        {
            int.TryParse(companyId, out int tenantId);
            var config = await _context.StorageConfigs
                .FirstOrDefaultAsync(c => c.Company_Id == tenantId && c.Provider == "AWS" && c.Status == "Active");
            if (config == null || string.IsNullOrEmpty(config.Bucket_Name))
            {
                throw new InvalidOperationException("Target S3 Bucket descriptor context unconfigured.");
            }
            var client = await GetS3ClientAsync(tenantId);
            var request = new GetObjectRequest
            {
                BucketName = config.Bucket_Name,
                Key = storagePath
            };
            GetObjectResponse response = await client.GetObjectAsync(request);
            return response.ResponseStream;
        }
        // FIXED SIGNATURE: DeleteFileAsync(string) -> returns plain Task
        public async Task DeleteFileAsync(string storagePath)
        {
            // Extract the companyId out of the structured storage key path ("tenants/{companyId}/files/...")
            int tenantId = 0;
            var pathParts = storagePath.Split('/');
            if (pathParts.Length > 1 && pathParts[0] == "tenants")
            {
                int.TryParse(pathParts[1], out tenantId);
            }
            var config = await _context.StorageConfigs
                .FirstOrDefaultAsync(c => c.Company_Id == tenantId && c.Provider == "AWS" && c.Status == "Active");

            if (config == null || string.IsNullOrEmpty(config.Bucket_Name))
            {
                return; // Void return for Task type matching
            }
            try
            {
                using var client = await GetS3ClientAsync(tenantId);
                var deleteObjectRequest = new DeleteObjectRequest
                {
                    BucketName = config.Bucket_Name,
                    Key = storagePath
                };

                await client.DeleteObjectAsync(deleteObjectRequest);
            }
            catch
            {
                // Swallowing safely to maintain the original fault-tolerant execution strategy
            }
        }
    }
}
