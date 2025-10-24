namespace Sample.Channels;

public class JobInfo
{
    public int JobId { get; set; }
    public int RetryCount { get; set; }
    public DateTime? ScheduledFor { get; set; }
}
