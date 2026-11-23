using Microsoft.EntityFrameworkCore;
using TodoList.Api.Entities;

namespace TodoList.Api.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TodoDbContext>();

        if (!await dbContext.Todos.AnyAsync())
        {
            var todos = new List<Todo>
            {
                new() { Title = "Buy groceries", Description = "Buy waffles, yogurt, and snacks" },
                new() { Title = "Do chores", Description = "Vacuum floors, clean bathroom, and dust bedroom" },
                new() { Title = "Celebrate Christmas", Description = "Attend family event for the holidays" }
            };

            await dbContext.Todos.AddRangeAsync(todos);
            await dbContext.SaveChangesAsync();
        }
    }
}
