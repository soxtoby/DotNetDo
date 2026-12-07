using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace DotNetDo.Tests;

[Collection("Global logger")]
public sealed class BunLoggingTests
{
    public static TheoryData<ToolCommand> ScriptRunningCommands =>
        [Tools.Bun.Run, Tools.Bun.Install, Tools.Bun.Add, Tools.Bun.Publish];

    [Theory]
    [MemberData(nameof(ScriptRunningCommands))]
    public void Script_running_command_logs_script_echo_on_standard_error_as_information(ToolCommand sut)
    {
        var result = Assert.Single(CaptureLog(() => sut.Log!.Write(OutputType.Error, "$ vite build")));

        Assert.Equal(LogEventLevel.Information, result.Level);
        Assert.Equal("$ vite build", result.RenderMessage());
    }

    [Fact]
    public void Run_logs_colored_script_echo_as_information()
    {
        var result = Assert.Single(CaptureLog(() =>
            Tools.Bun.Run.Log!.Write(OutputType.Error, "\e[0m\e[2m\e[35m$\e[0m \e[2m\e[1mvite build\e[0m")));

        Assert.Equal(LogEventLevel.Information, result.Level);
    }

    [Fact]
    public void Run_logs_other_standard_error_as_error()
    {
        var result = Assert.Single(CaptureLog(() =>
            Tools.Bun.Run.Log!.Write(OutputType.Error, "error: script \"build\" exited with code 1")));

        Assert.Equal(LogEventLevel.Error, result.Level);
    }

    static List<LogEvent> CaptureLog(Action write)
    {
        var previous = Log.Logger;
        var sink = new CapturingSink();
        using var logger = new LoggerConfiguration()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            Log.Logger = logger;
            write();
        }
        finally
        {
            Log.Logger = previous;
        }

        return sink.Events;
    }

    sealed class CapturingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
