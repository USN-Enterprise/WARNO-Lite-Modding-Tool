using WarnoLiteModdingTool.Core.Weapons;

namespace WarnoLiteModdingTool.App.ViewModels.Weapons;

public sealed class WeaponMountItemViewModel(MountedWeaponRecord mount, AmmoRecord? ammo = null)
{
    public MountedWeaponRecord Mount { get; } = mount;
    public string Header => (Localisation.UiText.Current.English ? "Slot " : "槽位 ") + $"{Mount.Index + 1} · AmmoBox {Mount.AmmoBoxIndex?.ToString() ?? "?"}";
    public string AmmoName => ((Localisation.UiText.Current.English ? Mount.Fields.FirstOrDefault(f => MountDisplay.IsName(f.Key))?.DisplayValue : Mount.LocalName)
        ?? (ammo is null ? Mount.AmmoName : Localisation.UiText.Current.English ? ammo.DisplayName : ammo.ChineseName)) + " · " + Mount.AmmoName;
    public string Detail => string.Join(" · ", new[] { Mount.WeaponAlternative, Mount.EffectTag }.Where(item => item.Length > 0));
}
