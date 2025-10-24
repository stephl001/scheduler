namespace Sample.Hangfire;

public class JobExecutor(ILogger<JobExecutor> logger, TimeProvider timeProvider)
{
    public async Task ExecuteJobAsync(int jobId)
    {
        var startTime = timeProvider.GetUtcNow();
        logger.LogInformation("Job {JobId} started at {StartTime}", jobId, startTime);

        var random = new Random();
        var waitTimeMs = jobId == 36? 20000 : random.Next(0, 2001); // 0 to 2000 ms

        // Throw exception if wait time is between 50ms and 75ms
        if (waitTimeMs is >= 1000 and <= 2000)
        {
            logger.LogWarning("Job {JobId} failed with wait time {WaitTime}ms", jobId, waitTimeMs);
            throw new Exception($"Job {jobId} failed due to wait time being between 50ms and 75ms (actual: {waitTimeMs}ms)");
        }

        await Task.Delay(waitTimeMs);

        var endTime = timeProvider.GetUtcNow();
        logger.LogInformation("Job {JobId} completed at {EndTime} (waited {WaitTime}ms)", jobId, endTime, waitTimeMs);
    }
}
