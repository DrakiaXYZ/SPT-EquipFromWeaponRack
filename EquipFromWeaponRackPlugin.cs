using BepInEx;
using BepInEx.Unity.IL2CPP;
using DrakiaXYZ.EquipFromWeaponRack.Patches;
using SPTushonka.Reflection.Patching;

namespace DrakiaXYZ.EquipFromWeaponRack
{
    [BepInPlugin("xyz.drakia.equipfromweaponrack", "DrakiaXYZ-EquipFromWeaponRack", "1.7.0")]
    [BepInDependency("com.sptushonka.core", "~5.0.0")]
    public class EquipFromWeaponRackPlugin : BasePlugin
    {
        public override void Load()
        {
            new EquipItemWindowListPatch().Enable();
            new TagWeaponRackPatch().Enable();

            ModulePatch.Summarise("EquipFromWeaponRack");
        }
    }
}
