using System.Text.Json;
using Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var fileName = "users.json";

app.MapGet("/api/users", () =>
{
    if (!File.Exists(fileName)) return Results.Ok(Array.Empty<User>());
    var json = File.ReadAllText(fileName);
    var users = JsonSerializer.Deserialize<User[]>(json);
    return Results.Ok(users);
});

app.MapPost("/api/users", (User user) =>
{
    var Users = new List<User>();
    if (File.Exists(fileName))
    {
        var json = File.ReadAllText(fileName);
        Users = JsonSerializer.Deserialize<List<User>>(json);
    }

    Users.Add(user);
    File.WriteAllText(fileName, JsonSerializer.Serialize(Users));
});


//Lese en bruker info
//legge til en bruker med navn, email og passord

app.Run();