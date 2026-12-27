using BepInEx;
using HarmonyLib;

namespace SilksongStitchedMaps
{
    [BepInPlugin("io.github.fiudeus.silksongstitchedmaps", "SilksongStitchedMaps", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private Harmony? harmony;

        private void Awake()
        {
            harmony = new Harmony(Info.Metadata.GUID);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
            }
            catch
            {
                harmony.UnpatchSelf();
                throw;
            }
            Logger.LogInfo($"{Info.Metadata.Name} {Info.Metadata.Version} loaded");
        }

        private void OnDestroy()
        {
            OverviewView.Close();
            SeaSprite.Release();
            MapView.Close();
            harmony?.UnpatchSelf();
        }
    }
}
