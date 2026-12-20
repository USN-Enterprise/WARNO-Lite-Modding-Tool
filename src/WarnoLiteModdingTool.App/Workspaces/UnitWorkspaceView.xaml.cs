using System;
using System.Windows;
using System.Windows.Controls;

namespace WarnoLiteModdingTool.App.Workspaces;

public partial class UnitWorkspaceView : UserControl
{
    public UnitWorkspaceView() => InitializeComponent();
    private MainWindow Host => WarnoLiteModdingTool.App.Controls.FloatingPanels.Host(this);
    private void AddBatchDrafts_Click(object sender, RoutedEventArgs e) => Host.AddBatchDrafts_Click(sender, e);
    private void AddCommonBatchField_Click(object sender, RoutedEventArgs e) => Host.AddCommonBatchField_Click(sender, e);
    private void ClearBatchSelection_Click(object sender, RoutedEventArgs e) => Host.ClearBatchSelection_Click(sender, e);
    private void ClearUnitFilters_Click(object sender, RoutedEventArgs e) => Host.ClearUnitFilters_Click(sender, e);
    private void CloseUnitFilters_Click(object sender, RoutedEventArgs e) => Host.CloseUnitFilters_Click(sender, e);
    private async void UnitLifecycle_Click(object sender, RoutedEventArgs e)
    {
        if(DataContext is not WarnoLiteModdingTool.App.ViewModels.MainViewModel main || main.UnitWorkspace is not {} workspace) return;
        try
        {
            var action=(sender as FrameworkElement)?.Tag?.ToString();
            if(action=="picture") await workspace.EditPictureAsync(Host);
            else if(action=="abilities")
            {
                if (await workspace.EditCapabilitiesAsync(Host) is {} key &&
                    workspace.Fields.FirstOrDefault(f=>f.Key==key && f.IsVisible) is {} field &&
                    workspace.FieldSections.FirstOrDefault(s=>s.Title==field.Section) is {} section)
                {
                    section.IsExpanded = true;
                    // Groups are published incrementally at Background priority.
                    await Dispatcher.InvokeAsync(() => RevealField(this,field), System.Windows.Threading.DispatcherPriority.ContextIdle);
                }
            }
            else if(action=="delete") await workspace.DeleteNewUnitAsync(Host);
            else await workspace.EditIdentityAsync(Host,action=="registration");
        }
        catch(Exception ex) { WarnoLiteModdingTool.App.Localisation.LocalizedMessageBox.Show(Host,ex.Message,"单位操作未完成"); }
    }
    private static bool RevealField(DependencyObject node, ViewModels.Units.UnitFieldViewModel field)
    {
        if (node is Controls.FieldRow row && ReferenceEquals(row.DataContext,field))
        {
            row.BringIntoView();
            return true;
        }
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(node); i++)
            if (RevealField(System.Windows.Media.VisualTreeHelper.GetChild(node,i),field)) return true;
        return false;
    }
    private void CreateUnit_Click(object sender,RoutedEventArgs e) => Host.CreateUnit_Click(sender, e);
    private void DeploymentPreset_SelectionChanged(object sender, SelectionChangedEventArgs e) => Host.DeploymentPreset_SelectionChanged(sender, e);
    private void PreviewBatch_Click(object sender, RoutedEventArgs e) => Host.PreviewBatch_Click(sender, e);
    private void ReconPreset_SelectionChanged(object sender, SelectionChangedEventArgs e) => Host.ReconPreset_SelectionChanged(sender, e);
    private void RemoveFilterTag_Click(object sender, RoutedEventArgs e) => Host.RemoveFilterTag_Click(sender, e);
    private void RemoveUnitChoice_Click(object sender, RoutedEventArgs e) => Host.RemoveUnitChoice_Click(sender, e);
    private void SelectFieldChoices_Click(object sender, RoutedEventArgs e) => Host.SelectFieldChoices_Click(sender, e);
    private void SelectFilterDimension_Click(object sender, RoutedEventArgs e) => Host.SelectFilterDimension_Click(sender, e);
    private void SelectVisibleBatch_Click(object sender, RoutedEventArgs e) => Host.SelectVisibleBatch_Click(sender, e);
    private void UndoField_Click(object sender, RoutedEventArgs e) => Host.UndoField_Click(sender, e);
}
