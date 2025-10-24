using Hangfire.States;

namespace Sample.Hangfire;

public class JobFailureFilter(ILogger<JobFailureFilter> logger) : IElectStateFilter
{
    private const int MaxRetries = 2; // Total of 3 attempts (1 initial + 2 retries)

    public void OnStateElection(ElectStateContext context)
    {
        if (context.CandidateState is not FailedState failedState)
            return;

        var retryAttempt = context.GetJobParameter<int>("RetryCount");

        if (retryAttempt < MaxRetries)
        {
            // Schedule retry in 5 seconds
            var newRetryCount = retryAttempt + 1;
            context.SetJobParameter("RetryCount", newRetryCount);

            logger.LogWarning(
                "Job {JobId} failed (attempt {Attempt}/{MaxAttempts}). Scheduling retry in 5 seconds. Error: {Error}",
                context.BackgroundJob.Id,
                newRetryCount,
                MaxRetries + 1,
                failedState.Exception.Message);

            var delay = TimeSpan.FromSeconds(5);
            context.CandidateState = new ScheduledState(delay)
            {
                Reason = $"Retry attempt {newRetryCount} after failure"
            };
        }
        else
        {
            // Max retries reached, log and let it fail
            logger.LogError(
                "Job {JobId} failed permanently after {MaxAttempts} attempts. Error: {Error}",
                context.BackgroundJob.Id,
                MaxRetries + 1,
                failedState.Exception.Message);
        }
    }
}
