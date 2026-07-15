using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Options;
using StreamableHTTPMcpSample.Configuration;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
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

        public async Task<TodoEntity> AddTodoAsync(string text)
        {
            var todoEntity = new TodoEntity
            {
                PartitionKey = "Todo",
                RowKey = Guid.NewGuid().ToString(),
                Text = text,
                CreatedUtc = DateTimeOffset.UtcNow,
                Status = TodoStatus.Pending,
                Priority = 0
            };
            await _tableClient.AddEntityAsync(todoEntity);
            return todoEntity;
        }

        public async Task<TodoEntity?> GetTodoAsync(string id)
        {
            try
            {
                var response = await _tableClient.GetEntityAsync<TodoEntity>("Todo", id);
                return response.Value;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return null;
            }
        }

        public async Task<bool> DeleteTodoAsync(string todoId)
        {
            try
            {
                await _tableClient.DeleteEntityAsync("Todo", todoId);
                return true;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return false;
            }
        }

        public async Task<TodoEntity> CompleteTodoAsync(string todoId)
        {
            var todoEntity = await GetTodoAsync(todoId);
            if (todoEntity == null)
            {
                throw new InvalidOperationException($"Todo item with ID '{todoId}' not found.");
            }
            todoEntity.Status = TodoStatus.Completed;
            await _tableClient.UpdateEntityAsync(todoEntity, todoEntity.ETag, TableUpdateMode.Replace);
            return todoEntity;
        }

        public async Task<IList<TodoEntity>> ListTodosAsync()
        {
            var todos = new List<TodoEntity>();
            await foreach (var todo in _tableClient.QueryAsync<TodoEntity>(filter: $"PartitionKey eq 'Todo'"))
            {
                todos.Add(todo);
            }
            return todos;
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
