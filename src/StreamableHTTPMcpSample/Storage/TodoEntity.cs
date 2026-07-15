using Azure;
using Azure.Data.Tables;
using System;
using System.Collections.Generic;
using System.Text;

namespace StreamableHTTPMcpSample.Storage
{
    public enum TodoStatus
    {
        Pending,
        Completed,
        Canceled
    }

    public class TodoEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = "default";
        public string RowKey { get; set; } = default!;
        public string Text { get; set; } = default!;
        public DateTimeOffset CreatedUtc { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public TodoStatus Status { get; set; }
        public int Priority { get; set; } = 0;
        public DateTimeOffset? DueDate { get; set; }
        public string? Notes { get; set;  }
        public string Id => RowKey;
    }
}
