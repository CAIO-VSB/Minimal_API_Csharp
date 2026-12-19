using Microsoft.EntityFrameworkCore;
using TodoApi;

// Inicia uma instância da nossa API, serviços de autenticação, banco de dados e leitura do appsettings.json
var builder = WebApplication.CreateBuilder(args);

// Criamos um banco de dados em memória
builder.Services.AddDbContext<TodoDb>(opt => opt.UseInMemoryDatabase("TodoList"));

// Adiciona um serviço de documentação gerado pelo OpenAPI
builder.Services.AddOpenApi();

// Constrói uma instância final da aplicação com tudo que foi configurado no builder
var app = builder.Build();

// Verifica se estamos em ambiente de desenvolvimento
if (app.Environment.IsDevelopment())
{
    // Criamos uma rota na API que entrega um documento JSON descrevendo os endpoints da aplicação
    app.MapOpenApi();
}

// Cria um grupo de rotas com o prefixo "/todoitems" para evitar repetir esse caminho em cada endpoint
var todoItems = app.MapGroup("/todoitems");

// Mapeia as rotas do grupo apontando cada requisição para o seu respectivo método abaixo
todoItems.MapGet("/", GetAllTodos);
todoItems.MapGet("/complete", GetCompleteTodos);
todoItems.MapGet("/{id}", GetTodo);
todoItems.MapPost("/", CreateTodo);
todoItems.MapPut("/{id}", UpdateTodo);
todoItems.MapPatch("/{id}", PatchTodo);
todoItems.MapDelete("/{id}", DeleteTodo);

// Inicia o servidor e coloca a API no ar para escutar e responder requisições HTTP
app.Run();

// Retorna todos os itens (pendentes e concluídos) convertidos para DTO
static async Task<IResult> GetAllTodos(TodoDb db)
{
    return TypedResults.Ok(await db.Todos.Select(x => new TodoItemDTO(x)).ToArrayAsync());
}

// Retorna apenas os itens concluídos convertidos para DTO
static async Task<IResult> GetCompleteTodos(TodoDb db)
{
    return TypedResults.Ok(await db.Todos.Where(t => t.IsComplete).Select(x => new TodoItemDTO(x)).ToListAsync());
}

// Busca um item específico pelo ID e retorna como DTO (ou 404 Not Found se não existir)
static async Task<IResult> GetTodo(int id, TodoDb db)
{
    return await db.Todos.FindAsync(id)
        is Todo todo
            ? TypedResults.Ok(new TodoItemDTO(todo))
            : TypedResults.NotFound();
}

// Recebe um DTO, cria um novo item no banco de dados e retorna status 201 Created com o item criado
static async Task<IResult> CreateTodo(TodoItemDTO todoItemDTO, TodoDb db)
{
    var todoItem = new Todo
    {
        IsComplete = todoItemDTO.IsComplete,
        Name = todoItemDTO.Name
    };

    db.Todos.Add(todoItem);
    await db.SaveChangesAsync();

    todoItemDTO = new TodoItemDTO(todoItem);

    return TypedResults.Created($"/todoitems/{todoItem.Id}", todoItemDTO);
}

// Atualiza todos os dados de um item existente com base no seu ID (PUT)
static async Task<IResult> UpdateTodo(int id, TodoItemDTO todoItemDTO, TodoDb db)
{
    var todo = await db.Todos.FindAsync(id);

    if (todo is null) return TypedResults.NotFound();

    todo.Name = todoItemDTO.Name;
    todo.IsComplete = todoItemDTO.IsComplete;

    await db.SaveChangesAsync();

    return TypedResults.NoContent();
}

// Atualiza apenas os campos enviados (parcialmente) de um item com base no seu ID (PATCH)
static async Task<IResult> PatchTodo(int id, TodoPatchDto inputTodo, TodoDb db)
{
    var todo = await db.Todos.FindAsync(id);

    if (todo is null) return TypedResults.NotFound();

    if (inputTodo.Name is not null) todo.Name = inputTodo.Name;
    if (inputTodo.IsComplete is not null) todo.IsComplete = inputTodo.IsComplete.Value;

    await db.SaveChangesAsync();

    return TypedResults.NoContent();
}

// Deleta um item do banco de dados com base no seu ID
static async Task<IResult> DeleteTodo(int id, TodoDb db)
{
    if (await db.Todos.FindAsync(id) is Todo todo)
    {
        db.Todos.Remove(todo);
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    return TypedResults.NotFound();
}
