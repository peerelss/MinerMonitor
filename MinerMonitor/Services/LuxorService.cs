namespace MinerMonitor.Services;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public class LuxorService
{
    private readonly string _watcherToken = "watcher-cfabb00ab508bff0db810c5f1c92a003";
    private readonly int _progressiveUserId = 1174665;

    private readonly HttpClient _client;

    public LuxorService()
    {
        _client = new HttpClient();

        // Headers
        _client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("*/*")
        );
        _client.DefaultRequestHeaders.Add("accept-language", "en-US,en;q=0.9,zh-CN;q=0.8,zh;q=0.7");
        _client.DefaultRequestHeaders.Add("origin", "https://app.luxor.tech");
        _client.DefaultRequestHeaders.Add("referer", $"https://app.luxor.tech/en/views/watcher?token={_watcherToken}");
        _client.DefaultRequestHeaders.Add("user-agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36");
        _client.DefaultRequestHeaders.Add("x-lux-watcher-token", _watcherToken);
        _client.DefaultRequestHeaders.Add("x-trpc-source", "nextjs-react");
        _client.DefaultRequestHeaders.Add("trpc-accept", "application/jsonl");
    }

    public async Task<List<JsonElement>?> FetchDataAsync()
    {
        string url =
            "https://app.luxor.tech/api/trpc/pool.watcher.getHashrate,pool.watcher.getHashrate,pool.watcher.getActiveMiners,pool.watcher.getEfficiency,pool.watcher.getUptime,pool.watcher.getPendingBalance,pool.watcher.getRevenue,pool.watcher.getHashrateAndEfficiencyHistory,pool.watcher.getWorkers,pool.watcher.incrementWatcherViewCount?batch=1";

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long dateRangeStart = now - 15 * 3600; // 15 hours ago
        long dateRangeEnd = now;

        // 构造 payload
        var dataPayload = new Dictionary<string, object>
        {
            ["0"] = new
            {
                json = new { progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1, lastSeconds = 300 }
            },
            ["1"] = new
            {
                json = new
                {
                    progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1, lastSeconds = 86400
                }
            },
            ["2"] = new
            {
                json = new { progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1, lastSeconds = 300 }
            },
            ["3"] = new
            {
                json = new { progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1, lastSeconds = 300 }
            },
            ["4"] = new
            {
                json = new
                {
                    progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1, lastSeconds = 86400
                }
            },
            ["5"] = new { json = new { progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1 } },
            ["6"] = new
            {
                json = new
                {
                    progressiveUserIds = new[] { _progressiveUserId }, currencyProfile = 1, lastSeconds = 86400
                }
            },
            ["7"] = new
            {
                json = new
                {
                    progressiveUserIds = new[] { _progressiveUserId },
                    currencyProfile = 1,
                    dateRange = new
                    {
                        startDate = new { seconds = dateRangeStart.ToString(), nanos = 0 },
                        endDate = new { seconds = dateRangeEnd.ToString(), nanos = 0 }
                    },
                    granularityMinutes = 5
                }
            },
            ["8"] = new
            {
                json = new
                {
                    currencyProfile = 1,
                    progressiveUserIds = new[] { _progressiveUserId },
                    pagination = new { pageNumber = 1, pageSize = 10 },
                    lastSeconds = 900,
                    filter = new { name = "", status = 1, sorting = new { id = "workername", desc = false } }
                }
            },
            ["9"] = new { json = new { } }
        };

        try
        {
            var content = new StringContent(JsonSerializer.Serialize(dataPayload), Encoding.UTF8, "application/json");
            var response = await _client.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            var responseText = await response.Content.ReadAsStringAsync();

            // Luxor 返回 jsonl，每行一个 JSON
            var lines = responseText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var parsedResults = new List<JsonElement>();
            foreach (var line in lines)
            {
                var json = JsonSerializer.Deserialize<JsonElement>(line);
                parsedResults.Add(json);
            }

            // --- 示例: 提取 Active Miners ---
            var activeMinersResult = parsedResults[2]; // pool.watcher.getActiveMiners
            int activeMinersCount = 0;
            try
            {
                activeMinersCount = activeMinersResult
                    .GetProperty("result")
                    .GetProperty("data")
                    .GetProperty("json")[2][0][0]
                    .GetProperty("activeMiners").GetInt32();
                Console.WriteLine($"Active Miners: {activeMinersCount}");
            }
            catch
            {
                Console.WriteLine("Failed to extract active miners");
            }

            return parsedResults;
        }
        catch (HttpRequestException e)
        {
            Console.WriteLine($"Request error: {e.Message}");
            return null;
        }
    }

    public static (int activeCount, double activeHashrate) GetActiveMinerAndHashrate(List<JsonElement> data)
    {
        int activeMiners = -1;
        double hrPh = -1.1;
        foreach (var element in data)
        {
            if (element.TryGetProperty("json", out JsonElement jsonProp))
            {
                // jsonProp 可能是数组或对象
                if (jsonProp.ValueKind == JsonValueKind.Array)
                {
                    int index = 0;
                    foreach (var item in jsonProp.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var level2 in item.EnumerateArray())
                            {
                                if (level2.ValueKind != JsonValueKind.Array)
                                    continue;

                                foreach (var obj in level2.EnumerateArray())
                                {
                                    if (obj.ValueKind != JsonValueKind.Object)
                                        continue;

                                    if (obj.TryGetProperty("activeMiners", out var am))
                                    {
                                        activeMiners = am.GetInt32();
                                    }

                                    if (obj.TryGetProperty("hashrateLastPeriod", out var am1))
                                    {
                                        string hrStr = am1.GetString();

                                        // 用 double 即可（PH/s 精度足够）
                                        double hrPh_t = double.Parse(hrStr)
                                                        / 1_000_000_000_000_000;
                                        if (hrPh_t > hrPh)
                                        {
                                            hrPh = hrPh_t;
                                        }

                                    }
                                }
                            }
                        }

                        index++;
                    }
                }
            }
        }

        return (activeMiners, hrPh);
    }
}