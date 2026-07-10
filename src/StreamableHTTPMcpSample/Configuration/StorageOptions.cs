using System;
using System.Collections.Generic;
using System.Text;

namespace StreamableHTTPMcpSample.Configuration
{
    public sealed class StorageOptions
    {
        public const string SectionName = "Storage";

        public required string ConnectionString { get; set; }   
    }
}
