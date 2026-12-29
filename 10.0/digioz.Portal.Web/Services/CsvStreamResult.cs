using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace digioz.Portal.Web.Services
{
    /// <summary>Writes a CSV download row by row, so large exports are never held in memory.</summary>
    public sealed class CsvStreamResult<T> : IActionResult
    {
        private readonly string _header;
        private readonly IAsyncEnumerable<T> _records;
        private readonly Func<T, string> _formatRow;

        public CsvStreamResult(string fileName, string header, IAsyncEnumerable<T> records, Func<T, string> formatRow)
        {
            FileDownloadName = fileName;
            _header = header;
            _records = records;
            _formatRow = formatRow;
        }

        public string FileDownloadName { get; }

        public async Task ExecuteResultAsync(ActionContext context)
        {
            var response = context.HttpContext.Response;
            var disposition = new ContentDispositionHeaderValue("attachment");
            disposition.SetHttpFileName(FileDownloadName);
            response.ContentType = "text/csv";
            response.Headers.ContentDisposition = disposition.ToString();

            await using var writer = new StreamWriter(response.Body, new UTF8Encoding(false), 65536, leaveOpen: true);
            await writer.WriteLineAsync(_header);
            await foreach (var record in _records.WithCancellation(context.HttpContext.RequestAborted))
            {
                await writer.WriteLineAsync(_formatRow(record));
            }
        }
    }
}
