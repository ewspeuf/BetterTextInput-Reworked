using System.Linq;
using PugMod;
using UnityEngine;

namespace ChatTweaks
{
    public class ChatTweaksMod : IMod
    {
        public const string Version = "1.0.0";
        public const string ModName = "ChatTweaks";

        private static LoadedMod _modInfo;

        public void EarlyInit()
        {
            _modInfo = API.ModLoader.LoadedMods.FirstOrDefault(m => m.Handlers.Contains(this));
            Log(_modInfo != null ? $"Loaded v{Version}" : $"Loaded v{Version} (mod metadata not found)");
        }

        public void Init()
        {
        }

        public void Shutdown()
        {
        }

        public void ModObjectLoaded(Object obj)
        {
        }

        public void Update()
        {
        }

        public static void Log(string message)
        {
            Debug.Log($"[{ModName}] {message}");
        }
    }
}
