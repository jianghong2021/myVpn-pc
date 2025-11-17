using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using myVPN.api;
using myVPN.Common;
using myVPN.Manager;
using myVPN.ViewModels;
using ServiceLib.Helper;
using ServiceLib.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static MaterialDesignThemes.Wpf.Theme.ToolBar;

namespace myVPN.Views;

/// <summary>
/// NodesMainWindow.xaml 的交互逻辑
/// </summary>
public partial class NodesMainWindow : Window
{
    private readonly NodesMainModel appModel;
    private readonly MainWindowViewModel serverModel;

    private bool restarting = false;

    public NodesMainWindow()
    {
        InitializeComponent();
        Closing += MainWindow_Closing;
        serverModel = new MainWindowViewModel(UpdateViewHandler);
        appModel = new NodesMainModel();

        DataContext = appModel;

        nodesBox.ItemsSource = appModel.ProfileItems;

        startServerBtn.MouseLeftButtonUp += StartServerBtn_MouseLeftButtonUp;
        startServerBtnBg.MouseLeftButtonUp += StartServerBtn_MouseLeftButtonUp;

        InitData();
    }


    private void InitData()
    {
        LocalCache.Load();

        var token = LocalCache.GetCache("token");
        if (token == null)
        {
            return;
        }
        appModel.IsLogined = true;

        //加载订阅
        LoadSubscribe();
    }

    private async void LoadSubscribe()
    {
        appModel.LastRefreshNodes = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        try
        {
            //加载用户
            var userRes = await ApiClient.GetUserInfo();
            if (userRes != null)
            {
                appModel.UserInfo = userRes.Data;
            }
            //订阅信息
            var subscribeRes = await ApiClient.GetSubscirb();
            if(subscribeRes == null)
            {
                return;
            }
            appModel.Subscribe = subscribeRes.Data;
            //节点信息
            var nodesRes = await ApiClient.GetNodes(subscribeRes.Data.SubscribeUrl);
            if(!nodesRes.IsNullOrEmpty())
            {
                appModel.ProfileItems.Clear();
                await serverModel.SetNodesWithString(nodesRes);
                var nodes = await AppManager.Instance.ProfileItems("");
                var hasActiveNode = false;
                for(var i=0;i< nodes.Count;i++ )
                {
                    var n = nodes[i];
                    if (!hasActiveNode || AppManager.Instance.Config.IndexId == n.IndexId)
                    {
                        hasActiveNode = true;
                        n.Selected = true;
                        nodesBox.SelectedIndex = i;
                    }
                    appModel.ProfileItems.Add(n);
                }
                if (!hasActiveNode && nodes.Count>0)
                {
                    appModel.ProfileItems[0].Selected = true;
                    nodesBox.SelectedIndex = 0;
                    await ConfigHandler.SetDefaultServerIndex(AppManager.Instance.Config,nodes[0].IndexId);
                }
            }
        }
        catch (Exception ex) {
            MessageBox.Show(ex.Message);
        }
    }

    /// <summary>
    /// 登录
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private async void LoginForm_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!appModel.LoginEnable)
        {
            return;
        }
        var userName = loginName.Text.Trim();
        var userPassword = loginPassword.Password.Trim();
        if (userName.Equals("")|| userPassword.Equals(""))
        {
            MessageBox.Show("请输入账号或密码");
            return;
        }
        var form = new Dictionary<string, string>();
        form["email"] = userName;
        form["password"] = userPassword;
        appModel.LoginEnable = false;

        await LoginSubmit(form);


    }

    private async Task LoginSubmit(Dictionary<string, string> form)
    {
        try
        {
            var res = await ApiClient.Login(form);

            Dispatcher.Invoke(new Action(() =>
            {
                appModel.LoginEnable = true;
                appModel.IsLogined = true;

            }));

            LocalCache.SetCache("token", res.Data.Token);
            LocalCache.SetCache("authData", res.Data.AuthData);
            LocalCache.Save();

            LoadSubscribe();
        }
        catch (Exception ex) {
            Dispatcher.Invoke(new Action(() =>
            {
                appModel.LoginEnable = true;

            }));
            Console.WriteLine(ex);
            MessageBox.Show(ex.Message);
        }
    }

    /// <summary>
    /// 退出账号
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void Label_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        appModel.IsLogined = false;
        LocalCache.RemoveCache("token");
        LocalCache.RemoveCache("authData");
        LocalCache.Save();
    }

    private void Label_MouseLeftButtonDown_1(object sender, MouseButtonEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = ApiClient.Website,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法打开链接: {ex.Message}");
        }
    }

    private async Task AddServerViaClipboardAsync()
    {
        var clipboardData = WindowsUtils.GetClipboardData();
        if (clipboardData.IsNotEmpty() && serverModel != null)
        {
            await serverModel.AddServerViaClipboardAsync(clipboardData);
        }
    }

    private async Task<bool> UpdateViewHandler(EViewAction action, object? obj)
    {
        switch (action)
        {
            case EViewAction.AddServerViaClipboard:
                await AddServerViaClipboardAsync();
                break;
        }
        return await Task.FromResult(true);
    }

    public void ShowHideWindow(bool? blShow)
    {
        var bl = blShow ?? !AppManager.Instance.Config.UiItem.ShowInTaskbar;
        if (bl)
        {
            this?.Show();
            if (this?.WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            this?.Activate();
            this?.Focus();
            
        }
        else
        {
            this?.Hide();
            
                
        }
        AppManager.Instance.Config.UiItem.ShowInTaskbar = bl;
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        ShowHideWindow(false);
    }

    private async void TestServerAvailability()
    {
        var item = await ConfigHandler.GetDefaultServer(AppManager.Instance.Config);
        if (item == null)
        {
            return;
        }

        item.DelayVal = ResUI.Speedtesting;
        item.Selected = true;
        appModel.UpdateNode(item);

        appModel.RunningServerDisplay = ResUI.Speedtesting;

        var msg = await Task.Run(ConnectionHandler.RunAvailabilityCheck);
        appModel.RunningServerDisplay = msg;

        item.DelayVal = msg;
        item.Selected = true;
        appModel.UpdateNode(item);
    }

    private async Task StartServer()
    {
        await serverModel.StartService();
        TestServerAvailability();
        appModel.Running = true;
        myNotifyIcon.ToolTipText = "MyVPN: 已启动";
        myNotifyIcon.IconSource = BitmapFrame.Create(new Uri($"pack://application:,,,/Resources/NotifyIcon{2}.ico", UriKind.RelativeOrAbsolute));
        Application.Current.MainWindow.Icon = BitmapFrame.Create(new Uri($"pack://application:,,,/Resources/NotifyIcon{2}.ico", UriKind.RelativeOrAbsolute));
    }

    private async Task StopServer()
    {
        await serverModel.StopService();
        appModel.Running = false;
        myNotifyIcon.ToolTipText = "MyVPN: 已停止";
        myNotifyIcon.IconSource = BitmapFrame.Create(new Uri($"pack://application:,,,/Resources/NotifyIcon{1}.ico", UriKind.RelativeOrAbsolute));
        Application.Current.MainWindow.Icon = BitmapFrame.Create(new Uri($"pack://application:,,,/Resources/NotifyIcon{1}.ico", UriKind.RelativeOrAbsolute));
    }

    /// <summary>
    /// 启动服务
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private async void StartServerBtn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var token = LocalCache.GetCache("token");
        if (token.IsNullOrEmpty())
        {
            // 未登录
            mainUiTabs.SelectedIndex = 2;
            return;
        }
        if (appModel.ProfileItems.Count == 0)
        {
            MessageBox.Show("没有可用节点，请检查套餐订阅信息");
            return;
        }
        if (appModel.Connecting)
        {
            return;
        }
        appModel.Connecting = true;
        try
        {
            if (appModel.Running)
            {
                await StopServer();
            }
            else
            {
                await StartServer();
            }

        }
        catch (Exception ex)
        {
            appModel.Running = false;
            MessageBox.Show(ex.Message);
        }
        finally
        {
            appModel.Connecting = false;
        }
    }

    private async void MenuItem_Click(object sender, RoutedEventArgs e)
    {
        myNotifyIcon.Visibility = Visibility.Hidden;
        await serverModel.StopService();
        myNotifyIcon.Dispose();
        //Environment.Exit(0);
        Application.Current.Shutdown();
    }

    private void MenuItem_Click_1(object sender, RoutedEventArgs e)
    {
        ShowHideWindow(true);
    }

    private void CancelSetNode(object sender, RoutedEventArgs e)
    {
        
    }

    private async void SetCurrentNode(object sender, RoutedEventArgs e)
    {
        if (restarting)
        {
            return;
        }
        var checkEl = (RadioButton)sender;
        var index = nodesBox.SelectedIndex;
        if (index < 0)
        {
            return;
        }
        var node = appModel.ProfileItems[index];
        if (node==null)
        {
            return;
        }
        if (AppManager.Instance.Config.IndexId == node.IndexId)
        {
            return;
        }

        restarting = true;
        checkEl.IsEnabled = false;

        var temp = new ArrayList();
        for (var i = 0; i < appModel.ProfileItems.Count; i++)
        {
            
            if (appModel.ProfileItems[i].Selected)
            {
                appModel.ProfileItems[i].Selected = false;
            }
            else if (appModel.ProfileItems[i].IndexId == node.IndexId)
            {
                appModel.ProfileItems[i].Selected = true;
            }
            temp.Add(appModel.ProfileItems[i]);
        }
        appModel.ProfileItems.Clear();
        foreach (var item in temp)
        {
            appModel.ProfileItems.Add((ProfileItem)item);
        }
        await ConfigHandler.SetDefaultServerIndex(AppManager.Instance.Config, node.IndexId);
        TestServerAvailability();
        //如果已经启动，则重启
        if (appModel.Running)
        {
            await StopServer();
            await StartServer();
        }

        restarting = false;
        checkEl.IsEnabled = true;
    }

    private void TabChange(object sender, EventArgs e) {
        var index = ((TabControl)sender).SelectedIndex;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(index != 1 || appModel.LastRefreshNodes == 0 || now - appModel.LastRefreshNodes < 60 * 30)
        {
            return;
        }
        LoadSubscribe();
    }
}
