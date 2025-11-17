using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using myVPN.Common;
using myVPN.api.login;
using myVPN.api.subscribe;
using myVPN.api.user;
using Windows.ApplicationModel.Contacts;

namespace myVPN.api;

/// <summary>
/// api 请求工具
/// </summary>
public class ApiClient
{
    public static readonly string Website = "http://8.218.243.125:8848";
    private static readonly string BaseHost = Website + "/api/v1/";

    public static async Task<TValue> Request<TValue>(HttpMethod method,string path, Dictionary<string,string> data)
    {
        var client = new HttpClient();
        var form = new HttpRequestMessage
        {
            Method = method,
            RequestUri = new Uri(BaseHost + path)
        };
        if (path.Trim().StartsWith("http"))
        {
            form.RequestUri = new Uri(path);
        }
        var token = LocalCache.GetCache("authData");
        if (token != null)
        {
            form.Headers.Add("Authorization", token);
        }
        

        if(method != HttpMethod.Get)
        {
            form.Content = new StringContent(JsonSerializer.Serialize(data), Encoding.UTF8, "application/json");
        }

        var res = await client.SendAsync(form);

        var resData = await res.Content.ReadAsStringAsync();

        var type = typeof(TValue);
        if (type == typeof(string))
        {
            return (TValue)(object)resData;
        }

        var dataObj = JsonSerializer.Deserialize<TValue>(resData);
        if (dataObj == null || res.StatusCode != HttpStatusCode.OK)
        {
            var prop = dataObj.GetType().GetProperty("Message");
            if (prop != null)
            {
                var message = prop?.GetValue(dataObj);
                if (message != null)
                {
                    throw new Exception(message.ToString());
                }
            }
            
            throw new Exception("网络请求失败，请稍后重试");
        }
        return dataObj;
    }

    public static Task<TValue> Get<TValue>(string path)
    {
        return Request<TValue>(HttpMethod.Get, path, new Dictionary<string, string>());
    }

    public static Task<TValue> Post<TValue>(string path, Dictionary<string, string> data)
    {
        return Request<TValue>(HttpMethod.Post, path, data);
    }

    public static Task<TValue> Put<TValue>(string path, Dictionary<string, string> data)
    {
        return Request<TValue>(HttpMethod.Put, path, data);
    }

    public static Task<TValue> Delete<TValue>(string path, Dictionary<string, string> data)
    {
        return Request<TValue>(HttpMethod.Delete, path, data);
    }

    /// <summary>
    /// 登录
    /// </summary>
    /// <param name="form"></param>
    /// <returns>LoginResponse</returns>
    public static Task<LoginResponse> Login(Dictionary<string, string> form)
    {
        return Post<LoginResponse>("passport/auth/login", form);
    }

    /// <summary>
    /// 获取订阅信息
    /// </summary>
    /// <returns>SubscribeResponse</returns>
    public static Task<SubscribeResponse> GetSubscirb()
    {
        return Get<SubscribeResponse>("user/getSubscribe");
    }

    public static Task<UserInfoResponse> GetUserInfo()
    {
        return Get<UserInfoResponse>("user/info");
    }
    /// <summary>
    /// 使用订阅链接获取节点信息
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static Task<string> GetNodes(string url)
    {
        return Get<string>(url);
    }
}
