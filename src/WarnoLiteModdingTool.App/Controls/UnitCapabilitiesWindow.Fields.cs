using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Localisation;
using WarnoLiteModdingTool.Core.Units;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow
{
    private void SetIcon(string key, bool present)
    {
        if (!CanEditIcons || State.Specialties.Contains(key) == present) return;
        var icons = State.Specialties.ToList();
        if (!present) icons.RemoveAll(x => x == key);
        else
        {
            var index = Array.IndexOf(_baseline.Specialties, key);
            if (index < 0) icons.Add(key);
            else icons.Insert(Math.Min(index, icons.Count), key);
        }
        State = State with { Specialties = icons.ToArray() };
    }

    private void FieldRows()
    {
        foreach (var key in new[] { "_era", "_mountaineer" })
        {
            var era = key == "_era";
            var info = Specialties[key];
            var current = State.Terrain?.After ?? _original?.Binding;
            bool has = era ? string.Equals(State.Era?.After ?? _fields.Era, "True", StringComparison.OrdinalIgnoreCase)
                : current?.Name == CapabilityFields.Mountain;
            bool icon = State.Specialties.Contains(key);
            if (!Visible(2, has || icon, key, info.Chinese, info.English, info.Path, era ? "ERA 反应装甲" : "山地 山地兵 MountaineerTerrainSpeedFactors " + current?.Reference)) continue;
            if (_traits.Children.Count == 0) _traits.Children.Add(Heading(Local("防护与机动", "Armor & movement")));
            string? issue = era ? _eraError : _terrainError;
            bool compatible = era ? _fields.IsArmored : _fields.IsInfantry;
            bool canEdit = issue == null && (_advanced || compatible);
            bool declared = _catalog.Icons.ContainsKey(key) || _catalog.Declarations.ContainsKey(key);
            bool canPair = CanEditIcons && (icon || declared);
            bool changed = (era ? State.Era != null : State.Terrain != null) || icon != _baseline.Specialties.Contains(key);
            var status = issue != null ? Local("不可用", "Unavailable") :
                UiText.T(has ? icon ? "已配套" : "仅能力" : icon ? "仅显示" : "未添加");
            if (issue != null && icon) status += " · " + UiText.T("仅显示");
            var panel = Row(key, IconName(key), status, out var buttons);
            var warning = issue ?? (!compatible ? Local("平台适用性未确认，请在专业模式核对。", "Platform compatibility unknown. Check in Professional mode.") : null);
            if (warning != null) panel.Children.Add(Note(warning));
            if (!canPair) panel.Children.Add(Note(Local("当前项目缺少可用的图标或显示列表，无法联动。", "No usable display key or list for paired editing.")));
            panel.Children.Add(Note(info.Path + "  ·  " + (era ? State.Era?.After ?? _fields.Era : current?.Reference ?? _fields.Terrain)));
            var options = new WrapPanel { Margin = new(0,6,0,6) };

            void Icon(bool value) { SetIcon(key, value); Refresh(); }
            if (changed)
                AddButton(buttons, Local("撤回", "Undo"), () =>
                {
                    State = era ? State with { Era = null } : State with { Terrain = null };
                    Icon(_baseline.Specialties.Contains(key));
                });
            if (canPair && has && !icon)
                AddButton(buttons, Local("补图标", "Add label"), () => Icon(true));
            if (canPair)
                AddButton(options, icon ? Local("仅移除图标", "Remove label only") : Local("仅加图标", "Label only"), () => Icon(!icon));

            if (era)
            {
                void Switch(bool link)
                {
                    string value = (!has).ToString();
                    if (_fields.Era is "true" or "false") value = value.ToLowerInvariant();
                    State = State with { Version = Math.Max(State.Version, 2), Era = value == _fields.Era ? null : new(_fields.Era!, value) };
                    if (link) SetIcon(key, !has);
                    Refresh();
                }
                if (canEdit && compatible && canPair)
                    AddButton(buttons, has ? Local("停用并移除图标", "Disable & remove label") :
                        icon ? Local("启用反应装甲", "Enable ERA") : Local("启用并显示", "Enable & show"), () => Switch(true));
                if (_advanced && canEdit)
                    AddButton(options, has ? Local("仅关闭 ERA", "Disable ERA only") : Local("仅开启 ERA", "Enable ERA only"), () => Switch(false));
                panel.Children.Add(options);
                panel.Children.Add(Note(Local("仅切换反应装甲。生命、四向护甲和串联战斗部保持原值。",
                    "Health, directional armor and tandem ammunition stay unchanged.")));
                if (_catalog.Tandem.Count > 0) panel.Children.Add(Note(string.Join("\n", _catalog.Tandem)));
            }
            else
            {
                var targets = _tables.Where(o => o.Binding.Name == CapabilityFields.Mountain).ToArray();
                void SelectTable(TerrainBinding target, bool link)
                {
                    State = State with { Version = Math.Max(State.Version, 2), Terrain = target == _original!.Binding ? null : new(_original.Binding, target) };
                    if (link) SetIcon(key, target.Name == CapabilityFields.Mountain);
                    Refresh();
                }
                if (canEdit && compatible && canPair && current?.Name == CapabilityFields.Infantry && targets is [{ Empty: true } mountain])
                    AddButton(buttons, icon ? Local("切换山地表", "Use mountain table") : Local("切换并显示", "Switch & show"),
                        () => SelectTable(mountain.Binding, true));
                if (has && canEdit && State.Terrain != null && _original?.Binding.Name != CapabilityFields.Mountain)
                    AddButton(buttons, Local("恢复原表", "Restore table"), () => SelectTable(_original!.Binding, true));

                panel.Children.Add(Note(Local("只更换当前单位的引用，保留基础速度、寻路和共享表。", "Only this reference changes. Speed, pathfinding and shared tables stay unchanged.")));
                if (targets.Length != 1 || !targets[0].Empty)
                    panel.Children.Add(Note(Local("山地表缺失、多义或含自定义系数，无法自动切换。", "No unique default mountain table. Automatic switching is unavailable.")));
                panel.Children.Add(options);
                if (canEdit)
                {
                    var allowed = _tables.Where(t => _advanced || t.Binding.Name is CapabilityFields.Infantry or CapabilityFields.Mountain).ToArray();
                    if (allowed.Length > 0 && (_advanced || has))
                    {
                        var picker = new ComboBox { Name = "TerrainPicker", ItemsSource = allowed, DisplayMemberPath = "Label", Margin = new(0,5,0,4) };
                        var details = Note();
                        picker.ToolTip = Local("仅列出当前项目可唯一解析的地形表", "Unique references in this mod only");
                        var apply = new WrapPanel();
                        var linked = AddButton(apply, Local("换表并同步图标", "Switch & sync label"),
                            () => SelectTable(((TerrainOption)picker.SelectedItem).Binding, true));
                        Button? only = _advanced ? AddButton(apply, Local("仅换表", "Switch only"),
                            () => SelectTable(((TerrainOption)picker.SelectedItem).Binding, false)) : null;
                        linked.IsEnabled = false;
                        if (only != null) only.IsEnabled = false;
                        picker.SelectionChanged += (_, _) =>
                        {
                            var next = picker.SelectedItem as TerrainOption;
                            bool different = next != null && next.Binding != current;
                            linked.IsEnabled = different && canPair && compatible &&
                                (next!.Binding.Name == CapabilityFields.Infantry || next.Binding.Name == CapabilityFields.Mountain && next.Empty);
                            if (only != null) only.IsEnabled = different;
                            details.Text = next == null ? "" : TableSummary(next);
                        };
                        panel.Children.Add(Note(Local("选择替代表", "Choose a replacement table")));
                        panel.Children.Add(picker); panel.Children.Add(details); panel.Children.Add(apply);
                    }
                }
                if (has && State.Terrain == null && canEdit)
                    panel.Children.Add(Note(Local("原本已使用山地表。停用时请选择替代表。", "This unit already uses the mountain table. Select a replacement to disable it.")));
                if (_original != null) panel.Children.Add(Note(Local("原表", "Original") + " · " + TableSummary(_original)));
                if (targets.Length == 1 && _original?.Binding != targets[0].Binding)
                    panel.Children.Add(Note(Local("山地表", "Mountain") + " · " + TableSummary(targets[0])));
            }
            panel.Children.Add(new Expander { Header = Local("图标来源", "Display source"), Content = Note(IconDetails(key)), Margin = new(0,6,0,0) });
        }
    }

    private string TableSummary(TerrainOption table)
    {
        var users = _catalog.Uses.GetValueOrDefault(table.Binding.File + "|" + table.Binding.Name);
        var names = users == null ? "" : string.Join(", ", users.Take(5)) + (users.Count > 5 ? " …" : "");
        return table.Binding.Reference + "\n" + table.Factors + "\n" +
            Local("使用单位", "Units") + " " + (users?.Count ?? 0) + "  " + names;
    }
}
