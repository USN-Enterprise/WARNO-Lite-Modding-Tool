using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using WarnoLiteModdingTool.App.ViewModels.Units;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Weapons;

namespace WarnoLiteModdingTool.App.ViewModels.Weapons;

public sealed class WeaponWorkspaceViewModel : ObservableObject
{
    private readonly WeaponSafetyFeedback _feedback = new();
    public Task FeedbackTask => _feedback.Completion;
    public void SetActive(bool active) { _feedback.Active = active; if (!active) _feedback.Dispose(); }
    public void Dispose() => _feedback.Dispose();
    private readonly WeaponWorkspaceData _data;
    private readonly IReadOnlyList<WeaponFieldViewModel.ReferenceChoice> _ammoChoicesEnglish;
    private readonly IReadOnlyList<WeaponFieldViewModel.ReferenceChoice> _ammoChoicesChinese;
    private readonly DraftStore _draftStore;
    private readonly PendingFieldEdits<WeaponFieldViewModel> _fieldEdits;
    private readonly UnitWorkspaceViewModel _transactions;
    private readonly Action<string> _setStatus;
    private UnitListItemViewModel? _selectedUnit;
    private WeaponRecord? _selectedWeapon;
    private WeaponMountItemViewModel? _selectedMount;
    private string _selectedScope = "仅当前 Unit";
    private string _unitSearchText = string.Empty;

    public WeaponWorkspaceViewModel(
        WeaponWorkspaceData data,
        DraftStore draftStore,
        UnitWorkspaceViewModel transactions,
        Action<string> setStatus)
    {
        _data = data;
        _ammoChoicesEnglish=data.Ammunition.OrderBy(a=>a.Name,StringComparer.Ordinal).Select(a=>new WeaponFieldViewModel.ReferenceChoice(a.Name,a.DisplayName,a.SearchText)).ToArray();
        _ammoChoicesChinese=data.Ammunition.OrderBy(a=>a.Name,StringComparer.Ordinal).Select(a=>new WeaponFieldViewModel.ReferenceChoice(a.Name,a.ChineseName,a.SearchText)).ToArray();
        _draftStore = draftStore;
        _transactions = transactions;
        _setStatus = setStatus;
        Units = new ObservableCollection<UnitListItemViewModel>(data.Units.Where(item => item.Weapons.Count > 0).Select(item => new UnitListItemViewModel(item)));
        FilterRows = data.Units.Select(Controls.FilterRows.Unit).ToArray();
        UnitsView = new ListCollectionView(Units) { Filter = MatchesUnitSearch };
        Weapons = [];
        Mounts = [];
        Fields = [];
        _fieldEdits = new(Fields, field => field.FlushAsync(), field => field.HasUnsavedEdit);
        FieldSections = [];
        ScopeOptions = ["仅当前 Unit", "所选 Unit", "全部引用"];
        SelectedUnit = Units.FirstOrDefault();
    }

    public IReadOnlyList<Controls.FilterRow> FilterRows { get; private set; } = [];
    public Func<string,bool>? UnitFilter { get; set; }
    public ObservableCollection<UnitListItemViewModel> Units { get; }
    public ICollectionView UnitsView { get; }
    public ObservableCollection<WeaponRecord> Weapons { get; }
    public ObservableCollection<WeaponMountItemViewModel> Mounts { get; }
    public ObservableCollection<WeaponFieldViewModel> Fields { get; }
    private string _fieldSearch = "";
    public string FieldSearch { get => _fieldSearch; set { if (SetProperty(ref _fieldSearch, value ?? "")) RebuildSections(); } }
    private void RebuildSections()
    {
        FieldSections.Clear();
        foreach (var section in FieldSectionBuilder.Build(Fields.Where(f => (Localisation.UiText.T(f.Label) + " " + f.OriginalParameter + " " + f.FieldPath + " " + f.Label).Contains(FieldSearch, StringComparison.OrdinalIgnoreCase)), f => f.Section, f => f.Group)) FieldSections.Add(section);
    }

    public ObservableCollection<FieldSectionViewModel<WeaponFieldViewModel>> FieldSections { get; }
    public IReadOnlyList<string> ScopeOptions { get; }
    public IEnumerable<string> VisibleScopeOptions => ScopeOptions.Where(s => Advanced.EditorMode.IsAdvanced || s != "全部引用");
    public void RefreshMode()
    {
        if (!Advanced.EditorMode.IsAdvanced && SelectedScope == "全部引用") SelectedScope = ScopeOptions[0];
        OnPropertyChanged(nameof(VisibleScopeOptions));
        foreach (var field in Fields) field.RefreshMode();
        RebuildFields();
    }

    public string UnitSearchText
    {
        get => _unitSearchText;
        set
        {
            if (SetProperty(ref _unitSearchText, value ?? string.Empty))
            {
                UnitsView.Refresh();
            }
        }
    }

    public UnitListItemViewModel? SelectedUnit
    {
        get => _selectedUnit;
        set
        {
            if (SetProperty(ref _selectedUnit, value))
            {
                if (value is not null)
                {
                    value.IsWeaponScopeSelected = true;
                }

                RebuildWeapons();
                OnPropertyChanged(nameof(WeaponScopeSelectedCount));
            }
        }
    }

    public WeaponRecord? SelectedWeapon
    {
        get => _selectedWeapon;
        set
        {
            if (SetProperty(ref _selectedWeapon, value))
            {
                RebuildMounts();
                OnPropertyChanged(nameof(ImpactText));
                OnPropertyChanged(nameof(SelectedUnitsText));
            }
        }
    }

    public WeaponMountItemViewModel? SelectedMount
    {
        get => _selectedMount;
        set
        {
            if (SetProperty(ref _selectedMount, value))
            {
                RebuildFields();
                OnPropertyChanged(nameof(ImpactText));
                OnPropertyChanged(nameof(TotalAmmoText));
                OnPropertyChanged(nameof(PresentationText));
            }
        }
    }

    public string SelectedScope
    {
        get => _selectedScope;
        set
        {
            if (SetProperty(ref _selectedScope, value ?? ScopeOptions[0]))
            {
                OnPropertyChanged(nameof(SelectedUnitsText));
                RebuildFields();
            }
        }
    }

    public string ImpactText
    {
        get
        {
            if (SelectedWeapon is null)
            {
                return "尚未选择 Weapon";
            }

            var weaponUnits = _data.References.WeaponUnits.GetValueOrDefault(SelectedWeapon.Name) ?? [];
            if (SelectedMount is null || SelectedMount.Mount.AmmoName.Length == 0)
            {
                return $"Weapon 被 {weaponUnits.Count} 个 Unit 引用";
            }

            var ammo = SelectedMount.Mount.AmmoName;
            var ammoWeapons = _data.References.AmmoWeapons.GetValueOrDefault(ammo) ?? [];
            var ammoUnits = _data.References.AmmoUnits.GetValueOrDefault(ammo) ?? [];
            if (Localisation.UiText.Current.English) return $"Weapon: {weaponUnits.Count} units · Ammo: {ammoWeapons.Count} weapons / {ammoUnits.Count} units";
            return $"Weapon：{weaponUnits.Count} 个 Unit · Ammo：{ammoWeapons.Count} 个 Weapon / {ammoUnits.Count} 个 Unit";
        }
    }

    public string SelectedUnitsText => SelectedScope switch
    {
        "全部引用" => "作用域：全部引用者；将直接修改共享对象",
        "所选 Unit" => $"作用域：{Units.Count(item => item.IsWeaponScopeSelected)} 个勾选 Unit",
        _ => $"作用域：{SelectedUnit?.DisplayName ?? "未选择"}"
    };

    public int WeaponScopeSelectedCount => Units.Count(item => item.IsWeaponScopeSelected);

    public string TotalAmmoText
    {
        get
        {
            if (SelectedWeapon is null || SelectedMount?.Mount.AmmoBoxIndex is not int box)
            {
                return "总弹量：无法推导";
            }

            if (_draftStore.Operations.Any(o => o.TargetKind == DraftTargetKind.WeaponBatch) && SelectedUnit is not null)
            {
                try { return Localisation.UiText.T("草稿推导总弹量") + "：" + WeaponBatch.TotalAmmo(_data,
                    Core.Transactions.WeaponBatchApplyPlanner.ValidateCombination(_data,_draftStore.Operations),
                    new(SelectedUnit.InternalName,SelectedWeapon.Name,SelectedMount.Mount.Index)); }
                catch (Core.Transactions.TransactionValidationException) { return Localisation.UiText.T("存在武器草稿冲突，请打开批量窗口处理"); }
            }
            var salves = SelectedWeapon.Field($"weapon.salves.{box}");
            var ammo = _data.Ammo(SelectedMount.Mount.AmmoName);
            if (!int.TryParse(salves?.DisplayValue, out var salvoCount) || ammo?.ShotsPerSalvo is not int shots)
            {
                return "总弹量：缺少 Salves 或 ShotsCountPerSalvo";
            }

            return $"推导总弹量：{salvoCount} × {shots} = {salvoCount * shots}；界面每轮 {ammo.DisplayPerSalvo?.ToString() ?? "?"}";
        }
    }

    public string PresentationText
    {
        get
        {
            if (SelectedMount is null)
            {
                return "尚未选择挂载";
            }

            var values = new[]
            {
                $"EffectTag: {SelectedMount.Mount.EffectTag}",
                $"WeaponAlternative: {SelectedMount.Mount.WeaponAlternative}",
                $"动画键: {SelectedMount.Mount.AnimationKeys}",
                $"Weapon 表现引用: {SelectedMount.Mount.PresentationReferences}",
                $"Unit 表现引用: {string.Join(", ", SelectedUnit?.Unit.PresentationReferences ?? [])}"
            };
            return string.Join(Environment.NewLine, values);
        }
    }

    public void ScopeSelectionChanged()
    {
        OnPropertyChanged(nameof(WeaponScopeSelectedCount));
        OnPropertyChanged(nameof(SelectedUnitsText));
        RebuildFields();
    }

    public void SelectVisibleScopeUnits()
    {
        if (SelectedWeapon is null)
        {
            return;
        }

        var visible = UnitsView.Cast<UnitListItemViewModel>().Select(item => item.InternalName).ToHashSet(StringComparer.Ordinal);
        var affected = (_data.References.WeaponUnits.GetValueOrDefault(SelectedWeapon.Name) ?? []).ToHashSet(StringComparer.Ordinal);
        foreach (var unit in Units)
        {
            if (!affected.Contains(unit.InternalName))
            {
                unit.IsWeaponScopeSelected = false;
            }
            else if (visible.Contains(unit.InternalName))
            {
                unit.IsWeaponScopeSelected = true;
            }
        }

        ScopeSelectionChanged();
    }

    public void ClearScopeSelection()
    {
        foreach (var unit in Units.Where(item => item.IsWeaponScopeSelected))
        {
            unit.IsWeaponScopeSelected = false;
        }

        ScopeSelectionChanged();
    }

    public async Task OpenBatchAsync(System.Windows.Window owner)
    {
        await FlushAsync();
        var window = new Controls.WeaponBatchWindow(_data, _draftStore,
            Units.Where(u => u.IsWeaponScopeSelected).Select(u => u.InternalName).ToArray(),
            UnitsView.Cast<UnitListItemViewModel>().Select(u => u.InternalName).ToArray(),
            () => { _transactions.RefreshExternalDraftState(); RebuildFields(); }) { Owner = owner };
        window.ShowDialog();
    }
    public async Task OpenDamageAsync(System.Windows.Window owner)
    {
        await FlushAsync();
        if(_transactions.IsTransactionBusy)throw new InvalidOperationException("事务处理中，暂时不能修改草稿。");
        var ammo=_data.Ammo(SelectedMount?.Mount.AmmoName??"")??throw new InvalidOperationException("请先选择弹药");
        var scope=ToScope();
        IReadOnlyList<string> units=scope==DraftEditScope.AllReferences?[]:scope==DraftEditScope.CurrentUnit?[SelectedUnit?.InternalName??""]:
            Units.Where(u=>u.IsWeaponScopeSelected).Select(u=>u.InternalName).ToArray();
        _setStatus("正在读取伤害规则与引用…");
        var damage=await Task.Run(()=>{var data=_transactions.Data.Rules!.Damage;_ = data.FullReferences();return data;});
        _setStatus("伤害规则已加载");
        new Controls.DamageAmmoWindow(damage,_data,_draftStore,[ammo],scope,units,
            ()=>{_transactions.RefreshExternalDraftState();RebuildFields();}){Owner=owner}.ShowDialog();
    }
    public async Task OpenStructureAsync(System.Windows.Window owner)
    {
        await FlushAsync();
        if (_transactions.IsTransactionBusy) throw new InvalidOperationException("事务处理中，暂时不能修改草稿。");
        _setStatus("正在读取武器槽与表现关系…");
        var graph = await Task.Run(() => new WarnoLiteModdingTool.Core.Units.UnitProjectGraph(_draftStore.ProjectRoot));
        var window = new Controls.WeaponStructureWindow(_data, graph, _draftStore.Operations, SelectedUnit?.InternalName, _draftStore,
            () => { _transactions.RefreshExternalDraftState(); RebuildFields(); }) { Owner = owner };
        window.ShowDialog(); RefreshFromDrafts();
    }
    public void RefreshFromDrafts() { RebuildFields(); OnPropertyChanged(nameof(TotalAmmoText)); }

    public async Task FlushAsync()
    {
        await _fieldEdits.FlushAsync();
    }

    public async Task UndoFieldAsync(WeaponFieldViewModel field)
    {
        var operation = _draftStore.Operations.FirstOrDefault(item => item.Id == field.Draft?.Id);
        if (operation is null)
        {
            return;
        }

        await _draftStore.RemoveAsync(operation.Id);
        field.MarkPersisted(null, field.Field.DisplayValue, "已撤销草稿");
        _feedback.Refresh(Fields, _data, _draftStore.Operations, SelectedUnit?.InternalName ?? "", SelectedWeapon?.Name ?? "", SelectedMount?.Mount.Index ?? -1);
        _transactions.RefreshExternalDraftState();
        _setStatus("已撤销一项 Weapon/Ammo 草稿");
    }

    public void SetTransactionLocked(bool locked)
    {
        foreach (var field in Fields)
        {
            field.SetLocked(locked);
        }

    }

    private async Task PersistFieldAsync(WeaponFieldViewModel viewModel, string? weaponName, int? mountIndex, DraftEditScope scope, string scopeLabel, IReadOnlyList<string> selectedUnits)
    {
        if (viewModel.BatchLocked) throw new InvalidOperationException("存在相关批量草稿，请在草稿中心应用或移除相关批次");
        if (!WeaponValueConverter.TryFormat(viewModel.Field, viewModel.EditValue, out var normalized, out var raw, out var error))
        {
            viewModel.Revert(error);
            return;
        }

        var owner = viewModel.Field.Definition.Owner;
        var kind = owner switch
        {
            WeaponFieldOwner.Ammo => DraftTargetKind.AmmoField,
            WeaponFieldOwner.MountedWeapon when viewModel.Field.Definition.FieldName == "Ammunition" => DraftTargetKind.MountedWeaponAmmo,
            _ => DraftTargetKind.WeaponField
        };
        var affected = owner == WeaponFieldOwner.Ammo
            ? _data.References.AmmoUnits.GetValueOrDefault(viewModel.Field.OwnerObjectName) ?? []
            : _data.References.WeaponUnits.GetValueOrDefault(weaponName ?? "") ?? [];
        if (scope != DraftEditScope.AllReferences && (selectedUnits.Count == 0 || selectedUnits.Any(unit => !affected.Contains(unit))))
            throw new InvalidOperationException("当前作用域没有有效的 Weapon/Ammo 引用。");
        var scopeUnits = selectedUnits;
        var relative = viewModel.Field.Location.RelativeSourceFile;
        var operation = new DraftOperation(
            DraftOperation.CreateId(kind, relative, viewModel.Field.OwnerObjectName, viewModel.Field.Key),
            null,
            kind,
            kind == DraftTargetKind.AmmoField ? "ammo" : "weapons",
            relative,
            viewModel.Field.OwnerObjectName,
            viewModel.Field.OwnerObjectType,
            viewModel.Field.Key,
            viewModel.Field.Location.FieldPath,
            viewModel.Field.Definition.ValueKind.ToString(),
            viewModel.Field.DisplayValue,
            viewModel.Field.RawValue,
            normalized,
            raw,
            $"{viewModel.Field.OwnerObjectName} · {viewModel.Field.Definition.Label}：{(viewModel.Field.IsMissing ? "未显式设置" : viewModel.Field.DisplayValue)} → {normalized}（{scopeLabel}）",
            null,
            false,
            DateTimeOffset.UtcNow,
            EditScope: scope,
            SelectedUnitNames: scopeUnits,
            ContextWeaponName: weaponName,
            ContextIndex: mountIndex, InsertAmmoField: viewModel.Field.IsMissing);

        if (MountDisplay.IsName(operation.FieldKey))
        {
            var token = _draftStore.Operations.FirstOrDefault(o => o.Id == operation.Id)?.NameToken ?? _transactions.Data.Localisation.GenerateToken();
            operation = operation with { NameToken = token, TargetRaw = "'" + token + "'", RequiresNameTokenChange = true };
        }
        operation = await Task.Run(() => ApBinding.Prepare(_data, _draftStore.Operations, operation));
        // Restoring an existing draft to its Ammo baseline removes the complete owned group.
        var restoringMotion = MissileMotion.IsParameter(operation.FieldKey) && operation.TargetRaw == operation.BaselineRaw && _draftStore.Operations.Any(o => o.Id == operation.Id);
        if (!restoringMotion) operation = await Task.Run(() => MissileMotion.Prepare(_data, _draftStore.Operations, operation));
        if (normalized == viewModel.Field.DisplayValue && !ApBinding.Has(operation) && !MissileMotion.Has(operation))
        {
            if (_draftStore.Operations.Any(item => item.Id == operation.Id))
            {
                await _draftStore.RemoveAsync(operation.Id);
            }
            viewModel.MarkPersisted(null, viewModel.Field.DisplayValue, "已恢复基线");
        }
        else
        {
            await _draftStore.UpsertAsync(operation);
            viewModel.MarkPersisted(operation, normalized, viewModel.Field.IsMissing ? "已保存新增字段草稿" : "草稿已保存");
        }

        _feedback.Refresh(Fields, _data, _draftStore.Operations, SelectedUnit?.InternalName ?? "", SelectedWeapon?.Name ?? "", SelectedMount?.Mount.Index ?? -1);
        _transactions.RefreshExternalDraftState();
        _setStatus(Localisation.UiText.Current.English ? $"Saved {_draftStore.Operations.Count} drafts. Mod files unchanged." : $"Weapon/Ammo 草稿已保存 · {_draftStore.Operations.Count} 项 · 正式 Mod 文件未改变");
    }

    private DraftEditScope ToScope() => SelectedScope switch
    {
        "所选 Unit" => DraftEditScope.SelectedUnits,
        "全部引用" => DraftEditScope.AllReferences,
        _ => DraftEditScope.CurrentUnit
    };

    private void RebuildWeapons()
    {
        Weapons.Clear();
        foreach (var name in SelectedUnit?.Unit.Weapons ?? [])
        {
            if (_data.Weapon(name) is { } weapon)
            {
                Weapons.Add(weapon);
            }
        }

        SelectedWeapon = Weapons.FirstOrDefault();
    }

    private void RebuildMounts()
    {
        Mounts.Clear();
        foreach (var mount in SelectedWeapon?.Mounts ?? [])
        {
            Mounts.Add(new WeaponMountItemViewModel(mount, _data.Ammo(mount.AmmoName)));
        }

        SelectedMount = Mounts.FirstOrDefault();
    }

    private void RebuildFields()
    {
        Fields.Clear();
        FieldSections.Clear();
        if (SelectedWeapon is null || SelectedMount is null)
        {
            return;
        }

        var fields = new List<WeaponFieldValue>();
        if (SelectedMount.Mount.AmmoBoxIndex is int box && SelectedWeapon.Field($"weapon.salves.{box}") is { } salves)
        {
            fields.Add(salves);
        }
        fields.AddRange(SelectedMount.Mount.Fields);
        fields.AddRange(SelectedWeapon.Fields.Where(item => item.Key.StartsWith($"turret.{SelectedMount.Mount.TurretIndex}.", StringComparison.Ordinal)));
        if (_data.Ammo(SelectedMount.Mount.AmmoName) is { } ammo)
        {
            fields.AddRange(ammo.Fields);
        }

        var resolved = _transactions.ResolvedDrafts
            .Where(item => item.Status == DraftResolutionStatus.Active)
            .ToDictionary(item => item.Operation.Id, item => item.Operation, StringComparer.Ordinal);
        foreach (var field in fields.DistinctBy(item => item.Key).Where(f => AmmoProfessional.Visible(f, Advanced.EditorMode.IsAdvanced)))
        {
            var kind = field.Definition.Owner switch
            {
                WeaponFieldOwner.Ammo => DraftTargetKind.AmmoField,
                WeaponFieldOwner.MountedWeapon when field.Definition.FieldName == "Ammunition" => DraftTargetKind.MountedWeaponAmmo,
                _ => DraftTargetKind.WeaponField
            };
            var id = DraftOperation.CreateId(kind, field.Location.RelativeSourceFile, field.OwnerObjectName, field.Key);
            var weaponName = SelectedWeapon.Name;
            var mountIndex = SelectedMount.Mount.Index;
            var scope = ToScope();
            var scopeLabel = SelectedScope;
            IReadOnlyList<string> selectedUnits = scope == DraftEditScope.AllReferences ? [] :
                scope == DraftEditScope.CurrentUnit ? new[] { SelectedUnit?.InternalName ?? "" } :
                Units.Where(unit => unit.IsWeaponScopeSelected).Select(unit => unit.InternalName).ToArray();
            var viewModel = new WeaponFieldViewModel(field, resolved.GetValueOrDefault(id),
                vm => PersistFieldAsync(vm, weaponName, mountIndex, scope, scopeLabel, selectedUnits))
            { ProjectRoot = _draftStore.ProjectRoot, LocalisationCatalog = _transactions.Data.Localisation, BatchLocked = WeaponBatch.Blocks(_draftStore.Operations, c => c.Weapon == weaponName || c.Ammo == field.OwnerObjectName),
                StructureLocked = WarnoLiteModdingTool.Core.Transactions.WeaponStructurePlanner.Combined(_draftStore.Operations).Any(s => s.Weapon.Name == weaponName && (s.Shared || s.Unit == SelectedUnit?.InternalName)),
                EditContext = weaponName + ":" + mountIndex + ":" + scope + ":" + string.Join(",", selectedUnits) };
            if(field.Definition.FieldName=="Ammunition")viewModel.SetAmmoChoices(Localisation.UiText.Current.English?_ammoChoicesEnglish:_ammoChoicesChinese);
            viewModel.SetLocked(_transactions.IsTransactionBusy);
            Fields.Add(viewModel);
        }

        for (var i = 0; i < Fields.Count; i++)
        {
            var current = Fields[i];
            Fields[i] = _fieldEdits.Restore(current, old => old.Field.OwnerObjectName == current.Field.OwnerObjectName &&
                old.Field.Key == current.Field.Key && old.EditContext == current.EditContext && old.StructureLocked == current.StructureLocked);
        }
        foreach (var f in Fields) f.LinkedTags = Fields.FirstOrDefault(t => t.Field.OwnerObjectName == f.Field.OwnerObjectName && t.Field.Definition.ValueKind == WeaponValueKind.Tags);
        _feedback.Refresh(Fields, _data, _draftStore.Operations, SelectedUnit?.InternalName ?? "", SelectedWeapon?.Name ?? "", SelectedMount?.Mount.Index ?? -1);
        RebuildSections();
    }

    private bool MatchesUnitSearch(object item) =>
        item is UnitListItemViewModel unit && (UnitFilter?.Invoke(unit.InternalName) ?? true) &&
        (UnitSearchText.Length == 0 ||
         unit.DisplayName.Contains(UnitSearchText, StringComparison.CurrentCultureIgnoreCase) ||
         unit.InternalName.Contains(UnitSearchText, StringComparison.OrdinalIgnoreCase));
}
