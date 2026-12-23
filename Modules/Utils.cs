using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.Data;
using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes;
using InnerNet;
using Microsoft.VisualBasic;
using TownOfHostY.Modules;
using TownOfHostY.Roles;
using TownOfHostY.Roles.AddOns.Common;
using TownOfHostY.Roles.AddOns.Crewmate;
using TownOfHostY.Roles.AddOns.Impostor;
using TownOfHostY.Roles.Core;
using TownOfHostY.Roles.Core.Interfaces;
using TownOfHostY.Roles.Crewmate;
using TownOfHostY.Roles.Impostor;
using TownOfHostY.Roles.Neutral;
using UnityEngine;
using static TownOfHostY.Translator;

namespace TownOfHostY;

public static class Utils
{
    public static bool IsActive(SystemTypes type)
    {
        if (ShipStatus.Instance == null) return false;
        if (ShipStatus.Instance.Systems == null) return false;

        MapNames map = MapNames.Skeld;
        try
        {
            if (Main.NormalOptions != null)
            {
                map = (MapNames)Main.NormalOptions.MapId;
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Main.NormalOptions.MapId の取得で例外: {ex.Message}", "Utils");
            map = MapNames.Skeld;
        }

        switch (type)
        {
            case SystemTypes.Electrical:
                {
                    if (map is MapNames.Fungle) return false;
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;
                    var SwitchSystem = system.Cast<SwitchSystem>();
                    return SwitchSystem != null && SwitchSystem.IsActive;
                }
            case SystemTypes.Reactor:
                {
                    if (map is MapNames.Polus or MapNames.Airship) return false;
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;
                    var ReactorSystemType = system.Cast<ReactorSystemType>();
                    return ReactorSystemType != null && ReactorSystemType.IsActive;
                }
            case SystemTypes.Laboratory:
                {
                    if (map is not MapNames.Polus) return false;
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;
                    var ReactorSystemType = system.Cast<ReactorSystemType>();
                    return ReactorSystemType != null && ReactorSystemType.IsActive;
                }
            case SystemTypes.LifeSupp:
                {
                    if (map is not MapNames.Skeld and not MapNames.MiraHQ) return false;
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;
                    var LifeSuppSystemType = system.Cast<LifeSuppSystemType>();
                    return LifeSuppSystemType != null && LifeSuppSystemType.IsActive;
                }
            case SystemTypes.Comms:
                {
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;

                    if (map is MapNames.MiraHQ or MapNames.Fungle)
                    {
                        var HqHudSystemType = system.Cast<HqHudSystemType>();
                        return HqHudSystemType != null && HqHudSystemType.IsActive;
                    }
                    else
                    {
                        var HudOverrideSystemType = system.Cast<HudOverrideSystemType>();
                        return HudOverrideSystemType != null && HudOverrideSystemType.IsActive;
                    }
                }
            case SystemTypes.HeliSabotage:
                {
                    if (map is not MapNames.Airship) return false;
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;
                    var HeliSabotageSystem = system.Cast<HeliSabotageSystem>();
                    return HeliSabotageSystem != null && HeliSabotageSystem.IsActive;
                }
            case SystemTypes.MushroomMixupSabotage:
                {
                    if (map is not MapNames.Fungle) return false;
                    if (!ShipStatus.Instance.Systems.ContainsKey(type)) return false;
                    var system = ShipStatus.Instance.Systems[type];
                    if (system == null) return false;
                    var mushroomMixupSabotageSystem = system.TryCast<MushroomMixupSabotageSystem>();
                    return mushroomMixupSabotageSystem != null && mushroomMixupSabotageSystem.IsActive;
                }
            default:
                return false;
        }
    }
    public static bool IsActiveDontOpenMeetingSabotage(out SystemTypes sabotage)
    {
        sabotage = SystemTypes.Admin;
        SystemTypes[] Sabotage = { SystemTypes.Electrical, SystemTypes.Comms,
            SystemTypes.Reactor, SystemTypes.Laboratory,
            SystemTypes.LifeSupp,  SystemTypes.HeliSabotage };

        foreach (SystemTypes type in Sabotage)
        {
            if (IsActive(type))
            {
                sabotage = type;
                return true;
            }
        }

        return false;
    }
    public static SystemTypes GetCriticalSabotageSystemType() => (Main.NormalOptions == null) ? SystemTypes.Reactor : (MapNames)Main.NormalOptions.MapId switch
    {
        MapNames.Polus => SystemTypes.Laboratory,
        MapNames.Airship => SystemTypes.HeliSabotage,
        _ => SystemTypes.Reactor,
    };
    public static void SetVision(this IGameOptions opt, bool HasImpVision)
    {
        if (HasImpVision)
        {
            opt.SetFloat(
                FloatOptionNames.CrewLightMod,
                opt.GetFloat(FloatOptionNames.ImpostorLightMod));
            if (IsActive(SystemTypes.Electrical))
            {
                opt.SetFloat(
                FloatOptionNames.CrewLightMod,
                opt.GetFloat(FloatOptionNames.CrewLightMod) * 5);
            }
            return;
        }
        else
        {
            opt.SetFloat(
                FloatOptionNames.ImpostorLightMod,
                opt.GetFloat(FloatOptionNames.CrewLightMod));
            if (IsActive(SystemTypes.Electrical))
            {
                opt.SetFloat(
                FloatOptionNames.ImpostorLightMod,
                opt.GetFloat(FloatOptionNames.ImpostorLightMod) / 5);
            }
            return;
        }
    }
    //誰かが死亡したときのメソッド
    public static void TargetDies(MurderInfo info)
    {
        PlayerControl killer = info.AppearanceKiller, target = info.AttemptTarget;

        if (!target.Data.IsDead || GameStates.IsMeeting) return;
        foreach (var seer in Main.AllPlayerControls)
        {
            if (KillFlashCheck(info, seer))
            {
                seer.KillFlash();
            }
        }
    }
    public static bool KillFlashCheck(MurderInfo info, PlayerControl seer)
    {
        PlayerControl killer = info.AppearanceKiller, target = info.AttemptTarget;
        // 霊界キルフラッシュ
        if (seer.Is(CustomRoles.GM)) return true;
        if (CheckKillFlashAfterDead(seer) && seer != target) return true;
        // ターゲット(属性)
        foreach (var subRole in PlayerState.GetByPlayerId(target.PlayerId).SubRoles)
        {
            if (subRole == CustomRoles.VIP) return true;
        }
        // ターゲット(役職)
        if (target == BestieWolf.EnableKillFlash) return true;

        if (seer.Data.IsDead || killer == seer || target == seer) return false;

        if (seer.GetRoleClass() is IKillFlashSeeable killFlashSeeable)
        {
            return killFlashSeeable.CheckKillFlash(info);
        }
        foreach (var subRole in PlayerState.GetByPlayerId(seer.PlayerId).SubRoles)
        {
            if (subRole == CustomRoles.AddSeer) return true;
        }

        return seer.GetCustomRole() switch
        {
            // IKillFlashSeeable未適用役職はここに書く
            _ => seer.Is(CustomRoles.SKMadmate) && Options.MadmateCanSeeKillFlash.GetBool(),
        };
    }
    public static void KillFlash(this PlayerControl player)
    {
        bool ReactorCheck = IsActive(GetCriticalSabotageSystemType());

        var Duration = Options.KillFlashDuration.GetFloat();
        if (ReactorCheck) Duration += 0.2f;
        //キルフラッシュ(ブラックアウト+リアクターフラッシュ)の処理
        var state = PlayerState.GetByPlayerId(player.PlayerId);
        state.IsBlackOut = true;//ブラックアウト
        if (player.PlayerId == 0)
        {
            FlashColor(new(1f, 0f, 0f, 0.5f));
            if (Constants.ShouldPlaySfx()) RPC.PlaySound(player.PlayerId, Sounds.KillSound);
        }
        else if (!ReactorCheck) player.ReactorFlash(0f);//リアクターフラッシュ
        player.MarkDirtySettings();
        _ = new LateTask(() =>
        {
            state.IsBlackOut = false;//ブラックアウト解除
            player.MarkDirtySettings();
        }, Options.KillFlashDuration.GetFloat(), "RemoveKillFlash");
    }
    public static void BlackOut(this IGameOptions opt, bool IsBlackOut)
    {
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, Main.DefaultImpostorVision);
        opt.SetFloat(FloatOptionNames.CrewLightMod, Main.DefaultCrewmateVision);
        if (IsBlackOut)
        {
            opt.SetFloat(FloatOptionNames.ImpostorLightMod, 0);
            opt.SetFloat(FloatOptionNames.CrewLightMod, 0);
        }
        return;
    }
    /// <summary>
    /// seerが自分であるときのseenのRoleName + ProgressText
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <returns>RoleName + ProgressTextを表示するか、構築する色とテキスト(bool, Color, string)</returns>
    public static (bool enabled, string text) GetRoleNameAndProgressTextData(bool isMeeting, PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;// CO可否表示
        var coDisplay = (seer == seen && isMeeting) ? DisplayComingOut.GetString(seer.GetCustomRole()) : "";
        var teamMark = RoleText.GetDisplayTeamMark(seer, seen);
        var roleName = RoleText.GetDisplayRoleName(isMeeting, seer, seen);
        var progressText = GetProgressText(seer, seen);
        var text = coDisplay + teamMark + roleName + (roleName != "" ? " " : "") + progressText;
        return (text != "", text);
    }
    public static string GetRoleName(CustomRoles role)
    {
        return GetRoleString(Enum.GetName(typeof(CustomRoles), role));
    }
    public static string GetAddonAbilityInfo(CustomRoles role)
    {
        var text = role.ToString();
        return GetString($"{text}Info1");
    }
    public static string GetDeathReason(CustomDeathReason status)
    {
        return GetString("DeathReason." + Enum.GetName(typeof(CustomDeathReason), status));
    }
    public static Color GetRoleColor(CustomRoles role)
    {
        if (!Main.roleColors.TryGetValue(role, out var hexColor))
        {
            hexColor = role.GetRoleInfo()?.RoleColorCode;
        }
        _ = ColorUtility.TryParseHtmlString(hexColor, out Color c);
        return c;
    }
    public static string GetRoleColorCode(CustomRoles role)
    {
        if (!Main.roleColors.TryGetValue(role, out var hexColor))
        {
            hexColor = role.GetRoleInfo()?.RoleColorCode;
        }
        return hexColor;
    }
    public static string GetVitalText(byte playerId, bool RealKillerColor = false)
    {
        var state = PlayerState.GetByPlayerId(playerId);
        string deathReason = state.IsDead ? GetString("DeathReason." + state.DeathReason) : GetString("Alive");
        if (RealKillerColor)
        {
            var KillerId = state.GetRealKiller();
            Color color = KillerId != byte.MaxValue ? Main.PlayerColors[KillerId] : GetRoleColor(CustomRoles.Doctor);
            deathReason = ColorString(color, deathReason);
        }
        return deathReason;
    }
    public static (string, Color) GetRoleTextHideAndSeek(RoleTypes oRole, CustomRoles hRole)
    {
        string text = "Invalid";
        Color color = Color.red;
        switch (oRole)
        {
            case RoleTypes.Impostor:
            case RoleTypes.Shapeshifter:
            case RoleTypes.Phantom:
                text = "Impostor";
                color = Palette.ImpostorRed;
                break;
            default:
                switch (hRole)
                {
                    case CustomRoles.Crewmate:
                        text = "Crewmate";
                        color = Color.white;
                        break;
                    case CustomRoles.HASFox:
                        text = "Fox";
                        color = Color.magenta;
                        break;
                    case CustomRoles.HASTroll:
                        text = "Troll";
                        color = Color.green;
                        break;
                }
                break;
        }
        return (text, color);
    }

    public static bool HasTasks(NetworkedPlayerInfo p, bool ForRecompute = true)
    {
        if (GameStates.IsLobby) return false;
        //Tasksがnullの場合があるのでその場合タスク無しとする
        if (p.Tasks == null) return false;
        if (p.Role == null) return false;
        if (p.Disconnected) return false;

        var hasTasks = true;
        var States = PlayerState.GetByPlayerId(p.PlayerId);
        if (p.Role.IsImpostor)
            hasTasks = false;
        //タスクはCustomRoleを元に判定する
        if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
        {
            if (p.IsDead) hasTasks = false;
            if (States.GetNowMainRole() is CustomRoles.HASFox or CustomRoles.HASTroll) hasTasks = false;
        }
        else if (Options.IsCCMode)
        {
            if (States.GetNowMainRole().IsCCLeaderRoles()) hasTasks = false;
        }
        else
        {
            // 死んでいて，死人のタスク免除が有効なら確定でfalse
            if (p.IsDead && Options.GhostIgnoreTasks.GetBool() && !p.Object.Is(CustomRoles.Gang))
            {
                return false;
            }
            // 死んでいて，妖狐がいるかつ無効化設定ならfalse
            if (CustomRoles.FoxSpirit.IsPresent() && FoxSpirit.IgnoreGhostTask && p.IsDead && !p.Object.Is(CustomRoles.Gang))
            {
                return false;
            }
            if (LoyalDoggy.IgnoreTask(p))
            {
                return false;
            }
            var role = States.GetNowMainRole();
            var roleClass = CustomRoleManager.GetByPlayerId(p.PlayerId);
            if (roleClass != null)
            {
                switch (roleClass.HasTasks)
                {
                    case HasTask.True:
                        hasTasks = true;
                        break;
                    case HasTask.False:
                        hasTasks = false;
                        break;
                    case HasTask.ForRecompute:
                        hasTasks = !ForRecompute;
                        break;
                }
            }
            switch (role)
            {
                case CustomRoles.GM:
                case CustomRoles.SKMadmate:
                    hasTasks = false;
                    break;
                default:
                    if (role.IsImpostor()) hasTasks = false;
                    break;
            }
            //タスクを勝利用にカウントしない
            foreach (var subRole in States.SubRoles)
                switch (subRole)
                {
                    case CustomRoles.Lovers:
                    case CustomRoles.Archenemy:
                    case CustomRoles.ChainShifterAddon:
                        hasTasks &= !ForRecompute;
                        break;
                }
        }
        return hasTasks;
    }
    private static string GetProgressText(PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;
        var comms = IsActive(SystemTypes.Comms);
        //seer側による変更
        bool enabled = seer == seen
                    || (Main.VisibleTasksCount && !seer.IsAlive() && !Options.GhostCantSeeOtherTasks.GetBool())
                    || (seen.Is(CustomRoles.Workaholic) && Workaholic.Seen && Workaholic.TaskSeen);
        string text = GetProgressText(seen.PlayerId, comms);

        seer.GetRoleClass()?.OverrideProgressTextAsSeer(seen, ref enabled, ref text);
        if (Options.IsCCMode && seer == seen)
        {
            text += CatchCat.Common.GetMark(seer);
        }

        return enabled ? text : "";
    }
    private static string GetProgressText(byte playerId, bool comms = false)
    {
        var ProgressText = new StringBuilder();
        var State = PlayerState.GetByPlayerId(playerId);
        var role = State.GetNowMainRole();
        var roleClass = CustomRoleManager.GetByPlayerId(playerId);
        ProgressText.Append(GetTaskProgressText(playerId, comms));
        ProgressText.Append(VentEnterTask.GetProgressText(playerId, comms));
        if (roleClass != null)
        {
            ProgressText.Append(roleClass.GetProgressText(comms));
        }

        if (GetPlayerById(playerId).CanMakeMadmate()) ProgressText.Append(ColorString(Palette.ImpostorRed.ShadeColor(0.5f), $"[{Options.CanMakeMadmateCount.GetInt() - Main.SKMadmateNowCount}]"));

        return ProgressText.ToString();
    }
    public static string GetTaskProgressText(byte playerId, bool comms = false)
    {
        var state = PlayerState.GetByPlayerId(playerId);
        if (state == null || state.taskState == null || !state.taskState.hasTasks)
        {
            return "";
        }

        Color TextColor = Color.yellow;
        var info = GetPlayerInfoById(playerId);
        var TaskCompleteColor = HasTasks(info) ? Color.green : GetRoleColor(state.GetNowMainRole()).ShadeColor(0.5f);
        //タスク完了後の色
        var NonCompleteColor = HasTasks(info) ? Color.yellow : Color.white;
        //カウントされない人外は白色
        if (Workhorse.IsThisRole(playerId))
            NonCompleteColor = Workhorse.RoleColor;

        var NormalColor = state.taskState.IsTaskFinished ? TaskCompleteColor : NonCompleteColor;

        TextColor = comms ? Color.gray : NormalColor;
        string Completed = comms ? "?" : $"{state.taskState.CompletedTasksCount}";
        return ColorString(TextColor, $"({Completed}/{state.taskState.AllTasksCount})");

    }
    public static (int, int) GetTasksState()
    {
        var completed = 0;
        var all = 0;
        foreach (var pc in Main.AllPlayerControls)
        {
            var taskState = PlayerState.GetByPlayerId(pc.PlayerId).taskState;
            if (taskState.hasTasks && HasTasks(pc.Data))
            {
                completed += taskState.CompletedTasksCount;
                all += taskState.AllTasksCount;
            }
        }
        (int vtComp, int vtTotal) = VentEnterTask.TaskWinCountData();
        return (completed + vtComp, all + vtTotal);
    }

    public static void ShowMyRoleInfo(PlayerControl player, byte PlayerId = byte.MaxValue)
    {
        if (!GameStates.IsInGame) return;
        string formatTag = "<size=70%><line-height=1.6pic>";

        var sb = new StringBuilder();
        var myRole = player.GetCustomRole();
        var roleInfoLong = player.GetRoleInfo(true);
        if (myRole == CustomRoles.Potentialist)
        {
            myRole = CustomRoles.Crewmate;
            roleInfoLong = GetString("PotentialistInfo");
        }

        var roleName = myRole.ToString();
        if (myRole == CustomRoles.Bakery && Bakery.IsNeutral(player))
        {
            roleName = "NBakery";
        }

        string RoleInfoTitleString = $"{GetString("RoleInfoTitle")}";
        string RoleInfoTitle = $"{ColorString(GetRoleColor(myRole), RoleInfoTitleString)}";

        var roleString = $"<size=85%>{GetString(roleName)}</size>".Color(GetRoleColor(myRole).ToReadableColor());
        var roleInfoString = $"\n{roleInfoLong}</line-height></size>";
        sb.Append(roleString).Append(formatTag).Append(roleInfoString);

        SendMessageAutoSplitAndClearSB(PlayerId, sb, RoleInfoTitle, formatTag);

        if (!myRole.IsDontShowOptionRole() && myRole != CustomRoles.GM)
        {
            formatTag = "<size=65%><line-height=1.5pic>";
            ShowChildrenSettings(Options.CustomRoleSpawnChances[myRole], ref sb);
            if (sb.Length > 0)
            {
                sb.Insert(0, formatTag);
                SendMessageAutoSplitAndClearSB(PlayerId, sb, "", formatTag);
            }
        }

        formatTag = "<size=70%><line-height=1.6pic>";
        foreach (var subRole in player.GetCustomSubRoles())
        {
            if (subRole != CustomRoles.NotAssigned)
            {
                if (myRole == CustomRoles.ChainShifter && subRole == CustomRoles.ChainShifterAddon) continue;

                var subroleName = subRole.ToString();
                if (subRole == CustomRoles.ChainShifterAddon)
                {
                    subroleName = CustomRoles.ChainShifter.ToString();
                }

                var subroleString = $"<size=85%>{GetString(subroleName)}</size>".Color(GetRoleColor(subRole).ToReadableColor());
                var subroleInfoString = $"{GetString($"{subroleName}InfoLong")}</line-height></size>";

                sb.Append(subroleString).Append(formatTag).Append(subroleInfoString);

                SendMessageAutoSplitAndClearSB(PlayerId, sb, "", formatTag);
            }
        }
    }

    private static string GetRoleInfoLongText(CustomRoles role)
    {
        var r = role.VanillaRoleConversion();
        string roleInfoLong = "";
        if (Translator.HasString($"{role}InfoLong"))
        {
            roleInfoLong = GetString($"{role}InfoLong");
        }
        else if (Translator.HasString($"{r}InfoLong"))
        {
            roleInfoLong = GetString($"{r}InfoLong");
        }
        else if (r.IsVanilla())
        {
            var tag = "BlurbLong";
            if (r is CustomRoles.Impostor or CustomRoles.Crewmate or CustomRoles.Viper)
            {
                tag = "Blurb";
            }
            roleInfoLong = "\n" + GetString($"{r}{tag}");
        }
        else
        {
            roleInfoLong = GetString($"{role.ToString()}InfoLong");
        }

        return roleInfoLong;
    }

    public static string GetRoleInfoLongWithColor(CustomRoles role)
    {
        string roleInfoLong = GetRoleInfoLongText(role);

        return $"{GetString(role.ToString()).Color(GetRoleColor(role).ToReadableColor())}\n{roleInfoLong}";
    }

    public static void ShowRoleInfoLong(CustomRoles role, byte PlayerId = byte.MaxValue)
    {
        var sb = new StringBuilder();
        var r = role.VanillaRoleConversion();
        string roleInfoLong = GetRoleInfoLongText(r);

        string formatTag = "<size=70%><line-height=1.6pic>";

        var roleString = $"<size=85%>{GetString(role.ToString())}</size>".Color(GetRoleColor(role).ToReadableColor());
        sb.Append(roleString).Append(formatTag).Append(roleInfoLong).Append("</line-height></size>");

        SendMessageAutoSplitAndClearSB(PlayerId, sb, "", formatTag);

        if (!role.IsDontShowOptionRole() && role != CustomRoles.GM)
        {
            formatTag = "<size=65%><line-height=1.5pic>";
            ShowChildrenSettings(Options.CustomRoleSpawnChances[role], ref sb);
            if (sb.Length > 0)
            {
                sb.Insert(0, formatTag);
                SendMessageAutoSplitAndClearSB(PlayerId, sb, "", formatTag);
            }
        }
    }

    // Help Now
    public static void ShowActiveSettingsHelp(byte PlayerId = byte.MaxValue)
    {
        string formatTag = "<size=65%><line-height=1.5pic>";

        if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
        {
            SendMessageAutoSplit(GetString("CurrentActiveSettingsHelp") + ":", true, sendTo: PlayerId);
            SendMessageAutoSplit(GetString("HideAndSeekInfo"), true, sendTo: PlayerId);
            if (CustomRoles.HASFox.IsEnable()) { SendMessageAutoSplit(GetRoleName(CustomRoles.HASFox) + GetString("HASFoxInfoLong"), true, sendTo: PlayerId); }
            if (CustomRoles.HASTroll.IsEnable()) { SendMessageAutoSplit(GetRoleName(CustomRoles.HASTroll) + GetString("HASTrollInfoLong"), true, sendTo: PlayerId); }
        }
        else if (Options.IsCCMode)
        {
            CatchCat.Infomation.ShowSettingHelp(PlayerId);
        }
        else
        {
            //if (Options.IsONMode)
            //{
            //    SendMessage(GetString("ONInfoStart") + ":", PlayerId);
            //    SendMessage(GetString("ONInfo1"), PlayerId);
            //    SendMessage(GetString("ONInfo2"), PlayerId);
            //    SendMessage(GetString("ONInfo3"), PlayerId);
            //}
            //else

            //if (Options.DisableDevices.GetBool()) { SendMessage(GetString("DisableDevicesInfo"), PlayerId); }
            //if (Options.SyncButtonMode.GetBool()) { SendMessage(GetString("SyncButtonModeInfo"), PlayerId); }
            //if (Options.SabotageTimeControl.GetBool()) { SendMessage(GetString("SabotageTimeControlInfo"), PlayerId); }

            formatTag = "<size=70%><line-height=1.6pic>";
            if (Options.RandomMapsMode.GetBool())
            {
                SendMessageAutoSplit($"{formatTag}{GetString("RandomMapsModeInfo")}", false, "", PlayerId, formatTag);
            }
            if (Options.IsStandardHAS)
            {
                SendMessageAutoSplit($"{formatTag}{GetString("StandardHASInfo")}", false, "", PlayerId, formatTag);
            }
            if (Options.EnableGM.GetBool())
            {
                SendMessageAutoSplit($"{formatTag}{GetRoleName(CustomRoles.GM)}{GetString("GMInfoLong")}", false, "", PlayerId, formatTag);
            }

            foreach (var role in CustomRolesHelper.AllStandardRoles)// OneNight追加時にワンナイト役職も含める
            {
                //if (Options.IsONMode && !role.IsONRole()) continue;
                if (!role.IsEnable() || role.IsVanilla()) continue;
                if (role is CustomRoles.NormalImpostor) continue;

                string infoLongText = "";
                var roleName = Enum.GetName(typeof(CustomRoles), role);
                var vanillaName = Enum.GetName(typeof(CustomRoles), role.VanillaRoleConversion());
                if (Translator.HasString(roleName + "InfoLong"))
                {
                    infoLongText = GetString(roleName + "InfoLong");
                }
                else if (Translator.HasString(vanillaName + "InfoLong"))
                {
                    infoLongText = GetString(vanillaName + "InfoLong");
                }
                else if (role.IsNormalVanillaRole())
                {
                    infoLongText = '\n' + GetString(vanillaName + "BlurbLong");
                }
                else
                {
                    infoLongText = GetString(roleName + "InfoLong");
                }

                var sb = new StringBuilder();
                formatTag = "<size=70%><line-height=1.6pic>";

                sb.Append($"<size=85%>{GetRoleName(role)}</size>".Color(GetRoleColor(role).ToReadableColor()))
                    .Append(formatTag).Append('\n').Append(infoLongText);
                SendMessageAutoSplitAndClearSB(PlayerId, sb, "", formatTag);

                //setting
                formatTag = "<size=60%><line-height=1.5pic>";
                ShowChildrenSettings(Options.CustomRoleSpawnChances[role], ref sb);
                if (sb.Length > 0)
                {
                    sb.Insert(0, formatTag);
                    SendMessageAutoSplit(sb.ToString(), false, "", PlayerId, formatTag);
                }
            }

            foreach (var role in CustomRolesHelper.AllAddOnRoles.Where(role => role.IsOtherAddOn()))
            {
                if (!role.IsEnable()) continue;
                var addonName = role.ToString();
                var sb = new StringBuilder();
                formatTag = "<size=70%><line-height=1.6pic>";

                sb.Append($"<size=85%>{GetRoleName(role)}</size>".Color(GetRoleColor(role).ToReadableColor()))
                    .Append(formatTag).Append(GetString($"{addonName}InfoLong"));
                SendMessageAutoSplitAndClearSB(PlayerId, sb, "", formatTag);

                //setting
                formatTag = "<size=60%><line-height=1.5pic>";
                ShowChildrenSettings(Options.CustomRoleSpawnChances[role], ref sb);
                if (sb.Length > 0)
                {
                    sb.Insert(0, formatTag);
                    SendMessageAutoSplit(sb.ToString(), false, "", PlayerId, formatTag);
                }
            }

            foreach (var role in CustomRolesHelper.AllAddOnRoles.Where(role => role.IsAddOn()))
            {
                if (!role.IsEnable()) continue;
                var addonName = role.ToString();
                var sb = new StringBuilder();
                formatTag = "<size=70%><line-height=1.6pic>";

                sb.Append($"<size=85%>{GetRoleName(role)}</size>".Color(GetRoleColor(role).ToReadableColor()))
                    .Append(formatTag).Append(GetString($"{addonName}InfoLong"));

                SendMessageAutoSplit(sb.ToString(), false, "", PlayerId, formatTag);
            }
        }
        if (Options.NoGameEnd.GetBool())
        {
            formatTag = "<size=70%><line-height=1.6pic>";
            SendMessageAutoSplit($"{formatTag}{GetString("NoGameEndInfo")}", false, "", PlayerId, formatTag);
        }
    }
    // Now
    public static void ShowActiveSettings(byte PlayerId = byte.MaxValue)
    {
        bool roleAssignRandomMode = RoleAssignManager.OptionAssignMode.GetBool();
        string formatTag = $"<size={ActiveSettingsSize}>";

        var title = $"【{GetString("Settings")}】".Color(Color.yellow);
        var mapId = Main.NormalOptions.MapId;
        if (Options.HideGameSettings.GetBool() && PlayerId != byte.MaxValue)
        {
            SendMessageAutoSplit(GetString("Message.HideGameSettings"), true, title, PlayerId);
            return;
        }
        var sb = new StringBuilder();
        if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
        {
            sb.Append(GetString("Roles")).Append(':');
            if (CustomRoles.HASFox.IsEnable()) sb.AppendFormat("\n{0}:{1}", GetRoleName(CustomRoles.HASFox), CustomRoles.HASFox.GetCount());
            if (CustomRoles.HASTroll.IsEnable()) sb.AppendFormat("\n{0}:{1}", GetRoleName(CustomRoles.HASTroll), CustomRoles.HASTroll.GetCount());
            SendMessageAutoSplit(sb.ToString(), true, title, PlayerId);
            sb.Clear().Append(GetString("Settings")).Append(':');
            sb.Append(GetString("HideAndSeek"));
            SendMessageAutoSplitAndClearSB(PlayerId, sb, title, formatTag);
        }
        else if (Options.IsCCMode)
        {
            CatchCat.Infomation.ShowSetting(sb);
            SendMessageAutoSplitAndClearSB(PlayerId, sb, title, formatTag);
        }
        else
        {
            //if (Options.IsONMode)
            //{
            //    sb.Append(GetString("ONInfoWarning")).Append("\n");
            //    sb.Append(GetString("Settings")).Append(":");
            //    foreach (var role in Options.CustomRoleCounts)
            //    {
            //        if (role.Key.IsEnable() && role.Key.IsOneNightRoles())
            //        {
            //            sb.Append($"\n【{GetRoleName(role.Key)}×{role.Key.GetCount()}】\n");
            //            ShowChildrenSettings(Options.CustomRoleSpawnChances[role.Key], ref sb);
            //            var text = sb.ToString();
            //            sb.Clear().Append(text);
            //        }
            //    }
            //}
            //else
            {
                sb.AppendFormat("<size={0}>", ActiveSettingsSize);

                formatTag = "<size=65%><line-height=1.5pic>";
                sb.AppendFormat("<size={0}>【{1}: {2}】\n<line-height=1.5pic>", "65%", RoleAssignManager.OptionAssignMode.GetName(true), RoleAssignManager.OptionAssignMode.GetString());
                if (roleAssignRandomMode)
                {
                    ShowChildrenSettings(RoleAssignManager.OptionAssignMode, ref sb);
                }
                sb.Append("\n</line-height></size>");
                SendMessageAutoSplitAndClearSB(PlayerId, sb, title, formatTag);

                foreach (var role in Options.CustomRoleCounts.Keys)
                {
                    if (!role.IsEnable() || role is CustomRoles.HASFox or CustomRoles.HASTroll
                        || role.IsCCRole() /*|| role.Key.IsONRole()*/)
                    {
                        continue;
                    }

                    formatTag = "<size=85%>";
                    sb.Append(formatTag);
                    if (role.IsAddOn() || role.IsOtherAddOn())
                    {
                        sb.Append("<color=#c71585>○</color>");
                    }
                    else if (role.GetCustomRoleTypes() == CustomRoleTypes.Unit)
                    {
                        sb.Append("<color=#7fff00>Ⓤ</color>");
                    }
                    else
                    {
                        sb.Append(GetTeamMark(role, 85, false));
                    }

                    sb.Append($"<u><b>{GetRoleName(role)}</b></u>".Color(GetRoleColor(role).ToReadableColor()));
                    sb.AppendFormat(" x{0}{1}{2}\n", role.GetCount(), role.IsPairRole() ? GetString("Pair") : "", roleAssignRandomMode ? $"</size><size=70%> ({role.GetChance()}%)</size>" : "");

                    formatTag = "<size=65%><line-height=1.5pic>";
                    sb.Append(formatTag);
                    ShowChildrenSettings(Options.CustomRoleSpawnChances[role], ref sb);
                    sb.Append("</line-height>\n</size>");

                    SendMessageAutoSplitAndClearSB(PlayerId, sb, formatTag: formatTag);
                }
            }

            formatTag = "<size=65%><line-height=1.5pic>";
            foreach (var opt in OptionItem.AllOptions.Where(x => x.GetBool() && x.Parent == null && x.Id >= 100000 && !x.IsHiddenOn(Options.CurrentGameMode)))
            {
                // 常時表示しないオプション
                if (Options.NotShowOption(opt.Name)) continue;

                // アクティブマップ毎に表示しないオプション
                if (opt.Name == "MapOption_Skeld" && !Options.IsActiveSkeld) continue;
                if (opt.Name == "MapOption_MiraHQ" && !Options.IsActiveMiraHQ) continue;
                if (opt.Name == "MapOption_Polus" && !Options.IsActivePolus) continue;
                if (opt.Name == "MapOption_Airship" && !Options.IsActiveAirship) continue;
                if (opt.Name == "MapOption_Fungle" && !Options.IsActiveFungle) continue;

                if (opt.Name is "NameChangeMode" && Options.GetNameChangeModes() != NameChange.None)
                {
                    sb.Append($"<size=72%>◆<u>{opt.GetName(true)}</u> ：{opt.GetString()}\n</size>");
                }
                else if (opt.Name is "SyncColorMode" && Options.GetSyncColorMode() != SyncColorMode.None)
                {
                    sb.Append($"<size=72%>◆<u>{opt.GetName(true)}</u> ：{opt.GetString()}\n</size>");
                }
                else
                {
                    sb.Append($"<size=72%>◆<u>{opt.GetName(true)}</u>\n</size>");
                }

                sb.Append(formatTag);
                ShowChildrenSettings(opt, ref sb);
                sb.Append("</line-height>\n</size>");
            }
            if (sb.Length > formatTag.Length)
            {
                SendMessageAutoSplitAndClearSB(PlayerId, sb, formatTag: formatTag);
            }
        }
    }

    public static void CopyCurrentSettings()
    {
        var sb = new StringBuilder();
        if (Options.HideGameSettings.GetBool() && !AmongUsClient.Instance.AmHost)
        {
            ClipboardHelper.PutClipboardString(GetString("Message.HideGameSettings"));
            return;
        }
        sb.Append($"━━━━━━━━━━━━【{GetString("Roles")}】━━━━━━━━━━━━");
        foreach (var role in Options.CustomRoleCounts)
        {
            if (!role.Key.IsEnable() || role.Key is CustomRoles.HASFox or CustomRoles.HASTroll
                || role.Key.IsCCRole() /*|| role.Key.IsONRole()*/) continue;

            if (role.Key.IsAddOn() || role.Key.IsOtherAddOn())
                sb.Append($"\n〖{GetRoleName(role.Key)}×{role.Key.GetCount()}〗\n");
            else
                sb.Append($"\n【{GetRoleName(role.Key)}×{role.Key.GetCount()}】\n");
            ShowChildrenSettings(Options.CustomRoleSpawnChances[role.Key], ref sb);
            var text = sb.ToString();
            sb.Clear().Append(text.RemoveHtmlTags());
        }
        sb.Append($"━━━━━━━━━━━━【{GetString("Settings")}】━━━━━━━━━━━━");
        foreach (var opt in OptionItem.AllOptions.Where(x => x.GetBool() && x.Parent == null && x.Id >= 100000 && !x.IsHiddenOn(Options.CurrentGameMode)))
        {
            if (!Options.NotShowOption(opt.Name))
                sb.Append($"\n【{opt.GetName(true)}】\n");
            ShowChildrenSettings(opt, ref sb);
            var text = sb.ToString();
            sb.Clear().Append(text.RemoveHtmlTags());
        }
        sb.Append($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        ClipboardHelper.PutClipboardString(sb.ToString());
    }
    // Now Role
    public static void ShowActiveRoles(byte PlayerId = byte.MaxValue)
    {
        if (Options.HideGameSettings.GetBool() && PlayerId != byte.MaxValue)
        {
            SendMessageAutoSplit(GetString("Message.HideGameSettings"), true, sendTo: PlayerId);
            return;
        }

        bool roleAssignRandomMode = RoleAssignManager.OptionAssignMode.GetBool();
        string formatTag = $"<size=80%><line-height=1.8pic>";
        var sb = new StringBuilder();

        //if (Options.IsONMode) sb.Append("\n").Append(GetString("ONInfoWarning")).Append("\n");
        if (Options.EnableGM.GetBool())
        {
            sb.AppendFormat("{0}{1} ：{2}</size>\n</line-height>", formatTag, $"<color={GetRoleColorCode(CustomRoles.GM)}>{GetRoleName(CustomRoles.GM)}</color>", Options.EnableGM.GetString());
        }
        // TOHY独自のMODゲームモードがあるため各モードに分けてに書き換え
        if (Options.CurrentGameMode != CustomGameMode.Standard)
        {
            CustomRoles[] targetRoles = Array.Empty<CustomRoles>();
            if (Options.IsHASMode) targetRoles = CustomRolesHelper.AllHASRoles;
            else if (Options.IsCCMode) targetRoles = CustomRolesHelper.AllCCRoles.Where(role => role.IsCCLeaderRoles()).ToArray();
            //else if (Options.IsONMode) targetRoles = CustomRolesHelper.AllONRoles;

            sb.Append(formatTag);
            foreach (CustomRoles role in targetRoles)
            {
                if (!role.IsEnable()) continue;

                // 役職名表示
                sb.Append($" {GetRoleName(role)}".Color(GetRoleColor(role)));
                // 確率＆人数
                sb.Append($" x{role.GetCount()}\n");
            }
            SendMessageAutoSplitAndClearSB(PlayerId, sb, $"【{GetString("Roles")}】".Color(Color.yellow), formatTag);
        }
        else
        {
            sb.Append(formatTag);
            foreach (CustomRoles role in CustomRolesHelper.AllStandardRoles)
            {
                if (!role.IsEnable()) continue;
                // バニラ役職(元)は反映させないので表示させない
                if (role.IsVanilla()) continue;

                // 陣営ごとのマーク
                if (role.GetCustomRoleTypes() == CustomRoleTypes.Unit)
                {
                    sb.Append("<color=#7fff00>Ⓤ</color>");
                }
                else
                {
                    sb.Append(GetTeamMark(role, 80, false));
                }

                // 役職名表示
                sb.Append($" {GetRoleName(role)}".Color(GetRoleColor(role)));
                // 確率＆人数
                sb.AppendFormat(" x{0}{1}{2}\n", role.GetCount(), role.IsPairRole() ? GetString("Pair") : "", roleAssignRandomMode ? $"<size=70%> ({role.GetChance()}%)</size>" : "");
            }
            SendMessageAutoSplitAndClearSB(PlayerId, sb, $"【{GetString("Roles")}】".Color(Color.yellow), formatTag);

            formatTag = $"<size=70%><line-height=1.5pic>";
            sb.Append(formatTag);
            foreach (CustomRoles role in CustomRolesHelper.AllAddOnRoles)
            {
                if (!role.IsEnable()) continue;

                // 陣営ごとのマーク
                sb.Append("<color=#ee82ee>○</color>");
                // 役職名表示
                sb.Append($" {GetRoleName(role)}".Color(GetRoleColor(role)));
                // 確率＆人数
                sb.AppendFormat(" x{0}{1}\n", role.GetCount(), roleAssignRandomMode ? $"<size=65%> ({role.GetChance()}%)</size>" : "");
            }
            if (sb.Length > formatTag.Length)
            {
                SendMessageAutoSplitAndClearSB(PlayerId, sb, string.Empty, formatTag);
            }
        }
    }

    public static void ShowChildrenSettings(OptionItem option, ref StringBuilder sb, int deep = 0)
    {
        foreach (var opt in option.Children.Select((v, i) => new { Value = v, Index = i + 1 }))
        {
            if (opt.Value.Name == "Maximum") continue;//Maximumの項目は飛ばす
            if (opt.Value.Parent.Name == "displayComingOut%type%" && !opt.Value.GetBool()) continue;

            if (opt.Value.Parent.Name == "AddOnBuffAssign" && !opt.Value.GetBool()) continue;
            if (opt.Value.Parent.Name == "AddOnBuffAssign%role%" && !opt.Value.GetBool()) continue;
            if (opt.Value.Parent.Name == "AddOnDebuffAssign" && !opt.Value.GetBool()) continue;
            if (opt.Value.Parent.Name == "AddOnDebuffAssign%role%" && !opt.Value.GetBool()) continue;
            if (opt.Value.Parent.Name == "SkinControle" && !opt.Value.GetBool()) continue;
            if (opt.Value.Parent.Name == "DisableTasks" && !opt.Value.GetBool()) continue;
            if (opt.Value.Parent.Name == "EvilHackerFixedRole" && !opt.Value.GetBool()) continue;

            if (deep > 0)
            {
                sb.Append(string.Concat(Enumerable.Repeat("┃", Mathf.Max(deep - 1, 0))));
                sb.Append(opt.Index == option.Children.Count ? "┗ " : "┣ ");
            }
            sb.Append($"{opt.Value.GetName(true)} ：{opt.Value.GetString()}\n");
            if (opt.Value.GetBool()) ShowChildrenSettings(opt.Value, ref sb, deep + 1);
        }
    }
    public static void ShowVanillaSetting(byte PlayerId = byte.MaxValue)
    {
        string formatTag = $"<size=70%><line-height=1.6pic>";

        StringBuilder message = new();
        message.Append(formatTag);
        foreach (var s in GameOptionsManager.Instance.CurrentGameOptions.ToHudString(GameData.Instance ? GameData.Instance.PlayerCount : 10))
        {
            if (s == '科') break;
            message.Append(s);
        }
        SendMessageAutoSplit(message.ToString(), true, "【Vanilla Setting】", PlayerId, formatTag);
    }

    public static void ShowLastResult(byte PlayerId = byte.MaxValue)
    {
        if (AmongUsClient.Instance.IsGameStarted)
        {
            SendMessageAutoSplit(GetString("CantUse.lastresult"), true, sendTo: PlayerId);
            return;
        }
        var sb = new StringBuilder();
        var winnerColor = ((CustomRoles)CustomWinnerHolder.WinnerTeam).GetRoleInfo()?.RoleColor ?? Palette.DisabledGrey;

        sb.Append("""<align="center">""");
        sb.Append("<size=120%>").Append(GetString("LastResult")).Append("</size>").Append('\n');
        sb.Append(SetEverythingUpPatch.LastWinsText.Mark(winnerColor, false)).Append('\n');
        sb.Append("</align>");

        string formatTag = $"<size=70%><line-height=1.6pic>";

        sb.Append(formatTag);
        List<byte> cloneRoles = new(PlayerState.AllPlayerStates.Keys);
        foreach (var id in Main.winnerList)
        {
            sb.Append($"★ ".Color(winnerColor)).Append(SummaryTexts(id, true)).Append('\n');
            cloneRoles.Remove(id);
        }
        SendMessageAutoSplitAndClearSB(PlayerId, sb, formatTag: formatTag);

        sb.Append(formatTag);
        foreach (var id in cloneRoles)
        {
            sb.Append($"　 ").Append(SummaryTexts(id, true)).Append('\n');
        }
        SendMessageAutoSplitAndClearSB(PlayerId, sb, formatTag: formatTag);
    }
    public static void ShowKillLog(byte PlayerId = byte.MaxValue)
    {
        string formatTag = $"<size=70%><line-height=1.6pic>";

        if (GameStates.IsInGame)
        {
            SendMessageAutoSplit($"{formatTag}{GetString("CantUse.killlog")}", true, "", PlayerId, formatTag);
            return;
        }
        SendMessageAutoSplit($"{formatTag}{EndGamePatch.KillLog}", true, "", PlayerId, formatTag);
    }

    public static string GetTeamMark(CustomRoles role, int sizePer, bool sizeTag = true)
    {
        string text = "　";
        if (role.IsImpostor()) text = "<color=#ff1919>Ⓘ</color>";
        else if (role.IsMadmate()) text = "<color=#ff4500>Ⓜ</color>";
        else if (role.IsCrewmate()) text = "<color=#7ee6e6>Ⓒ</color>";
        else if (role.IsNeutral()) text = "<color=#ffa500>Ⓝ</color>";

        return sizeTag ? $"<size={sizePer}%>{text}</size>" : text;
    }

    public static void ShowHelp(byte PlayerId = byte.MaxValue)
    {
        string formatTag = $"<size=70%><line-height=1.6pic>";
        StringBuilder sb = new();

        sb.Append(formatTag);
        sb.Append(GetString("CommandList"));
        sb.Append($"\n/winner - {GetString("Command.winner")}");
        sb.Append($"\n/lastresult - {GetString("Command.lastresult")}");
        sb.Append($"\n/rename - {GetString("Command.rename")}");
        sb.Append($"\n/now - {GetString("Command.now")}");
        sb.Append($"\n/h now - {GetString("Command.h_now")}");
        sb.Append($"\n/h roles {GetString("Command.h_roles")}");
        sb.Append($"\n/h addons {GetString("Command.h_addons")}");
        sb.Append($"\n/h modes {GetString("Command.h_modes")}");
        sb.Append($"\n/dump - {GetString("Command.dump")}");
        sb.Append($"\n/brackout - {GetString("Command.killflashall")}");
        sb.Append($"\n\n視界が暗転した参加者が発生した場合は、\nチャットコマンド[/brackout・/bo]か、左Control,K,Lを同時に押下してください");

        SendMessageAutoSplit(sb.ToString(), true, sendTo: PlayerId);
    }

    private static void SendMessageAutoSplitAndClearSB(byte PlayerId, StringBuilder sb, string title = "", string formatTag = "")
    {
        bool showTitle = title != string.Empty;
        SendMessageAutoSplit(sb.ToString(), showTitle, title, PlayerId, formatTag);
        sb.Clear();
    }

    /*public static void SendMessage(string text, byte sendTo = byte.MaxValue, string title = "")
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (title == "") title = "<color=#aaaaff>" + GetString("DefaultSystemMessageTitle") + "</color>";
        else title = title.Color(Color.white);

        Logger.Info($"[MessagesToSend.Add] sendTo: {sendTo}", "SendMessage");
        Main.MessagesToSend.Add(($"<align={"left"}><size=90%>{text}</size></align>", sendTo, $"<align={"left"}>{title}</align>", false));
    }*/
    public static void SendMessageAutoSplit(string text, bool showTitle, string title = "", byte sendTo = byte.MaxValue, string formatTag = "<size=70%><line-height=1.6pic>")
    {
        if (!AmongUsClient.Instance.AmHost) return;

        const int MAX_LENGTH = 320;
        const int MAX_LINES = 13;
        // 1行が長すぎると下の分割では切れず、1パケットの上限(1200バイト)を超えちゃうようなので
        const int MAX_LINE_BYTES = 900;
        const string FORMAT_TAG_START = "<align=left><color=#ffffff>";

        string titleText = (title == "") ? $"<color=#aaaaff>{GetString("DefaultSystemMessageTitle")}</color>" : title;

        string fullText;
        if (showTitle)
        {
            fullText = $"{FORMAT_TAG_START}{titleText}\n{formatTag}{text}";
        }
        else
        {
            fullText = $"{FORMAT_TAG_START}{formatTag}{text}";
        }

        // 一回の送信で収まる場合はそのまま送信
        if (fullText.Length <= MAX_LENGTH && (fullText.Split("\n")?.Length ?? 0) <= MAX_LINES
            && Encoding.UTF8.GetByteCount(fullText) <= MAX_LINE_BYTES)
        {
            Main.MessagesToSend.Add((fullText, sendTo, "", true));
            return;
        }

        var lines = new List<string>();
        foreach (var line in text.Split("\n"))
        {
            lines.AddRange(SplitLineByBytes(line, MAX_LINE_BYTES));
        }
        var chunk = new List<string>();

        bool showedTitle = false;
        bool firstSending = true;

        for (int i = 0; i < lines.Count; i++)
        {
            chunk.Add(lines[i]);

            string chunkText;
            if (showTitle && !showedTitle)
            {
                chunkText = firstSending ?
                    $"{FORMAT_TAG_START}{titleText}\n{string.Join("\n", chunk)}"
                    : $"{FORMAT_TAG_START}{titleText}\n{formatTag}{string.Join("\n", chunk)}";
            }
            else
            {
                chunkText = firstSending ? $"{FORMAT_TAG_START}{string.Join("\n", chunk)}"
                    : $"{FORMAT_TAG_START}{formatTag}{string.Join("\n", chunk)}";
            }

            bool willExceed = chunkText.Length > MAX_LENGTH || chunk.Count > MAX_LINES
                || Encoding.UTF8.GetByteCount(chunkText) > MAX_LINE_BYTES;
            if (willExceed)
            {
                string sendText = string.Empty;

                if (chunk.Count == 1)
                {
                    sendText = chunkText;
                    chunk.Clear();
                }
                else
                {
                    var sendRaw = string.Join("\n", chunk.Take(chunk.Count - 1));
                    if (showTitle && !showedTitle)
                    {
                        sendText = firstSending ? $"{FORMAT_TAG_START}{titleText}\n{sendRaw}"
                            : $"{FORMAT_TAG_START}{titleText}\n{formatTag}{sendRaw}";
                    }
                    else
                    {
                        sendText = firstSending ? $"{FORMAT_TAG_START}{sendRaw}"
                            : $"{FORMAT_TAG_START}{formatTag}{sendRaw}";
                    }
                    var last = chunk.Last();
                    chunk.Clear();
                    chunk.Add(last);
                }

                if (HasVisibleText(sendText))
                {
                    Main.MessagesToSend.Add((RemoveFirstNewLine(sendText), sendTo, "", true));
                    showedTitle = true;
                    firstSending = false;
                }
            }
        }

        // 残りを送信
        if (chunk.Count > 0)
        {
            string finalText;
            var finalRaw = string.Join("\n", chunk);
            if (showTitle && !showedTitle)
            {
                finalText = firstSending ? $"{FORMAT_TAG_START}{titleText}\n{finalRaw}"
                    : $"{FORMAT_TAG_START}{titleText}\n{formatTag}{finalRaw}";
            }
            else
            {
                finalText = firstSending ? $"{FORMAT_TAG_START}{finalRaw}"
                    : $"{FORMAT_TAG_START}{formatTag}{finalRaw}";
            }

            if (HasVisibleText(finalRaw))
            {
                Main.MessagesToSend.Add((RemoveFirstNewLine(finalText), sendTo, "", true));
            }
        }
    }
    private static List<string> SplitLineByBytes(string line, int maxBytes)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(line) || Encoding.UTF8.GetByteCount(line) <= maxBytes)
        {
            result.Add(line);
            return result;
        }

        var sb = new StringBuilder();
        var bytes = 0;
        var inTag = false;
        for (int i = 0; i < line.Length; i++)
        {
            var charLength = char.IsHighSurrogate(line[i]) && i + 1 < line.Length ? 2 : 1;
            var piece = line.Substring(i, charLength);
            var pieceBytes = Encoding.UTF8.GetByteCount(piece);

            if (line[i] == '<') inTag = true;
            if (!inTag && sb.Length > 0 && bytes + pieceBytes > maxBytes)
            {
                result.Add(sb.ToString());
                sb.Clear();
                bytes = 0;
            }
            sb.Append(piece);
            bytes += pieceBytes;
            if (line[i] == '>') inTag = false;

            i += charLength - 1;
        }
        if (sb.Length > 0) result.Add(sb.ToString());
        return result;
    }

    private static bool HasVisibleText(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        string withoutTags = Regex.Replace(text, "<.*?>", "");
        withoutTags = withoutTags.Replace("\r", "").Replace("\n", "").Replace("\t", "");
        return !string.IsNullOrWhiteSpace(withoutTags);
    }

    private static string RemoveFirstNewLine(string text)
    {
        int tagEndIndex = 0;

        while (tagEndIndex < text.Length && text[tagEndIndex] == '<')
        {
            int closeIndex = text.IndexOf('>', tagEndIndex);

            if (closeIndex < 0)
            {
                break;
            }

            tagEndIndex = closeIndex + 1;
        }

        if (tagEndIndex < text.Length && text[tagEndIndex] == '\n')
        {
            return text.Remove(tagEndIndex, 1);
        }

        return text;
    }

    public static void ApplySuffix()
    {
        var client = AmongUsClient.Instance;
        var localPlayer = PlayerControl.LocalPlayer;
        var playerData = DataManager.player;
        if (client == null || !client.AmHost
            || localPlayer == null
            || playerData?.Customization == null)
            return;

        string name = playerData.Customization.Name;
        if (Main.nickName != "") name = Main.nickName;
        if (client.IsGameStarted)
        {
            if (Main.nickName == "")
            {
                if (Options.GetNameChangeModes() == NameChange.Color)
                {
                    if (localPlayer.Is(CustomRoles.Rainbow))
                        name = GetString("RainbowColor");
                    else if (Camouflage.PlayerSkins.TryGetValue(localPlayer.PlayerId, out var playerSkin))
                        name = Palette.GetColorName(playerSkin.ColorId);
                }
            }
        }
        else
        {
            if (Options.IsCCMode)
                name = $"<color={Main.ModColor}>{GetString("CatchCat")}</color>\r\n" + name;
            //else if (Options.IsONMode)
            //    name = $"<color={GetRoleColorCode(CustomRoles.ONVillager)}>TOH_Y {GetString("OneNight")}</color>\r\n" + name;
            else if (client.IsGamePublic)
                name = $"<color={Main.ModColor}>TownOfHost_Y v{Main.PluginVersion}</color>\r\n" + name;
            switch (Options.GetSuffixMode())
            {
                case SuffixModes.None:
                    break;
                case SuffixModes.TOH_Y:
                    name += $"\r\n<color={Main.ModColor}>TOH_Y v{Main.PluginVersion}</color>";
                    break;
                case SuffixModes.Streaming:
                    name += $"\r\n<color={Main.ModColor}>{GetString("SuffixMode.Streaming")}</color>";
                    break;
                case SuffixModes.Recording:
                    name += $"\r\n<color={Main.ModColor}>{GetString("SuffixMode.Recording")}</color>";
                    break;
                case SuffixModes.RoomHost:
                    name += $"\r\n<color={Main.ModColor}>{GetString("SuffixMode.RoomHost")}</color>";
                    break;
                case SuffixModes.OriginalName:
                    name += $"\r\n<color={Main.ModColor}>{playerData.Customization.Name}</color>";
                    break;
            }
        }
        if (name != localPlayer.name && localPlayer.CurrentOutfitType == PlayerOutfitType.Default)
            localPlayer.RpcSetName(name);
    }
    private static Dictionary<byte, PlayerControl> cachedPlayers = new(15);
    public static PlayerControl GetPlayerById(int playerId) => GetPlayerById((byte)playerId);
    public static PlayerControl GetPlayerById(byte playerId)
    {
        if (cachedPlayers.TryGetValue(playerId, out var cachedPlayer) && cachedPlayer != null)
        {
            return cachedPlayer;
        }
        var player = Main.AllPlayerControls.Where(pc => pc.PlayerId == playerId).FirstOrDefault();
        cachedPlayers[playerId] = player;
        return player;
    }
    public static PlayerControl GetPlayerByColorName(string colorName)
    {
        if (colorName == null) return null;
        return Main.AllPlayerControls.Where(pc =>
                GetColorTypeName(pc.Data.DefaultOutfit.ColorId).ToLower() == colorName.ToLower() ||
                Palette.GetColorName(pc.Data.DefaultOutfit.ColorId).ToLower() == colorName.ToLower()).FirstOrDefault();
    }
    public static string GetColorTypeName(int colorId)
    {
        if (colorId >= 0 && colorId < Palette.ColorNames.Length)
        {
            var name = Palette.ColorNames[colorId].ToString();
            return name[5..];
        }
        return "???";
    }

    public static NetworkedPlayerInfo GetPlayerInfoById(int PlayerId) =>
        GameData.Instance.AllPlayers.ToArray().Where(info => info.PlayerId == PlayerId).FirstOrDefault();
    private static StringBuilder SelfMark = new(20);
    private static StringBuilder SelfSuffix = new(20);
    private static StringBuilder SelfLower = new(20);
    private static StringBuilder TargetMark = new(20);
    private static StringBuilder TargetSuffix = new(20);
    public static void NotifyRoles(bool isForMeeting = false, PlayerControl SpecifySeer = null, bool NoCache = false, bool ForceLoop = false)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (Main.AllPlayerControls == null) return;

        //ミーティング中の呼び出しは不正
        if (GameStates.IsMeeting) return;

        if (MushroomMixupUpdateSystemPatch.InSabotage) return; //キノコカオス中は無効

        var caller = new System.Diagnostics.StackFrame(1, false);
        var callerMethod = caller.GetMethod();
        string callerMethodName = callerMethod?.Name;
        string callerClassName = callerMethod?.DeclaringType?.FullName;
        var logger = Logger.Handler("NotifyRoles");
        logger.Info("NotifyRolesが" + callerClassName + "." + callerMethodName + "から呼び出されました");
        HudManagerPatch.NowCallNotifyRolesCount++;
        HudManagerPatch.LastSetNameDesyncCount = 0;

        var seerList = PlayerControl.AllPlayerControls;
        if (SpecifySeer != null)
        {
            seerList = new();
            seerList.Add(SpecifySeer);
        }
        //seer:ここで行われた変更を見ることができるプレイヤー
        //target:seerが見ることができる変更の対象となるプレイヤー
        foreach (var seer in seerList)
        {
            //seerが落ちているときに何もしない
            if (seer == null || seer.Data.Disconnected) continue;

            string fontSize = isForMeeting ? "1.5" : Main.RoleTextSize.ToString();
            if (isForMeeting && (seer.GetClient().PlatformData.Platform is Platforms.Playstation or Platforms.Switch)) fontSize = "70%";
            logger.Info("NotifyRoles-Loop1-" + seer.GetNameWithRole() + ":START");

            var seerRole = seer.GetRoleClass();

            //名前の後ろに付けるマーカー
            SelfMark.Clear();

            //seer役職が対象のMark
            SelfMark.Append(seerRole?.GetMark(seer, isForMeeting: isForMeeting));
            //seerに関わらず発動するMark
            SelfMark.Append(CustomRoleManager.GetMarkOthers(seer, isForMeeting: isForMeeting));
            //Lovers
            SelfMark.Append(Lovers.GetMark(seer));
            //report
            if (ReportDeadBodyPatch.DontReportMarkList.Contains(seer.PlayerId))
                SelfMark.Append(ColorString(Palette.Orange, "◀×"));

            //Markとは違い、改行してから追記されます。
            SelfSuffix.Clear();

            //seer役職が対象のSuffix
            SelfSuffix.Append(seerRole?.GetSuffix(seer, isForMeeting: isForMeeting));
            //seerに関わらず発動するSuffix
            SelfSuffix.Append(CustomRoleManager.GetSuffixOthers(seer, isForMeeting: isForMeeting));
            // Management
            if (seer.Is(CustomRoles.Management))
            {
                SelfSuffix.Append(Management.GetSuffix(seer, isForMeeting: isForMeeting));
            }

            //TargetDeadArrow
            if (!isForMeeting) SelfSuffix.Append(TargetDeadArrow.GetDeadBodiesArrow(seer, seer));

            SelfLower.Clear();
            // ベントタスクの対象ベント表示
            SelfLower.Append(VentEnterTask.GetLowerText(seer, isForMeeting: isForMeeting));
            //seer役職が対象のLowerText
            SelfLower.Append(seerRole?.GetLowerText(seer, isForMeeting: isForMeeting));
            //seerに関わらず発動するLowerText
            SelfLower.Append(CustomRoleManager.GetLowerTextOthers(seer, isForMeeting: isForMeeting));

            //RealNameを取得 なければ現在の名前をRealNamesに書き込む
            string SeerRealName = seer.GetRealName(isForMeeting);

            if (!isForMeeting && (Options.IsCCMode || (MeetingStates.FirstMeeting && Options.ChangeNameToRoleInfo.GetBool())))
                SeerRealName = seer.GetRoleInfo();

            //seerの役職名とSelfTaskTextとseerのプレイヤー名とSelfMarkを合成
            var (enabled, text) = GetRoleNameAndProgressTextData(isForMeeting, seer);
            string SelfRoleName = enabled ? $"<size={fontSize}>{text}</size>" : "";
            string SelfDeathReason = seer.KnowDeathReason(seer) ? $"({ColorString(GetRoleColor(CustomRoles.Doctor), GetVitalText(seer.PlayerId))})" : "";

            StringBuilder SelfName = new();
            if (!(Options.IsSyncColorMode && isForMeeting && seer.IsAlive())
                || seer.Is(CustomRoles.Rainbow)
                || seer.Is(CustomRoles.Workaholic))
            {
                SelfName.Append(SelfRoleName).Append("\r\n");
            }

            Color SelfNameColor = seer.GetRoleColor();

            string t = "";
            //trueRoleNameでColor上書きあればそれにする
            seer.GetRoleClass()?.OverrideShowMainRoleText(ref SelfNameColor, ref t);//colorのみ

            bool selfNameOriginal = true;
            if (seer.Is(CustomRoles.SeeingOff) || seer.Is(CustomRoles.Sending) || seer.Is(CustomRoles.MadDilemma))
            {
                string str = Sending.RealNameChange();
                if (str != string.Empty)
                {
                    SelfName.Append(str);
                    selfNameOriginal = false;
                }
            }
            if (Options.IsSyncColorMode && isForMeeting && seer.IsAlive() &&
                !seer.Is(CustomRoleTypes.Impostor) &&
                !seer.Is(CustomRoles.Rainbow) &&
                !seer.Is(CustomRoles.Workaholic))
            {
                SelfName.Append($"{ColorString(Color.white, SeerRealName)}{SelfDeathReason}{SelfMark}");
            }
            else if (selfNameOriginal)
            {
                SelfName.Append($"{ColorString(SelfNameColor, SeerRealName)}{SelfDeathReason}{SelfMark}");
            }

            if (SelfSuffix.Length != 0)
            {
                SelfName.Append("\r\n").Append($"<size={fontSize}>{SelfSuffix}</size>");
            }
            if (SelfLower.Length != 0)
            {
                SelfName.Append("\r\n").Append($"<size={fontSize}>{SelfLower}</size>");
            }

            if (!isForMeeting) SelfName.Append("\r\n");

            //lobby中のバニラ視点にMOD名/Versionを記載
            //if (GameStates.IsLobby)
            //    SelfName = $"{$"<color={Main.ModColor}>TownOfHost_Y</color> v{Main.PluginVersion}\n\n".Color(Color.white)}</align>"
            //     + $"<line-height=6em>\n</line-height>" + SelfName + "<line-height=6em>\n</line-height>ㅤ";

            // ミーティングテキスト
            string name = MeetingDisplayText.AddTextForVanilla(seer, SelfName.ToString(), SelfSuffix.ToString(), SelfRoleName, isForMeeting);
            //適用
            seer.RpcSetNamePrivate(name, force: NoCache);

            //seerが死んでいる場合など、必要なときのみ第二ループを実行する
            if (seer.Data.IsDead //seerが死んでいる
                || seer.GetCustomRole().IsImpostor() //seerがインポスター
                || PlayerState.GetByPlayerId(seer.PlayerId).TargetColorData.Count > 0 //seer視点用の名前色データが一つ以上ある
                || seer.Is(CustomRoles.Arsonist)
                || seer.Is(CustomRoles.Lovers)
                || Witch.IsSpelled()
                || Bakery.IsPoisoned()
                || seer.Is(CustomRoles.Executioner)
                || seer.Is(CustomRoles.Doctor) //seerがドクター
                || seer.Is(CustomRoles.Puppeteer)
                || seer.Is(CustomRoles.God)
                || seer.IsNeutralKiller() //seerがキル出来るニュートラル
                || (IsActive(SystemTypes.Electrical) && CustomRoles.Mare.IsEnable())    //メアーが入っていない時は通さない
                || (IsActive(SystemTypes.Comms) && Options.CommsCamouflage.GetBool())   //カモフラオプションがない時は通さない
                || EvilDyer.IsColorCamouflage    //カモフラがない時は通さない
                || NoCache
                || ForceLoop
                || Options.IsCCMode
                || Options.GetNameChangeModes() == NameChange.Crew
                || (CustomRoles.Workaholic.IsEnable() && Workaholic.Seen)
                || CustomRoles.Rainbow.IsEnable()
                || (seer.Is(CustomRoles.FortuneTeller) && ((FortuneTeller)seer.GetRoleClass()).HasForecastResult())
                || seer.Is(CustomRoles.Sympathizer)
                || seer.Is(CustomRoles.Medic)
                || seer.Is(CustomRoles.GrudgeSheriff)
                || seer.Is(CustomRoles.AntiComplete)
                || seer.Is(CustomRoles.Totocalcio)
                || seer.Is(CustomRoles.Immoralist)
                || seer.Is(CustomRoles.LoyalDoggy)
                || seer.Is(CustomRoles.jO)
                || VentEnterTask.HaveTask(seer)

                || Duelist.CheckNotify(seer)
                )
            {
                foreach (var target in Main.AllPlayerControls)
                {
                    //targetがseer自身の場合は何もしない
                    if (target == seer) continue;
                    logger.Info("NotifyRoles-Loop2-" + target.GetNameWithRole() + ":START");

                    //名前の後ろに付けるマーカー
                    TargetMark.Clear();

                    //seer役職が対象のMark
                    TargetMark.Append(seerRole?.GetMark(seer, target, isForMeeting));
                    //seerに関わらず発動するMark
                    TargetMark.Append(CustomRoleManager.GetMarkOthers(seer, target, isForMeeting));
                    //Lovers
                    TargetMark.Append(Lovers.GetMark(seer, target));

                    //他人の役職とタスクは幽霊が他人の役職を見れるようになっていてかつ、seerが死んでいる場合のみ表示されます。それ以外の場合は空になります。
                    var targetRoleData = GetRoleNameAndProgressTextData(isForMeeting, seer, target);
                    var TargetRoleText = targetRoleData.enabled ? $"<size={fontSize}>{targetRoleData.text}</size>\r\n" : "";

                    TargetSuffix.Clear();
                    //seerに関わらず発動するLowerText
                    TargetSuffix.Append(CustomRoleManager.GetLowerTextOthers(seer, target, isForMeeting: isForMeeting));

                    //seer役職が対象のSuffix
                    TargetSuffix.Append(seerRole?.GetSuffix(seer, target, isForMeeting: isForMeeting));
                    //seerに関わらず発動するSuffix
                    TargetSuffix.Append(CustomRoleManager.GetSuffixOthers(seer, target, isForMeeting: isForMeeting));
                    // 空でなければ先頭に改行を挿入
                    if (TargetSuffix.Length > 0)
                    {
                        TargetSuffix.Insert(0, "\r\n<size={fontSize}>");
                        TargetSuffix.Append("</size>");
                    }

                    //RealNameを取得 なければ現在の名前をRealNamesに書き込む
                    string TargetPlayerName = isForMeeting ? target.GetRealName(true) : Main.AllPlayerNames[target.PlayerId];

                    //ターゲットのプレイヤー名の色を書き換えます。
                    TargetPlayerName = TargetPlayerName.ApplyNameColorData(seer, target, isForMeeting);

                    string TargetDeathReason = "";
                    if (seer.KnowDeathReason(target))
                        TargetDeathReason = $"({ColorString(GetRoleColor(CustomRoles.Doctor), GetVitalText(target.PlayerId))})";

                    if (IsActive(SystemTypes.Comms) && Options.CommsCamouflage.GetBool() && !isForMeeting && !Options.IsSyncColorMode)
                        TargetPlayerName = $"<size=0%>{TargetPlayerName}</size>";
                    if (EvilDyer.IsColorCamouflage && !isForMeeting)
                        TargetPlayerName = $"<size=0%>{TargetPlayerName}</size>";

                    //全てのテキストを合成します。
                    string TargetName = $"{TargetRoleText}{TargetPlayerName}{TargetDeathReason}{TargetMark}{TargetSuffix}";

                    // バニラ視点にMOD名/Versionを記載
                    TargetName = MeetingDisplayText.AddTextForVanilla(target, TargetName, TargetSuffix.ToString(), TargetRoleText, isForMeeting);

                    //適用
                    target.RpcSetNamePrivate(TargetName, seer, force: NoCache);

                    logger.Info("NotifyRoles-Loop2-" + target.GetNameWithRole() + ":END");
                }
            }
            logger.Info("NotifyRoles-Loop1-" + seer.GetNameWithRole() + ":END");
        }
    }
    public static void MarkEveryoneDirtySettings()
    {
        PlayerGameOptionsSender.SetDirtyToAll();
    }
    public static void SyncAllSettings()
    {
        PlayerGameOptionsSender.SetDirtyToAll();
        GameOptionsSender.SendAllGameOptions();
    }
    public static void SyncPlayerSettings()
    {
        PlayerGameOptionsSender.SetDirtyToAll();
        PlayerGameOptionsSender.SendPlayerGameOptions();
    }
    public static void AfterMeetingTasks()
    {
        foreach (var pc in Main.AllAlivePlayerControls)
        {
            var state = PlayerState.GetByPlayerId(pc.PlayerId);
            state.IsBlackOut = false; //ブラックアウト解除
        }
        foreach (var roleClass in CustomRoleManager.AllActiveRoles.Values)
            roleClass.AfterMeetingTasks();

        Counselor.AfterMeetingTask();
        ChainShifterAddon.AfterMeetingTasks();
        VentEnterTask.AfterMeetingTasks();

        if (Options.AirShipVariableElectrical.GetBool())
            AirShipElectricalDoors.Initialize();
        DoorsReset.ResetDoors();
    }
    public static void ProtectedFirstPlayer()
    {
        var lists = Main.AllAlivePlayerControls.Where(pc => pc.GetRoleClass() is not IKiller);
        var pc = lists.ElementAtOrDefault(new System.Random().Next(lists.Count()));

        if (pc == null)
        {
            pc = Main.AllAlivePlayerControls.FirstOrDefault();
            // パリン
            Logger.Info($"nullcase:{pc.GetNameWithRole()}に強制守護天使表示", "ForceProtected");
            pc.SetKillCooldown(ForceProtect: true);
        }
        else
        {
            // パリン
            Logger.Info($"{pc.GetNameWithRole()}に強制守護天使表示", "ForceProtected");
            pc.RpcProtectedMurderPlayer();
        }
    }

    public static void SetKillFlashAfterDead(PlayerControl pc, bool isHost = false)
    {
        string name = pc.Data.PlayerName;
        if (!Main.KillFlashAfterDead.Contains(name))
        {
            // 登録
            if (isHost) Main.KillFlashAfterDeadByHost.Value = true;
            Main.KillFlashAfterDead.Add(name);
            SendMessageAutoSplit(string.Format(GetString("Message.KillFlashAfterDeadOn"), name), true, sendTo: pc.PlayerId);
            Logger.Info($"KillFlashAfterDead ON - {name}", "ChatCommand");
        }
        else
        {
            // 解除
            if (isHost) Main.KillFlashAfterDeadByHost.Value = false;
            Main.KillFlashAfterDead.Remove(name);
            SendMessageAutoSplit(string.Format(GetString("Message.KillFlashAfterDeadOff"), name), true, sendTo: pc.PlayerId);
            Logger.Info($"KillFlashAfterDead OFF - {name}", "ChatCommand");
        }
    }
    public static bool CheckKillFlashAfterDead(PlayerControl pc)
    {
        if (pc.IsAlive()) return false;
        string name = pc.Data.PlayerName;
        return Main.KillFlashAfterDead.Contains(name);
    }

    public static void ChangeInt(ref int ChangeTo, int input, int max)
    {
        var tmp = ChangeTo * 10;
        tmp += input;
        ChangeTo = Math.Clamp(tmp, 0, max);
    }
    public static void CountAlivePlayers(bool sendLog = false)
    {
        int AliveImpostorCount = Main.AllAlivePlayerControls.Count(pc => pc.Is(CustomRoleTypes.Impostor));
        if (Main.AliveImpostorCount != AliveImpostorCount)
        {
            Logger.Info("生存しているインポスター:" + AliveImpostorCount + "人", "CountAliveImpostors");
            Main.AliveImpostorCount = AliveImpostorCount;
            LastImpostor.SetSubRole();
            if (AmongUsClient.Instance.AmHost)
            {
                foreach (var pc in Main.AllAlivePlayerControls)
                {
                    if (pc.GetRoleClass() is not BestieWolf) continue;
                    pc.ResetKillCooldown();
                    pc.SyncSettings();
                }
            }
        }

        if (sendLog)
        {
            var sb = new StringBuilder(100);
            foreach (var countTypes in EnumHelper.GetAllValues<CountTypes>())
            {
                var playersCount = PlayersCount(countTypes);
                if (playersCount == 0) continue;
                sb.Append($"{countTypes}:{AlivePlayersCount(countTypes)}/{playersCount}, ");
            }
            sb.Append($"All:{AllAlivePlayersCount}/{AllPlayersCount}");
            Logger.Info(sb.ToString(), "CountAlivePlayers");
        }
    }
    public static string PadRightV2(this object text, int num)
    {
        int bc = 0;
        var t = text.ToString();
        foreach (char c in t) bc += Encoding.GetEncoding("UTF-8").GetByteCount(c.ToString()) == 1 ? 1 : 2;
        return t?.PadRight(Mathf.Max(num - (bc - t.Length), 0));
    }
    public static DirectoryInfo GetLogFolder(bool auto = false)
    {
        var folder = Directory.CreateDirectory($"{Application.persistentDataPath}/TownOfHost_Y/Logs");
        if (auto)
        {
            folder = Directory.CreateDirectory($"{folder.FullName}/AutoLogs");
        }
        return folder;
    }
    public static void DumpLog()
    {
        var logs = GetLogFolder();
        var filename = CopyLog(logs.FullName);
        OpenDirectory(filename);
        if (PlayerControl.LocalPlayer != null)
            HudManager.Instance?.Chat?.AddChat(PlayerControl.LocalPlayer, Translator.GetString("Message.LogsSavedInLogsFolder"));
    }
    public static void SaveNowLog()
    {
        var logs = GetLogFolder(true);
        // 7日以上前のログを削除
        logs.EnumerateFiles().Where(f => f.CreationTime < DateTime.Now.AddDays(-7)).ToList().ForEach(f => f.Delete());
        CopyLog(logs.FullName);
    }
    public static string CopyLog(string path)
    {
        string t = DateTime.Now.ToString("yyyy-MM-dd_HH.mm.ss");
        string fileName = $"{path}/TownOfHostY-v{Main.PluginVersion}-{t}.log";
        FileInfo file = new(@$"{System.Environment.CurrentDirectory}/BepInEx/LogOutput.log");
        var logFile = file.CopyTo(fileName);

        /*try
        {
            var workspaceDest = @"D:\\Among Us\\Project Files\\TownOfHost_Y";
            if (!Directory.Exists(workspaceDest)) Directory.CreateDirectory(workspaceDest);

            var destTimestamp = Path.Combine(workspaceDest, $"LogOutput-{t}.log");
            file.CopyTo(destTimestamp, true);

            var destLatest = Path.Combine(workspaceDest, "LogOutput.log");
            file.CopyTo(destLatest, true);
        }
        catch (System.Exception ex)
        {
            Logger.Warn($"LogOutput の追加コピーに失敗しました: {ex.Message}", "CopyLog");
        }*/

        return logFile.FullName;
    }
    public static void OpenLogFolder()
    {
        var logs = GetLogFolder(true);
        OpenDirectory(logs.FullName);
    }
    public static void OpenDirectory(string path)
    {
        Process.Start("Explorer.exe", $"/select,{path}");
    }
    public static string SummaryTexts(byte id, bool isForChat)
    {
        // 全プレイヤー中最長の名前の長さからプレイヤー名の後の水平位置を計算する
        // 1em ≒ 半角2文字
        // 空白は0.5emとする
        // SJISではアルファベットは1バイト，日本語は基本的に2バイト
        var longestNameByteCount = Main.AllPlayerNames.Values.Select(name => name.GetByteCount()).OrderByDescending(byteCount => byteCount).FirstOrDefault();
        //最大11.5emとする(★+日本語10文字分+半角空白)
        var pos = Math.Min(((float)longestNameByteCount / 2) + 1.5f /* ★+末尾の半角空白 */ , 11.5f);

        var builder = new StringBuilder();
        builder.Append(ColorString(Main.PlayerColors[id], Main.AllPlayerNames[id]));
        builder.AppendFormat("<pos={0}em>", pos).Append(isForChat ? GetProgressText(id).RemoveColorTags() : GetProgressText(id)).Append("</pos>");
        // "(00/00) " = 4em
        pos += 4f;
        builder.AppendFormat("<pos={0}em>", pos).Append(GetVitalText(id)).Append("</pos>");
        // "Lover's Suicide " = 8em
        // "回線切断 " = 4.5em
        pos += DestroyableSingleton<TranslationController>.Instance.currentLanguage.languageID == SupportedLangs.English ? 8f : 4.5f;
        builder.AppendFormat("<pos={0}em>", pos);
        builder.Append(RoleText.GetRoleNameText(id, true));
        builder.Append("</pos>");
        return builder.ToString();
    }
    public static string RemoveHtmlTags(this string str) => Regex.Replace(str, "<[^>]*?>", "");
    public static string RemoveColorTags(this string str) => Regex.Replace(str, "</?color(=#[0-9a-fA-F]*)?>", "");
    public static void FlashColor(Color color, float duration = 1f)
    {
        var hud = DestroyableSingleton<HudManager>.Instance;
        if (hud.FullScreen == null) return;
        var obj = hud.transform.FindChild("FlashColor_FullScreen")?.gameObject;
        if (obj == null)
        {
            obj = GameObject.Instantiate(hud.FullScreen.gameObject, hud.transform);
            obj.name = "FlashColor_FullScreen";
        }
        hud.StartCoroutine(Effects.Lerp(duration, new Action<float>((t) =>
        {
            obj.SetActive(t != 1f);
            obj.GetComponent<SpriteRenderer>().color = new(color.r, color.g, color.b, Mathf.Clamp01((-2f * Mathf.Abs(t - 0.5f) + 1) * color.a)); //アルファ値を0→目標→0に変化させる
        })));
    }

    public static Sprite LoadSprite(string path, float pixelsPerUnit = 1f)
    {
        Sprite sprite = null;
        try
        {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(path);
            var texture = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            using MemoryStream ms = new();
            stream.CopyTo(ms);
            ImageConversion.LoadImage(texture, ms.ToArray());
            sprite = Sprite.Create(texture, new(0, 0, texture.width, texture.height), new(0.5f, 0.5f), pixelsPerUnit);
        }
        catch
        {
            Logger.Error($"\"{path}\"の読み込みに失敗しました。", "LoadImage");
        }
        return sprite;
    }


    public static string ColorString(Color32 color, string str) => $"<color=#{color.r:x2}{color.g:x2}{color.b:x2}{color.a:x2}>{str}</color>";
    /// <summary>
    /// Darkness:１の比率で黒色と元の色を混ぜる。マイナスだと白色と混ぜる。
    /// </summary>
    public static Color ShadeColor(this Color color, float Darkness = 0)
    {
        bool IsDarker = Darkness >= 0; //黒と混ぜる
        if (!IsDarker) Darkness = -Darkness;
        float Weight = IsDarker ? 0 : Darkness; //黒/白の比率
        float R = (color.r + Weight) / (Darkness + 1);
        float G = (color.g + Weight) / (Darkness + 1);
        float B = (color.b + Weight) / (Darkness + 1);
        return new Color(R, G, B, color.a);
    }

    /// <summary>
    /// 乱数の簡易的なヒストグラムを取得する関数
    /// <params name="nums">生成した乱数を格納したint配列</params>
    /// <params name="scale">ヒストグラムの倍率 大量の乱数を扱う場合、この値を下げることをお勧めします。</params>
    /// </summary>
    public static string WriteRandomHistgram(int[] nums, float scale = 1.0f)
    {
        int[] countData = new int[nums.Max() + 1];
        foreach (var num in nums)
        {
            if (0 <= num) countData[num]++;
        }
        StringBuilder sb = new();
        for (int i = 0; i < countData.Length; i++)
        {
            // 倍率適用
            countData[i] = (int)(countData[i] * scale);

            // 行タイトル
            sb.AppendFormat("{0:D2}", i).Append(" : ");

            // ヒストグラム部分
            for (int j = 0; j < countData[i]; j++)
                sb.Append('|');

            // 改行
            sb.Append('\n');
        }

        // その他の情報
        sb.Append("最大数 - 最小数: ").Append(countData.Max() - countData.Min());

        return sb.ToString();
    }

    public static void Safe(Action action, string tag)
    {
        try
        {
            action?.Invoke();
        }
        catch (Exception ex)
        {
            Logger.Error($"Safe wrapper caught exception: {ex.Message}", tag);
            Logger.Exception(ex, tag);
        }
    }

    public static bool TryCast<T>(this Il2CppObjectBase obj, out T casted)
    where T : Il2CppObjectBase
    {
        casted = obj.TryCast<T>();
        return casted != null;
    }
    public static int AllPlayersCount => PlayerState.AllPlayerStates.Values.Count(state => state.CountType != CountTypes.OutOfGame);
    public static int AllAlivePlayersCount => Main.AllAlivePlayerControls.Count(pc => !pc.Is(CountTypes.OutOfGame));
    public static bool IsAllAlive => PlayerState.AllPlayerStates.Values.All(state => state.CountType == CountTypes.OutOfGame || !state.IsDead);
    public static int PlayersCount(CountTypes countTypes) => PlayerState.AllPlayerStates.Values.Count(state => state.CountType == countTypes);
    public static int AlivePlayersCount(CountTypes countTypes) => Main.AllAlivePlayerControls.Count(pc => pc.Is(countTypes));
    private const string ActiveSettingsSize = "90%";
    /// <summary>
    /// 安全にキル可能距離を取得します。LogicOptions が null の場合はデフォルト値を返します。
    /// </summary>
    public static float SafeGetKillDistance()
    {
        try
        {
            var gm = GameManager.Instance;
            if (gm == null)
            {
                Logger.Warn("GameManager.Instance が null のため SafeGetKillDistance はデフォルトを返します", "Utils");
                return 0.5f;
            }

            try
            {
                var logic = gm.LogicOptions;
                if (logic == null)
                {
                    Logger.Warn("GameManager.Instance.LogicOptions が null のため SafeGetKillDistance はデフォルトを返します", "Utils");
                    return 0.5f;
                }

                return logic.GetKillDistance();
            }
            catch (System.NullReferenceException ex)
            {
                Logger.Error($"LogicOptions.GetKillDistance で例外: {ex.Message}", "Utils");
                Logger.Exception(ex, "Utils");
                return 0.5f;
            }
            catch (System.Exception ex)
            {
                Logger.Error($"LogicOptions.GetKillDistance で予期しない例外: {ex.Message}", "Utils");
                Logger.Exception(ex, "Utils");
                return 0.5f;
            }
        }
        catch (System.Exception ex)
        {
            Logger.Error($"SafeGetKillDistance の取得で例外: {ex.Message}", "Utils");
            Logger.Exception(ex, "Utils");
            return 0.5f;
        }
    }
}
