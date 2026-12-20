using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WarnoLiteModdingTool.App.Controls;
using WarnoLiteModdingTool.App.Localisation;
using WarnoLiteModdingTool.App.Theming;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Projects;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Units;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private const string TerrainFile = "GameData/Custom/Tables.ndf";
    private static string CapabilityFixture(string nl = "\n")
    {
        var root = Fixture199(nl);
        var path = Path.Combine(root, Unit199Path);
        var text = File.ReadAllText(path)
            .Replace("ResistanceFront = TResistanceTypeRTTI(Family=ResistanceFamily_blindage Index=18)",
                "ExplosiveReactiveArmor = False // keep" + nl + "                ResistanceFront = TResistanceTypeRTTI(Family=ResistanceFamily_blindage Index=18)")
            .Replace("MaxSpeedInKmph = 36", "MaxSpeedInKmph = 36 PathfindType = $/Pathfind/PathfindTypes/Infantry")
            .Replace("TGenericMovementModuleDescriptor(MaxSpeedInKmph = 36", "TLandMovementModuleDescriptor(UnitMovingType = EUnitMovingType/Infantry TerrainSpeedFactors = $/MyTables/InfantryTerrainSpeedFactors)," + nl + "        TGenericMovementModuleDescriptor(MaxSpeedInKmph = 36");
        File.WriteAllText(path, text);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, TerrainFile))!);
        File.WriteAllText(Path.Combine(root, TerrainFile), """
            export InfantryTerrainSpeedFactors is TRTTIGameplayTerrainSpeedFactors
            (
                SpeedFactorPerTerrainType = MAP [(~/ETerrainType/ForetLegere, 0.75),]
            )
            export MountaineerTerrainSpeedFactors is TRTTIGameplayTerrainSpeedFactors
            (
                SpeedFactorPerTerrainType = MAP []
            )
            export CustomTerrain is TRTTIGameplayTerrainSpeedFactors
            (
                SpeedFactorPerTerrainType = MAP [(~/ETerrainType/Ruin, 0.35),]
            )
            """);
        File.WriteAllText(Path.Combine(root, "GameData/Custom/Icons.ndf"), """
            UnitSpecialties is TUnitSpecialtiesContainer
            (
                Descriptors = MAP [
                    ("_era", TUnitSpecialtyDescriptor(SpecialtyTextureName = "ERA")),
                    ("_mountaineer", TUnitSpecialtyDescriptor(SpecialtyTextureName = "Mount")),
                    ("_smoke_launcher", TUnitSpecialtyDescriptor(SpecialtyTextureName = "Smoke")),
                    ("ExtraIcon", TUnitSpecialtyDescriptor(SpecialtyTextureName = "Mod")),
                ]
            )
            """);
        return root;
    }

    private static UnitCapabilityState EnableEra(UnitRecord unit) =>
        UnitCapabilities.FromBody(UnitCreation.Source(unit)) with { Version = 2, Era = new("False", "True"), Specialties = ["_era"] };

    private static UnitCapabilityState EnableMountain(UnitRecord unit, UnitProjectGraph graph)
    {
        var tables = CapabilityFields.Tables(graph, unit.Source.RelativeSourceFile).ToArray();
        Assert(tables.Length == 3, "includes unused custom terrain definitions");
        return UnitCapabilities.FromBody(UnitCreation.Source(unit)) with
        {
            Version = 2, Specialties = ["_mountaineer"],
            Terrain = new(tables.Single(x => x.Binding.Name == CapabilityFields.Infantry).Binding,
                          tables.Single(x => x.Binding.Name == CapabilityFields.Mountain).Binding)
        };
    }

    private static async Task CapabilityPartial()
    {
        foreach (bool first in new[] { true, false })
        {
            var root = CapabilityFixture(first ? "\r\n" : "\n");
            try
            {
                var (_, data, _) = await LoadP4Async(root);
                var tank = data.Units.First();
                var original = File.ReadAllText(Path.Combine(root, Unit199Path));
                var era = UnitCapabilities.Operation(tank, EnableEra(tank));
                var health = CreateFieldDraft(tank, tank.Field("survival.health")!, "12", "12");
                using var store = new DraftStore(root);
                await store.LoadAsync();
                await store.UpsertAsync(health);
                await store.UpsertAsync(era);
                Assert((await store.LoadAsync()).Document.SchemaVersion == 12 && store.Operations.Count == 2, "draft v12 reload");
                Assert(File.ReadAllText(Path.Combine(root, Unit199Path)) == original, "staged only");
                var service = new UnitTransactionService();
                var plan = await service.PrepareApplyAsync(root, [first ? era : health]);
                Assert(plan.Operations.Count == 1, "independent operations");
                var applied = await service.CommitApplyAsync(plan, store);
                var interim = File.ReadAllText(Path.Combine(root, Unit199Path));
                Assert(interim.Contains("ExplosiveReactiveArmor = True") == first && interim.Contains("MaxPhysicalDamages = 12") != first, "partial commit");
                await store.LoadAsync();
                Assert(store.Operations.Count == 1, "retain other draft");
                var second = await service.CommitApplyAsync(await service.PrepareApplyAsync(root, store.Operations), store);
                var result = File.ReadAllText(Path.Combine(root, Unit199Path));
                Assert(result.Contains("True // keep") && result.Contains("'_era'") && result.Contains("MaxPhysicalDamages = 12")
                    && result.Contains("Index=18") && (!first || !result.Replace("\r\n","").Contains('\n')), "both intents preserved");
                await service.CommitRestoreAsync(service.PrepareRestore(root, second.BackupId));
                await service.CommitRestoreAsync(service.PrepareRestore(root, applied.BackupId));
                Assert(File.ReadAllText(Path.Combine(root, Unit199Path)) == original, "byte-preserving restore");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }

    private static async Task CapabilityTerrain()
    {
        foreach (bool inherited in new[] { false, true })
        {
            var root = CapabilityFixture();
            try
            {
                var file = Path.Combine(root, TerrainFile);
                var tables = File.ReadAllText(file);
                var path = Path.Combine(root, Unit199Path);
                var original = File.ReadAllText(path);
                var relative = inherited ? "GameData/Generated/Gameplay/TacticalUnits.ndf" : Unit199Path;
                if (inherited)
                {
                    Directory.CreateDirectory(Path.Combine(root, "CommonData"));
                    File.WriteAllText(Path.Combine(root, "CommonData/Test.ndf"), "Constant is 1\n");
                    File.Move(path, Path.Combine(root, relative));
                    path = Path.Combine(root, relative);
                    Template(root);
                }
                var (_, data, _) = await LoadP4Async(root);
                var graph = new UnitProjectGraph(root);
                var infantry = data.Units.Last();
                var state = EnableMountain(infantry, graph);
                Assert(new CapabilityFields(UnitCreation.Source(infantry)).IsInfantry, "movement and path");
                var op = UnitCapabilities.Operation(infantry, state);
                using var store = new DraftStore(root); await store.LoadAsync(); await store.UpsertAsync(op);
                var service = new UnitTransactionService();
                var plan = await service.PrepareApplyAsync(root, [op]);
                var change = plan.Files.Single(f => f.Kind == FormalTextFileKind.Ndf);
                Assert(change.RelativePath == relative && change.Existed != inherited, "unit-only write");
                if (!inherited)
                {
                    File.WriteAllText(file, tables.Replace("MAP []", "MAP [(~/ETerrainType/Ruin, 1),]"));
                    await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.PrepareApplyAsync(root, [op]), "table changed after staging");
                    await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(plan, store), "table changed after preview");
                    Assert(File.ReadAllText(path) == original, "stale preview cannot write");
                    File.WriteAllText(file, tables);
                    plan = await service.PrepareApplyAsync(root, [op]);
                }
                var result = await service.CommitApplyAsync(plan, store);
                var text = File.ReadAllText(path);
                Assert(text.Contains("$/MyTables/MountaineerTerrainSpeedFactors") && text.Contains("'_mountaineer'") &&
                    text.Contains("MaxSpeedInKmph = 36") && ModSources.ReadAllText(file) == tables, "reference only");
                await service.CommitRestoreAsync(service.PrepareRestore(root, result.BackupId));
                Assert(File.Exists(path) != inherited && ModSources.ReadAllText(path) == original, "restore inheritance");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }

    private static async Task CapabilityBoundaries()
    {
        var root = CapabilityFixture();
        try
        {
            var (_, data, _) = await LoadP4Async(root);
            var graph = new UnitProjectGraph(root);
            var catalog = CapabilityCatalog.For(graph);
            Assert(catalog.Declarations.ContainsKey("ExtraIcon") && !catalog.Icons.ContainsKey("ExtraIcon"), "unused mod icon");
            var tank = data.Units.First();
            var original = UnitCreation.Source(tank);
            var state = EnableEra(tank);
            Assert(new CapabilityFields(original).IsArmored, "front armor family");
            var ambiguous = original.Replace("TDamageModuleDescriptor", "TDamageModuleDescriptor(), TDamageModuleDescriptor");
            Assert(new CapabilityFields(ambiguous).Era == null && new CapabilityFields(original.Replace("= False","= ~/Maybe")).Era == null, "ambiguous or opaque");
            var unknown = original.Replace("TTypeUnitModuleDescriptor", "TCapaciteModuleDescriptor(DefaultSkillList = ~/Opaque), TTypeUnitModuleDescriptor");
            var before = UnitCapabilities.Inspect(unknown, out var errors);
            Assert(errors.Contains("DefaultSkillList") && UnitCapabilities.Apply(unknown, before, state).Contains("DefaultSkillList = ~/Opaque"), "opaque skill list retained");
            var commented = original.Replace("UnitRole = 'armor'", "SpecialtiesList = [\n\t\t'KeepMe' // note\n\t]\n            UnitRole = 'armor'");
            var previous = UnitCapabilities.FromBody(commented);
            var inserted = UnitCapabilities.Apply(commented, previous, state with { Specialties = ["KeepMe", "_era"] });
            Assert(inserted.Contains("'KeepMe', // note\n\t\t'_era',\n\t]"), "preserve indentation and comments");
            var old = UnitCapabilities.FromBody(original) with { Specialties = ["_era"] };
            Assert(UnitCapabilities.Apply(original, UnitCapabilities.FromBody(original), old).Contains("Armor = False"), "v1 display stays display");
            using var store = new DraftStore(root); await store.LoadAsync();
            var create = UnitCreation.New(tank, data, []) with { Capabilities = state };
            var service = new UnitTransactionService();
            await store.UpsertAsync(UnitCreation.Operation(tank, create));
            Assert((await store.LoadAsync()).Document.SchemaVersion == 12, "nested capabilities version guard");
            var plan = await service.PrepareApplyAsync(root, store.Operations);
            var applied = await service.CommitApplyAsync(plan, store);
            var (_, created, _) = await LoadP4Async(root);
            var clone = UnitCreation.Source(created.Units.Single(u => u.Name == create.Id));
            Assert(clone.Contains("Armor = True") && clone.Contains("'_era'") && clone.Contains("UNITE_" + create.Id["Descriptor_Unit_".Length..]), "create retained identity");
            await service.CommitRestoreAsync(service.PrepareRestore(root, applied.BackupId));
            var rename = UnitIdentityEditing.Operation(tank, "Descriptor_Unit_Capability_Renamed");
            await store.ApplyBatchAsync([rename, UnitCapabilities.Operation(tank, state)], []);
            plan = await service.PrepareApplyAsync(root, [rename]);
            Assert(plan.Operations.Count == 2 && Encoding.UTF8.GetString(plan.Files.Single(f => f.RelativePath == Unit199Path).CandidateBytes).Contains("Armor = True"), "rename dependency");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static Task CapabilityWindowTest(bool second = false, bool third = false, bool fourth = false)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var root = fourth ? CapabilityDFixture() : third ? CapabilityCFixture() : second ? CapabilityBFixture() : CapabilityFixture();
            try
            {
                var app = new WarnoLiteModdingTool.App.App(launchWorkspace: false);
                app.InitializeComponent();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var (_, units, weapons) = LoadP4Async(root).GetAwaiter().GetResult();
                var graph = new UnitProjectGraph(root);
                foreach (var (language, advanced, width, theme) in new[]
                {
                    ("zh-CN",false,920,AppTheme.LightBlue), ("en",true,720,AppTheme.DarkBlue),
                    ("zh-CN",true,720,AppTheme.DarkBlue), ("en",false,920,AppTheme.LightBlue)
                })
                {
                    UiText.Current.SetLanguage(language);
                    WarnoLiteModdingTool.App.Advanced.EditorMode.IsAdvanced = advanced;
                    ThemeManager.ApplyTheme(theme, false);
                    var unit = advanced && !second && !third && !fourth ? units.Units.Last() : units.Units.First();
                    var state = UnitCapabilities.FromBody(UnitCreation.Source(unit));
                    if (fourth)
                    {
                        var wizard = new UnitCreationWindow(units,weapons,null,[],graph)
                            { ShowInTaskbar=false, Width=width, Height=740 };
                        try
                        {
                            if (width < 800) ((FrameworkElement)wizard.Content).LayoutTransform = new ScaleTransform(1.12,1.12);
                            wizard.Show();
                            Descendants198(wizard).OfType<TabControl>().Single().SelectedIndex = 1;
                            wizard.UpdateLayout();
                            var controls = Descendants198(wizard).OfType<ComboBox>().ToArray();
                            var role = controls.Single(c=>Equals(c.SelectedValue,"armor"));
                            var factory = controls.Single(c=>Equals(c.SelectedValue,"Tanks"));
                            role.SelectedValue = "reco";
                            factory.SelectedValue = "Recons";
                            wizard.UpdateLayout();
                            Snapshot199(wizard,$"d-wizard-{language}-{advanced}.png");
                            bool fresh = false;
                            wizard.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () =>
                            {
                                var dialog = wizard.OwnedWindows.OfType<UnitCapabilitiesWindow>().Single();
                                try
                                {
                                    Descendants198(dialog).OfType<ComboBox>().Single(c=>c.Name=="TraitCategory").SelectedIndex=10;
                                    dialog.UpdateLayout();
                                    var expander = Descendants198(dialog).OfType<Expander>().Single(x=>Equals(x.Tag,"_reco"));
                                    expander.IsExpanded = true;
                                    dialog.UpdateLayout();
                                    fresh = Descendants198(dialog).OfType<TextBlock>().Any(b=>b.Text.Contains("reco") && b.Text.Contains("Factory/Recons"));
                                    Snapshot199(dialog,$"d-current-{language}-{advanced}.png");
                                }
                                finally { dialog.Close(); }
                            });
                            Descendants198(wizard).OfType<Button>().Single(x=>Equals(x.Content,UiText.T("特性与实际能力")))
                                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Assert(fresh,"unsaved role and factory values");
                        }
                        finally { wizard.Close(); }
                    }
                    var window = new UnitCapabilitiesWindow(unit, graph, state) { ShowInTaskbar = false, Width = width, Height = 740 };
                    try
                    {
                        if (width < 800) ((FrameworkElement)window.Content).LayoutTransform = new ScaleTransform(1.12,1.12);
                        window.Show();
                        void Layout() { window.UpdateLayout(); DrainDispatcher(window.Dispatcher); }
                        void Click(string a, string b)
                        {
                            var button = Descendants198(window).OfType<Button>().First(x => Equals(x.Content, language == "en" ? b : a));
                            Assert(button.IsEnabled, "expected enabled " + b);
                            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Layout();
                        }
                        Layout();
                        var search = Descendants198(window).OfType<TextBox>().Single(x => x.Name == "TraitSearch");
                        if (fourth)
                        {
                            CapabilityDWindow(window,search,language,advanced,Layout,Click);
                        }
                        else if (third)
                        {
                            CapabilityCWindow(window,search,language,advanced,Layout,Click);
                        }
                        else if (second)
                        {
                            CapabilityBWindow(window, search, language, advanced, Layout, Click);
                        }
                        else
                        {
                        var id = advanced ? "_mountaineer" : "_era";
                        search.Text = advanced ? "山地" : "Explosive reactive";
                        Layout();
                        Assert(Descendants198(window).OfType<Expander>().Any(x => Equals(x.Tag,id)), "bilingual search");
                        if (advanced) Click("切换并显示","Switch & show"); else Click("启用并显示","Enable & show");
                        Assert(window.State.Specialties.Contains(id) && (advanced ? window.State.Terrain != null : window.State.Era != null), "combined edit");
                        Click("撤回","Undo");
                        Assert(!window.HasChanges, "undo");
                        search.Text = ""; Layout();
                        Descendants198(window).OfType<Expander>().Single(x => Equals(x.Tag,id)).IsExpanded=true;
                        Layout();
                        if (advanced) Click("切换并显示","Switch & show"); else Click("启用并显示","Enable & show");
                        Layout();
                        Snapshot199(window, $"a-{language}-{advanced}.png");
                        if (advanced)
                        {
                            var picker = Descendants198(window).OfType<ComboBox>().Single(x => x.Name == "TerrainPicker");
                            picker.SelectedItem = picker.Items.Cast<TerrainOption>().Single(o => o.Binding.Name == "CustomTerrain");
                            Layout(); Click("仅换表","Switch only");
                            Assert(window.State.Terrain?.After.Name == "CustomTerrain" && window.State.Specialties.Contains(id), "independent reference");
                        }
                        var category = Descendants198(window).OfType<ComboBox>().Single(x => x.Name == "TraitCategory");
                        category.SelectedIndex = 6; Layout();
                        Snapshot199(window, $"a-raw-{language}-{advanced}.png");
                        category.SelectedIndex = 0;
                        search.Text = "ExtraIcon"; Layout();
                        Assert(Descendants198(window).OfType<Expander>().Any(x => Equals(x.Tag,"ui:ExtraIcon")), "custom UI declaration");
                        search.Text = "Unused_Custom"; Layout();
                        Assert(Descendants198(window).OfType<Expander>().Any(x => x.Tag?.ToString()?.Contains("Unused_Custom") == true), "unused skill");
                        }
                    }
                    finally { window.Close(); }
                    var modal = new UnitCapabilitiesWindow(unit, graph, window.State, showFieldLinks:fourth) { ShowInTaskbar = false };
                    modal.ContentRendered += (_, _) =>
                    {
                        if (fourth)
                        {
                            Descendants198(modal).OfType<ComboBox>().Single(c => c.Name == "TraitCategory").SelectedIndex = 10;
                            modal.UpdateLayout();
                            Descendants198(modal).OfType<Expander>().Single(x => Equals(x.Tag,"_reco")).IsExpanded = true;
                            modal.UpdateLayout();
                            Descendants198(modal).OfType<TextBox>().Single(x => x.Name == "TimeBetweenEachIdentifyRoll").Text = "6.5";
                        }
                        if (fourth && advanced)
                        {
                            var links = Descendants198(modal).OfType<Expander>().Single(x=>x.Name=="ReconFieldLinks");
                            links.IsExpanded = true;
                            modal.UpdateLayout();
                            links.BringIntoView();
                            modal.UpdateLayout();
                            Snapshot199(modal,$"d-links-{language}-{advanced}.png");
                            Descendants198(links).OfType<Button>().Single(b=> Equals(b.Content,language=="en" ? "Vision" : "视野"))
                                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }
                        else Descendants198(modal).OfType<Button>().Single(b => Equals(b.Content, UiText.T("保存草稿")))
                            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if (modal.IsVisible) modal.Close();
                    };
                    Assert(modal.ShowDialog() == true && modal.HasChanges, "save modal state");
                    if (fourth && advanced) Assert(modal.TargetField=="recon.vision.standard","navigation after validation");
                    if (fourth) Assert(modal.State.IdentifyInterval?.After == "6.5" && modal.State.IdentifyProbability?.After == "0.55","direct save identification");
                    var op = UnitCapabilities.Operation(unit, modal.State);
                    Assert(UnitCapabilities.Read(op).Version == (fourth ? 6 : third ? 4 : second ? 3 : 2), "window state round trip");
                }
                app.Shutdown();
            }
            catch (Exception e) { failure = e; }
            finally
            {
                System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
                DeleteTemporaryFixture(root);
            }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        thread.Join();
        return failure == null ? Task.CompletedTask : Task.FromException(failure);
    }
}
