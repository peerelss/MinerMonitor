using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace MinerMonitor.Services;

public class PingService
{
    public static async Task<bool> CheckAsync(string ip)
    {
        int fail = 0;
        using var ping = new Ping();

        for (int i = 0; i < 10; i++)
        {
            var reply = await ping.SendPingAsync(ip, 1000);
            if (reply.Status != IPStatus.Success)
                fail++;
        }

        return fail < 3;
    }
}