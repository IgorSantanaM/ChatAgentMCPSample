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

        [McpServerTool, Description("Adds a new todo item to the list. Returns the created todo item.")]
        public async Task<TodoEntity> AddTodo([Description("Text of the todo item.")]string text)
        {
            return await _storageClient.AddTodoAsync(text);
        }

        [McpServerTool, Description("You can use this to get a specific todo item by its IDs")]
        public async Task<TodoEntity?> GetTodo([Description("ID of the todo item.")]string id)
        {
            return await _storageClient.GetTodoAsync(id);
        }

        [McpServerTool, Description("Deletes a todo item by its ID. Returns true if the item was deleted, false if it was not found.")]
        public async Task<bool> DeleteTodo([Description("ID of the todo item.")]string todoId)
        {
            return await _storageClient.DeleteTodoAsync(todoId);
        }
    }
}
