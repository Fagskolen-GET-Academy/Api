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

const string fileName = "users.json";

app.MapGet("/api/users", () =>
{
    var users = GetUsers(fileName);
    return Results.Ok(users);
});


app.MapPost("/api/users", (User user) =>
{
    var users = GetUsers(fileName); //hent brukere, put den i list 
    user.Id = users.Count > 0 ? users.Max(u => u.Id) + 1 : 0;// legg til id til ny bruker
    users.Add(user);//legg til ny bruker til listen
    File.WriteAllText(fileName, JsonSerializer.Serialize(users)); //gjør listen til json og skriv til filen
    return Results.Created($"/api/users/{user.Id}", user);
});



static List<User>? GetUsers(string fileName)
{
    if (!File.Exists(fileName)) return [];
    var json = File.ReadAllText(fileName);
    return JsonSerializer.Deserialize<List<User>>(json);
}


app.UseStaticFiles();
app.Run();

