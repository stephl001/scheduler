namespace Sample.Channels;

public class JobWorker(JobScheduler scheduler, ILogger<JobWorker> logger, TimeProvider timeProvider) : BackgroundService
{
    private readonly SemaphoreSlim _semaphore = new(MaxConcurrentJobs, MaxConcurrentJobs);
    private const int MaxConcurrentJobs = 10;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Job Worker started with {MaxWorkers} concurrent workers", MaxConcurrentJobs);

        var reader = scheduler.GetJobReader();

        await foreach (var jobInfo in reader.ReadAllAsync(stoppingToken))
        {
            // Wait if job is scheduled for future
            if (jobInfo.ScheduledFor.HasValue && jobInfo.ScheduledFor.Value > timeProvider.GetUtcNow().UtcDateTime)
            {
                var delay = jobInfo.ScheduledFor.Value - timeProvider.GetUtcNow().UtcDateTime;
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, stoppingToken);
                }
            }

            // Wait for an available slot (max 10 concurrent jobs)
            await _semaphore.WaitAsync(stoppingToken);

            // Process job in background task
            _ = Task.Run(async () =>
            {
                try
                {
                    await ProcessJobAsync(jobInfo);
                }
                finally
                {
                    _semaphore.Release();
                }
            }, stoppingToken);
        }
    }

    private async Task ProcessJobAsync(JobInfo jobInfo)
    {
        try
        {
            var startTime = timeProvider.GetUtcNow();
            logger.LogInformation("Job {JobId} started at {StartTime}", jobInfo.JobId, startTime);

            var random = new Random();
            var waitTimeMs = jobInfo.JobId ==36? 20000 : random.Next(0, 2001); // 0 to 2000 ms
            
            // Throw exception if wait time is between 50ms and 75ms
            if (waitTimeMs is >= 1000 and <= 2000)
            {
                throw new Exception(
                    $"Job {jobInfo.JobId} failed due to wait time being between 50ms and 75ms (actual: {waitTimeMs}ms)");
            }

            await Task.Delay(waitTimeMs);

            var endTime = timeProvider.GetUtcNow();
            logger.LogInformation(
                "Job {JobId} completed at {EndTime} (waited {WaitTime}ms)",
                jobInfo.JobId,
                endTime,
                waitTimeMs);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Job {JobId} failed (attempt {Attempt}): {Error}",
                jobInfo.JobId,
                jobInfo.RetryCount + 1,
                ex.Message);

            // Handle retry logic
            if (scheduler.ShouldRetry(jobInfo))
            {
                await scheduler.EnqueueJobForRetryAsync(jobInfo);
            }
            else
            {
                scheduler.MarkJobAsFailed(jobInfo);
            }
        }
    }
}
