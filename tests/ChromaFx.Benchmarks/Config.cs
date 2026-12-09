using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

namespace ChromaFx.Benchmarks;

/// <summary>
/// Cross-platform benchmark config (memory diagnoser; in-process toolchain).
/// In-process avoids CsProjCoreToolchain SDK validation failures when the host
/// rolls forward (e.g. net10.0 TFM on a .NET 11-only install).
/// </summary>
public class Config : ManualConfig
{
    public Config()
    {
        AddLogger(ConsoleLogger.Default);
        AddColumnProvider(DefaultColumnProviders.Instance);
        AddExporter(MarkdownExporter.GitHub);
        AddDiagnoser(MemoryDiagnoser.Default);
        AddJob(Job.Default.WithToolchain(InProcessEmitToolchain.Instance));
    }
}
