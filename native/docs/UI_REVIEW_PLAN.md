# Waller UI review

31 December 2026 · Monitor workspace

The workspace replaces the sidebar, separate editor and preset dialogs reviewed in December. The checks below use a private desktop, simulated displays, a test wallpaper service and isolated files. [The capture catalog](../../scripts/ui-capture/views.psd1) lists the views available for inspection.

| Review item | Behavior |
| --- | --- |
| W1 · Delete a preset | The question replaces the row and names the preset. Cancel receives focus. Enter cancels, Escape dismisses, and Tab followed by Enter confirms. After deleting the last preset, focus returns to the current desktop. |
| W2 · Empty list | The current desktop and Save as preset stay available. Only saved presets have rename, duplicate and delete actions. |
| W3 · Theme | A single control selects System, Light or Dark. Settings save immediately. |
| W4 · Framing | Select a monitor and drag its image or use the arrow keys. The toolbar shows framing for pictures and folders, and a rotation interval for folders. It hides both for solid colors. Older presets keep their anchor values. |
| W5 · Contrast | Monitor numbers sit on a backed label. The color value appears in the tooltip, accessible name and color editor. |
| W6 · List size | The preset list grows to its height limit and then scrolls. Rename and confirmation stay in the selected row. |
| W7 · Status | Each pending monitor has a dot. The preset name marks unsaved edits separately. Errors and status changes use accessible notifications. |

## Verification limits

The keyboard walkthrough checks focus and automation names. A live screen reader, Windows contrast themes, physical displays, startup registration, system wallpaper changes and installation require separate checks.
