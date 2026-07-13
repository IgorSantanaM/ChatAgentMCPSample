using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using StreamableHTTPMcpSample.Storage;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace StreamableHTTPMcpSample.Tools
{
    [McpServerToolType]
    public class TodoListTools
    {
        private readonly StorageClient _storageClient;

        public TodoListTools(StorageClient storageClient)
        {
            _storageClient = storageClient; 
        }

        [Authorize("McpToolsWriteScope")]
        [McpServerTool, Description("Adds a new todo item to the list.")]
        public async Task AddTodoAsync([Description("The text of the todo item")] string text)
        {
            await _storageClient.AddTodoAsync(text);
        }

        [Authorize("McpToolsReadScope")]
        [McpServerTool, Description("Lists all todo items.")]
        public async Task<IList<TodoEntity>> ListTodosAsync()
        {
            return await _storageClient.ListTodosAsync();
        }

        [Authorize("McpToolsWriteScope")]
        [McpServerTool, Description("Deletes a todo item by its RowKey.")]
        public async Task DeleteTodoAsync([Description("The RowKey of the todo item to delete")] string rowKey)
        {
            await _storageClient.DeleteTodoAsync(rowKey);
        }


    }
}
