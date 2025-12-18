using System;
using System.Reactive;
using System.Threading.Tasks;
using Avalonia.Media;
using MinerMonitor.Services;
using ReactiveUI;
using ManagedBass;
using System.Media;

namespace MinerMonitor.ViewModels;
using NAudio.Wave;
public class MainWindowViewModel : ViewModelBase
{
    private readonly SoundPlayer _alarmPlayer;
    public string Ip { get; } = "100.88.16.1";

    private string _lastUpdateTime = "--";

    public string LastUpdateTime
    {
        get => _lastUpdateTime;
        set => this.RaiseAndSetIfChanged(ref _lastUpdateTime, value);
    }

    private int _activeMiners;

    public int ActiveMiners
    {
        get => _activeMiners;
        set => this.RaiseAndSetIfChanged(ref _activeMiners, value);
    }

    private double _hashratePh;

    public double HashratePh
    {
        get => _hashratePh;
        set => this.RaiseAndSetIfChanged(ref _hashratePh, value);
    }

    private string _ipStatus = "未知";

    public string IpStatus
    {
        get => _ipStatus;
        set => this.RaiseAndSetIfChanged(ref _ipStatus, value);
    }

    private IBrush _ipStatusColor = Brushes.Gray;

    public IBrush IpStatusColor
    {
        get => _ipStatusColor;
        set => this.RaiseAndSetIfChanged(ref _ipStatusColor, value);
    }

    private string _minerStatus = "未知";

    public string MinerStatus
    {
        get => _minerStatus;
        set => this.RaiseAndSetIfChanged(ref _minerStatus, value);
    }

    private IBrush _minerStatusColor = Brushes.Gray;

    public IBrush MinerStatusColor
    {
        get => _minerStatusColor;
        set => this.RaiseAndSetIfChanged(ref _minerStatusColor, value);
    }

    // 👉 Reactive Command
    public ReactiveCommand<Unit, Unit> RefreshCommand { get; }

    public MainWindowViewModel()
    {
        RefreshCommand = ReactiveCommand.CreateFromTask(RefreshAsync);
    }

    private async Task RefreshAsync()
    {
        LastUpdateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        bool online = await PingService.CheckAsync(Ip);
        SetIpStatus(online);
        var fetcher = new LuxorService();
        var result = await fetcher.FetchDataAsync();
        var (ac, ah) = LuxorService.GetActiveMinerAndHashrate(result);
        ActiveMiners = ac;
        HashratePh = Math.Round(ah, 3);
        if (!online)
        {
            try
            {
                var audioFile = new AudioFileReader("Assets/alarm.wav");
                var outputDevice = new WaveOutEvent();
                outputDevice.Init(audioFile);
                outputDevice.Play();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"播放报警音失败: {ex.Message}");
            }
        }
      

        SetMinerStatus(ac);
    }

    private void SetIpStatus(bool online)
    {
        IpStatus = online ? "在线" : "离线";
        IpStatusColor = online ? Brushes.LimeGreen : Brushes.Red;
    }

    private void SetMinerStatus(int ac)
    {
        if (ac >= 1006)
        {
            MinerStatus = "正常";
            MinerStatusColor = Brushes.LimeGreen;
        }
        else if (ac > 900)
        {
            MinerStatus = "警告";
            MinerStatusColor = Brushes.Gold;
        }
        else
        {
            MinerStatus = "异常";
            MinerStatusColor = Brushes.Red;
        }
    }
}