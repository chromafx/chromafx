using BenchmarkDotNet.Running;

namespace ChromaFx.Benchmarks.Compare;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Any(a => a.Equals("--fairness-probe", StringComparison.OrdinalIgnoreCase)))
        {
            FairnessProbe.Run();
            return;
        }

        new BenchmarkSwitcher(typeof(Program).Assembly).Run(args, new Config());
    }
}
