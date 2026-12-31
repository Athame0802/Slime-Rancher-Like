using System.Linq;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class PlayerController
    {
        internal bool HasBond(ZoneType region) => region switch
        {
            ZoneType.Dewwind => HasWindGlide,
            ZoneType.Beach => inkTrail != null,
            ZoneType.Ember => HasRockEarBrace,
            ZoneType.Echolime => HasDiscoveredSlime(SlimeKind.CompassFlower),
            ZoneType.Wetland => HasMistLantern,
            _ => false
        };

        internal PlayerSave CaptureSave(bool workMode) => new()
        {
            position = transform.position, yaw = transform.eulerAngles.y, pitch = pitch,
            health = Health, stamina = Stamina, healthUpgrades = HealthUpgradeLevel, staminaUpgrades = StaminaUpgradeLevel,
            doubleJump = HasDoubleJump, windGlide = HasWindGlide, mistLantern = HasMistLantern,
            rockEarBrace = HasRockEarBrace, inkTrail = inkTrail != null, inMeadow = InDewwind, workMode = workMode,
            inventory = Inventory.CaptureSave(), selectedSlot = Inventory.Selected, tutorials = Tutorials.CaptureSave(),
            discoveries = discoveredSlimes.OrderBy(kind => kind).ToArray()
        };

        internal void RestoreSave(PlayerSave saved)
        {
            HealthUpgradeLevel = saved.healthUpgrades;
            StaminaUpgradeLevel = saved.staminaUpgrades;
            MaxHealth = 100f + 25f * HealthUpgradeLevel;
            MaxStamina = 100f + 25f * StaminaUpgradeLevel;
            Health = Mathf.Clamp(saved.health, 1f, MaxHealth);
            Stamina = Mathf.Clamp(saved.stamina, 0f, MaxStamina);
            HasDoubleJump = saved.doubleJump;
            HasWindGlide = saved.windGlide;
            HasMistLantern = saved.mistLantern;
            HasRockEarBrace = saved.rockEarBrace;
            if (saved.inkTrail) inkTrail ??= new InkFootprintTrail();
            discoveredSlimes.Clear();
            discoveredSlimes.UnionWith(saved.discoveries);
            Inventory.RestoreSave(saved.inventory, saved.selectedSlot);
            Tutorials.RestoreSave(saved.tutorials);
            var meadow = saved.inMeadow ? FindFirstObjectByType<DewwindMeadow>() : null;
            if (meadow != null && !InDewwind) meadow.SetVisit(this, true);
            MoveTo(saved.inMeadow && meadow == null ? ranchSpawn : saved.position, Quaternion.Euler(0f, saved.yaw, 0f));
            pitch = Mathf.Clamp(saved.pitch, -85f, 85f);
            CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            ResumeWorldInput();
        }
    }
}
