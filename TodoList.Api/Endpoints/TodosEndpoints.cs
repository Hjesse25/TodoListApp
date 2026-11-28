using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TodoList.Api.Data;
using TodoList.Api.DTOs;
using TodoList.Api.Entities;

namespace TodoList.Api.Endpoints;

public static class TodosEndpoints
{
    public static void MapTodosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/todos")
            .WithTags("Todos");

        group.MapGet("/{id:int}", GetById)
            .WithName("GetTodoById")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/", GetAll);

        group.MapPost("/", Create)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:int}", Update)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", Delete)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<TodoDto>, ProblemHttpResult>> GetById(
        int id,
        TodoDbContext dbContext
    )
    {
        var todo = await dbContext.Todos.FindAsync(id);

        if (todo is null)
        {
            return TypedResults.Problem(
                detail: $"A todo with Id {id} has not been found.",
                statusCode: StatusCodes.Status404NotFound
            );
        }

        var todoDto = new TodoDto(todo.Id, todo.Title, todo.Description);

        return TypedResults.Ok(todoDto);
    }

    private static async Task<Ok<List<TodoDto>>> GetAll(
        TodoDbContext dbContext
    )
    {
        var todos = await dbContext.Todos.ToListAsync();

        var todoDtos = todos.Select(todo =>
            new TodoDto(todo.Id, todo.Title, todo.Description)
        ).ToList();

        return TypedResults.Ok(todoDtos);
    }

    private static async Task<Results<CreatedAtRoute<TodoDto>, ProblemHttpResult>> Create(
        CreateTodoDto createDto,
        TodoDbContext dbContext
    )
    {
        if (string.IsNullOrWhiteSpace(createDto.Title))
        {
            return TypedResults.Problem(
                detail: "A todo title cannot be empty.",
                statusCode: StatusCodes.Status400BadRequest
            );
        }

        if (string.IsNullOrWhiteSpace(createDto.Description))
        {
            return TypedResults.Problem(
                detail: "A todo description cannot be empty.",
                statusCode: StatusCodes.Status400BadRequest
            );
        }

        if (await dbContext.Todos.AnyAsync(
            existingTodo => existingTodo.Title == createDto.Title))
        {
            return TypedResults.Problem(
                detail: $"A todo with Title {createDto.Title} already exists",
                statusCode: StatusCodes.Status409Conflict
            );
        }

        var todo = new Todo
        {
            Title = createDto.Title,
            Description = createDto.Description
        };

        dbContext.Todos.Add(todo);
        await dbContext.SaveChangesAsync();

        var todoDto = new TodoDto(todo.Id, todo.Title, todo.Description);

        return TypedResults.CreatedAtRoute(
            todoDto,
            "GetTodoById",
            new { id = todo.Id }
        );
    }

    private static async Task<Results<Ok<TodoDto>, ProblemHttpResult>> Update(
        int id,
        UpdateTodoDto updateDto,
        TodoDbContext dbContext
    )
    {
        if (string.IsNullOrWhiteSpace(updateDto.Title))
        {
            return TypedResults.Problem(
                detail: "A todo title cannot be empty.",
                statusCode: StatusCodes.Status400BadRequest
            );
        }

        if (string.IsNullOrWhiteSpace(updateDto.Description))
        {
            return TypedResults.Problem(
                detail: "A todo description cannot be empty.",
                statusCode: StatusCodes.Status400BadRequest
            );
        }

        var existingTodo = await dbContext.Todos.FindAsync(id);

        if (existingTodo is null)
        {
            return TypedResults.Problem(
                detail: $"A todo with Id {id} has not been found.",
                statusCode: StatusCodes.Status404NotFound
            );
        }

        if (await dbContext.Todos.AnyAsync(todo =>
            todo.Id != id &&
            todo.Title == updateDto.Title))
        {
            return TypedResults.Problem(
                detail: $"A todo with name {updateDto.Title} already exists",
                statusCode: StatusCodes.Status409Conflict
            );
        }

        existingTodo.Title = updateDto.Title;
        existingTodo.Description = updateDto.Description;
        await dbContext.SaveChangesAsync();

        var todoDto = new TodoDto(existingTodo.Id, existingTodo.Title, existingTodo.Description);

        return TypedResults.Ok(todoDto);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(
        int id,
        TodoDbContext dbContext
    )
    {
        var todoToDelete = await dbContext.Todos.FindAsync(id);

        if (todoToDelete is null)
        {
            return TypedResults.Problem(
                detail: $"A todo with Id {id} has not been found.",
                statusCode: StatusCodes.Status404NotFound
            );
        }

        dbContext.Remove(todoToDelete);
        await dbContext.SaveChangesAsync();

        return TypedResults.NoContent();
    }
}
