# UI color roles

The semantic palette lives in `Core/OneRugbyNavi2.Core/UiSemanticColors.cs`. `PageStyles` consumes those constants for generated MAUI views. `Resources/Styles/Colors.xaml` mirrors the XAML resource values; `Platforms/Android/Resources/values/colors.xml` supplies Android's native primary colors. `UiSemanticColorsTests` checks the primary palette values and every light/dark text pair's contrast.

| Role | Light foreground / background | Dark foreground / background | Use |
| --- | --- | --- | --- |
| Main text | `#172033` / `#FFFFFF` | `#F3F6FA` / `#192A40` | Body text and team names |
| Heading | `#10233F` / `#FFFFFF` | `#D8E7FB` / `#192A40` | Titles and section headings |
| Muted | `#667085` / `#FFFFFF` | `#B7C3D3` / `#192A40` | Venue, metadata, helper text |
| Primary action | `#FFFFFF` / `#0057B8` | `#FFFFFF` / `#0057B8` | Primary action and selected control |
| Chip | `#10233F` / `#EDF3FF` | `#D8E7FB` / `#233D5C` | Category and secondary selection |
| Success | `#2E7D32` / `#E8F5E2` | `#8FD39E` / `#1E3C2B` | Completed match and successful state |
| Warning | `#7A4E00` / `#FFF8E6` | `#FFD36B` / `#42351A` | Unscheduled, changed, or caution state |
| Error | `#9B1C2B` / `#FDECEF` | `#FF9AA8` / `#4A222A` | Validation and operation errors |

Backgrounds are `#F5F7FB` (light) and `#101B2B` (dark), cards are `#FFFFFF` and `#192A40`, and borders are `#E5EAF3` and `#35465D`. Information panels use a separate blue pair. Borders used only as decorative separators are not treated as text contrast pairs.

Normal text pairs are checked against 4.5:1 in unit tests. Those tests do not certify every ad hoc drawing, image, focus ring, disabled state, or Android system surface. The primary action pair and semantic statuses are included in the checks. Team logos and official brand artwork remain unchanged.

`PageStyles.ApplyTheme` now changes only known semantic colors and preserves unrecognized colors. Generated cards and list headers pass through the same role mapping. Main schedule XAML uses explicit light/dark bindings for virtualized rows, which are created outside the initial page visual tree.
