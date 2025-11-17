using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using Humanizer;
using ServiceLib.Models;
using myVPN.api.subscribe;
using myVPN.api.user;

namespace myVPN.ViewModels;

/// <summary>
/// 主界面数据模型
/// </summary>
internal class NodesMainModel : INotifyPropertyChanged
{
    private readonly string[] _connectBtn = { "#66249BF6", "#66F62442" };
    private readonly string[] __connectBtnIcons = ["pack://application:,,,/Resources/icon/connected.png", "pack://application:,,,/Resources/icon/disconnect.png"];

    private bool _running = false;
    private bool _connecting = false;

    private bool _loginEnable = true;

    private bool _isLogined = false;

    public long LastRefreshNodes = 0;

    //订阅信息
    private SubscribeData _subscribeData;
    //用户信息
    private UserInfoResponseData _userInfo;
    //节点信息
    public IObservableCollection<ProfileItem> ProfileItems { get; } = new ObservableCollectionExtended<ProfileItem>();
    //服务运行信息
    private string _RunningServerDisplay;

    public bool AppQuit = false;


    public event PropertyChangedEventHandler PropertyChanged;
    private void OnPropertyChanged(string property)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }

    /// <summary>
    /// 是否运行中---s
    /// </summary>
    public bool Running
    {
        get => _running;
        set
        {
            _running = value;
            OnPropertyChanged("Running");
            OnPropertyChanged("ConnectIconColor");
            OnPropertyChanged("ConnectText");
            OnPropertyChanged("ConnectIcon");

        }
    }

    public bool Connecting
    {
        get => _connecting;
        set
        {
            _connecting = value;
            OnPropertyChanged("Connecting");
            OnPropertyChanged("ConnectText");
        }
    }

    /// <summary>
    /// 连接图标颜色
    /// </summary>
    public string ConnectIconColor
    {
        get
        {
            if (_running)
            {
                return _connectBtn[0];
            }
            else
            {
                return _connectBtn[1];
            }
        }
    }

    /// <summary>
    /// 连接图标颜色
    /// </summary>
    public string ConnectIcon
    {
        get
        {
            if (_running)
            {
                return __connectBtnIcons[0];
            }
            else
            {
                return __connectBtnIcons[1];
            }
        }
    }

    public string ConnectText
    {
        get
        {
            if (_connecting)
            {
                return "请稍后...";
            }else if (_running)
            {
                return "已连接";
            }
            else
            {
                return "未连接";
            }
        }
    }

    public bool LoginEnable
    {
        get => _loginEnable;
        set {
            _loginEnable = value;
            OnPropertyChanged("LoginEnable");
        }
    }
    /// <summary>
    /// 是否登录
    /// </summary>
    public bool IsLogined
    {
        get => _isLogined;
        set
        {
            _isLogined = value;
            OnPropertyChanged("IsLogined");
            OnPropertyChanged("UserInfoPanelVisible");
            OnPropertyChanged("LoginPanelVisible");
        }
    }
    /// <summary>
    /// 显示用户信息
    /// </summary>
    public string UserInfoPanelVisible => _isLogined ? "Visible" : "Hidden";

    /// <summary>
    /// 显示登录表单
    /// </summary>
    public string LoginPanelVisible => _isLogined ? "Hidden" : "Visible";


    public SubscribeData Subscribe
    {
        get => _subscribeData;
        set {
            _subscribeData = value;
            OnPropertyChanged("Subscribe");
            OnPropertyChanged("SubscribeExpired");
        }
    }

    public string SubscribeExpired {

        get
        {
            if (_subscribeData == null)
            {
                return "-";
            }
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var exp = _subscribeData.ExpiredAt - timestamp;
            if (exp <= 0)
            {
                return "已过期";
            }
            var remaining = TimeSpan.FromSeconds(exp);
            return remaining.Humanize();
        }
    }

    public UserInfoResponseData UserInfo
    {
        get => _userInfo;
        set
        {
            _userInfo = value;
            OnPropertyChanged("UserInfo");
        }
    }

    public string RunningServerDisplay
    {
        get => _RunningServerDisplay;
        set
        {
            _RunningServerDisplay = value;
            OnPropertyChanged("RunningServerDisplay");
        }
    }

    public void UpdateNode(ProfileItem node)
    {
        var temp = new ArrayList();
        for (var i = 0; i < ProfileItems.Count; i++)
        {

            if (node.IndexId == ProfileItems[i].IndexId)
            {
                ProfileItems[i] = node.CopyObjectReflection(node);
            }
            temp.Add(ProfileItems[i]);
        }
        ProfileItems.Clear();
        foreach (var item in temp)
        {
            ProfileItems.Add((ProfileItem)item);
        }
    }
}
