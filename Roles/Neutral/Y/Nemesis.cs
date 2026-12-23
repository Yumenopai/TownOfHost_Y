using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using TownOfHostY.Roles.AddOns.Common;
using TownOfHostY.Roles.Core;
using TownOfHostY.Roles.Core.Interfaces;

namespace TownOfHostY.Roles.Neutral;

public sealed class Nemesis : RoleBase, IKiller, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
         SimpleRoleInfo.Create(
            typeof(Nemesis),
            player => new Nemesis(player),
            CustomRoles.Nemesis,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            (int)Options.offsetId.NeuY + 1200,
            SetupOptionItem,
            "ネメシス",
            "#d73595",
            true,
            countType: CountTypes.Crew,
            assignInfo: new RoleAssignInfo(CustomRoles.Nemesis, CustomRoleTypes.Neutral)
            {
                AssignCountRule = new(1, 1, 1)
            }
        );
    public Nemesis(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        killCooldown = OptionKillCooldown.GetFloat();
        HasImpostorVision = OptionHasImpostorVision.GetBool();
        SelfKillRequired = OptionSelfKillRequired.GetBool();
    }

    public override void OnDestroy()
    {
        nemesis = null;
    }

    enum OptionName
    {
        NemesisKillLimit,
        NemesisSelfKillRequired,
    }

    private static OptionItem OptionKillCooldown;
    private static OptionItem OptionHasImpostorVision;
    private static OptionItem OptionKillLimit;
    private static OptionItem OptionSelfKillRequired;
    private static float killCooldown;
    private static bool HasImpostorVision;
    private static bool SelfKillRequired;

    private static Nemesis nemesis;

    private PlayerControl Target = null;
    private PlayerControl killedPlayer = null;
    private int killLimit;
    private bool selfKill = false;

    public SchrodingerCat.TeamType SchrodingerCatChangeTo => SchrodingerCat.TeamType.Nemesis;

    private static void SetupOptionItem()
    {
        OptionKillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionHasImpostorVision = BooleanOptionItem.Create(RoleInfo, 11, GeneralOption.ImpostorVision, false, false);
        OptionKillLimit = IntegerOptionItem.Create(RoleInfo, 12, OptionName.NemesisKillLimit, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        OptionSelfKillRequired = BooleanOptionItem.Create(RoleInfo, 13, OptionName.NemesisSelfKillRequired, false, false);
    }

    public override void Add()
    {
        nemesis = this;

        DicideTarget();

        killLimit = OptionKillLimit.GetInt();
        killedPlayer = null;
        selfKill = false;
    }

    private void DicideTarget()
    {
        List<PlayerControl> targetList = new();
        var rand = IRandom.Instance;
        foreach (var target in Main.AllPlayerControls)
        {
            if (target.PlayerId == Player.PlayerId) continue;
            if (target.Is(CustomRoles.GM)) continue;

            targetList.Add(target);
        }
        Target = targetList[rand.Next(targetList.Count)];
        Logger.Info($"{Player.GetNameWithRole()}:{Target.GetNameWithRole()}", "Nemesis");
    }

    public float CalculateKillCooldown() => killedPlayer == null ? killCooldown : 0f;
    public bool CanUseKillButton() => Player.IsAlive() && killedPlayer == null && killLimit > 0;
    public bool CanUseImpostorVentButton() => false;
    public override bool OnInvokeSabotage(SystemTypes systemType) => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(HasImpostorVision);
    public void ApplySchrodingerCatOptions(IGameOptions option) => ApplyGameOptions(option);

    public static bool CheckWin()
    {
        if (nemesis == null) return false;

        if (SelfKillRequired && !nemesis.selfKill)
        {
            Logger.Info($"Didn't kill target. {nemesis.Player.name} is loser.", "Nemesis");
            return false;
        }

        return nemesis.Player.IsAlive() && !nemesis.Target.IsAlive();
    }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        (var killer, var target) = info.AttemptTuple;

        if (killedPlayer != null)
        {
            info.DoKill = false;
            Logger.Info($"{killer.GetNameWithRole()} : 既にこのターンにキルしています", "Nemesis");
            return;
        }

        // 通常キル
    }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        (var killer, var target) = info.AttemptTuple;

        if (target == Target)
        {
            selfKill = true;
        }

        killedPlayer = Target;
        killer.ResetKillCooldown();
    }

    public override void AfterMeetingTasks()
    {
        if (!Player.IsAlive()) return;

        killedPlayer = null;
        Player.ResetKillCooldown();
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen, bool _ = false)
    {
        //seenが省略の場合seer
        seen ??= seer;

        if (seer == Player && seen == Target)
        {
            return Utils.ColorString(RoleInfo.RoleColor, "χ");
        }

        return string.Empty;
    }

    public override void OnStartMeeting()
    {
        if (nemesis.killedPlayer == null)
        {
            return;
        }

        var nemesisTitle = $"<color={RoleInfo.RoleColorCode}>{Translator.GetString("NemesisKilledPlayerHeader")}</color>";
        string formatTag = $"<size=70%><line-height=1.6pic>";

        var killedPlayerData = nemesis.killedPlayer.Data;
        var colorText = killedPlayerData.ColorName;
        string message = string.Format(Translator.GetString("NemesisKilledPlayerMessage"), $"{killedPlayerData.PlayerName}{colorText.Color(killedPlayerData.Color)}");

        Utils.SendMessageAutoSplit($"{formatTag}{message}", true, nemesisTitle, formatTag: formatTag);
    }

    public static (string, int) AddMeetingDisplay()
    {
        if (nemesis == null || nemesis.killedPlayer == null)
        {
            return ("", 0);
        }

        StringBuilder addText = new();
        addText.Append($"<size=80%><color={nemesis.Player.GetRoleColorCode()}>").Append(Translator.GetString("NemesisKilledPlayerHeader"));

        var killedPlayerData = nemesis.killedPlayer.Data;
        var colorText = killedPlayerData.ColorName;
        addText.Append(":</color>").Append(colorText.Color(killedPlayerData.Color)).Append("</size><line-height=0.8em>\n　</line-height>");

        return (addText.ToString(), 1);
    }
}
