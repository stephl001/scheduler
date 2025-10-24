using Sample.Channels;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();

// Register TimeProvider
builder.Services.AddSingleton(TimeProvider.System);

// Register our custom job scheduler and worker
builder.Services.AddSingleton<JobScheduler>();
builder.Services.AddHostedService<JobWorker>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/schedule", async (JobScheduler scheduler) =>
{
    var tasks = new List<Task>();

    for (int i = 1; i <= 100; i++)
    {
        tasks.Add(scheduler.EnqueueJobAsync(i));
    }

    await Task.WhenAll(tasks);

    return Results.Ok(new
    {
        Message = "100 jobs scheduled successfully"
    });
})
.WithName("ScheduleJobs");

app.Run();
