# Job Scheduler Implementations

This solution contains two implementations of a job scheduling system using .NET 9 and C#.

## Projects

### 1. Sample.Hangfire
A production-ready implementation using the Hangfire library.

**Features:**
- Uses Hangfire for job scheduling and processing
- In-memory storage for jobs
- Built-in retry mechanism with custom filter
- Dashboard UI available at `/hangfire` endpoint
- 10 concurrent workers processing jobs
- Automatic retry on failure (up to 3 attempts total: 1 initial + 2 retries)
- 5-second delay between retries

**How to run:**
```bash
cd Sample.Hangfire
dotnet run
```

**Endpoints:**
- `POST /schedule` - Schedules 100 jobs to run immediately
- `GET /hangfire` - Dashboard for monitoring jobs (in browser)

**NuGet Packages:**
- Hangfire.Core
- Hangfire.AspNetCore
- Hangfire.InMemory

### 2. Sample.Channels
A lightweight custom implementation using System.Threading.Channels.

**Features:**
- Custom job queue using Channels
- SemaphoreSlim for concurrency control (max 10 concurrent jobs)
- Background service (JobWorker) for processing jobs
- Manual retry logic with 5-second delay
- No external dependencies (beyond .NET runtime)
- Full control over implementation

**How to run:**
```bash
cd Sample.Channels
dotnet run
```

**Endpoints:**
- `POST /schedule` - Schedules 100 jobs to run immediately

**Architecture:**
- `JobInfo` - Model representing a job with retry information
- `JobScheduler` - Manages the job queue and retry logic
- `JobWorker` - Background service that processes jobs with concurrency control

## Common Behavior

Both implementations follow the same job execution pattern:

1. Each job logs the current time at start
2. Waits a random duration between 0-2000ms
3. Logs the current time at completion
4. **Throws an exception** if wait time is between 50-75ms (inclusive)
5. Failed jobs are automatically retried after 5 seconds
6. Jobs that fail 3 times total (1 initial + 2 retries) are marked as permanently failed
7. Up to 10 jobs run simultaneously

## Testing

To test either implementation:

1. Start the application
2. Send a POST request to the `/schedule` endpoint:

```bash
curl -X POST http://localhost:5000/schedule
```

or using PowerShell:

```powershell
Invoke-WebRequest -Uri http://localhost:5000/schedule -Method POST
```

3. Watch the console logs to see jobs executing, failing, and retrying

## Comparison

| Feature | Hangfire | Channels |
|---------|----------|----------|
| External Dependencies | Yes (3 NuGet packages) | No |
| Dashboard UI | Yes | No |
| Persistence | Configurable (in-memory, SQL, etc.) | In-memory only |
| Production Ready | Yes | Proof of concept |
| Code Complexity | Low (leverages library) | Medium (custom implementation) |
| Learning Value | Low | High |
| Monitoring | Built-in dashboard | Console logs only |
| Scalability | High (proven in production) | Limited |

## Recommendation

- Use **Sample.Hangfire** for production scenarios or when you need monitoring capabilities
- Use **Sample.Channels** for learning purposes or when you need full control over the implementation
