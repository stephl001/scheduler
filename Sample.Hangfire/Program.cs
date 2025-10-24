using Hangfire;
using Sample.Hangfire;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();

// Add Hangfire services
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseInMemoryStorage());

// Add Hangfire server with max 10 workers
builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 10;
});

// Register TimeProvider
builder.Services.AddSingleton(TimeProvider.System);

// Register services
builder.Services.AddScoped<JobExecutor>();
builder.Services.AddSingleton<JobFailureFilter>();

var app = builder.Build();

// Add the global filter after building the app
GlobalJobFilters.Filters.Add(app.Services.GetRequiredService<JobFailureFilter>());

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Add Hangfire Dashboard (optional but useful for monitoring)
app.UseHangfireDashboard("/hangfire");

app.UseHttpsRedirection();

app.MapPost("/schedule", (IBackgroundJobClient backgroundJobClient) =>
{
    var jobIds = new List<string>();

    for (int i = 1; i <= 100; i++)
    {
        var jobId = backgroundJobClient.Enqueue<JobExecutor>(
            executor => executor.ExecuteJobAsync(i));

        // Initialize retry count
        backgroundJobClient.ChangeState(jobId, new Hangfire.States.EnqueuedState(), "default");

        jobIds.Add(jobId);
    }

    return Results.Ok(new
    {
        Message = "100 jobs scheduled successfully",
        JobIds = jobIds
    });
})
.WithName("ScheduleJobs");

app.Run();
