using System.Text;
using NLog;
using NLog.Layouts;
using NzbDrone.Common.EnvironmentInfo;

namespace NzbDrone.Common.Instrumentation;

// NLog 6 sealed SimpleLayout, so we derive from Layout and delegate to a
// SimpleLayout instance instead.
public class CleansingConsoleLogLayout : Layout
{
    private readonly SimpleLayout _inner;

    public CleansingConsoleLogLayout(string format)
    {
        _inner = format;
    }

    protected override string GetFormattedMessage(LogEventInfo logEvent)
    {
        if (!RuntimeInfo.IsProduction)
        {
            return _inner.Render(logEvent);
        }

        return CleanseLogMessage.Cleanse(logEvent, RenderUncleansed);
    }

    protected override void RenderFormattedMessage(LogEventInfo logEvent, StringBuilder target)
    {
        target.Append(GetFormattedMessage(logEvent));
    }

    private string RenderUncleansed(LogEventInfo logEvent)
    {
        return _inner.Render(logEvent);
    }
}
