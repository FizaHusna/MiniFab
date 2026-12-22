namespace MiniFab.Api.Services;

// Statistical Process Control rules. No database here: pure functions, easy to unit test.
public static class SpcRules
{
    public const int SampleSize = 25;   // measurements used to calculate control limits
    public const int RunLength = 8;     // Western Electric Rule 2: 8 in a row on one side

    // Mean and (sample) standard deviation
    public static (double Mean, double Sigma) Limits(IReadOnlyList<double> values)
    {
        var mean = values.Average();
        var sigma = Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Count - 1));
        return (mean, sigma);
    }

    // recent = measurements oldest → newest; the last one is the new point.
    // Returns the broken rule as a message, or null if the process is in control.
    public static string? Check(IReadOnlyList<double> recent, double mean, double ucl, double lcl)
    {
        if (recent.Count == 0) return null;
        var last = recent[^1];

        // Rule 1: one point beyond 3 sigma
        if (last > ucl || last < lcl)
            return $"Rule 1: {last:F2} outside control limits [{lcl:F2}, {ucl:F2}]";

        // Rule 2: 8 points in a row on the same side of the mean
        if (recent.Count >= RunLength)
        {
            var run = recent.TakeLast(RunLength).ToList();
            if (run.All(v => v > mean)) return $"Rule 2: {RunLength} points in a row above the mean";
            if (run.All(v => v < mean)) return $"Rule 2: {RunLength} points in a row below the mean";
        }

        return null;
    }
}