# Forelesning: Core API i C# — ClaimTheSquareAPI-stilen

## Læringsmål

Etter denne forelesningen skal studentene kunne:

- Sette opp et ASP.NET Core Minimal API-prosjekt
- Forstå hva en endpoint er og hvordan routing fungerer
- Lage `GET` og `POST` endepunkter
- Returnere data fra en `.json`-fil
- Installere og bruke Swagger for å teste API-et
- Forklare hvorfor vi trenger en DTO — og lage en
- Koble API-et til en HTML/JS-frontend i `wwwroot`

---

## Del 1 — Backend: API i C#

---

### Det enkleste mulige API-et

Ingen database, ingen modeller — bare en endpoint som svarer:

```csharp
var app = WebApplication.Create(args);

app.MapGet("/", () => "Hello World!");

app.Run();
```

Kjør dette. Åpne nettleseren på `https://localhost:{port}/`. Du får tilbake teksten `Hello World!`.

Det er et API. En URL, en funksjon, et svar.

> **Hver gang du går til en nettside i nettleseren, sender du en GET-request.**
> `https://vg.no` → GET `/` → VG sender tilbake HTML.
> Det samme skjer her — bare at vi sender tilbake tekst i stedet for en hel nettside.

---

### Routing — URL-er med parametre

En endpoint kan ta parametere direkte fra URL-en:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/users/{userId}/books/{bookId}",
    (int userId, int bookId) => $"The user id is {userId} and book id is {bookId}");

app.Run();
```

Prøv `/users/5/books/42` i nettleseren. Du får:

```
The user id is 5 and book id is 42
```

ASP.NET Core leser `{userId}` og `{bookId}` fra URL-en og sender dem inn som parametere automatisk.

---

### Hva er egentlig `builder` og `app`?

```csharp
var builder = WebApplication.CreateBuilder(args); // konfigurer tjenester
var app = builder.Build();                        // bygg appen

app.MapGet("/", () => "Hello!");                  // registrer routes

app.Run();                                        // start serveren
```

- **`builder`** — brukes til å sette opp tjenester (Swagger, database, osv.) *før* appen starter
- **`app`** — brukes til å registrere routes og middleware *etter* at appen er bygget
- **`app.Run()`** — starter serveren og lytter etter requests

---

### Modellen

```csharp
// User.cs
namespace UserApi;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
```

---

### Prosjektstruktur

```
UserApi/
├── wwwroot/
│   └── index.html       ← frontend (kommer i del 2)
├── Program.cs            ← alle endepunkter her
├── User.cs               ← modellen
└── users.json            ← lagres i prosjektrot (ikke wwwroot)
```

> **Merk:** `users.json` ligger i **prosjektroten**, ikke i `wwwroot`.
> `wwwroot` er kun for filer som skal være tilgjengelige fra nettleseren (HTML, CSS, JS).
> Datafilen skal ikke ligge der — den skal ikke kunne lastes ned av hvem som helst.

---

### GET — hent alle brukere

```csharp
var fileName = "users.json";

app.MapGet("/api/users", () =>
{
    if (!File.Exists(fileName)) return Results.Ok(Array.Empty<User>());
    var json = File.ReadAllText(fileName);
    var users = JsonSerializer.Deserialize<User[]>(json);
    return Results.Ok(users);
});
```

Kjør appen og åpne `https://localhost:{port}/api/users` i nettleseren. Du får tilbake en tom liste — eller brukerne hvis filen allerede finnes.

**GET fungerer fint i nettleseren — nettleseren sender alltid GET når du skriver inn en URL.**

---

### Hvordan tester vi POST?

Nettleseren kan ikke sende POST bare ved å gå til en URL. Så hvordan tester vi det?

Vi kunne skrive frontend-koden først — men da blander vi to ting samtidig. Det finnes et bedre verktøy: **Swagger**.

---

### Installer Swagger

Swagger gir deg et visuelt grensesnitt for å teste alle endepunkter direkte i nettleseren — uten å skrive frontend-kode.

```bash
dotnet add package Swashbuckle.AspNetCore
```

Legg til i `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
```

Åpne `https://localhost:{port}/swagger` — du ser alle endepunktene dine og kan sende requests direkte derfra.

---

### POST — legg til ny bruker

```csharp
app.MapPost("/api/users", (User user) =>
{
    var users = new List<User>();
    if (File.Exists(fileName))
    {
        var json = File.ReadAllText(fileName);
        users = JsonSerializer.Deserialize<List<User>>(json);
    }
    user.Id = users.Count > 0 ? users.Max(u => u.Id) + 1 : 0;
    users.Add(user);
    File.WriteAllText(fileName, JsonSerializer.Serialize(users));
});
```

Test i Swagger — send inn:

```json
{
  "name": "Kenneth",
  "email": "kenneth@example.com",
  "password": "hemmelighetsord123"
}
```

Åpne `users.json` i Rider ved siden av — se filen oppdatere seg i sanntid.

---

### Problemet med å returnere `User` direkte

Gjør en GET-request i Swagger etter at du har lagt til en bruker. Se på svaret:

```json
[
  {
    "id": 1,
    "name": "Kenneth",
    "email": "kenneth@example.com",
    "password": "hemmelighetsord123"
  }
]
```

**Spørsmål til klassen:** Er det greit at passordet sendes tilbake til alle som spør?

---

### Løsningen — DTO

Legg til én ny fil:

```csharp
// UserDto.cs
namespace UserApi;

public class UserDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    // Password er ikke her — med vilje
}
```

> **DTO** står for *Data Transfer Object* — et objekt som beskriver nøyaktig hva som skal sendes over nettverket, uavhengig av hva som lagres internt.

Oppdater GET og POST til å returnere `UserDto`:

```csharp
// GET → returner UserDto, ikke User
app.MapGet("/api/users", () =>
{
    if (!File.Exists(fileName)) return Results.Ok(Array.Empty<UserDto>());
    var json = File.ReadAllText(fileName);
    var users = JsonSerializer.Deserialize<User[]>(json);
    var dtos = users.Select(u => new UserDto
    {
        Id = u.Id,
        Name = u.Name,
        Email = u.Email
    }).ToArray();
    return Results.Ok(dtos);
});

// POST → lagre User, men returner UserDto
app.MapPost("/api/users", (User newUser) =>
{
    var users = new List<User>();
    if (File.Exists(fileName))
    {
        var existingJson = File.ReadAllText(fileName);
        users.AddRange(JsonSerializer.Deserialize<User[]>(existingJson));
    }
    newUser.Id = users.Count > 0 ? users.Max(u => u.Id) + 1 : 1;
    users.Add(newUser);
    File.WriteAllText(fileName, JsonSerializer.Serialize(users));

    var dto = new UserDto { Id = newUser.Id, Name = newUser.Name, Email = newUser.Email };
    return Results.Created($"/api/users/{newUser.Id}", dto);
});
```

Gjør GET igjen i Swagger — passordet er borte.

---

## Del 2 — Frontend: koble HTML/JS til API-et

---

### Aktiver statiske filer

Legg til én linje i `Program.cs` — **etter** endepunktene:

```csharp
app.MapGet("/api/users", ...);
app.MapPost("/api/users", ...);
app.UseStaticFiles(); // ← server index.html fra wwwroot/
app.Run();
```

API-rutene registreres først, statiske filer fyller resten.

---

### wwwroot/index.html

Samme mønster som ClaimTheSquareAPI-frontenden — `init()`, `updateView()`, `getData()`:

```html
<!DOCTYPE html>
<html lang="no">
<head>
  <meta charset="UTF-8">
  <title>Brukere</title>
  <script src="https://cdn.jsdelivr.net/npm/axios/dist/axios.min.js"></script>
</head>
<body>
  <div id="app"></div>

  <script>
    let model;
    init();

    function init() {
      model = {
        inputs: { name: "", email: "", password: "" },
        users: []
      };
      getData();
    }

    function updateView() {
      document.getElementById("app").innerHTML = `
        <h1>Brukere</h1>

        <div>
          <input type="text" placeholder="Navn"
            oninput="model.inputs.name = this.value"
            value="${model.inputs.name}" />
          <input type="text" placeholder="E-post"
            oninput="model.inputs.email = this.value"
            value="${model.inputs.email}" />
          <input type="password" placeholder="Passord"
            oninput="model.inputs.password = this.value"
            value="${model.inputs.password}" />
          <button onclick="createUser()">Legg til</button>
        </div>

        <ul>
          ${model.users.map(u => `<li>${u.id}. ${u.name} (${u.email})</li>`).join("")}
        </ul>
      `;
    }

    async function getData() {
      const response = await axios.get("/api/users");
      model.users = response.data;
      updateView();
    }

    async function createUser() {
      const { name, email, password } = model.inputs;
      if (!name || !email || !password) return;

      await axios.post("/api/users", { name, email, password });

      model.inputs = { name: "", email: "", password: "" };
      getData();
    }
  </script>
</body>
</html>
```

---

### Flyten — hva skjer egentlig?

```
Bruker klikker "Legg til"
        ↓
createUser() i JS
        ↓
axios.post("/api/users", { name, email, password })
        ↓
Program.cs: MapPost leser body, lagrer til users.json
        ↓
getData() henter oppdatert liste
        ↓
updateView() tegner siden på nytt
```

### Sammenlign med ClaimTheSquareAPI

| ClaimTheSquareAPI | Ditt API |
|---|---|
| `squares.json` | `users.json` |
| `Square` | `User` |
| `Index`, `Text`, `ForeColor`, `BackColor` | `Id`, `Name`, `Email` |
| `app.MapGet("/api/square", ...)` | `app.MapGet("/api/users", ...)` |
| `app.MapPost("/api/square", ...)` | `app.MapPost("/api/users", ...)` |

---

## Legg til utvidelser sammen

- `DELETE /api/users/{id}` — slett en bruker
- Validering: hva skjer om `Name` er tom?
- Flytte fillogikken til en egen hjelpeklasse
- Vise en feilmelding i frontend hvis POST feiler

---

## Kjøretid

- **Del 1** — ca. 30–40 minutter med live-koding og Swagger-testing
- **Del 2** — ca. 15–20 minutter

**Tips:** Åpne `users.json` i Rider ved siden av nettleseren mens du POSTer.
Studentene synes det er tydelig og motiverende å se filen oppdatere seg i sanntid.
