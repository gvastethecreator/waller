# Waller UI review plan

12 December 2026 · Open work · Baseline `d09e583`

Start with deletion safety, then fix preset and theme states. Keep the two-monitor layout and the separate actions for one screen and all screens.

The review covers all six PNGs in `.scratch/ui-capture/views/` and the existing `review-workspace.jpg` sequence for `workspace.mp4`. The English dark view is 1240 × 790 DIPs at 125%. All paths below start in `native/Waller.Native.App/` unless stated otherwise. Evidence files are local. [The catalog](../../scripts/ui-capture/views.psd1) lists the scenarios.

## P1 · Protect the selected preset

### W1. Make Cancel the safe way out

In `delete.png`, “Delete” and “Confirm delete” remain visible together. The warning and the dialog each have an ×. Neither control says which action it cancels. A second Enter can target the destructive action.

[MainPage](../Waller.Native.App/MainPage.xaml.cs) queues `FocusConfirmDelete`. [The dialog](../Waller.Native.App/Controls/ManagePresetsModal.xaml.cs) gives focus to the confirm button. The capture adapter disconnects those handlers. The keyboard risk comes from source inspection.

[ManagePresetsModal.xaml](../Waller.Native.App/Controls/ManagePresetsModal.xaml) sets the warning's `IsOpen` to true. Its visibility follows a separate modal state. There is no handler here to clear a pending deletion when the warning dismisses. Verify whether dismissing it leaves the manager locked.

- Give Cancel initial focus. Route Cancel, Escape and warning dismissal through the same pending-delete cleanup. Keep the target name visible. Hide or disable the edit actions during confirmation.
- Update the existing focus expectation in `native/scripts/TestModalKeyboardContract.ps1` with the change. Preserve the named confirm command and verify both focus and cancellation.
- **Accept** when Enter after requesting deletion cannot delete the preset. Cancel twice across separate attempts, reopen the warning, then confirm once. Only the named test preset should disappear. Return focus to a useful row or the empty state.

## P2 · Remove misleading choices

### W2. Give an empty manager a useful next step

`presets-empty.png` shows “No presets saved yet.” above an editable-looking field and Rename, Duplicate and Delete. Compare the same actions with “Studio” selected in `presets.png`. The controls look equally available.

`ManagePresetsModal.xaml` binds them to `CanMutateManagedPresets`. [ShellWorkspace](../Waller.Native.Workflows/Shell/ShellWorkspace.cs) checks apply and delete state. It does not require a selection. Keep the selection rule in the preset view model. Preserve command validation.

- Replace the empty form with “Save the current setup as a preset” and a path to the existing Save as flow. Keep the close action available.
- **Accept** when zero items expose no editing commands, one selection enables valid actions, and removing the last item restores the empty state. Do not nest two editing dialogs.

### W3. Use one theme control

`settings.png` shows “Dark” in the picker, the switch header and the switch state. The switch can also read “Light” while the picker follows Windows. [The synchronization logic](../Waller.Native.App/ViewModels/MainPageViewModel.Changes.Settings.cs) maps every non-dark preference to an off switch.

- Keep the three-way picker in `Controls/SettingsModal.xaml`. Remove the duplicate switch and its synchronization after checking its consumers. Keep the existing theme preference and save behavior.
- **Accept** when System, Light and Dark each have one unambiguous selection. Verify save, close and reopen for all three. Keep the theme picker's accessible name and initial focus.

### W4. Fit placement controls to the source

In `workspace.png`, the editor shows a solid color, a disabled Fit selector and a faint anchor grid. Only fragments of its lower arrows appear at the bottom edge. Compare the more visible arrows behind `presets.png`. This may include an entrance transition. The image does not prove that the last row is unreachable.

[MonitorWorkspace](../Waller.Native.App/Controls/MonitorWorkspace.xaml) gives the scrolling editor 301 DIPs. [EditPanel](../Waller.Native.App/Controls/EditPanel.xaml) reserves 110 DIPs for a three-row anchor list. `MonitorEditorViewModel.CanEditPlacement` applies to image and folder sources.

- Hide placement-only controls for solid colors. Use the released space for the swatches and hex field. Keep the reset command near placement controls for supported sources.
- **Accept** when solid color has no inert placement grid. At the baseline size, verify that an image shows nine complete anchors after settling. Check the last row with keyboard navigation in a smaller window. Do not increase the minimum height to hide overflow.

### W5. Keep the color value readable over any swatch

In `workspace.png`, white text sits directly on the orange preview in three places. Even pure white against `#C07F48` gives about 3.30 to 1 contrast. The adjacent resolution badge has its own dark backing.

- In [SourcePreview](../Waller.Native.App/Controls/SourcePreview.xaml), give the small text a contrasting foreground or a backed label. Apply it in the sidebar, diagram and editor. Preserve the color itself.
- **Accept** when the label reaches 4.5 to 1 on both sample colors, white and black in both themes. Keep the monitor number and value separate. Check Windows contrast themes independently.

## P3 · Tighten the layout and text

### W6. Size the preset list to its contents

In `presets.png`, one row leaves a wide gap before “Preset name”. In `delete.png`, the confirmation makes the dialog taller while the gap remains. `ManagePresetsModal.xaml` reserves 220 DIPs even when the list has one item.

- Use the current list height as a cap. Allow shorter lists to shrink. Preserve scrolling and keep the field and buttons together.
- **Accept** when the empty and single-item states have no unused list block. With many items, verify that the selected name and actions remain visible. Compare the spacing with `save-as.png`.

### W7. Report the state once

`workspace.png` says “Select a monitor” while Studio is already selected. Both cards say “Clean - Saved”. The footer adds “Loaded current Windows setup. 2 monitor(s).” The header already shows the count. `settings.png` repeats the open dialog in the footer.

- In `Controls/TopologyStrip.xaml`, reserve the selection prompt for no selection. In `MonitorRowViewModel.StatusSummary`, distinguish pending edits from saved state in user language. Remove redundant success narration from the visible footer. Preserve useful errors and accessible status announcements.
- **Accept** when one and two displays have natural localized labels, changing selection updates the editor, and unsaved changes remain distinct from saved presets and applied wallpaper.

## Evidence limits

The video sequence shows selection moving from Studio to Portrait. Keep the name, border and editor synchronized. It cannot prove smoothness. The adapter uses a nonvirtualized list, synthetic monitors and an isolated preset store. It bypasses startup settings. Verify the language, startup controls and actual modal focus in the running app before filing additional defects. The empty title bar area is outside the captured page's responsibility. No wallpaper change is needed to check these items.
