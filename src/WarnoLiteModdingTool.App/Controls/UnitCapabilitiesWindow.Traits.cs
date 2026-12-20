using System.Windows.Controls;
using WarnoLiteModdingTool.App.Localisation;
using WarnoLiteModdingTool.Core.Units;
using WarnoLiteModdingTool.Core.Ndf;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow
{
    private bool HasAbility(string key) => State.Skills.Any(r => _graph.Resolve(FileName, r) is
        { TypeName: "TCapaciteDescriptor" } o && o.Name == "Capacite_" + key);
    private bool Available(string key) => _choices.Where(c => c.Name == "Capacite_" + key).ToArray() is [{ Error: null }];

    private void ChangeAbility(UnitTrait trait, bool add)
    {
        State = UnitCapabilities.Toggle(State, trait, add, _graph, FileName, _choices);
        Refresh();
    }

    private void UndoTrait(Panel panel, UnitTrait trait)
    {
        // Preserve the positions and spelling of the original references. A sibling
        // role may still need the icon after this branch has been rolled back.
        bool Relevant(string r) => trait.Skills.Any(k => NdfSyntaxDocument.Leaf(r) == "Capacite_" + k);
        static string[] Restore(string[] current, string[] initial, Func<string,bool> belongs)
        {
            if (current.Where(belongs).SequenceEqual(initial.Where(belongs))) return current;
            var values = current.Where(x => !belongs(x)).ToList();
            for (var i = 0; i < initial.Length; i++)
                if (belongs(initial[i])) values.Insert(Math.Min(i, values.Count), initial[i]);
            return values.ToArray();
        }
        var skills = Restore(State.Skills, _baseline.Skills, Relevant);
        var tags = Restore(State.Tags, _baseline.Tags, t => t == trait.Tag);
        var shared = UnitCapabilities.Traits.Where(t => t.Key != trait.Key && t.Specialty == trait.Specialty)
            .Any(t => t.Skills.Any(HasAbility));
        var labels = shared ? State.Specialties : Restore(State.Specialties, _baseline.Specialties, t => t == trait.Specialty);
        var restored = State with { Skills = skills, Tags = tags, Specialties = labels };
        if (!UnitCapabilities.SameLists(State, restored))
            AddButton(panel, Local("撤回此项", "Undo this trait"), () => { State = restored; Refresh(); });
    }

    private string OrderNotice()
    {
        var a = _catalog.Order(_fields.ValidOrders);
        var b = _catalog.Order(_fields.UnlockableOrders);
        string Status(CapabilityOrder order) => order.Allows switch
        {
            true => Local("有", "present"), false => Local("无", "absent"), _ => Local("未确认", "unknown")
        };
        var same = a.Reference != null && a.Reference == b.Reference;
        var difference = same ? Status(a) + Local("（同表）", " (same table)") :
            "ValidOrders " + Status(a) + " / UnlockableOrders " + Status(b);
        return (State.Skills.Length == 0 ? Local("移除末项", "Last ability removed") : Local("首次添加", "First ability added"))
            + " · UseCapacite " + difference + Local(" · 保留命令，依赖未验证", " · Orders unchanged, dependency unverified");
    }

    private string OrderDetails()
    {
        string Show(string key, CapabilityOrder o) => key + " · " + (o.Reference ?? "—") + "\n" +
            (o.Source ?? "—") + " · UseCapacite " + (o.Allows?.ToString() ?? "?") + " · " + Local("使用单位 ", "Units ") + o.Users;
        return Show("ValidOrders", _catalog.Order(_fields.ValidOrders)) + "\n" +
            Show("UnlockableOrders", _catalog.Order(_fields.UnlockableOrders));
    }

    private void DescribeTrait(StackPanel panel, UnitTrait trait, UnitCapabilityChoice[] definitions, string[] unavailable)
    {
        var undo = new WrapPanel();
        UndoTrait(undo, trait);
        if (undo.Children.Count != 0) panel.Children.Add(undo);
        var hint = trait.Key switch
        {
            "gsr" => Local("isGSR 使单位成为 jammer_gsr 的干扰目标。保留 reco_radar。", "isGSR exposes this unit to jammer_gsr. reco_radar stays unchanged."),
            "reservist" => Local("免疫取决于效果和触发条件。保留 poorly_trained。", "Immunity depends on effects and conditions. Leaves poorly_trained unchanged."),
            "ifv_receiver" => Local("接受支援需要 Infanterie_IFV。保留提供方能力。", "Receiving support uses Infanterie_IFV. The provider ability stays unchanged."),
            "ifv_provider" => Local("支援目标由 IFV 的过滤条件决定。", "IFV filters determine which units receive support."),
            "instructor_inf" or "instructor_tnk" => Local("分别选择受训对象，另一分支继续使用共用图标。", "Choose trainees by branch. The other branch retains the shared label."),
            "sniper" or "choc" => Local("准备和激活标签由效果产生。", "Effects control readiness and activation tags."),
            "sigint" => Local("近程和远程为一组，反馈可选。", "Close and far work together. Feedback is optional."),
            "cbr" => Local("射后暴露属于被侦测单位。", "Firing signature belongs to the detected unit."),
            "security" => Local("警戒不自动添加 security_feedback。", "Security leaves security_feedback unchanged."),
            "electronic_warfare" => Local("AA_radar 是敌方目标过滤标签。", "AA_radar filters enemy targets."),
            _ => ""
        };
        if (hint != "") panel.Children.Add(Note(hint));
        if (trait.Tag != null) panel.Children.Add(Note("TagSet · " + trait.Tag + " " + (State.Tags.Contains(trait.Tag) ? "✓" : "—")));
        if (unavailable.Length > 0) panel.Children.Add(Note(UiText.T("当前Mod未提供唯一能力定义") + " · " + string.Join(", ", unavailable)));
        foreach (var key in trait.Skills)
        {
            var name = "Capacite_" + key;
            var role = key.EndsWith("_feedback") ? Local("反馈", "Feedback") : Local("能力", "Ability");
            panel.Children.Add(Note((HasAbility(key) ? "✓ " : "— ") + role + " · " + name));
            foreach (var choice in definitions.Where(c => c.Name == name))
            {
                if (choice.Error != null) panel.Children.Add(Note(choice.Error));
                if (choice.Conditions.Length > 0) panel.Children.Add(Note(Local("前置条件", "Conditions") + " · " + string.Join(", ", choice.Conditions)));
                if (choice.Filters.Length > 0) panel.Children.Add(Note(Local("目标过滤", "Target filters") + " · " + string.Join(", ", choice.Filters)));
            }
        }
        var more = new Expander { Header = Local("定义、使用对象与命令表", "Definitions, users and orders"), Margin = new(0,6,0,0) };
        more.Expanded += (_, _) => more.Content ??= Note(OrderDetails() + "\n" +
            (trait.Specialty.Length == 0 ? "" : IconDetails(trait.Specialty) + "\n") + string.Join("\n\n", definitions.Select(Detail)));
        panel.Children.Add(more);
    }
}
