// ============================================================
//  SaveDataManager.cs  -  EchoVault Core
//  AES-128 encrypted JSON save/load with atomic write.
// ============================================================
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace EchoVault.Core
{
    [Serializable]
    public class SaveData
    {
        public int[]     levelStars = new int[20];
        public string[]  upgrades   = new string[0];
        public float     masterVol  = 1f;
        public float     sfxVol     = 1f;
        public bool      subtitles  = false;
        public int       colourBlind= 0;
    }

    public class SaveDataManager : MonoBehaviour
    {
        public static SaveDataManager Instance { get; private set; }

        private static readonly byte[] _key = Encoding.UTF8.GetBytes("EchoVault_K3y_16");
        private static readonly byte[] _iv  = Encoding.UTF8.GetBytes("EchoVault__IV_16");

        private SaveData _d    = new SaveData();
        private string   _path;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Instance?.Register(this);
            _path = Path.Combine(Application.persistentDataPath, "echovault.dat");
            Load();
        }

        public int  GetLevelStars(int i)
        {
            if (i < 0 || i >= _d.levelStars.Length) return 0;
            return _d.levelStars[i];
        }

        public void SetLevelStars(int i, int s)
        {
            if (i < 0 || i >= _d.levelStars.Length) return;
            _d.levelStars[i] = Mathf.Max(_d.levelStars[i], s);
        }

        public bool HasUpgrade(string id)
        {
            if (_d.upgrades == null) return false;
            foreach (var u in _d.upgrades)
                if (u == id) return true;
            return false;
        }

        public SaveData GetData() => _d;

        public void Save()
        {
            try
            {
                string json   = JsonUtility.ToJson(_d);
                byte[] cipher = Encrypt(json);
                string tmp    = _path + ".tmp";
                File.WriteAllBytes(tmp, cipher);
                // Validate
                Decrypt(File.ReadAllBytes(tmp));
                File.Copy(tmp, _path, true);
                File.Delete(tmp);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[Save] " + e.Message);
            }
        }

        public void Load()
        {
            if (!File.Exists(_path)) { _d = new SaveData(); return; }
            try
            {
                _d = new SaveData();
                JsonUtility.FromJsonOverwrite(Decrypt(File.ReadAllBytes(_path)), _d);
            }
            catch
            {
                _d = new SaveData();
            }
        }

        private static byte[] Encrypt(string s)
        {
            using (var a = Aes.Create())
            {
                a.Key = _key; a.IV = _iv;
                a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7;
                using (var e = a.CreateEncryptor())
                {
                    var b = Encoding.UTF8.GetBytes(s);
                    return e.TransformFinalBlock(b, 0, b.Length);
                }
            }
        }

        private static string Decrypt(byte[] b)
        {
            using (var a = Aes.Create())
            {
                a.Key = _key; a.IV = _iv;
                a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7;
                using (var d = a.CreateDecryptor())
                {
                    var plain = d.TransformFinalBlock(b, 0, b.Length);
                    return Encoding.UTF8.GetString(plain);
                }
            }
        }
    }
}
