using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Weapons;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record SystemMount(string Weapon, string Id, string Turret, string Type, string Ammo, int Box,
    int Salves, bool Bomb, bool Smoke, string? Entity, string? Effect, string? Hidden)
{
    public string MountLabel => Id + " · " + Ammo;
    public string Label => $"{Weapon} · {Id} · {Ammo} · AmmoBoxIndex {Box} · Salves {Salves}";
}

public sealed partial class UnitSystems
{
    public const string SmokeAmmo = "Ammo_SMOKE_Vehicle_Grenadex8";
    private const string SmokeEntity = "Descriptor_Smoke_Fumi_smoke_grenade";

    // Generated ammunition in the stock GFX weapon namespace can be a plain declaration.
    // No fallback for other namespaces, duplicate names or arbitrary leaf matches.
    public static NdfObjectInfo? Ammunition(UnitProjectGraph graph, string source, string reference)
    {
        var obj = graph.Resolve(source,reference);
        if (obj == null && graph.FindObjects(NdfSyntaxDocument.Leaf(reference)) is [var ammo] &&
            reference == "$/GFX/Weapon/" + ammo.Name &&
            UnitProjectGraph.Normalize(ammo.RelativeSourceFile).Equals("GameData/Generated/Gameplay/Gfx/Ammunition.ndf",StringComparison.OrdinalIgnoreCase))
            obj = ammo;
        return obj?.TypeName == "TAmmunitionDescriptor" && !graph.FileOf(obj).HasScanErrors ? obj : null;
    }

    public IReadOnlyList<SystemMount> Loadout(UnitProjectGraph graph, string file)
    {
        var result = new List<SystemMount>();
        foreach (var raw in References)
        {
            if (graph.Resolve(file,raw) is not { TypeName: "TWeaponManagerModuleDescriptor" } obj) continue;
            var syntax = new WeaponStructureSyntax(graph.Body(obj));
            foreach (var turret in syntax.Turrets)
            foreach (var mount in turret.Mounts)
            {
                var ammo = Ammunition(graph,obj.RelativeSourceFile,mount.Ammo);
                var name = NdfSyntaxDocument.Leaf(mount.Ammo);
                var stock = int.Parse(syntax.Document.Raw(syntax.Boxes[mount.Box]));
                var fields = WeaponStructureSyntax.Values(mount.Body,"TMountedWeaponDescriptor",["HideInInterface","EffectTag","NbWeapons"]);
                bool enabled = stock > 0 && (!fields.TryGetValue("NbWeapons",out var count) || int.TryParse(count,out int nb) && nb > 0);
                bool bomb = false, smoke = false;
                string? entity = null;
                if (ammo != null)
                {
                    var doc = graph.Document(ammo);
                    if (doc.FindConstructors(ammo.TypeName) is [var node])
                    {
                        string? ValueOf(string key) => doc.FindDirectAssignments(node,key) is [var v] ? doc.Raw(v) : null;
                        bomb = enabled && turret.Type == "TTurretBombardierDescriptor" && ValueOf("ProjectileType") == "EProjectileType/Bombe";
                        entity = ValueOf("SmokeDescriptor");
                        smoke = name == SmokeAmmo && entity != null && graph.Resolve(ammo.RelativeSourceFile,entity) is
                            { TypeName: "TEntityDescriptor", Name: SmokeEntity } target &&
                            graph.Document(target).FindConstructors("TSmokeModuleDescriptor").Count == 1;
                    }
                }
                result.Add(new(obj.Name,mount.Id,turret.Id,turret.Type,name,mount.Box,stock,bomb,smoke,entity,
                    fields.GetValueOrDefault("EffectTag"),fields.GetValueOrDefault("HideInInterface")));
            }
        }
        return result;
    }

    public bool SmokeOrders(CapabilityCatalog catalog) => HasOrders(catalog,"ShootDefensiveSmoke") ||
        HasOrders(catalog,"ShootOnPositionSmoke","ShootOnPositionWithoutCorrectionSmoke");

    public static NdfObjectInfo? Strategy(UnitProjectGraph graph,string key) =>
        graph.FindObjects(key) is [var obj] && obj.TypeName == "T" + key && !graph.FileOf(obj).HasScanErrors ? obj : null;

    public void RequireBomb(UnitProjectGraph graph,string file,CapabilityCatalog catalog)
    {
        if (!Plane || !HasOrders(catalog,"AirplaneAttack","AirplaneShoot")) throw Invalid("AirplaneAttack / AirplaneShoot");
        foreach (var (name,icon) in new[]{(Dive,"_dive_bomber"),(Level,"_level_bomber")})
            if (Strategy(graph,name) == null || catalog.Declarations.GetValueOrDefault(icon)?.Count != 1) throw Invalid(name + " / " + icon);
        if (!Loadout(graph,file).Any(m => m.Bomb)) throw Invalid("TTurretBombardierDescriptor / EProjectileType/Bombe");
    }

    public static SmokeChange PrepareSmoke(UnitProjectGraph graph, WeaponWorkspaceData weapons, UnitRecord unit,
        SystemMount target, SystemUnit? donor = null, SystemMount? source = null)
    {
        var systems = new UnitSystems(UnitCreation.Source(unit));
        var weapon = weapons.Weapon(target.Weapon) ?? throw Invalid(target.Weapon);
        if (!systems.Land || !systems.Loadout(graph,unit.Source.RelativeSourceFile).Contains(target)) throw Invalid(target.Id);
        var state = WeaponStructure.New(unit,weapon);
        if (donor == null)
        {
            if (!target.Smoke) throw Invalid(SmokeAmmo);
            WeaponStructure.Remove(state,target.Id);
        }
        else
        {
            var catalog = CapabilityCatalog.For(graph);
            if (!systems.SmokeOrders(catalog) || !donor.Systems.Land || !donor.Systems.SmokeOrders(catalog) ||
                source is not { Smoke: true, Salves: > 0 } || source.Type != target.Type ||
                !donor.Systems.Loadout(graph,donor.Source.RelativeSourceFile).Contains(source) ||
                systems.Loadout(graph,unit.Source.RelativeSourceFile).Any(m => m.Ammo == SmokeAmmo)) throw Invalid("Smoke / ShootDefensiveSmoke");
            var src = WeaponStructure.Source(weapons.Weapon(source.Weapon) ?? throw Invalid(source.Weapon));
            var mount = new WeaponStructureSyntax(src.Body).Mounts.Single(m => m.Id == source.Id);
            if (Ammunition(graph,state.Weapon.File,mount.Ammo) != Ammunition(graph,src.File,mount.Ammo)) throw Invalid(source.Ammo);
            WeaponStructure.Add(state,src,mount.Id,donor.Name,target.Turret,target.Id,mount.Ammo,source.Salves);
        }
        WeaponStructure.Validate(state,weapons);
        WeaponStructurePresentation.Capture(graph,state);
        WeaponStructurePresentation.Validate(graph,state);
        _ = WeaponStructureRenderer.Render(state,state.Weapon.Body);
        return new(donor != null,state);
    }

    public static void ValidateSmoke(UnitProjectGraph graph, string file, SmokeChange smoke)
    {
        var plan = smoke.Plan;
        var host = new UnitSystems(plan.UnitBaseline);
        var mounts = host.Loadout(graph,file);
        var original = new WeaponStructureSyntax(plan.Weapon.Body);
        if (plan.Boxes.Count != original.Boxes.Count + (smoke.Add ? 1 : 0) ||
            original.Boxes.Where((box,i) => plan.Boxes.GetValueOrDefault("b:" + i,-1) != int.Parse(original.Document.Raw(box))).Any())
            throw Invalid("Salves");
        if (!host.Land || plan.Shared || plan.Initialize || plan.Fields.Count != 0 || plan.AmmoFields.Count != 0 ||
            plan.Turrets.Count != 0 || plan.Added.Count + plan.Removed.Count != 1) throw Invalid("Smoke scope");
        if (!smoke.Add)
        {
            if (plan.Removed is not [var id] || !mounts.Any(m => m.Weapon == plan.Weapon.Name && m.Smoke && m.Id == id)) throw Invalid(SmokeAmmo);
            return;
        }
        var catalog = CapabilityCatalog.For(graph);
        if (plan.Added is not [var add] || !add.Box.StartsWith("new:") || !plan.Boxes.ContainsKey(add.Box) ||
            graph.FindObjects(add.SourceUnit) is not [var donor] ||
            mounts.Any(m => m.Ammo == SmokeAmmo) || !host.SmokeOrders(catalog)) throw Invalid(SmokeAmmo);
        var other = new UnitSystems(graph.Document(donor));
        if (!other.Land || !other.SmokeOrders(catalog) || !other.Loadout(graph,donor.RelativeSourceFile).Any(m =>
            m.Weapon == add.Source.Name && m.Id == add.SourceMount && m.Smoke && m.Salves > 0 && plan.Boxes[add.Box] == m.Salves &&
            mounts.Any(t => t.Weapon == plan.Weapon.Name && t.Id == add.VisualMount && t.Type == m.Type && t.Turret == add.Turret)))
            throw Invalid(add.SourceUnit);
    }
}
