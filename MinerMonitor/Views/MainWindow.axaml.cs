using System;
using Avalonia.Controls;
using Avalonia.Threading;
using MinerMonitor.ViewModels;

namespace MinerMonitor.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer;
    private readonly MainWindowViewModel _viewModel;
    public MainWindow()
    {
        
        InitializeComponent();
        _viewModel = new MainWindowViewModel();
        DataContext = _viewModel;

        // 启动立即执行一次
        _viewModel.RefreshCommand.Execute().Subscribe();

        // 定时器：5 分钟
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(5)
        };

        _timer.Tick += (_, _) =>
        {
            // ReactiveUI 推荐写法
            _viewModel.RefreshCommand.Execute().Subscribe();
        };

        _timer.Start();
    }
    
}