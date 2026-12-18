using System.Diagnostics;

// Usage: Bench <url> <apiKey> <totalRequests> <concurrency>
var url = args[0];
var key = args[1];
var total = int.Parse(args[2]);
var conc = int.Parse(args[3]);

using var http = new HttpClient(new SocketsHttpHandler { MaxConnectionsPerServer = conc });
http.DefaultRequestHeaders.Add("X-Api-Key", key);

async Task<(double[] times, int errors)> Run(int n)
{
    var times = new double[n];
    var next = -1;
    var errors = 0;
    var workers = Enumerable.Range(0, conc).Select(_ => Task.Run(async () =>
    {
        while (true)
        {
            var i = Interlocked.Increment(ref next);
            if (i >= n) break;
            var sw = Stopwatch.StartNew();
            var r = await http.GetAsync(url);
            await r.Content.ReadAsByteArrayAsync();
            sw.Stop();
            if (!r.IsSuccessStatusCode) Interlocked.Increment(ref errors);
            times[i] = sw.Elapsed.TotalMilliseconds;
        }
    })).ToArray();
    await Task.WhenAll(workers);
    return (times, errors);
}

await Run(500);                                   // warm-up, not measured
var wall = Stopwatch.StartNew();
var (t, err) = await Run(total);
wall.Stop();

Array.Sort(t);
double P(double p) => t[(int)(p * (t.Length - 1))];
Console.WriteLine($"mean={t.Average():F2}ms p50={P(0.50):F2}ms p95={P(0.95):F2}ms p99={P(0.99):F2}ms rps={total / wall.Elapsed.TotalSeconds:F0} errors={err}");
