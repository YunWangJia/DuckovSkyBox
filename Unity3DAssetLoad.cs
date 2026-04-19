using Duckov.Quests;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace DuckovSkyBox
{
    public class Unity3DAssetLoad
    {
        //private static string Unity3DFilePath => Path.Combine("Duckov_Data/Mods/DuckovSkyBox/SkyBoxTexture.unity3d");
        private static string Unity3DFilePath = "SkyBoxTexture.unity3d";

        /// <summary>
        /// 同步加载资源
        /// </summary>
        public T LoadSkyBoxAsset<T>(AssetBundle AB, string assetName) where T : UnityEngine.Object
        {

            // 从AssetBundle加载资源
            T asset = AB.LoadAsset<T>(assetName);

            if (asset != null)
            {
                Debug.Log($"成功加载资源: {assetName}");
            }
            else
            {
                Debug.LogError($"加载资源失败: {assetName}");
            }

            return asset;
        }
        public IEnumerator AssetLoad()//Unity3DAssetLoad
        {
            ModBehaviour Unity3Dinstance = ModBehaviour.instance;
            // 获取当前DLL运行的路径
            string assemblyLocation = Assembly.GetExecutingAssembly().Location;
            string bundleDirectory = Path.GetDirectoryName(assemblyLocation);
            string bundlePath = Path.Combine(bundleDirectory, Unity3DFilePath);

            // 强制使用正斜杠（Mac兼容）
            bundlePath = bundlePath.Replace('\\', '/');
            // 在关键位置增加平台信息输出
            Debug.Log($"当前平台：{Application.platform}，资源路径：{bundlePath}");

            // 1. 异步加载AssetBundle（避免阻塞主线程）
            var request = AssetBundle.LoadFromFileAsync(bundlePath);

            //Debug.Log($"开始等待异步加载完成: {Time.realtimeSinceStartup}秒");
            yield return request;

            AssetBundle AB = request.assetBundle;
            if (AB == null)
            {
                Debug.LogError("Error: 异步加载AB文件失败，返回null");
                yield break;
            }
            //Debug.Log($"异步加载完成: {Time.realtimeSinceStartup}秒");//约20秒，主要耗时阶段。

            // 2. 集中管理所有资源信息：资源名称 + 赋值回调（核心优化点）
            // 后期增删改只需修改这个列表，无需改动加载逻辑
            var assetInfos = new List<(string assetName, Action<Material> setMaterial)>
                {
                    // 外星星空
                    ("UnearthlyRed", mat => Unity3Dinstance.UnearthlyRed = mat),
                    ("AllSky_Space_AnotherPlanet", mat => Unity3Dinstance.AllSky_Space_AnotherPlanet = mat),
                    ("PlanetaryEarth", mat => Unity3Dinstance.PlanetaryEarth = mat),
                    //2
                    ("Purple_2K_Resolution", mat => Unity3Dinstance.Purple_2K_Resolution = mat),
                    ("Sb2", mat => Unity3Dinstance.Sb2 = mat),
                    ("skyboxv1_earthfar", mat => Unity3Dinstance.skyboxv1_earthfar = mat),
                    ("skyboxv1_jupiter1", mat => Unity3Dinstance.skyboxv1_jupiter1 = mat),
                    ("skyboxv1_jupiter2", mat => Unity3Dinstance.skyboxv1_jupiter2 = mat),


                    // 晴天
                    ("Cloudymorning", mat => Unity3Dinstance.Cloudymorning = mat),
                    ("DuckovSidedFluffball", mat => Unity3Dinstance.DuckovSidedFluffball = mat),
                    ("CasualDay", mat => Unity3Dinstance.CasualDay = mat),
                    ("DayInTheClouds", mat => Unity3Dinstance.DayInTheClouds = mat),
                    ("Epic_BlueSunset Equirect", mat => Unity3Dinstance.Epic_BlueSunset = mat),
                    ("FluffballDay", mat => Unity3Dinstance.FluffballDay = mat),
                    ("SkyhighFluffycloudField", mat => Unity3Dinstance.SkyhighFluffycloudField = mat),
                    ("SunlessCirruscover", mat => Unity3Dinstance.SunlessCirruscover = mat),

                    // 傍晚
                    ("DuckovSidedMegaSun", mat => Unity3Dinstance.DuckovSidedMegaSun = mat),
                    ("CloudedSunGlow", mat => Unity3Dinstance.CloudedSunGlow = mat),
                    ("DeepDuskEquirect", mat => Unity3Dinstance.DeepDuskEquirect = mat),
                    ("HighFantasy", mat => Unity3Dinstance.HighFantasy = mat),
                    ("MegaSun", mat => Unity3Dinstance.MegaSun = mat),
                    //2
                    ("FS003_Sunset", mat => Unity3Dinstance.FS003_Sunset = mat),


                    // 深夜、星空
                    ("CosmicCoolCloud_Eq", mat => Unity3Dinstance.CosmicCoolCloud_Eq = mat),
                    ("CoriolisNight4k", mat => Unity3Dinstance.CoriolisNight4k = mat),
                    ("AllSky_Night_MoonBurst Equirect", mat => Unity3Dinstance.AllSky_Night_MoonBurstEquirect = mat),
                    //2
                    ("FS017_Night", mat => Unity3Dinstance.FS017_Night = mat)

                };

            // 3. 分帧加载：每帧加载2个资源（可根据性能调整数量）
            int frameLoadCount = 2; // 每帧加载数量，平衡速度与卡顿
            int index = 0;

            while (index < assetInfos.Count)
            {
                // 加载当前帧的资源（最多frameLoadCount个）
                for (int i = 0; i < frameLoadCount && index < assetInfos.Count; i++)
                {
                    var (assetName, setMaterial) = assetInfos[index];
                    Material mat = LoadSkyBoxAsset<Material>(AB, assetName);
                    setMaterial(mat); // 赋值到实例变量
                    index++;
                }
                yield return null; // 每帧结束后让出主线程，避免卡顿
            }

            Debug.Log($"{Unity3DFilePath}：资源异步加载完成!");
            AB.Unload(false); // 卸载包体，保留已加载资源
        }




    }
}
