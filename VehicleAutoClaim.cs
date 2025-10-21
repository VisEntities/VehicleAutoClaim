/*
 * Copyright (C) 2024 Game4Freak.io
 * This mod is provided under the Game4Freak EULA.
 * Full legal terms can be found at https://game4freak.io/eula/
 */

using Newtonsoft.Json;
using System.Collections.Generic;

namespace Oxide.Plugins
{
    [Info("Vehicle Auto Claim", "VisEntities", "1.0.0")]
    [Description("Hands ownership to the first player who uses or works on an unclaimed vehicle.")]
    public class VehicleAutoClaim : RustPlugin
    {
        #region Fields

        private static VehicleAutoClaim _plugin;
        private static Configuration _config;

        #endregion Fields

        #region Configuration

        private class Configuration
        {
            [JsonProperty("Version")]
            public string Version { get; set; }

            [JsonProperty("Claim On Engine Start")]
            public bool ClaimOnEngineStart { get; set; }

            [JsonProperty("Claim On First Mount")]
            public bool ClaimOnFirstMount { get; set; }

            [JsonProperty("Claim On Repair Or Refuel")]
            public bool ClaimOnRepairOrRefuel { get; set; }

            [JsonProperty("Disallow In Others' TC Range")]
            public bool DisallowInOthersTCRange { get; set; }
        }

        protected override void LoadConfig()
        {
            base.LoadConfig();
            _config = Config.ReadObject<Configuration>();

            if (string.Compare(_config.Version, Version.ToString()) < 0)
                UpdateConfig();

            SaveConfig();
        }

        protected override void LoadDefaultConfig()
        {
            _config = GetDefaultConfig();
        }

        protected override void SaveConfig()
        {
            Config.WriteObject(_config, true);
        }

        private void UpdateConfig()
        {
            PrintWarning("Config changes detected! Updating...");

            Configuration defaultConfig = GetDefaultConfig();

            if (string.Compare(_config.Version, "1.0.0") < 0)
                _config = defaultConfig;

            PrintWarning("Config update complete! Updated from version " + _config.Version + " to " + Version.ToString());
            _config.Version = Version.ToString();
        }

        private Configuration GetDefaultConfig()
        {
            return new Configuration
            {
                Version = Version.ToString(),
                ClaimOnEngineStart = true,
                ClaimOnFirstMount = true,
                ClaimOnRepairOrRefuel = true,
                DisallowInOthersTCRange = true
            };
        }

        #endregion Configuration

        #region Oxide Hooks

        private void Init()
        {
            _plugin = this;
            PermissionUtil.RegisterPermissions();
        }

        private void Unload()
        {
            _config = null;
            _plugin = null;
        }

        private void OnEntityMounted(BaseMountable mountable, BasePlayer player)
        {
            if (!_config.ClaimOnFirstMount)
                return;

            if (player == null || mountable == null)
                return;

            BaseVehicle vehicle = mountable.GetParentEntity() as BaseVehicle;
            if (vehicle == null)
                return;

            TryClaim(player, vehicle, "first-mount");
        }

        private void OnEngineStarted(BaseVehicle vehicle, BasePlayer driver)
        {
            if (!_config.ClaimOnEngineStart)
                return;

            if (driver == null || vehicle == null)
                return;

            TryClaim(driver, vehicle, "engine-start");
        }

        private void OnHammerHit(BasePlayer player, HitInfo hitInfo)
        {
            if (!_config.ClaimOnRepairOrRefuel)
                return;

            if (player == null || hitInfo == null)
                return;

            BaseVehicle vehicle = hitInfo.HitEntity as BaseVehicle;
            if (vehicle == null)
                return;

            if (hitInfo.Weapon == null)
                return;

            Item item = hitInfo.Weapon.GetItem();
            if (item == null || item.info == null || item.info.shortname != "hammer")
                return;

            if (vehicle != null && vehicle.health >= vehicle._maxHealth)
                return;

            TryClaim(player, vehicle, "repair");
        }

        private void OnItemAddedToContainer(ItemContainer container, Item item)
        {
            if (!_config.ClaimOnRepairOrRefuel)
                return;

            if (container == null || item == null)
                return;

            BasePlayer actor = container.playerOwner;
            if (actor == null)
                return;

            BaseVehicle vehicle = container.entityOwner as BaseVehicle;
            if (vehicle == null)
                return;

            TryClaim(actor, vehicle, "refuel");
        }

        #endregion Oxide Hooks

        #region Claim Logic

        private void TryClaim(BasePlayer player, BaseVehicle vehicle, string reason)
        {
            if (player == null || vehicle == null)
                return;

            if (vehicle.OwnerID != 0UL)
                return;

            if (!PermissionUtil.HasPermission(player, PermissionUtil.CLAIM))
                return;

            if (_config.DisallowInOthersTCRange && player.IsBuildingBlocked())
                return;

            vehicle.OwnerID = player.userID;
            vehicle.SendNetworkUpdate();
            Puts($"Auto-claimed {vehicle.ShortPrefabName} for {player.displayName} ({player.userID}) via {reason}.");
        }

        #endregion Claim Logic

        #region Permissions

        private static class PermissionUtil
        {
            public const string CLAIM = "vehicleautoclaim.claim";
            private static readonly List<string> _permissions = new List<string>
            {
                CLAIM,
            };

            public static void RegisterPermissions()
            {
                foreach (string perm in _permissions)
                    _plugin.permission.RegisterPermission(perm, _plugin);
            }

            public static bool HasPermission(BasePlayer player, string permission)
            {
                return _plugin.permission.UserHasPermission(player.UserIDString, permission);
            }
        }

        #endregion Permissions
    }
}