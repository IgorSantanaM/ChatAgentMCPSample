using Azure.Data.Tables;
using Microsoft.Extensions.Options;
using StreamableHTTPMcpSample.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace StreamableHTTPMcpSample.Storage
{
    public sealed class StorageClient
    {
        private readonly StorageOptions _storageOptions;
        private readonly TableClient _tableClient;

        public StorageClient(IOptions<StorageOptions> storageOptions)
        {
            _storageOptions = storageOptions.Value;
            _tableClient = CreateTableClient();
        }


        public async Task AddTodoAsync(string text)
        {
            var todo = new TodoEntity
            {
               PartitionKey = "default",    
               RowKey = Guid.NewGuid().ToString(),
               Text = text,
               CratedUtc = DateTimeOffset.UtcNow
            };

            await _tableClient.AddEntityAsync(todo);
        }

        public async Task<IList<TodoEntity>> ListTodosAsync()
        {
            var result = new List<TodoEntity>();

            await foreach(var todo in _tableClient.QueryAsync<TodoEntity>(t => t.PartitionKey == "default"))
            {
                result.Add(todo);
            }

            return result
                .OrderBy(t => t.CratedUtc)
                .ToList();

        }
        
        public async Task DeleteTodoAsync(string rowKey)
        {
            await _tableClient.DeleteEntityAsync("default", rowKey);
        }

        private TableClient CreateTableClient()
        {
            var connectionString = _storageOptions.ConnectionString;
            var tableName = "TodoItems";

            var client = new TableClient(connectionString, tableName);
            client.CreateIfNotExists();

            return client;
        }
    }
}
