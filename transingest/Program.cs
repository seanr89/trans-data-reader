using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using CsvHelper;
using CsvHelper.Configuration;

class Program
{
    static async Task Main(string[] args)
    {
        var stopwatch = Stopwatch.StartNew();
        string apiUrl = "http://localhost:8080/api/transactions/batch";
        string csvPath = "./large_transactions.csv";

        Console.WriteLine($"Starting ingestion from {csvPath} using CsvHelper and HTTP API...");

        using var httpClient = new HttpClient();

        try
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = "|",
                HasHeaderRecord = true,
                MissingFieldFound = null
            };

            using var reader = new StreamReader(csvPath);
            using var csv = new CsvReader(reader, config);

            // Read header
            await csv.ReadAsync();
            csv.ReadHeader();

            // Batch size for posting to API
            const int BatchSize = 10_000;
            var batch = new List<object>(BatchSize);

            int rowCount = 0;
            while (await csv.ReadAsync())
            {
                var transaction = new
                {
                    TransactionId = csv.GetField<Guid>(0),
                    AccountId = csv.GetField<Guid>(1),
                    TransactionDate = csv.GetField<string>(2)!,
                    TransactionType = csv.GetField<string>(3)!,
                    TransactionCurrency = csv.GetField<string>(4)!,
                    TransactionAmount = csv.GetField<decimal>(5),
                    TransactionNarrative = csv.GetField<string>(6)!,
                    ReversalIndicator = csv.GetField<string>(7)!,
                    MID = csv.GetField<string>(8)!,
                    CardType = csv.GetField<string>(9)!,
                    MCC = csv.GetField<string>(10)!,
                    Narrative = string.Empty
                };

                batch.Add(transaction);
                rowCount++;

                if (batch.Count >= BatchSize)
                {
                    await PostBatchAsync(httpClient, apiUrl, batch);
                    Console.WriteLine($"Committed batch of {BatchSize} rows. Total processed: {rowCount:N0}");
                    batch.Clear();
                }
            }

            // Commit remaining
            if (batch.Count > 0)
            {
                await PostBatchAsync(httpClient, apiUrl, batch);
                Console.WriteLine($"Committed final batch of {batch.Count} rows. Total processed: {rowCount:N0}");
            }
            stopwatch.Stop();

            Console.WriteLine($"Import complete!");
            Console.WriteLine($"Processed {rowCount:N0} rows in {stopwatch.Elapsed.TotalSeconds:F2} seconds.");
            if (stopwatch.Elapsed.TotalSeconds > 0)
            {
                Console.WriteLine($"Throughput: {rowCount / stopwatch.Elapsed.TotalSeconds:N0} rows/sec");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }

    static async Task PostBatchAsync(HttpClient client, string url, List<object> batch)
    {
        var response = await client.PostAsJsonAsync(url, batch);
        response.EnsureSuccessStatusCode();
    }
}
