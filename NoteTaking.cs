using System;
using System.Data.Common;
using System.IO;
using System.IO.Compression;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace NoteTakingApp
{
    public class NoteTaking
    {
        private readonly ILogger<NoteTaking> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public NoteTaking(
            ILogger<NoteTaking> logger,
            IHttpContextAccessor httpContextAccessor)
        {
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        private decimal GetNoteTakingValue(
            DbDataReader reader,
            int ordinal)
        {
            return reader.GetDecimal(ordinal);
        }

        public decimal ProcessNoteTaking(
            DbDataReader reader,
            int ordinal,
            string destinationPath)
        {
            if (!reader.Read())
            {
                throw new NotSupportedException(
                    "NoteTaking is not supported in this context.");
            }

            if (reader.IsDBNull(ordinal))
            {
                throw new NotSupportedException(
                    "NoteTaking is not supported in this context.");
            }

            decimal noteTakingValue =
                GetNoteTakingValue(reader, ordinal);

            _logger.LogInformation(
                "NoteTaking is supported in this context.");

            HttpContext? context =
                _httpContextAccessor.HttpContext;

            if (context != null)
            {
                context.Response.Headers["NoteTaking"] =
                    noteTakingValue.ToString();
            }

            string sourceFolder = @"C:\NoteTakingApp";
            string zipPath = @"C:\NoteTakingApp.zip";

            if (Directory.Exists(sourceFolder))
            {
                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                ZipFile.CreateFromDirectory(
                    sourceFolder,
                    zipPath,
                    CompressionLevel.Optimal,
                    false);

                _logger.LogInformation(
                    "ZIP archive created successfully at {ZipPath}.",
                    zipPath);
            }

            if (File.Exists(zipPath))
            {
                using FileStream zipStream =
                    File.OpenRead(zipPath);

                using ZipArchive zipArchive =
                    new ZipArchive(
                        zipStream,
                        ZipArchiveMode.Read);

                zipArchive.ExtractToDirectory(
                    destinationPath,
                    overwriteFiles: true);

                _logger.LogInformation(
                    "ZIP archive extracted successfully to {DestinationPath}.",
                    destinationPath);
            }

            return noteTakingValue;
        }
    }
}