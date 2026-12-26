using Npgsql;
using MindDuck.Contracts;
using MindDuck.Persistence;
using MindDuck.Server.WebSockets;
using MindDuck.Server.Services;
using MindDuck.Rules;
using MindDuck.Rules.Fakes;
using MindDuck.Rules.Interfaces;
using Microsoft.AspNetCore.StaticFiles;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var allowedCorsOrigins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (string origin in builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
{
    if (Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
    {
        allowedCorsOrigins.Add(uri.GetLeftPart(UriPartial.Authority));
    }
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebGL", policy =>
    {
        policy
            .SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && (uri.IsLoopback
                    || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
                    || allowedCorsOrigins.Contains(uri.GetLeftPart(UriPartial.Authority))))
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var connectionString = builder.Configuration
    .GetConnectionString("MindDuck")
    ?? throw new InvalidOperationException(
        "Nie skonfigurowano connection stringa 'MindDuck'.");

builder.Services.AddSingleton(
    _ => NpgsqlDataSource.Create(connectionString));

builder.Services.AddScoped<ICardRepository, PostgreSqlCardRepository>();
builder.Services.AddScoped<IMatchRepository, PostgreSqlMatchRepository>();
builder.Services.AddScoped<IPlayerRepository, PostgreSqlPlayerRepository>();
builder.Services.AddScoped<ICardService, CardService>();

if (builder.Configuration.GetValue<bool>("GameEngine:UseFake"))
{
    builder.Services.AddSingleton<IGameEngine>(_ => new FakeGameEngine());
}
else
{
    builder.Services.AddSingleton<IGameEngine, GameEngine>();
}

builder.Services.AddSingleton<RoomManager>();
builder.Services.AddSingleton<MatchManager>();
builder.Services.AddSingleton<GameStateViewBuilder>();
builder.Services.AddSingleton<SocketMessageSender>();
builder.Services.AddSingleton<IGameService, GameService>();
builder.Services.AddTransient<GameWebSocketHandler>();

var app = builder.Build();

string? fixedRoomCode = builder.Configuration["Dev:FixedRoomCode"];
if (!string.IsNullOrWhiteSpace(fixedRoomCode))
{
    app.Services.GetRequiredService<RoomManager>().CreateRoomWithCode(fixedRoomCode);
}

app.UseCors("WebGL");
app.UseDefaultFiles();
var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".data"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions 
{ 
    ContentTypeProvider = contentTypes,
    OnPrepareResponse = ctx =>
    {
        // refresh index.html 
        if (ctx.File.Name == "index.html")
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});

app.UseWebSockets();

// endpointy API tutaj beda
app.MapGet("/api/cards", async (ICardRepository repo, CancellationToken cancellationToken) =>
{
    var cards = await repo.GetAllCardsAsync(cancellationToken);

    return cards.Select(card => new CardDefinitionDto
    {   Id = card.CardId, Name = card.Name, Power = card.Power, Keyword = card.Keyword,
        Abilities = card.Abilities.Select(ability => new AbilityDto 
        {Trigger = ability.Trigger, Effect = ability.Effect, Value = ability.Value}).ToList(), ArtKey = card.ArtKey}).ToList();
});

app.MapGet("/api/matches/recent", async (IMatchRepository repo, int? limit, CancellationToken cancellationToken) =>
{
    int requestedLimit = limit ?? 20;
    if (requestedLimit < 0)
    {
        return Results.BadRequest(new { Message = "Limit cannot be negative." });
    }

    var matches = await repo.GetRecentAsync(requestedLimit, cancellationToken);

    var summaries = matches.Select(match =>
    {
        PlayerSeat? winner = Enum.TryParse<PlayerSeat>(match.Winner, out var parsedWinner)
            ? parsedWinner
            : null;
        MatchEndReason? endReason = Enum.TryParse<MatchEndReason>(match.EndReason, out var parsedEndReason)
            ? parsedEndReason
            : null;

        return new MatchSummaryDto
        {
            MatchId = match.MatchId, StartedAtUtc = match.StartedAtUtc, EndedAtUtc = match.EndedAtUtc, P1Nickname = match.P1Nickname, P2Nickname = match.P2Nickname, Winner = winner, EndReason = endReason, TurnCount = match.TurnCount
        };
    }).ToList();

    return Results.Ok(summaries);
});

app.MapPost("/api/rooms", (RoomManager roomManager) =>
{
    string roomCode = roomManager.CreateRoom();
    return Results.Created($"/api/rooms/{roomCode}", new CreateRoomResponse { RoomCode = roomCode });
});

app.MapGet("/api/rooms/{code}", (string code, RoomManager roomManager) =>
{
    var room = roomManager.GetRoom(code);
    if (room is null)
    {
        return Results.NotFound(new ErrorResponse
        {
            Code = ErrorCode.RoomNotFound,
            Message = "Room not found."
        });
    }

    int players = (room.Player1Nickname is null ? 0 : 1) + (room.Player2Nickname is null ? 0 : 1);

    return Results.Ok(new RoomInfoDto
    {
        RoomCode = room.RoomCode,
        Status = room.Status,
        Players = players
    });
});

app.Map(Protocol.WebSocketPath, async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var handler = context.RequestServices.GetRequiredService<GameWebSocketHandler>();

        await handler.HandleAsync(webSocket);
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
    }
});

app.MapGet("/health/db", async (NpgsqlDataSource dataSource) =>
{
    await using var connection = await dataSource.OpenConnectionAsync();
    await using var command = new NpgsqlCommand("SELECT 1", connection);
    await command.ExecuteScalarAsync();

    return Results.Ok(new { database = "connected" });
});

app.Run();