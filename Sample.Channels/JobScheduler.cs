using System.Threading.Channels;

namespace Sample.Channels;

public class JobScheduler(ILogger<JobScheduler> logger, TimeProvider timeProvider)
{
    private readonly Channel<JobInfo> _jobChannel = Channel.CreateUnbounded<JobInfo>(new UnboundedChannelOptions
    {
        SingleReader = false,
        SingleWriter = false
    });

    private const int MaxRetries = 2; // Total of 3 attempts (1 initial + 2 retries)
    private const int RetryDelaySeconds = 5;

    // Unbounded channel to hold all jobs

    public async Task EnqueueJobAsync(int jobId)
    {
        var jobInfo = new JobInfo
        {
            JobId = jobId,
            RetryCount = 0,
            ScheduledFor = timeProvider.GetUtcNow().UtcDateTime
        };

        await _jobChannel.Writer.WriteAsync(jobInfo);
        logger.LogInformation("Job {JobId} enqueued", jobId);
    }

    public async Task EnqueueJobForRetryAsync(JobInfo jobInfo)
    {
        jobInfo.RetryCount++;
        jobInfo.ScheduledFor = timeProvider.GetUtcNow().UtcDateTime.AddSeconds(RetryDelaySeconds);

        await _jobChannel.Writer.WriteAsync(jobInfo);
        logger.LogInformation(
            "Job {JobId} re-queued for retry (attempt {Attempt}/{MaxAttempts}) scheduled for {ScheduledTime}",
            jobInfo.JobId,
            jobInfo.RetryCount + 1,
            MaxRetries + 1,
            jobInfo.ScheduledFor);
    }

    public ChannelReader<JobInfo> GetJobReader() => _jobChannel.Reader;

    public bool ShouldRetry(JobInfo jobInfo) => jobInfo.RetryCount < MaxRetries;

    public void MarkJobAsFailed(JobInfo jobInfo)
    {
        logger.LogError(
            "Job {JobId} failed permanently after {MaxAttempts} attempts",
            jobInfo.JobId,
            MaxRetries + 1);
    }
}
