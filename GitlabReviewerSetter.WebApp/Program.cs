using System.Text.Json;
using System.Threading.Channels;
using GitlabReviewerSetter.WebApp;
using GitlabReviewerSetter.WebApp.GitLabApi;
using GitlabReviewerSetter.WebApp.Options;
using GitlabReviewerSetter.WebApp.ReviewerAssignment;
using GitlabReviewerSetter.WebApp.WebhookModels;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;
using StackExchange.Redis.KeyspaceIsolation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));
builder.Services.AddSingleton<IDatabase>(sp =>
{
    var prefix = builder.Configuration["Redis:KeyPrefix"] ?? "reviewer-setter:";
    return sp.GetRequiredService<IConnectionMultiplexer>()
        .GetDatabase()
        .WithKeyPrefix(prefix);
});
builder.Services.Configure<ReviewerPickerOptions>(builder.Configuration.GetSection("ReviewerPicker"));
builder.Services.AddMemoryCache();
builder.Services.AddGitLabClient(builder.Configuration);
builder.Services.AddSingleton<ReviewerPicker>();
builder.Services.AddSingleton(Channel.CreateBounded<SetReviewersData>(100));
builder.Services.AddSingleton<ReviewerAssignmentService>();
builder.Services.AddHostedService<MrEventWorker>();
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

builder.Services.AddHttpLogging(o =>
{
    o.LoggingFields = HttpLoggingFields.None;
    o.RequestBodyLogLimit = 64 * 1024;
    o.MediaTypeOptions.Clear();
    o.MediaTypeOptions.AddText("application/json");
});

var app = builder.Build();

app.UseHttpLogging();

app.MapGet("/", () => "GitLab Reviewer Setter");

app.MapPost("gitlab-webhook/set-reviewers", async ([FromBody]MrEvent e, [FromQuery] long? teamGroupId, HttpRequest request, Channel<SetReviewersData> ch, IConfiguration config) =>
{
    var secret = config.GetValue<string>("GitLabOptions:Secret");

    if (request.Headers["X-Gitlab-Token"] != secret)
        return Results.Unauthorized();

    var setReviewersData = new SetReviewersData
    {
        MrEvent = e,
        TeamGroupId = teamGroupId,
    };

    await ch.Writer.WriteAsync(setReviewersData);
    return Results.Accepted();
})
.WithHttpLogging(HttpLoggingFields.RequestPropertiesAndHeaders | HttpLoggingFields.RequestBody);

app.Run();

public sealed record SetReviewersData
{
    public required MrEvent MrEvent { get; set; }

    public long? TeamGroupId { get; set; }
}