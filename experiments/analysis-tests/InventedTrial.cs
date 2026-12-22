using System.Globalization;
using System.IO.Compression;
using Waybill.Harness;

namespace Waybill.Analysis.Tests;

/// <summary>Trials with chosen outcomes, in memory or as the files a trial leaves behind.</summary>
internal static class InventedTrial
{
    /// <summary>The start of the measured window, in Unix milliseconds.</summary>
    public const long Start = 1_800_000_000_000;

    public static DateTimeOffset At(double seconds) =>
        DateTimeOffset.FromUnixTimeMilliseconds(Start).AddSeconds(seconds);

    /// <summary>Requests of one operation, one every 100 ms, each taking 10 ms.</summary>
    public static IEnumerable<TrialRequest> Requests(
        Operation operation,
        double fromSecond,
        double toSecond,
        bool succeed
    )
    {
        for (var at = (long)(fromSecond * 1000); at < (long)(toSecond * 1000); at += 100)
        {
            yield return new TrialRequest(
                Start + at + 10,
                10,
                operation.ToString(),
                "measure",
                succeed
            );
        }
    }

    public static TrialResults With(
        IEnumerable<TrialRequest> requests,
        FaultRecord? fault = null,
        IReadOnlyList<UnservedIterations>? unserved = null,
        IReadOnlyList<TrialBooking>? bookings = null,
        IReadOnlyDictionary<string, double>? rates = null,
        IReadOnlyList<ContainerUse>? containers = null
    )
    {
        TrialRequest[] all = [.. requests];
        return new TrialResults
        {
            Requests = all,
            Unserved = unserved ?? [],
            Bookings = bookings ?? [],
            Containers = containers ?? [],
            Window = new MeasuredWindow(At(0), At(100), all.Length),
            Rates = rates ?? new Dictionary<string, double> { ["measure"] = 10 },
            Fault = fault,
        };
    }

    /// <summary>The use of a container over the window of 100 s.</summary>
    public static ContainerUse Use(string container, string service, double cores, double mib) =>
        new()
        {
            Container = container,
            Service = service,
            CoreSeconds = cores * 100,
            MeanMemoryMiB = mib,
            LongestGapSeconds = 1,
        };

    /// <summary>
    /// Writes a trial of S0 to a folder: 10 s with 10 requests/s to O1, of which every tenth fails, a warm-up request that must not
    /// count, one confirmed and one pending booking, and an API that uses half a core and 100 MiB.
    /// </summary>
    public static void WriteTo(string folder)
    {
        List<string> requests =
        [
            "metric_name,timestamp,metric_value,error_code,expected_response,method,name,scenario,status,extra_tags,metadata",
            .. Request(Start - 1000, 999, true, "warmup", "measured=false&phase=warmup"),
        ];
        for (var request = 0; request <= 100; request++)
        {
            requests.AddRange(
                Request(
                    Start + (request * 100),
                    request,
                    request % 10 != 9,
                    "measure",
                    "phase=measure&measured=true"
                )
            );
        }

        using (var file = File.Create(Path.Combine(folder, "requests.csv.gz")))
        using (var gzip = new GZipStream(file, CompressionLevel.Fastest))
        using (var writer = new StreamWriter(gzip))
        {
            requests.ForEach(writer.WriteLine);
        }

        File.WriteAllText(
            Path.Combine(folder, "plan.json"),
            """
            {"phases":[
              {"name":"warmup","perMinute":600,"seconds":1,"measured":false,"mostUsers":10},
              {"name":"measure","perMinute":600,"seconds":10,"measured":true,"mostUsers":10}]}
            """
        );
        File.WriteAllLines(
            Path.Combine(folder, TrialTelemetry.BookingsFile),
            [
                "id,status,created_at,confirmed_at,rejected_at",
                $"a,Confirmed,{Time(1)},{Time(1.25)},",
                $"b,Pending,{Time(2)},,",
                $"c,Confirmed,{Time(-5)},{Time(-4)},",
            ]
        );
        File.WriteAllText(Path.Combine(folder, "trial.json"), """{"stageStartSeconds":12.5}""");
        var samples = Enumerable.Range(0, 11).ToList();
        var labels =
            "\"name\":\"waybill-s0-api-1\",\"container_label_com_docker_compose_service\":\"api\"";
        using var cadvisor = File.Create(Path.Combine(folder, TrialTelemetry.CadvisorFile));
        using var compressed = new GZipStream(cadvisor, CompressionLevel.Fastest);
        using var json = new StreamWriter(compressed);
        json.Write(
            $$$"""
            {"data":{"result":[
              {"metric":{"__name__":"container_cpu_usage_seconds_total","cpu":"total",{{{labels}}}},"values":[{{{Values(
                second => 40 + (0.5 * second)
            )}}}]},
              {"metric":{"__name__":"container_memory_working_set_bytes",{{{labels}}}},"values":[{{{Values(
                _ => 100 * 1024 * 1024
            )}}}]}]}}
            """
        );

        string Values(Func<int, double> value) =>
            string.Join(
                ',',
                samples.Select(second =>
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"[{(Start / 1000) + second},\"{value(second)}\"]"
                    )
                )
            );
    }

    private static string Time(double second) =>
        At(second).ToString("yyyy-MM-dd HH:mm:ss.fffzz", CultureInfo.InvariantCulture);

    private static IEnumerable<string> Request(
        long ended,
        int milliseconds,
        bool succeeded,
        string phase,
        string tags
    )
    {
        var rest =
            $",{(succeeded ? "true" : "false")},GET,O1,{phase},{(succeeded ? 200 : 502)},{tags},";
        yield return $"http_reqs,{ended},1.000000,{rest}";
        yield return $"http_req_duration,{ended},{milliseconds}.000000,{rest}";
        yield return $"http_req_failed,{ended},{(succeeded ? 0 : 1)}.000000,{rest}";
    }
}
