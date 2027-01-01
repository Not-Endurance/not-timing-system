using NC.Notify;

namespace NoTiming.Ui.Application.Tests.Features.Core.Dashboard.Harness;

internal sealed class RecordingNotifier : INotifier
{
    public List<string> Warnings { get; } = [];
    public List<string> Errors { get; } = [];

    public void Inform(string message) { }

    public void Success(string message) { }

    public void Warn(string message)
    {
        Warnings.Add(message);
    }

    public void Warn(IEnumerable<string> messages)
    {
        Warnings.AddRange(messages);
    }

    public void Error(string message)
    {
        Errors.Add(message);
    }

    public void Error(Exception ex)
    {
        Errors.Add(ex.Message);
    }
}
