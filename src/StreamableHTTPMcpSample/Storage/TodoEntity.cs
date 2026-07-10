using Azure;
using Azure.Data.Tables;
using System;
using System.Collections.Generic;
using System.Text;

namespace StreamableHTTPMcpSample.Storage
{
    public class TodoEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = "default";
        public string RowKey { get; set; } = default!;
        public string Text { get; set; } = default!;
        public DateTimeOffset CratedUtc { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }
    }
}
