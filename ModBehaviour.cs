using System;
using System.IO;
using Duckov.Modding;
using Duckov.UI;
using Duckov.Utilities;
using ItemStatsSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;
using Duckov.Weathers;
using System.Reflection;
using static NodeCanvas.DialogueTrees.LocalizedMultipleChoiceNode;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine.Rendering.LookDev;
using Duckov;
using System.Runtime.CompilerServices;


namespace DuckovSkyBox
{

    public class ModBehaviour : Duckov.Modding.ModBehaviour
    {
        public static ModBehaviour instance;
        public static Unity3DAssetLoad Unity3DInstance;

        //外星球
        public Material UnearthlyRed;
        public Material AllSky_Space_AnotherPlanet;
        public Material PlanetaryEarth;
        //2
        public Material Purple_2K_Resolution;
        public Material Sb2;
        public Material skyboxv1_earthfar;
        public Material skyboxv1_jupiter1;
        public Material skyboxv1_jupiter2;

        private List<int> _planet = new List<int>();

        //晴天
        public Material Cloudymorning;
        public Material DuckovSidedFluffball;
        public Material CasualDay;
        public Material DayInTheClouds;
        public Material Epic_BlueSunset;//Epic_BlueSunset Equirect
        public Material FluffballDay;
        public Material SkyhighFluffycloudField;
        public Material SunlessCirruscover;
        private List<int> _sunnyDay = new List<int>();


        //傍晚
        public Material DuckovSidedMegaSun;
        public Material CloudedSunGlow;
        public Material DeepDuskEquirect;
        public Material HighFantasy;
        public Material MegaSun;
        //2
        public Material FS003_Sunset;

        private List<int> _evening = new List<int>();

        //深夜、星空
        public Material CosmicCoolCloud_Eq;
        public Material CoriolisNight4k;
        public Material AllSky_Night_MoonBurstEquirect;//AllSky_Night_MoonBurst Equirect
        //2
        public Material FS017_Night;

        private List<int> _lateAtNight = new List<int>();




        //public Material initialSkybox;

        //[Tooltip("目标天空盒材质")]
        public Material targetSkybox;
        //[Tooltip("淡出+淡入的总时间（秒）")]
        public float totalDuration = 4f;

        private enum FadeState { None, FadingOut, Switching, FadingIn }
        private FadeState currentState = FadeState.None;

        // 存储曝光度参数
        private float originalExposure; // 源天空盒初始曝光度
        private float targetExposure;   // 目标天空盒最终曝光度
        private float currentExposure;  // 当前曝光度（插值用）

        private float fadeProgress; // 过渡进度（0→1）
        private Material originalSkybox; // 源天空盒

        private float defaultExp = 1.4f;//默认亮度，鸭科夫因为有滤镜的原因。所以想要提高亮度才能到达正常亮度。
        private Color32 defaultColor = new Color32(128, 128, 128, 255);

        private bool TheSkyHasChanged = false;
        private bool StartLoadingMap = false;


        void Awake()
        {
            Debug.Log("DuckovSkyBox Loaded!!!");
        }
        void Start()
        {
            // 确保只存在一个实例（单例模式常用写法）
            if (instance == null)
            {
                instance = this; // 将当前实例赋值给静态变量
            }
            if(Unity3DInstance == null)
            {
                Unity3DInstance = new Unity3DAssetLoad();
            }
            StartCoroutine(Unity3DInstance.AssetLoad());
            
        }
        void Update()
        {
            //if (Input.GetKeyDown(KeyCode.Keypad1))
            //{
            //    Debug.Log("按下了【小键盘1】");
            //    ApplySkyboxToCurrentScene(2);
            //}
            //if (Input.GetKeyDown(KeyCode.Keypad2))
            //{
            //    Debug.Log("按下了【小键盘2】");
            //    ApplySkyboxToCurrentScene(3);
            //}
            //if (Input.GetKeyDown(KeyCode.Keypad3))
            //{
            //    Debug.Log("按下了【小键盘3】");
            //    ApplySkyboxToCurrentScene(4);
            //}
            //if (Input.GetKeyDown(KeyCode.Keypad4))
            //{
            //    Debug.Log("按下了【小键盘4】");
            //    ApplySkyboxToCurrentScene(1);
            //}
            //if (Input.GetKey(KeyCode.Keypad5))
            //{
            //    string currentSceneName = SceneManager.GetActiveScene().name;//获取当前场景名称
            //    Debug.Log($"当前地图：【{currentSceneName}】");
                
            //}
            //if (Input.GetKeyDown(KeyCode.Keypad0))
            //{
            //    Debug.Log($"当前游戏时间：{GameClock.TimeOfDay.Days} 天 {GameClock.TimeOfDay.Hours:D2}:{GameClock.TimeOfDay.Minutes:D2}:{GameClock.TimeOfDay.Seconds:D2}");
            //    Debug.Log($"取已游玩游戏时间：{GameClock.Now.Days} 天 {GameClock.Now.Hours:D2}:{GameClock.Now.Minutes:D2}:{GameClock.Now.Seconds:D2}");
            //    Debug.Log($"现在小时：{GameClock.Hour} 点！");
            //    string weatherName = GetWeatherName(WeatherManager.GetWeather());
            //    Debug.Log($"现在天气：{weatherName}");
            //}StartLoadingMap
            if(LevelManager.LevelInitializing && !StartLoadingMap)
            {
                StartLoadingMap = true;
                Invoke("DelayDetection", 3f);
            }
            int currentHour = GameClock.Hour;
            int phase = (int)WeatherManager.GetWeather();
            if (currentHour == 22 && !TheSkyHasChanged)//0~23
            {
                TheSkyHasChanged = true;
                
                if (phase == 3 || phase == 4)//风暴
                {
                    ApplySkyboxToCurrentScene(1);
                }
                else
                {
                    ApplySkyboxToCurrentScene(4);
                }
            }
            else if(currentHour == 18 && !TheSkyHasChanged)
            {
                TheSkyHasChanged = true;
                if (phase == 3 || phase == 4)//风暴
                {
                    ApplySkyboxToCurrentScene(1);
                }
                else
                {
                    ApplySkyboxToCurrentScene(3);
                }
            }
            else if(currentHour == 6 && !TheSkyHasChanged)
            {
                TheSkyHasChanged = true;
                if (phase == 3 || phase == 4)//风暴
                {
                    ApplySkyboxToCurrentScene(1);
                }
                else
                {
                    ApplySkyboxToCurrentScene(2);
                }
            }
            else if(currentHour != 22 && currentHour != 18 && currentHour != 6 && TheSkyHasChanged)
            {
                TheSkyHasChanged = false;
                Debug.Log("更正了【TheSkyHasChanged】");
            }
            
            switch (currentState)
            {
                case FadeState.FadingOut:
                    // 淡出阶段：曝光度从originalExposure→0
                    fadeProgress += Time.deltaTime / (totalDuration / 2); // 前半时间用于淡出
                    fadeProgress = Mathf.Clamp01(fadeProgress);

                    currentExposure = Mathf.Lerp(originalExposure, 0, fadeProgress);
                    originalSkybox.SetFloat("_Exposure", currentExposure);

                    // 淡出结束，进入切换阶段
                    if (fadeProgress >= 1f)
                    {
                        currentState = FadeState.Switching;
                    }
                    break;

                case FadeState.Switching:
                    // 切换天空盒（此时曝光度为0，画面全黑，切换无突兀感）
                    RenderSettings.skybox = targetSkybox;
                    // 初始化目标天空盒的曝光度为0
                    targetSkybox.SetFloat("_Exposure", 0);
                    fadeProgress = 0f; // 重置进度用于淡入
                    currentState = FadeState.FadingIn;
                    break;

                case FadeState.FadingIn:
                    // 淡入阶段：曝光度从0→targetExposure
                    fadeProgress += Time.deltaTime / (totalDuration / 2); // 后半时间用于淡入
                    fadeProgress = Mathf.Clamp01(fadeProgress);

                    currentExposure = Mathf.Lerp(0, targetExposure, fadeProgress);
                    targetSkybox.SetFloat("_Exposure", currentExposure);

                    // 淡入结束，恢复状态
                    if (fadeProgress >= 1f)
                    {
                        currentState = FadeState.None;
                        //恢复原贴图值、颜色
                        originalSkybox.SetFloat("_Exposure", defaultExp);
                        originalSkybox.SetColor("_Tint", defaultColor);
                        Debug.Log("【成功】更改了天空盒！");
                    }
                    break;
            }

        }
        void OnDestroy()
        {
            //不需要，重复加载场景的时候，这会被重置。
            //RenderSettings.skybox = OriginalSkyboxMaterial;
        }
        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            
        }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log($"当前场景名称：{scene.name}");

            switch (scene.name)
            {
                case "Level_GroundZero_1"://零号区
                case "Level_StormZone_1"://风暴区
                case "Level_HiddenWarehouse"://仓库区
                case "Level_HiddenWarehouse_CellarUnderGround"://仓库区，地下
                case "Level_Farm_01"://农场镇
                case "Level_SnowMilitaryBase"://新增了冬季主题地图：37号实验区。
                case "Level_SurivalChallenge"://新增，海岛
                case "Level_Guide_2"://新增，解包区域
                case "Level_Desert"://新增，解包区域
                case "Level_DemoChallenge_1"://新增，解包区域
                case "Level_ChallengeSnow"://新增，解包区域

                    Debug.Log($"场景更换：{scene.name}");
                    Invoke("DelayDetection", 2f);
                    break;
            }
            //太早执行，会找不到SunFog物品。

            //最稳妥，找到玩家点击访问，从那里开始时。
            //AudioManager.IsStingerPlaying;
            //ApplySkyboxToCurrentScene();
        }
        private void DelayDetection()
        {
            int currentHour = GameClock.Hour;
            int phase = (int)WeatherManager.GetWeather();
            if (currentHour >= 22 || currentHour < 6)//0~23
            {

                if (phase == 3 || phase == 4)//风暴
                {
                    ApplySkyboxToCurrentScene(1);
                }
                else
                {
                    ApplySkyboxToCurrentScene(4);
                }
            }
            else if (currentHour >= 18 && currentHour < 22)
            {
                if (phase == 3 || phase == 4)//风暴
                {
                    ApplySkyboxToCurrentScene(1);
                }
                else
                {
                    ApplySkyboxToCurrentScene(3);
                }
            }
            else if (currentHour >= 6 && currentHour < 18)
            {
                if (phase == 3 || phase == 4)//风暴
                {
                    ApplySkyboxToCurrentScene(1);
                }
                else
                {
                    ApplySkyboxToCurrentScene(2);
                }
            }
            StartLoadingMap = false;
        }
        private bool GetTargetMap(string currentSceneName)
        {
            switch (currentSceneName)
            {
                case "Level_GroundZero_1"://零号区
                case "Level_StormZone_1"://风暴区
                case "Level_HiddenWarehouse"://仓库区
                case "Level_HiddenWarehouse_CellarUnderGround"://仓库区，地下
                case "Level_Farm_01"://农场镇
                case "Level_SnowMilitaryBase"://新增了冬季主题地图：37号实验区。
                case "Level_SurivalChallenge"://新增，海岛
                case "Level_Guide_2"://新增，解包区域
                case "Level_Desert"://新增，解包区域
                case "Level_DemoChallenge_1"://新增，解包区域
                case "Level_ChallengeSnow"://新增，解包区域

                    return true;
            }
            return false;
        }

        private void ApplySkyboxToCurrentScene(int fastTime)
        {
            // 获取当前场景主摄像机
            GameCamera mainCamera = GameCamera.Instance;
            if (mainCamera == null) return;

            string currentSceneName = SceneManager.GetActiveScene().name;//获取当前场景名称
            if (!GetTargetMap(currentSceneName))//存在问题，如果玩家是在地图中待到多云天气，会导致天空盒卡住。决绝办法：暂时去掉雾天判定
            {
                //Debug.Log("不是目标地图，跳过天空盒加载！");
                return;
            }

            switch (currentSceneName)
            {
                
                case "Level_StormZone_1"://风暴区
                    SetTheFinalSkyBox(1);
                    break;

                case "Level_GroundZero_1"://零号区
                case "Level_HiddenWarehouse"://仓库区
                case "Level_HiddenWarehouse_CellarUnderGround"://仓库区，地下
                case "Level_Farm_01"://农场镇
                case "Level_SnowMilitaryBase"://新增了冬季主题地图：37号实验区。
                case "Level_SurivalChallenge"://新增，海岛
                case "Level_Guide_2"://新增，解包区域
                case "Level_Desert"://新增，解包区域
                case "Level_DemoChallenge_1"://新增，解包区域
                case "Level_ChallengeSnow"://新增，解包区域

                    SetTheFinalSkyBox(fastTime);
                    break;


                default:
                    return;
            }


            Camera cam = mainCamera.renderCamera.GetComponent<Camera>();
            if(cam.clearFlags != CameraClearFlags.Skybox)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                Debug.Log("相机清除标志，已设置为天空盒。");
            }
            GameObject sunFog = GameObject.Find("/LevelConfig/LevelManager(Clone)/GameCamera/Main Camera/Fx/SunFog");
            if (sunFog != null && sunFog.activeSelf)
            {
                sunFog.SetActive(false);
                Debug.Log("SunFog已禁用");
            }

            //Main Camera/Fx/SunFog
            GameObject sunFog2 = GameObject.Find("Main Camera/Fx/SunFog");
            //Camera camObj = GameObject.Find("Main Camer").GetComponent<Camera>();
            if (sunFog2 != null && sunFog2.activeSelf)
            {
                sunFog2.SetActive(false);
                Debug.Log("发现脱离相机，SunFog已禁用");
            }
            //if (camObj.clearFlags != CameraClearFlags.Skybox)
            //{
            //    cam.clearFlags = CameraClearFlags.Skybox;
            //    Debug.Log("相机清除标志已设置为天空盒。");
            //}


        }

        /// <summary>
        /// 从目标列表中随机获取不重复的值（范围：1 ~ maxInt）
        /// 列表为空时自动填充1到maxInt的所有值
        /// </summary>
        /// <param name="targetList">存储待获取值的列表</param>
        /// <param name="maxInt">最大值（填充范围为1到maxInt）</param>
        /// <returns>随机获取的不重复值（1~maxInt）</returns>
        public int GetRandomUniqueNumber(List<int> targetList, int maxInt)
        {
            // 校验参数合法性（maxInt至少为1，否则范围无效）
            if (maxInt < 1)
            {
                Debug.LogError("maxInt不能小于1，请传入至少为1的整数！");
                return -1; // 无效值标记
            }

            // 如果列表为空，自动填充1到maxInt的所有值
            if (targetList.Count == 0)
            {
                targetList.Clear(); // 确保列表彻底清空
                for (int i = 1; i <= maxInt; i++)
                {
                    targetList.Add(i);
                }
                //Debug.Log($"列表已重置，填充值：1 ~ {maxInt}");
            }

            // 随机生成列表当前长度范围内的索引
            int randomIndex = UnityEngine.Random.Range(0, targetList.Count);
            // 获取选中的值
            int selectedNumber = targetList[randomIndex];
            // 移除已选中的值（保证后续不重复）
            targetList.RemoveAt(randomIndex);

            return selectedNumber;
        }

        private void SetTheFinalSkyBox(int targetInt)
        {
            
            switch (targetInt)
            {
                case 1://风暴
                    if ((int)WeatherManager.GetWeather() == 3)//风暴阶段1
                    {
                        switch (GetRandomUniqueNumber(_planet, 8))
                        {
                            case 1:
                                StartExposureFade(UnearthlyRed, new Color32(75, 0, 210, 255));
                                break;
                            case 2:
                                StartExposureFade(AllSky_Space_AnotherPlanet, defaultColor);
                                break;
                            case 3:
                                StartExposureFade(PlanetaryEarth, new Color32(54, 82, 152, 255));
                                break;
                            case 4:
                                StartExposureFade(Purple_2K_Resolution, defaultColor);
                                break;
                            case 5:
                                StartExposureFade(Sb2, new Color32(144, 59, 75, 255));
                                break;
                            case 6:
                                StartExposureFade(skyboxv1_earthfar, defaultColor);
                                break;
                            case 7:
                                StartExposureFade(skyboxv1_jupiter1, new Color32(164, 86, 86, 255));
                                break;
                            case 8:
                                StartExposureFade(skyboxv1_jupiter2, new Color32(154, 117, 65, 255));
                                break;
                        }
                        
                    }
                    else
                    {
                        switch (GetRandomUniqueNumber(_planet, 8))
                        {
                            case 1:
                                StartExposureFade(UnearthlyRed, new Color32(85, 10, 45, 255));//紫色外星
                                break;
                            case 2:
                                StartExposureFade(AllSky_Space_AnotherPlanet, new Color32(183, 58, 62, 255));
                                break;
                            case 3:
                                StartExposureFade(PlanetaryEarth, new Color32(120, 92, 210, 255));
                                break;
                            case 4:
                                StartExposureFade(Purple_2K_Resolution, new Color32(120, 92, 210, 255));
                                break;
                            case 5:
                                StartExposureFade(Sb2, new Color32(125, 40, 30, 255));
                                break;
                            case 6:
                                StartExposureFade(skyboxv1_earthfar, new Color32(147, 56, 56, 255));
                                break;
                            case 7:
                                StartExposureFade(skyboxv1_jupiter1, new Color32(180, 93, 217, 255));
                                break;
                            case 8:
                                StartExposureFade(skyboxv1_jupiter2, new Color32(154, 50, 140, 255));
                                break;
                        }
                        
                    }
                    break;

                case 2://晴天
                    switch (GetRandomUniqueNumber(_sunnyDay, 8))
                    {
                        case 1:
                            StartExposureFade(Cloudymorning, defaultColor);
                            break;
                        case 2:
                            StartExposureFade(DuckovSidedFluffball, defaultColor);
                            break;
                        case 3:
                            StartExposureFade(CasualDay, defaultColor);
                            break;
                        case 4:
                            StartExposureFade(DayInTheClouds, defaultColor);
                            break;
                        case 5:
                            StartExposureFade(Epic_BlueSunset, defaultColor);
                            break;
                        case 6:
                            StartExposureFade(FluffballDay, defaultColor);
                            break;
                        case 7:
                            StartExposureFade(SkyhighFluffycloudField, defaultColor);
                            break;
                        case 8:
                            StartExposureFade(SunlessCirruscover, defaultColor);
                            break;
                    }
                    break;

                case 3://傍晚
                    switch (GetRandomUniqueNumber(_evening, 6))
                    {
                        case 1:
                            StartExposureFade(DuckovSidedMegaSun, defaultColor);
                            break;
                        case 2:
                            StartExposureFade(CloudedSunGlow, defaultColor);
                            break;
                        case 3:
                            StartExposureFade(DeepDuskEquirect, defaultColor, 2.4f);
                            break;
                        case 4:
                            StartExposureFade(HighFantasy, defaultColor);
                            break;
                        case 5:
                            StartExposureFade(MegaSun, defaultColor);
                            break;
                        case 6:
                            StartExposureFade(FS003_Sunset, defaultColor);
                            break;
                    }
                    break;

                case 4://深夜
                    switch (GetRandomUniqueNumber(_lateAtNight, 4))
                    {
                        case 1:
                            StartExposureFade(CosmicCoolCloud_Eq, defaultColor, 2.4f);
                            break;
                        case 2:
                            StartExposureFade(CoriolisNight4k, defaultColor);
                            break;
                        case 3:
                            StartExposureFade(AllSky_Night_MoonBurstEquirect, defaultColor);
                            break;
                        case 4:
                            StartExposureFade(FS017_Night, defaultColor);
                            break;
                    }
                    break;

                default:
                    TheSkyHasChanged = false;
                    break;
            }
            
        }
        
        /// <summary>
        /// 开始曝光度过渡
        /// </summary>
        public void StartExposureFade(Material SetTargetSkybox, Color32 targetColor, float targetExp = 1.4f)
        {
            if (currentState != FadeState.None) return;
            if(SetTargetSkybox == null)
            {
                Debug.LogError("【SetTargetSkybox】材质为空！");
                return;
            }
            
            if(SetTargetSkybox == RenderSettings.skybox)
            {
                targetSkybox = new Material(SetTargetSkybox);
            }
            else
            {
                targetSkybox = SetTargetSkybox;
            }
            originalSkybox = RenderSettings.skybox;
            if (originalSkybox == null)
            {
                Debug.LogError("当前没有天空盒材质！");
                return;
            }

            // 获取源和目标的曝光度（兼容不同Shader）
            originalExposure = originalSkybox.HasProperty("_Exposure")? originalSkybox.GetFloat("_Exposure"): defaultExp; // 默认曝光度1.4f

            targetExposure = targetExp;

            //设置颜色案例
            //originalSkybox.SetColor("_Tint", new Color(0.8f, 0.2f, 0.2f)); // 深红色
            targetSkybox.SetColor("_Tint", targetColor);

            // 初始化过渡状态
            currentExposure = originalExposure;
            fadeProgress = 0f;
            currentState = FadeState.FadingOut;
        }

        //private string GetWeatherName(Weather weather)
        //{
        //    string result;
        //    switch ((int)weather)
        //    {
        //        case 0:
        //            result = "晴天";
        //            break;
        //        case 1:
        //            result = "多云";
        //            break;
        //        case 2:
        //            result = "雨天";
        //            break;
        //        case 3:
        //            result = "一級风暴";
        //            break;
        //        case 4:
        //            result = "二級风暴";
        //            break;
        //        default:
        //            result = "未知";
        //            break;
        //    }
        //    return result;
        //}

        



    }
}