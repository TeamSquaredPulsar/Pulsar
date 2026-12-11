using TMPro;

namespace Pulsar.UI
{
/// <summary>
/// Keeps the resolution dropdown visual state consistent while its options list is expanded.
/// </summary>
public class ResolutionDropdown : TMP_Dropdown
{
    private bool _wasExpanded;

    protected override void DoStateTransition(
        SelectionState state,
        bool instant)
    {
        base.DoStateTransition(IsExpanded ? SelectionState.Normal : state,
            instant);
    }

    private void LateUpdate()
    {
        if (_wasExpanded == IsExpanded) return;
        _wasExpanded = IsExpanded;
        DoStateTransition(currentSelectionState, false);
    }
}
}
