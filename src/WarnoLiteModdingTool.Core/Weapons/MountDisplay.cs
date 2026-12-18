using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Localisation;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Weapons;

public static class MountDisplay
{
    public static readonly (string Name, string Label)[] Members =
    [
        ("Name","挂载名称"), ("Caliber","口径"), ("TypeCategoryName","武器类别"),
        ("WeaponDescriptionToken","武器说明条目"), ("TraitsToken","武器说明标签"), ("InterfaceWeaponTexture","武器面板图片")
    ];
    public static bool IsName(string key) => key.StartsWith("mount.",StringComparison.Ordinal) && key.EndsWith(".ui.Name",StringComparison.Ordinal);
    public static bool IsDisplay(WeaponFieldValue f) => f.Key.StartsWith("mount.",StringComparison.Ordinal) && f.Key.Contains(".ui.", StringComparison.Ordinal);
    public static bool ValidName(string value, string raw) => value.Length > 0 && value == value.Trim() &&
        !value.Any(char.IsControl) && System.Text.RegularExpressions.Regex.IsMatch(raw, "^'[A-Z0-9]{10}'$");

    // Rebuild the shared choice lists and translated labels after both a cold load and a cache hit.
    public static WeaponRecord[] Bind(IEnumerable<WeaponRecord> records, IReadOnlyList<AmmoRecord> ammo, UnitLocalisationCatalog names)
    {
        var all = records.ToArray();
        var mounts = all.SelectMany(w => w.Mounts).ToArray();
        var fields = mounts.SelectMany(m => m.Fields).Where(IsDisplay).ToArray();
        if (fields.Length == 0) return all;
        var choices = fields.GroupBy(f => f.Definition.FieldName).ToDictionary(g => g.Key,
            g => g.Key == "TraitsToken" ? g.SelectMany(f => AmmoProfessional.Tags(f.RawValue)).Distinct().Order().ToArray()
                : g.Select(f => f.RawValue).Distinct().Order().ToArray());
        string Resolve(string token, bool chinese) => names.TryResolve(token, out var text) ? text :
            VanillaNames.Lookup("UNITS", token, chinese ? "SC" : "US") ?? token;
        var tokens = mounts.SelectMany(m => m.Fields.Where(f => IsName(f.Key))
            .Select(f => (m.AmmoName, Token: NdfSyntaxDocument.Unquote(f.RawValue)))).ToLookup(x => x.AmmoName, x => x.Token);
        names.AddKnownTokens(tokens.SelectMany(g => g));
        foreach (var a in ammo.Where(a => a.NameLocation is null))
        {
            var values = tokens[a.Name].Distinct().Order().ToArray();
            if (values.Length == 0) continue;
            a.NameToken = values.Length == 1 ? values[0] : "";
            a.DisplayName = string.Join(" / ",values.Select(v => Resolve(v,false)).Distinct());
            a.ChineseName = string.Join(" / ",values.Select(v => Resolve(v,true)).Distinct());
        }
        WeaponFieldValue BindField(WeaponFieldValue f)
        {
            if (!IsDisplay(f)) return f;
            if (!IsName(f.Key)) return f with { Choices = choices[f.Definition.FieldName] };
            var token = NdfSyntaxDocument.Unquote(f.RawValue);
            return f with { DisplayValue = Resolve(token, false), State = names.UniqueUnitsCsvPath is null ? WeaponFieldState.Unavailable : WeaponFieldState.Declared,
                Reason = names.UniqueUnitsCsvPath is null ? "缺少唯一 UNITS.csv / No unique UNITS.csv" : "" };
        }
        return all.Select(w => new WeaponRecord(w.Source, w.Fields, w.Mounts.Select(m =>
        {
            var token = m.Fields.FirstOrDefault(f => IsName(f.Key))?.RawValue;
            return m with { Fields = m.Fields.Select(BindField).ToArray(),
                LocalName = token is null ? null : Resolve(NdfSyntaxDocument.Unquote(token),true) };
        }).ToArray())).ToArray();
    }

    // A single ammo key may have several distinct presentations in a custom project.
    // Only transfer an unambiguous donor. Do not guess missing members or drop unknown fields.
    public static Dictionary<string,string>? Donor(WeaponWorkspaceData data, string ammo)
    {
        var donors = data.Weapons.SelectMany(w => w.Mounts).Where(m => m.AmmoName == ammo)
            .Select(m => m.Fields.Where(IsDisplay).ToDictionary(f => f.Definition.FieldName, f => f.RawValue))
            .DistinctBy(d => string.Join("\n", d.OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value))).Take(2).ToArray();
        return donors.Length == 1 && donors[0].ContainsKey("Name") ? donors[0] : null;
    }

    internal static IReadOnlyList<WeaponBatchCell> WithDisplay(WeaponWorkspaceData data, IReadOnlyList<WeaponBatchCell> cells, List<string> notes)
    {
        var result = cells.ToList();
        var donors = new Dictionary<string,Dictionary<string,string>?>();
        foreach (var cell in cells.Where(c => c.Key.StartsWith("mount.") && c.Key.EndsWith(".ammo")))
        {
            var mount = data.Weapon(cell.Weapon)!.Mounts.Single(m => m.Index == cell.Mount);
            var fields = mount.Fields.Where(IsDisplay).ToArray();
            if (fields.Length == 0) continue;
            if (!donors.TryGetValue(cell.Value, out var donor)) donors[cell.Value] = donor = Donor(data, cell.Value);
            var label = $"{cell.Weapon} #{cell.Mount + 1} → {cell.Value}";
            if (donor is null)
            {
                notes.Add(label + " · 显示来源不唯一，保留原挂载信息 / No unique donor, original presentation retained");
                continue;
            }
            foreach (var f in fields)
            {
                if (!donor.TryGetValue(f.Definition.FieldName, out var raw) || raw == f.RawValue ||
                    cells.Any(c => c.Weapon == cell.Weapon && c.Key == f.Key && (c.Unit == cell.Unit || c.Unit.Length == 0))) continue;
                result.Add(cell with { Key = f.Key, BaselineRaw = f.RawValue, Raw = raw, Value = NdfSyntaxDocument.Unquote(raw) });
                notes.Add($"{label} · {f.Definition.Label} {f.RawValue} → {raw}");
            }
            if (fields.Any(f => !donor.ContainsKey(f.Definition.FieldName)) || donor.Count != fields.Length)
                notes.Add(label + " · 仅同步双方已有显示字段 / Only common presentation fields copied");
        }
        return result;
    }
}
