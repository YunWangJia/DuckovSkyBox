using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace DuckovSkyBox
{
    /// <summary>
    /// 天空盒分包加载器。
    /// 对应 Bundles/SkyBox 产物：每个材质一个独立 AssetBundle，文件名无扩展名（sanitize 过的材质名）。
    /// 特点：
    ///   1. 自动索引目录，不靠硬编码路径 / 不假设扩展名；
    ///   2. 每包只有 1 个 Material，用 LoadAllAssets 取，不靠名字精确匹配；
    ///   3. 默认按需加载（用哪个装哪个），也保留一次性全量加载的兼容入口；
    ///   4. ChunkBased 包体（LZ4），LoadFromFileAsync 不会整包解压，加载完即 Unload(false) 释放压缩缓冲。
    /// </summary>
    public class Unity3DAssetLoad
    {
        // ======================= 可调参数 =======================

        /// <summary>分包所在的子目录名（相对 Mod 目录）。留空 "" 表示直接放在 Mod 目录里。</summary>
        public const string BundleFolderName = "SkyBox";

        /// <summary>材质加载完成后是否立刻关闭包体（贴图/材质已在内存，关掉可释放文件句柄与压缩缓冲）</summary>
        public static bool UnloadBundleAfterLoad = true;

        /// <summary>是否打印详细日志</summary>
        public static bool VerboseLog = true;

        // ======================= 内部状态 =======================

        static Dictionary<string, string> _index;                       // Normalize(文件名) -> 绝对路径
        static string _resolvedDir;

        readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        readonly Dictionary<string, AssetBundle> _bundles = new Dictionary<string, AssetBundle>();

        // ======================= 路径与索引 =======================

        /// <summary>Mod 根目录（DLL 所在目录）</summary>
        public static string ModDirectory
        {
            get
            {
                try
                {
                    string loc = Assembly.GetExecutingAssembly().Location;
                    if (!string.IsNullOrEmpty(loc)) return Path.GetDirectoryName(loc);
                }
                catch { }
                return Directory.GetCurrentDirectory();
            }
        }

        /// <summary>分包目录：优先 Mod目录/SkyBox，不存在则回退到 Mod目录</summary>
        public static string BundleDirectory
        {
            get
            {
                if (!string.IsNullOrEmpty(_resolvedDir)) return _resolvedDir;
                string mod = ModDirectory;
                if (!string.IsNullOrEmpty(BundleFolderName))
                {
                    string sub = Path.Combine(mod, BundleFolderName);
                    if (Directory.Exists(sub)) { _resolvedDir = sub; return _resolvedDir; }
                }
                _resolvedDir = mod;
                return _resolvedDir;
            }
        }

        /// <summary>把名字归一化成索引键：只保留字母数字并转小写。
        /// 这样 "Epic_BlueSunset Equirect" / "epic_bluesunset_equirect" / "Epic-BlueSunset_Equirect" 都能对上同一个包。</summary>
        static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>扫描分包目录建立索引（幂等，可强制重建）</summary>
        public static Dictionary<string, string> EnsureIndex(bool forceRebuild = false)
        {
            if (_index != null && !forceRebuild) return _index;

            _index = new Dictionary<string, string>();
            string dir = BundleDirectory;

            if (!Directory.Exists(dir))
            {
                Debug.LogError("[SkyBox] 分包目录不存在: " + dir);
                return _index;
            }

            string[] files = Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string ext = Path.GetExtension(file);

                // 跳过依赖清单
                if (!string.IsNullOrEmpty(ext) && ext.Equals(".manifest", StringComparison.OrdinalIgnoreCase))
                    continue;

                string bare = Path.GetFileNameWithoutExtension(file);

                // 跳过构建清单包本身（Bundles/SkyBox 与 SkyBox.manifest 同名）
                if (string.Equals(bare, BundleFolderName, StringComparison.OrdinalIgnoreCase))
                    continue;

                // 跳过明显不是包的小文件（清单残渣）
                long len;
                try { len = new FileInfo(file).Length; } catch { continue; }
                if (len < 1024) continue;

                string key = Normalize(bare);
                if (string.IsNullOrEmpty(key)) continue;

                if (_index.ContainsKey(key))
                {
                    if (VerboseLog) Debug.LogWarning("[SkyBox] 归一化后重名，忽略后一个: " + file);
                    continue;
                }
                _index[key] = file;
            }

            if (VerboseLog)
                Debug.Log("[SkyBox] 分包索引完成：" + _index.Count + " 个包 @ " + dir);

            return _index;
        }

        /// <summary>把材质名解析成分包绝对路径，找不到返回 null</summary>
        public string ResolveBundlePath(string materialName)
        {
            Dictionary<string, string> idx = EnsureIndex();
            string path;
            if (idx.TryGetValue(Normalize(materialName), out path)) return path;
            return null;
        }

        // ======================= 单包含载 =======================

        /// <summary>按材质名异步加载它的包，回调返回 AssetBundle（失败为 null）</summary>
        public IEnumerator LoadBundleAsync(string materialName, Action<AssetBundle> onDone)
        {
            string key = Normalize(materialName);

            AssetBundle cached;
            if (_bundles.TryGetValue(key, out cached) && cached != null)
            {
                if (onDone != null) onDone(cached);
                yield break;
            }

            string path = ResolveBundlePath(materialName);
            if (path == null)
            {
                Debug.LogError("[SkyBox] 找不到分包: " + materialName + "（目录: " + BundleDirectory + "）");
                if (onDone != null) onDone(null);
                yield break;
            }

            AssetBundleCreateRequest req = AssetBundle.LoadFromFileAsync(path);
            yield return req;

            AssetBundle ab = req.assetBundle;
            if (ab == null)
            {
                Debug.LogError("[SkyBox] 包加载失败: " + path);
                if (onDone != null) onDone(null);
                yield break;
            }

            _bundles[key] = ab;
            if (VerboseLog) Debug.Log("[SkyBox] 包已装载: " + Path.GetFileName(path));
            if (onDone != null) onDone(ab);
        }

        /// <summary>按材质名异步加载 Material（失败回调 null）。已缓存则立即回调。</summary>
        public IEnumerator LoadMaterialAsync(string materialName, Action<Material> onLoaded)
        {
            string key = Normalize(materialName);

            Material cachedMat;
            if (_materials.TryGetValue(key, out cachedMat) && cachedMat != null)
            {
                if (onLoaded != null) onLoaded(cachedMat);
                yield break;
            }

            AssetBundle ab = null;
            yield return LoadBundleAsync(materialName, delegate (AssetBundle b) { ab = b; });
            if (ab == null) { if (onLoaded != null) onLoaded(null); yield break; }

            // 每包只有 1 个 Material：直接全取再挑，避免 LoadAsset(名字) 因大小写/空格匹配不上
            AssetBundleRequest req = ab.LoadAllAssetsAsync<Material>();
            yield return req;

            Material mat = null;
            UnityEngine.Object[] all = req.allAssets;
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    mat = all[i] as Material;
                    if (mat != null) break;
                }
            }

            // 兜底：万一全量取不到，再按名字试一次
            if (mat == null) mat = ab.LoadAsset<Material>(materialName);

            if (mat == null)
            {
                Debug.LogError("[SkyBox] 包里没有 Material: " + materialName);
                if (onLoaded != null) onLoaded(null);
                yield break;
            }

            // 兜底：包内 shader 若丢失，用同名的内置 shader 顶上
            if (mat.shader == null || string.IsNullOrEmpty(mat.shader.name))
            {
                Shader builtin = Shader.Find("Skybox/Cubemap");
                if (builtin != null) mat.shader = builtin;
                if (VerboseLog) Debug.LogWarning("[SkyBox] shader 缺失，已回退内置: " + materialName);
            }

            _materials[key] = mat;

            if (UnloadBundleAfterLoad)
            {
                ab.Unload(false);          // 只释放包体缓冲，已加载的 Material/贴图继续有效
                _bundles.Remove(key);
            }

            if (onLoaded != null) onLoaded(mat);
        }

        
        // ======================= 兼容入口：一次性全量加载 =======================

        /// <summary>
        /// 旧行为兼容：把 26 个天空盒全部加载并赋给 ModBehaviour。
        /// 注意：全量约 350 MB 磁盘读取 + 350 MB 显存/内存驻留，建议改用下面的按需方式。
        /// </summary>
        public IEnumerator AssetLoad()
        {
            ModBehaviour inst = ModBehaviour.instance;
            if (inst == null)
            {
                Debug.LogError("[SkyBox] ModBehaviour.instance 为空，放弃加载");
                yield break;
            }

            EnsureIndex();

            ThreadPriority oldPriority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.High;

            List<KeyValuePair<string, Action<Material>>> slots = BuildSlots(inst);

            float startTime = Time.realtimeSinceStartup;
            int ok = 0;
            int failed = 0;

            for (int i = 0; i < slots.Count; i++)
            {
                KeyValuePair<string, Action<Material>> slot = slots[i];
                Action<Material> setter = slot.Value;
                Material got = null;

                yield return LoadMaterialAsync(slot.Key, delegate (Material m) { got = m; });

                if (got != null) { setter(got); ok++; }
                else failed++;

                yield return null;   // 一帧一个包，主线程不堆积
            }

            Application.backgroundLoadingPriority = oldPriority;

            Debug.Log("[SkyBox] 全量加载完成：成功 " + ok + "，失败 " + failed +
                      "，耗时 " + (Time.realtimeSinceStartup - startTime).ToString("F2") + " 秒");
        }

        /// <summary>
        /// 推荐用法：只加载当前需要的那几个天空盒。
        /// </summary>
        public IEnumerator LoadSet(Action<Material>[] assignSlots, string[] materialNames)
        {
            if (assignSlots == null || materialNames == null) yield break;

            int count = Mathf.Min(assignSlots.Length, materialNames.Length);
            for (int i = 0; i < count; i++)
            {
                Action<Material> setter = assignSlots[i];
                Material got = null;
                yield return LoadMaterialAsync(materialNames[i], delegate (Material m) { got = m; });
                if (got != null && setter != null) setter(got);
                yield return null;
            }
        }

        // ======================= 26 个天空盒的绑定表 =======================

        /// <summary>材质名（= 包名 sanitize 前） -> ModBehaviour 字段赋值。增删只改这里。</summary>
        static List<KeyValuePair<string, Action<Material>>> BuildSlots(ModBehaviour inst)
        {
            List<KeyValuePair<string, Action<Material>>> list =
                new List<KeyValuePair<string, Action<Material>>>();

            // ---- 外星星空 ----
            list.Add(S("UnearthlyRed", m => inst.UnearthlyRed = m));
            list.Add(S("AllSky_Space_AnotherPlanet", m => inst.AllSky_Space_AnotherPlanet = m));
            list.Add(S("PlanetaryEarth", m => inst.PlanetaryEarth = m));
            list.Add(S("Purple_2K_Resolution", m => inst.Purple_2K_Resolution = m));
            list.Add(S("Sb2", m => inst.Sb2 = m));
            list.Add(S("skyboxv1_earthfar", m => inst.skyboxv1_earthfar = m));
            list.Add(S("skyboxv1_jupiter1", m => inst.skyboxv1_jupiter1 = m));
            list.Add(S("skyboxv1_jupiter2", m => inst.skyboxv1_jupiter2 = m));

            // ---- 晴天 ----
            list.Add(S("Cloudymorning", m => inst.Cloudymorning = m));
            list.Add(S("DuckovSidedFluffball", m => inst.DuckovSidedFluffball = m));
            list.Add(S("CasualDay", m => inst.CasualDay = m));
            list.Add(S("DayInTheClouds", m => inst.DayInTheClouds = m));
            list.Add(S("Epic_BlueSunset Equirect", m => inst.Epic_BlueSunset = m));
            list.Add(S("FluffballDay", m => inst.FluffballDay = m));
            list.Add(S("SkyhighFluffycloudField", m => inst.SkyhighFluffycloudField = m));
            list.Add(S("SunlessCirruscover", m => inst.SunlessCirruscover = m));

            // ---- 傍晚 ----
            list.Add(S("DuckovSidedMegaSun", m => inst.DuckovSidedMegaSun = m));
            list.Add(S("CloudedSunGlow", m => inst.CloudedSunGlow = m));
            list.Add(S("DeepDuskEquirect", m => inst.DeepDuskEquirect = m));
            list.Add(S("HighFantasy", m => inst.HighFantasy = m));
            list.Add(S("MegaSun", m => inst.MegaSun = m));
            list.Add(S("FS003_Sunset", m => inst.FS003_Sunset = m));

            // ---- 深夜、星空 ----
            list.Add(S("CosmicCoolCloud_Eq", m => inst.CosmicCoolCloud_Eq = m));
            list.Add(S("CoriolisNight4k", m => inst.CoriolisNight4k = m));
            list.Add(S("AllSky_Night_MoonBurst Equirect", m => inst.AllSky_Night_MoonBurstEquirect = m));
            list.Add(S("FS017_Night", m => inst.FS017_Night = m));

            return list;
        }

        static KeyValuePair<string, Action<Material>> S(string name, Action<Material> setter)
        {
            return new KeyValuePair<string, Action<Material>>(name, setter);
        }
    }
}