using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;

namespace myVPN.Common;

public class LocalCache
{
    private static readonly string cacheDir = Environment.CurrentDirectory + "/data/";
    private static readonly string cacheFile = Environment.CurrentDirectory + "/data/myvpn.data";
    private static Dictionary<string,string> data = new();
    private static bool isLoaded = false;

    public static void SetCache(string key, string value)
    {
        if (!data.TryAdd(key, value))
        {
            data[key] = value;
        }
    }

    public static string GetCache(string key) {

        if (!data.TryGetValue(key, out var value))
        {
            return null;
        }
        return value;
    }

    public static void RemoveCache(string key)
    {
        data.Remove(key);
    }

    public static void Load()
    {
        if (isLoaded)
        {
            return;
        }
        isLoaded = true;
        if (!Directory.Exists(cacheDir))
        {
            Directory.CreateDirectory(cacheDir);
        }
        if (!File.Exists(cacheFile))
        {
            return;
        }
        try
        {
            var str = File.ReadAllText(cacheFile);
            data = JsonSerializer.Deserialize<Dictionary<string, string>>(str);
            Console.WriteLine(data);
        }
        catch (Exception)
        {
            MessageBox.Show("加载数据失败");
        }
    }

    public static void Save()
    {
        var str = JsonSerializer.Serialize(data);


        try
        {
            File.WriteAllText(cacheFile, str);
        }
        catch (Exception ex)
        {
            MessageBox.Show("保存数据失败");
            Console.WriteLine(ex);
            
        }

    }
}
