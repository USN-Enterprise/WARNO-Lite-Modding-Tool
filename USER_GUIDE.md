# WARNO Lite Modding Tool User Guide

For version **2.13.0**, Windows x64. Available fields and features depend on the selected Mod's data and structure.

[Home](README.md#english) · [中文教程](使用教程.md) · [Release notes](RELEASE_NOTES.md#english)

## Opening a 217301 Mod

1. Select the Mod root containing `base.zip` and `GenerateMod.bat`. You can browse inherited NDFs even with an almost empty `GameData` folder. A local file overrides the entire matching template file. Standalone projects use their own files.
2. Review the scope and new files in Draft overview. The first apply creates a full override. Restoring that backup removes the newly created override. Keep edits out of `base/` because official generation rebuilds it. Keep the original project and backups and review drafts again if the template changes.
3. In Weapons, select a unit and mount to change the name. Professional mode exposes existing caliber, category, description, traits and image fields. Review display values after swapping ammo. Ambiguous matches retain the original values.
4. For entity-only missiles, speed and acceleration apply to both movement configurations. Apply new slot structures first, then edit locally in Weapons or across references in Ammunition. Use 2.13.0 for schema 11 drafts. Older projects keep their existing structure. This build does not migrate them automatically.

## Contents

1. [Preparation and basic concepts](#prepare)
2. [Install, open or create a Mod](#open-mod)
3. [Workspace, search and editing modes](#workspace)
4. [Your first edit: change a unit's price](#first-edit)
5. [Drafts, applying changes and restoring backups](#drafts)
6. [Units, batch editing and creation](#units)
7. [Weapons and ammunition](#weapons-ammo)
8. [Divisions, emblems and descriptive text](#divisions)
9. [Army General and Strategic Packs](#strategic)
10. [Game rules, experience and terrain](#rules)
11. [Professional tools and reference inspection](#professional)
12. [Creation, generation, development launch and upload](#mod-tools)
13. [Settings, troubleshooting and feedback](#help)
14. [Current limits](#limits)
15. [Change records and cross-version restore](#change-records)

<a id="prepare"></a>

## 1. Preparation and basic concepts

You need the fully extracted editor release and an editable WARNO Mod source folder. Original names, official images, original division text and official creation/generation workflows also require a local WARNO installation. The editor itself does not require Python, the .NET SDK or unpacking software, and can run outside the game directory.

Distinguish these three folders:

| Folder | How to identify it | When to select it |
| --- | --- | --- |
| Editor folder | Contains `WarnoLiteModdingTool.exe` and its companion files | Starting the editor |
| WARNO game folder | The game installation, containing `Data/PC` | Setting the source for original names, images and text |
| Target Mod root | Contains that Mod's `GameData`; a complete official project also has generation scripts and other files | Opening and editing the Mod |

For a path such as `MyMod/GameData/...`, open `MyMod`, not a folder inside `GameData`. Compiled output without editable source files cannot replace the Mod source directory.

Editing has three separate stages:

| Stage | What it does | Does the game already use the change? |
| --- | --- | --- |
| Save drafts | Records pending edits without changing formal source files | No |
| Preview and apply | Validates, backs up and writes the current Mod's source files | Generation is still needed |
| Generate / compile | Runs the official WARNO workflow on the source files | After success, enable the Mod in the game and check it |

For a first exercise, consider a dedicated test Mod. Transaction backups preserve the affected files before application; they do not replace long-term backups of your whole project.

<a id="open-mod"></a>

## 2. Install, open or create a Mod

### 2.1 Download and launch

1. Visit the [project releases page](https://github.com/USN-Enterprise/WARNO-Lite-Modding-Tool/releases/latest) and choose the Windows x64 portable ZIP. End users do not need the Source code download.
2. Extract the entire ZIP to a local folder. Do not run inside the archive or copy only the EXE.
3. Run `WarnoLiteModdingTool.exe`. Only one instance is allowed in the same Windows login session. If it reports that it is already running, return to the existing window.
4. Before upgrading, close the old version normally. Extract the new version into a fresh directory. Drafts and transaction backups are stored inside the target Mod, not the editor installation.

This guide covers the 2.13.0 portable release. For other versions, see the release notes included in the package.

In 2.11.9, ordinary draft preview computation offers Cancel preview. Cancelling retains drafts and does not change formal files. Once formal application starts, the transaction follows its backup and recovery procedure. The first opening after upgrading rebuilds performance caches; existing drafts and backups remain available.

### 2.2 Open an existing Mod

1. Use automatic Mod discovery and select the desired project. The same action is available in Mod Tools.
2. If discovery finds nothing, use the action to open a Mod folder and select the root containing `GameData`.
3. Wait for loading, then check the current project path and object list. Make sure you have not opened a different copy with the same name.
4. If names appear as internal identifiers, configure the game folder under [original game names](#help). Available ordinary parameters can generally still be edited.

Features are enabled according to the target Mod's files. A project containing only ammunition or rule files can use those features without unrelated modules.

### 2.3 Create a Mod through the editor

1. Choose **Create New Mod** from the welcome page or Mod Tools.
2. Select WARNO's **parent `Mods` directory**. It must contain the official creation script and `ModData/base.zip`. This is a different folder choice from opening an existing Mod.
3. Enter a name of 1–32 ASCII letters or digits, such as `MyFirstMod`. It must not duplicate an existing Mod name.
4. Check the destination, confirm creation and wait for the official process to finish. The editor then attempts to open the new project.
5. If creation succeeds but opening fails, keep the output and retry by opening the Mod folder manually. For missing-script or missing-base-package errors, check the selected directory first.

<a id="workspace"></a>

## 3. Workspace, search and editing modes

Select a module on the left, select an object in its list, then edit its fields in the inspector. The top bar provides **Draft overview**, **Generate / compile Mod** and Problems. Settings and the professional-mode switch are at the lower left.

- **Search:** Start with a display name; part of an internal identifier can also work. Candidates come from the current Mod.
- **Filters:** Narrow the list by faction, country, category, production tab, role or draft status where available. Unit filters can match all or any conditions.
- **Browsing versus checking:** Clicking a row browses the object. A checkbox adds it to a batch selection; these are separate actions.
- **Select all filtered:** Includes the entire filtered result, not just the visible rows. Changing filters does not clear previous checkboxes. Check the selected count and hidden selections before batching.
- **Layout:** Drag dividers to resize panels; lists and the module sidebar can scroll. Detachable panels are covered under [Settings](#help).

This guide calls the everyday editing view **basic mode**. The current Settings option may read **Standard mode** (`普通模式` in Chinese); these refer to the same mode. **Professional mode** adds complex formulas, indices, source details and some specialist fields. Switching modes does not discard saved drafts.

Original parameter names beside fields help identify the underlying data. Read the reason for a disabled or read-only field; professional mode does not bypass missing data or structural conflicts.

<a id="first-edit"></a>

## 4. Your first edit: change a unit's price

This exercise changes one existing unit's deployment price. Use the value shown in your project; no particular country or unit model is required.

1. Open the target Mod and select **Units**. Use **Clear selection** to make sure you are not editing a checked batch.
2. Search for a unit you intend to test, click its name and verify the object in the inspector.
3. Expand the cost/deployment section and locate the command-points field, identified by `Resource_CommandPoints`. This is deployment price; the nearby Army General price is a different field.
4. Note the original value, then enter a different valid integer. For example, if the original value is `100`, try `90`. These are example values, not a claim about any vanilla unit.
5. Wait for the field's draft to save and check its status. Resolve input errors or save failures first; seeing a new number in the input alone does not establish a successful save.
6. Open **Draft overview**, find the price change and verify its object and before/after values. If other drafts exist, **Apply Selected** can limit this application. **Preview and apply all** includes all project drafts.
7. Wait for the preview, inspect the changes and related effects, then confirm. Check the completion result and backup information.
8. Use **Generate / compile Mod**, read the confirmation and run it. Wait for completion and check the output for success. For failures, see [troubleshooting](#help).
9. Enable the corresponding Mod in the game, select a division or deck that actually contains this unit, and check the displayed price. If the unit is missing, first verify the Mod and division/deck being used.

Before application, use the field's undo action or delete the draft. After application, either edit the price back and apply again, or use [backup restoration](#drafts). Regenerate after changing formal files to check the result in the game.

<a id="drafts"></a>

## 5. Drafts, applying changes and restoring backups

### 5.1 Which edits need a save button?

Ordinary single-field edits generally save drafts automatically. Unit/ammunition batches, creation wizards, division names and emblems, division text and Strategic Packs have an explicit **Add to drafts** action. The unit picture and Traits and abilities windows use **Save draft**. Complete the action in its window, then confirm the result in Draft overview.

Drafts are stored in `<Mod>/.warno-editor/draft-v1.json`. Before switching projects or closing normally, the editor waits for edits participating in its automatic-save workflow. Save failures retain the project and input. For pages with manual save buttons, save explicitly; closing the window is not equivalent to adding a draft.

### 5.2 Inspect and apply

1. Open **Draft overview** and find changes by summary, module, status or source file.
2. Select an entry to inspect its original/target values, object and scope. Expand batch groups to inspect their children.
3. Choose **Apply Selected** or **Preview and apply all**. Partial application still has to satisfy dependencies; object creation and required references cannot be separated arbitrarily.
4. Wait for candidate construction and validation, then read the final preview. Professional mode also offers before/after source text organized by file.
5. Confirm to write formal files. External file changes, changed references or failed candidate checks block the affected submission. Follow the diagnostic and preview again after resolving it.

**Delete Selected** and clearing all drafts cancel unapplied changes; they do not undo already written files. If submission succeeds but the subsequent refresh fails, reopen the same Mod and inspect the result rather than applying the change again immediately.

### 5.3 Restore applied changes

Version 2.13.0 checks file digests before restoring new editor and source backups. Older backups remain readable. A warning appears if integrity cannot be verified. Keep your original backups and check an independent copy if a digest fails. The source editor excludes files under `.warno-editor`.

Undoing the first override of a file inherited from `base.zip` removes the new physical file and restores inheritance. Check the template version if it has changed. New editor and source backups use version 2 manifests. Restoring change records on projects with a template creates version 5 receipts. Use this build or a compatible newer build to work with these records.

Each application saves relevant originals and a transaction manifest under `<Mod>/.warno-editor/backups/<backup-id>/`, and writes a record under that Mod's `logs/` folder.

1. In **Draft overview**, expand **Transaction backups and restore** and locate the relevant application.
2. Choose **Restore** and read the list of affected files.
3. **Restoration works at file level**, returning files to their state before that application. Later changes in the same files may also be overwritten. It is not a one-field undo action.
4. After confirmation, the editor first backs up the current state, then restores. Check the completion or failure message.
5. Inspect the reloaded data and remaining drafts. Regenerate if the restored data should take effect in the game.

Creation backups are also used to verify the origin of newly created units. Retain them for provenance checks and exclusive new name cleanup; deletion no longer requires them as eligibility evidence. These backups restore relevant files; they do not promise recovery of the whole game installation or every external manual edit.

<a id="units"></a>

## 6. Units, batch editing and creation

### 6.1 Stats, names and experience types

Select a unit and edit supported fields in the relevant groups: costs, deployment, survivability, vision, movement and other recognized parameters. Text inputs, dropdowns and tag selectors have different purposes. Unknown existing values are preserved.

- A display name is different from an internal variable name. Units sharing a name token can be renamed independently. Creating or renaming requires the local name dictionaries to be loaded for collision checks.
- **Aircraft movement (2.11.1)**: use **Mobility and endurance → Fixed-wing flight / Helicopter flight**. Basic mode includes aircraft flight altitude and turn radius, plus helicopter normal altitude, near-ground altitude and climb speed. Professional mode adds aircraft minimum altitude, pitch, roll, roll rate and evacuation angle. Only unique numeric literals in matching modules are editable. Altitudes remain in GRU, not real-world meters or a separate entry-altitude setting.
- **Aircraft maximum speed**: the existing maximum-speed control saves both generic and aircraft/helicopter movement speeds. Preview lists both changes. Opening a Mod preserves any original difference; resetting restores each original value. Batch formulas are supported, and linked speed drafts are applied or removed together.
- **Validation and drafts**: minimum / near-ground altitude must not exceed normal altitude; fixed-wing normal altitude is checked against the selected Mod's maximum. Standard aircraft templates and direct movement modules are supported; unverified template mappings or ceilings prevent altitude application. Combined drafts can be saved before preview. Aviation drafts use schema 5 and require 2.11.1 or a later compatible reader; old drafts remain readable. Attack-strategy editing, global ceiling editing and a separate entry altitude are not included.
- **Road speed multiplier**: under **Mobility and endurance → Speed and handling**, edit `TLandMovementModuleDescriptor.SpeedBonusFactorOnRoad` individually or in batches in either mode. Enter the raw multiplier (for example, `1.5`); finite nonnegative decimals are accepted. Missing, referenced, expression-based or ambiguous fields are not created or guessed. The former **Maximum road speed** is now **Displayed road speed**, which only edits `DisplayRoadSpeedInKmph`. These fields are saved independently, without automatic synchronization or conversion.
- **Supply capacity**: under **Mobility and endurance → Supply**, edit the supply points carried by a unit in either mode, including unit batch editing. Nonnegative values, including decimals, are accepted. Only a unique direct numeric `TSupplyModuleDescriptor.SupplyCapacity` is editable; missing or ambiguous structures are not created. This does not change supply rates or ammunition supply costs.
- ECM is displayed as a positive percentage; do not copy the sign from raw NDF values. Basic vision inputs scale related vision values using their original ratios. Check the combined preview.
- Forward deployment accepts a nonnegative distance or an existing preset from the current Mod. A reference preset does not automatically add every related ability to a unit.
- The experience-type selector chooses an available route from this Mod. Expand the level-effect details to inspect it. Changing a unit's route is different from editing a shared route's numbers; the latter is under [Game rules](#rules).

### 6.2 Traits and abilities

1. Open **Traits and abilities** in the unit's basic information. Search by Chinese or English name, abbreviation, display key or full reference. Choose **On this unit** to review existing settings. Expand a row for sources and conditions.
2. Basic mode keeps the 15 existing trait sets. Under **Armor & movement**, enable explosive reactive armor (ERA) or switch eligible infantry to the mountain terrain table. You can complete a missing setting or add a missing display label.
3. Professional mode also lets you change the ERA flag or terrain reference independently. Use **Labels & references** to add, replace, remove or clear abilities and edit display labels. If a unit already used the mountain table, select a replacement before disabling it.
4. Review the changes at the bottom. Use **Undo** for one of the new settings or **Reset all** for all trait changes in this window. Choose **Save draft**, then preview and apply from the draft overview. Cancel keeps the previous draft.

Adding a label alone grants no ability. Entries marked **Display edit only** require separate checks in the indicated modules. ERA leaves health and directional armor unchanged. Changing the terrain reference preserves base speed, pathfinding and shared table definitions. ERA and terrain drafts use schema 12. Saving amphibious movement, deployment or experience settings requires schema 13. Older builds cannot read an upgraded draft. Viewing settings alone does not upgrade it.

**Additional unit settings**

- Under **Armor & movement**, expand **Amphibious**. Pathfinding and movement switch together, keeping tracks or wheels and the existing terrain table. Ambiguous path types and mismatched pairs block conversion.
- Under **Deployment, XP & special abilities**, choose a distance used in this mod or enter a non-negative GRU value and click **Set distance**. LBU estimates use the mod’s scale when available. Removing the airborne label keeps the distance. Forward deployment does not enable airdrops. Choose the special forces label and XP route separately. Starting veterancy, role and noSIGINT stay unchanged. Edit a pending standalone parameter in its original editor.
- The gunship set requires recognized fixed-wing modules. Gunship affects target filters and leaves attack strategies unchanged. UAV only adds its modifiers. The artillery firing signature can expose a unit to detection. Neither adds a label.
- Expand **Trait sets** to review branches, conditions and filters. Instructor and IFV branches retain shared labels. GSR adds the isGSR jamming target tag and leaves reco_radar unchanged. SIGINT combines close and far detection with optional feedback. Adding the first or removing the last ability shows a UseCapacite notice. Orders remain unchanged. The dependency on this order has not been verified in game.

**Transport, command, bombing and smoke**

- Under **Transport & command**, edit carrier tags and passenger airlift eligibility separately. Expand the list of candidates to review seat counts, tag changes and transport assignments. Matching is provisional. Divisions, decks and strategic packs stay unchanged. Select labels independently. Transport 1 and 2 do not denote seats.
- To add a carrier module, choose a reference unit on the same platform. **Add carrier and copy orders** creates a private copy of the order table with the listed loading and unloading commands. It preserves the original table. Conflicting or unresolved orders and helicopters without Land block copying.
- Compare command modules, influence values and tags by platform. Only missing parts are added. Cost, role and model stay intact. Undo the current addition without stripping existing command settings.
- Under **Bombing & smoke**, inspect strategy order, definitions and bomb mounts. Switch one known bombing entry in place. Missing bombs, orders, labels or ambiguous priorities block conversion. Labels remain separate.
- For vehicle smoke, select a source in this mod and an existing target mount. The editor checks ammo, smoke entity, orders and presentation. Removing a confirmed launcher preserves other smoke weapons. The launcher and label share a draft. Applying isolates shared weapons. The standalone weapon slot editor saves separately.
- The new settings require draft schema 14, including changes saved in the creation wizard. Use this build or a compatible version to continue editing upgraded drafts.

**Fourth batch · False flag & recon**

- In **Units → Traits and abilities → False flag & recon**, expand either row. The button at the right changes only the label. You can add a label declared or used in the current mod.
- Compare units carrying the false flag label, their noSIGINT tags, appearance references and identification settings. Use + or − to change noSIGINT separately. Check which abilities allow or exclude the target. Neither the label nor the tag confirms how an enemy sees the unit.
- Review role, factory, deployment shift and three sets of detection values. Edit vision, optics and concealment on the unit page. Reco and platform tags are independent. Adding either requires an example on the same platform in this mod. Fixed-wing aircraft may have Avion_Reco alone.
- In **Reconnaissance**, enter a base probability from 0 to 1 and a positive roll interval, using a decimal point. Select **Set identification** to preview the changes or save the draft directly. **Reset identification** restores just these two settings. Missing, ambiguous and shared fields are read-only, as are appearance and visibility rule references.
- The new tag and identification operations require draft schema 15, including newly created units. Use this build or a compatible version for upgraded drafts. In-game disguise and identification effects still need testing.

**Threat diagnostics and reconnaissance**

- Expand **False flag** to check the original threat score and compare units on the same platform. Negative values are preserved. Missing, shared, unresolved and ambiguous modules are flagged. Stock false flag infantry and some ordinary vehicles lack the module. This check leaves it intact.
- **Reconnaissance** shows the battlefield marker and armory band separately. Ground units and helicopters use Reco and standard optics for the marker. Aircraft use Avion_Reco and high-altitude optics. Expand the rating criteria to see the mod’s thresholds and source files. The two tables can differ at a boundary. These are static ratings, not spotting distances.
- **Forward deployment** offers distances from recon and airborne recon units on this platform. Selecting one fills the pending value. Alternatively, enter a custom distance in GRU. Recon and airborne deployment share one setting. The latest value replaces the previous one. Aircraft and unknown platforms keep their existing setup.
- Under **Use a recon profile from this platform**, choose a reference, review the differences, check any of the three optics axes, probability and interval, then select **Use checked values**. The reference stays unchanged. Edit pending unit-page optics drafts on the unit page. Use **Save draft and go to unit fields** to return to the corresponding setting.
- A supported AntiRadar entry has its own input and reset. Resetting the other three axes leaves it intact. Use the set buttons to preview values or save directly to validate input. The editor does not add a missing AntiRadar entry.
- Changing optics through this window requires schema 16. Version 2.12.0 and earlier releases cannot open upgraded drafts. Version 2.13.0 continues to read previous supported schemas. Try it on a project copy first.

### 6.3 Batch-edit units

1. Check the target units. At least two checked units switch the existing right inspector to batch editing; you can also open the batch-edit controls manually.
2. Select the checked-unit or current-filtered-results scope and verify the count.
3. Set common fields together. Different original values appear as mixed, with an empty input awaiting a target. Empty does not mean zero.
4. For formulas, select a field and operation. Basic mode offers fixed values and percentage changes. Professional mode adds multiplication, fixed addition/subtraction, rounding and limits.
5. Preview targets, results and related effects, then choose **Add to drafts**. A 10% increase multiplies the original value by `1.1`; it does not add `10` to every object. Integer results also follow the selected rounding rule.
6. Write the result through the [common application workflow](#drafts). Clear checkboxes and close manual batch editing to return to the single-object inspector.

### 6.4 Create a unit from a template

Choose **New Unit** and follow the five pages:

1. **Template:** Select an existing unit from the current Mod as the source of fields, model, animations and slots.
2. **Basic settings:** Enter a display name and adjust the offered fields and abilities. The suggested variable name increments from the template; professional mode allows editing it.
3. **Weapon configuration:** Select Ammo for existing slots or add/remove compatible mounts in the weapon slot editor. Structural plans are saved and applied with the new unit.
4. **Available divisions:** Check the required divisions and configure the offered card and transport settings. Verify the selected row before adjusting transport.
5. **Creation draft:** Read the summary and choose **Add to drafts**. Formal data has not been written yet.

Use **Edit Creation Settings** to revise a pending unit. Applying writes the identity, name, registrations and selected division rules together. The new unit retains the template's appearance; replacing Ammo does not automatically adapt models or firing animations.

In 2.11.10, unchanged unverified module references inherited from the template remain visible as notices instead of blocking creation solely because the unit has a new name. Unverified does not mean game-validated. New or changed unresolved references and invalid dependency changes still prevent application.

### 6.5 Variable names, registration and deletion

- **Rename unit variable** in professional mode changes the internal identifier and updates verifiable references. It does not mean changing the display name; GUIDs, name tokens and registration numbers have separate roles.
- **Check unit registration** can generate a targeted repair draft when the issue is identifiable. Read the diagnostic and proposed changes; there is no need to run it repeatedly on every unit without a reason.
- **Delete unit / Undo deletion** is at the top of the unit inspector. It can cancel unapplied creation or delete existing units, units made by other tools, and units without creation backups.
- Normal deletion lists references, removes verifiable registrations/division rules/transport candidates, and requires valid replacements for remaining supported uses. Unresolved references or unverified files prevent normal deletion. Scanning includes NDF files in custom folders.
- In Professional mode, enable **Force delete (allow unresolved references)**. Review the residuals and unverified scope, then save the force deletion draft. Shared Weapon/Ammo, models and images are retained; name rows without verified creation provenance remain. Dangling references may cause generation or game loading to fail.
- **Locate in workspace** closes the deletion dialog and opens the reference location. Reopen deletion after resolving references. Saving a draft does not change formal data; use the common apply preview to commit. Undo before applying, or restore through file-level backups afterward.
- New deletion drafts use schema7 and deletion/reserved-number history uses v2. Older versions reject these formats; continue with 2.11.1 or a compatible newer build. Deleted registration numbers remain reserved against automatic reuse. External deck codes and saved games are not repaired automatically.

### 6.6 Unit portraits

1. Select a unit and open **Change unit picture**. Choose an existing picture in the Mod or import a custom image.
2. In the separate image editor, crop, zoom for inspection or adjust circular-region transparency. Check the result against light and dark preview backgrounds.
3. Confirm the image edit, then choose **Save draft** in the unit picture window. Reopening it shows the pending result.
4. Preview and apply, then generate the Mod. Custom pictures use independent PNG files and texture keys, redirecting only the selected unit and keeping the original image.

PNG/JPEG inputs must not exceed 8 MB or 4096 pixels on either edge. The encoded output PNG in a draft also has a size limit; reduce the image if validation rejects it. This changes the card portrait, not the 3D model, camouflage or animations.

<a id="weapons-ammo"></a>

## 7. Weapons and ammunition

### 7.1 Choose the right entry point

| Goal | Entry point and scope |
| --- | --- |
| Improve one unit's weapon only | Use Weapons with current-Unit scope; necessary references are isolated |
| Change weapon parameters for several units | Use Weapons with selected-Unit scope and check every target |
| Change an ammunition type for all its users | Edit shared Ammo in Ammunition and inspect its users |
| Adjust several ammunition types at once | Check them in Ammunition and batch edit; all users of each Ammo are affected |

Country, type or other filters on the ammunition list select Ammo objects. **They do not restrict shared ammunition effects to a filtered set of units.**

### 7.2 Weapons: mounts and local changes

1. Search for and select a Unit, then select the Weapon/mount to edit.
2. Confirm the scope first: current Unit by default, or selected Units. Professional mode also offers all references.
3. Edit recognized stock/salvo values, `NbWeapons`, hiding, turret angles, or select an existing Ammo replacement.
4. Adjust supported parameters of the mounted Ammo. Local changes clone the minimum necessary `Ammo → Weapon → Unit` reference chain.
5. Inspect shared effects, common ammo-box or turret relationships in the draft preview before applying.

The interface shows ammo-box indices, salvos, projectiles per salvo and calculated total ammunition where possible; these are different quantities. EffectTag, animation keys and other presentation references are for inspection. Use the dedicated editor below for slot changes; there is no whole-Weapon replacement picker.

The **Weapon slot editor** can add, duplicate and remove supported mounts. It affects the current unit by default; Professional mode can target every unit using the configuration. Explicitly choose the source unit/mount, target turret and existing firing attachment, then an Ammo from the current Mod and an independent or shared ammo box. New draft slots remain editable for Ammo, count, hiding, stock and supported ammunition performance. **Undo slot parameters** resets local parameters; **Undo removal** restores an original slot pending deletion.

Cross-unit transfer supports uniquely identified anchored instant-fire/continuous-fire operators. It can copy compatible turret parameters while reusing a target attachment. Unknown turrets, weapon-index consumers, missile carriages and infantry handheld alternatives block structural writes. Models, bones and animations are not created. Empty turret groups are removed; removing the last slot removes the unit's weapon-module reference while preserving original definitions and visuals. Unarmed units can use a reference configuration subject to target visual compatibility.

Batch operations require explicit per-unit Weapon and mount choices, followed by a complete review before one draft save. The unit-creation wizard opens the same editor and saves structural changes with the pending unit. Continue parameter editing in the slot editor while a structure draft exists. Existing parameter drafts are composed and checked in the final apply preview; conflicting edits must be applied or removed first.

The first structure save uses outer draft schema 2 and backs up any schema-1 draft unchanged to `.warno-editor/draft-before-structure-*.json`. Version 1.9.16 refuses these new drafts. Use this version to handle them; do not edit the schema number manually. Formal writes use the common preview, backup and recoverable transaction workflow.

**Preview limits:** Synthetic transaction tests and WPF construction/binding checks passed. Visual inspection of the weapon slot windows remains incomplete. Official generation and in-game display, firing, ammunition consumption and resupply have not been verified.

### 7.3 Ammunition: shared objects and batches

For a single record, search and select Ammo, then edit supported names, ranges, damage, suppression, splash, accuracy, dispersion, firing, ballistics, supply and behavior fields. Expand the references view to inspect the Ammo → Weapon → Unit chain. Both parameter changes and renaming affect every user.

For batch editing:

1. Check several Ammo records or open batch editing, then select checked ammunition or current filtered results. Browsing another row does not change the checkboxes.
2. Check the hidden-selection count. Common fields can be set together; mixed-value inputs remain empty until you enter a target.
3. Use fixed values, percentages or professional formulas. Formulas operate on each record's effective current value. Specify integer rounding; decimals retain fractions by default.
4. Preview every result and the searchable user list, then choose **Add to drafts**.
5. Preview and apply in Draft overview. Resolve any conflict with local edits to the same field or related Ammo replacement drafts.

Unused Ammo and projects containing only ammunition files are supported. The old standalone weapon-batch window has been removed. Existing historical batches can still be applied or removed in the draft center; do not follow old instructions that ask you to open that window.

**Legacy dual-layer missile movement (2.11.6):** projectile speed and maximum acceleration drafts include the Ammo field and the linked entity's DefaultConfig and UncontrollableConfig. Fixed values set all three; arithmetic and percentages use each field's own effective current value, with existing professional rounding and limits. Speed and acceleration remain independent. Opening a project preserves differences; undo restores each original value.

Weapon edits retain the selected Unit scope; ammunition edits affect all users of the selected Ammo. Entities shared with other Ammo are isolated when needed, preserving those other users. Review entity and config values in the preview. If a related missile-reference draft changes, re-edit movement before applying. The professional source link offers both the Ammo and its entity.

Unresolved entities, ambiguous/non-inline configs or unsupported numeric expressions prevent the new linked edit; other fields and ordinary ammunition retain their existing capabilities. Legacy drafts keep their Ammo-only meaning and display a notice. New movement drafts use schema9, preserve a pre-upgrade copy and are rejected by 2.11.5 and earlier. Values remain raw GRU; engine precedence and in-game flight effects have not been tested.

#### Repair existing missile clones

From 2.11.7, new missile clones receive separate NDF names, GUIDs and `ClassNameForDebug` values, fixing the 2.11.6 duplicate-debug-name defect. Updating the tool does not automatically change existing clones. Open the affected Mod, then:

1. Choose **Mod tools → Repair missile clones → Scan**. Both modes support this action; Unit and Weapon files are not required.
2. Review the original/repaired debug names and status. Technical details show origin and reference locations. Only confirmed duplicate tool clones with a matching retained origin are selectable; original entities, authored objects and ambiguous structures remain untouched.
3. Select clones, **Preview repairs**, then **Add to drafts**. Scanning and draft saving do not write Mod files.
4. Preview and apply the complete group in Draft overview. The normal backup/restore flow applies. Only the clone's debug string changes; NDF name, GUID, Ammo references, models and movement values are preserved.

**2.11.8 workflow:** scanning and preview show their current stage and support cancellation or closing the window. Cancelling computation does not write Mod files. Unreferenced old clones can still have duplicate debug identities; editing speed again does not remove those declarations. Preview separates repairs from required related drafts. Details retain origins, references, related before/after values and final affected files; unrelated drafts remain saved. Only a repair-only group changes debug strings alone; a mixed group also applies the movement targets explicitly shown in the preview.

Adding drafts rechecks complete input contents, the file set and draft revision; changes require another preview. Apply from Draft overview afterwards: finding repairable rows or saving drafts does not mean that repair has been applied. Schema10 repairs/schema9 motion and existing runtime dependencies are unchanged. Full-size verification used temporary copies and preserved the supplied Mod and official generated output.

Rescanning skips already-unique names. External changes, collisions or unclear origins require review. Repair drafts use schema10 with a preserved pre-upgrade copy; 2.11.6 and earlier reject them. Older drafts retain their meaning. This repair addresses the debug-identity error, not every possible Mod error. Official generation and in-game behavior have not been tested.

### 7.4 Professional mode: omitted and advanced ammunition fields

Professional mode adds 30 Ammo parameters and controlled insertion for fire and forget, maximum acceleration, aiming time and near/far dispersion: 35 audited parameters in total. Existing basic fields remain available. Search by label or source parameter name.

- **Not declared** is different from No or zero. Choosing a valid value creates an insertion draft. Untouched fields stay omitted; undoing an unapplied draft restores that state.
- **Explicit False** appears as No and can be changed to Yes. Unsupported, ambiguous, duplicate or inapplicable fields show a reason.
- Adding fire and forget requires an existing GuidedMissile structure; applying checks its missile entity and guided/movement modules. Review description tags explicitly: use the suggested changes or keep the current tags. Disabling does not infer manual/semiAuto, and other tags keep their order.
- Advanced damage/hits, firing/trajectory and presentation/reference groups provide typed controls. Guidance, range category, impact effects, missile entities, weapon images and description tokens use current-Mod choices. Expand image preview when needed. Description choices do not rewrite CSV text; load stock names or check the Mod's UNITS dictionary if a token cannot be resolved.
- Distance modifiers need a unique existing hit rule; fire parameters need a fire descriptor. Submunition edits change a flag without constructing a cluster system. Positive position-fire salvo counts require the final Allow fire at position value to be Yes; both can be drafted together.
- Batches can combine existing and addable fields. Initialize omitted numbers with a fixed value before applying formulas. Any invalid target prevents the whole batch from being saved. Description tags use the single-record linked editor.

Ammunition still edits every reference; Weapons and the slot editor retain their selected-unit/shared scopes. New professional drafts use outer schema 3. Older drafts remain readable, and the prior draft is backed up as `.warno-editor/draft-before-structure-*.json` on upgrade. Older releases reject the new format; use 1.9.19 or a compatible later version. Transaction restore can return newly added fields to their original omitted state; there is no arbitrary delete-existing-field action.

Availability follows the selected Mod's structures and resources. Unknown projectile shapes, ambiguous references and missing assets are not guessed. Successful editing and synthetic transaction tests do not establish in-game effects.

### 7.5 Distance rules and damage coefficients

1. On Weapons, select a mount and the current/selected-unit scope. On Ammunition, check the targets; if none are checked, the current ammunition is used. Open **Distance rules and damage lookup**.
2. Basic mode edits the interval for **DamageFamily_ap ammunition with PiercingWeapon=True and a valid step**, including pending linked AP drafts. For example, change 175 to 500 while retaining each target's AP. Professional mode also edits AP or selects a compatible existing rule in this Mod.
3. **Calculate preview**, inspect targets, GRU/AP and all affected units, then **Add to drafts**. Unsupported targets block the entire batch; revise the selection. In Professional batches, blank AP retains each target's current value; the interval must be explicit.
4. Preview and apply in Draft overview. Local weapon edits isolate the necessary Weapon/Ammo objects; numeric changes create independent steps. Ammunition edits still affect every user of the selected Ammo, while other Ammo retains its original step.

Distances are **raw GRU**. Arme.Index is retained; penetration at maximum range is not automatically preserved. Increasing the interval may change long-range results. Selecting an existing rule uses its current parameters; edit the shared definition on Game rules. Conflicting local/shared targets for the same field must be resolved first.

**Damage coefficient lookup** selects a Mod unit and its front, sides, rear or top. It displays both Family/Index coordinates and a static matrix coefficient from formal files, **excluding unapplied drafts**. It is not final damage or shots to kill, and excludes distance, hit rolls, suppression mappings and cover resistance changes. Apply drafts and reopen the lookup to query the resulting files.

**2.11.5 linked AP setup:** setting the damage family to `DamageFamily_ap` also prepares `PiercingWeapon=True` and a valid range-rule reference within the selected scope. Valid existing rules are retained. Nil or omitted fields are completed using 175 GRU/1 AP by default; if no clear compatible default exists, a dedicated step is created inside the current Mod. Single edits, batches and both modes share this behavior. For existing AP without a range rule, choose **Complete AP setup** in the range window. Opening a project does not rewrite older configurations.

Automatic values belong to the initiating family draft and are removed when it is undone; separately authored range drafts remain. Switching to another family does not clear existing range rules. Broken references, duplicate fields and conflicting explicit drafts need resolution first. The raw Index is unchanged; conversion does not preserve the original long-range armory value. Linked AP and new insertion drafts use schema8, preserve the pre-upgrade draft, and are rejected by 2.11.4 and earlier. Manage them with 2.11.5 or a compatible later release.

<a id="divisions"></a>

## 8. Divisions, emblems and descriptive text

### 8.1 Unit pools and costs

1. Open **Divisions**, search and select a division. Filters include country, faction, type and draft status where available.
2. In **Unit pool**, use **Add Unit** to select a unit. Search by display name or internal identifier, then filter by country, faction, production tab or role.
3. Select its rule row and adjust maximum cards, units per card, deployment-veterancy settings and transport candidates. Transport supports multiple selections; finish with the action that applies the selection. This confirms the picker, not a formal file write.
4. In division settings/costs, adjust type, tags, featured units and cost curves. Basic mode provides ten separate values per category; extra trailing entries are handled in professional mode.
5. Check the division's combined changes in Draft overview and apply.

New transport candidates must have a uniquely recognized transport module. Existing compatibility values whose transport capability cannot be confirmed are preserved and marked. Removing a unit-pool rule is blocked if a read-only default deck still references the unit.

### 8.2 Create or rename a division

Choose **Create tactical division**, select a template, name and emblem, then add the draft. Reopen the same entry point to continue a pending division. After applying creation, edit its unit pool and costs through the regular division page.

Creation automatically produces independent rule, cost and default-deck data. **This does not provide a default-deck editor.** Existing default decks remain read-only. Use **Name and emblem** for an existing division's identity.

### 8.3 Emblem images and fixed templates

1. In the creation or **Name and emblem** window, use **Choose existing emblem** to search the thumbnail gallery, or **Import or edit image** to import PNG/JPEG.
2. The image editor supports zooming for inspection, rectangular cropping, transparency inside/outside a circle, undo and reset. Confirm the image and return to division settings.
3. For a numbered emblem, use **Generate from template**. Ten fixed templates cover Guards, East German, airborne, black shield, four Polish geometric designs and two Czech central symbols. Numbers use 0–3 digits; Czech designs offer four colors. The Polish parachute-and-anchor design is not included.
4. Choose **Add to drafts** in division settings, then preview, apply and generate.

Templates include reconstructed artwork and are not guaranteed pixel-identical to vanilla assets. Custom PNGs, texture declarations, texture bank registrations and target division references are committed together, preserving originals and other users. Unit portraits use their own entry point and do not use emblem templates.

**Repair older custom emblems (1.9.18 onward):** For `Texture_Division_Emblem_mod_… not found in TBUCKTool texture bank`, open **Name and emblem** for the affected division, keep its current emblem and click **Add to drafts**, then preview and apply. The tool checks the existing PNG and declaration and adds only the missing bank registration; reimporting the image is unnecessary. You can add several affected divisions to drafts together. Run the complete **Generate / compile Mod** workflow afterward and check in game. Missing PNGs, conflicting registrations or ambiguous banks block the operation; inspect the Mod files rather than expecting images to be borrowed from another Mod.

### 8.4 Gameplay descriptions and history

1. Select an existing division and open **Division text**. For a new division, apply creation before editing its text.
2. If originals are unavailable, choose the game directory and extract/refresh original division text. Wait for completion; extraction can be cancelled.
3. Switch the Chinese/English original-reference language and expand **Original reference and token**. Switching reference language does not overwrite your input. Use the action to adopt the current reference text if you want to copy it into the editor.
4. Edit gameplay and history paragraphs, then choose **Add to drafts**. The page's revert-input action discards input not yet saved on that page.
5. Preview, apply and generate. Custom text receives an independent reference, preserving other divisions' original text.

Custom text is the default across languages. It is not translated automatically and does not inherit the old token's other-language translations. Featured units are edited in division settings/costs, separately from descriptive text.

<a id="strategic"></a>

## 9. Army General and Strategic Packs

### 9.1 Army General: existing formations

1. Open **Army General**, search for and select an existing strategic battalion.
2. Expand the battalion/regiment → company → platoon/group → unit tree and select the level you intend to change.
3. Use the level's available add, delete, move, reorder, rename or HQ actions. For unit entries, change unit, quantity, veterancy and transport.
4. Under pawn properties, edit recognized action points, recovery, movement, roles, zones of control, support ranges, strategic influence, names or existing icon references.
5. Review the concrete formation differences in the draft, then apply. The editor recalculates required PackIndex values and isolates shared definitions for the selected target.

This edits the contents of existing battalions. It does not create a whole strategic battalion or edit campaign maps, events or stories. Unrecognized fields are not written by guesswork.

### 9.2 Strategic Packs (SP): shared combinations

A Pack represents a combination of unit, transport, veterancy and related data referenced by strategic formations. The standalone SP page edits the shared Pack itself, affecting every formation that references it. This differs from Army General changes isolated to the current formation.

1. Open **Strategic Packs (SP)**, search by name, unit or transport, and select an entry. In narrow windows, use the detail/list actions to switch views.
2. Set unit, transport or no transport, veterancy and Pack name. Generating a readable name only proposes a name; it still needs saving.
3. Check usage locations and the impact summary. Select a usage to jump to Army General, or double-click the reference row.
4. Choose **Add to drafts**, inspect shared effects and apply through the common workflow. Pack renaming updates verifiable references and checks collisions.
5. When switching away from unsaved Pack edits, choose to save the draft and switch, discard and switch, or cancel.

Formation quantities and indices remain in Army General. If formation data is incomplete, usage counts cover recognized files only and do not establish that every reference has been found.

<a id="rules"></a>

## 10. Game rules, experience and terrain

Open **Game Rules** and use search and expandable categories to find settings. Descriptions, original parameters and editability depend on the current Mod. Shared rule changes may affect eligible units on both sides.

### 10.1 General rules and air layouts

General rules are organized into match, economy, AI, combat behavior, logistics, Army General and air categories. Read a field's explanation, change its value, confirm the draft and inspect related changes in preview. Settings such as player slots may resize associated tables; check more than the single number.

Air layouts provide grid presets and card scaling:

1. Choose the desired row/column arrangement; capacity is rows × columns.
2. Set the card multiplier, wait for the automatic draft save, then inspect the related layout preview and apply.
3. Scaling uses the card dimensions in the current formal files. Repeated previews do not compound. After application and reload, the new dimensions become the `1×` baseline, so another multiplier acts on those new dimensions.
4. Takeoff interval, firing during evacuation and evacuation altitude are professional-mode settings. Check the actual layout and behavior in the game after generation.

**Distance scale (professional mode)**: open **Game rules → Distance and scale → 55. Distance scale**. Edit `LBUToGRUConversionFactor` in the selected Mod's `CommonData/Gameplay/Constantes/InitialisationGameDistanceUnits.ndf`. Enter a positive raw LBU-to-GRU factor, not the denominator of an old 1:N scale. The original value comes from the current file. Unit speeds, weapon ranges and models are not rewritten automatically; generate and test the Mod to establish in-game effects.

Changes use drafts, preview, backup and apply, with draft undo and backup restoration. Missing files/fields, duplicate structures, references and expressions are not created or guessed. This rule works without the unit module.

### 10.2 Experience-route levels and effects

1. Expand experience/veterancy, then a route and level.
2. Inspect the route's users and confirm that you intend to change a shared route rather than merely select a different route for one unit.
3. Edit existing thresholds and supported effect values, then wait for the automatic draft save.
4. Preview all affected references and related files before applying.

Routes can have different level structures. Missing, unknown or multiply shared effects not supported for editing remain read-only. The tool does not automatically create missing levels, create unit-specific routes or update in-game tooltip text.

### 10.3 Terrain rules

Basic mode offers damage-reduction percentages for recognized existing infantry damage combinations. Professional mode also edits existing damage multipliers, concealment, visibility, movement blocking, aviation and flammability settings.

1. Find the terrain/combination and read its description and affected scope.
2. Change an editable field. Enter percentages and multipliers according to the field's meaning; they are not interchangeable.
3. Check before/after values in drafts, then apply and generate.

Changes affect eligible units on both sides in the current Mod. Terrain height is read-only. Terrain definitions and damage combinations cannot be added or removed, and missing combinations are not filled with zero. Projects containing only terrain-rule files can use the relevant functionality.

### 10.4 Professional mode: damage matrices and shared distance rules

Open **Game rules → Damage and resistance rules**:

- **Matrix:** select damage and resistance families and their index ranges (blank means the whole family). Each row represents one exact cell. Use Ctrl/Shift or **Select all cells shown**, choose Set, Multiply or Add, optional bounds and Preserve zeros. **Calculate preview**, inspect the changed count and zero transitions, then **Add to drafts**. Calculations start from current draft values. Changing a family or range clears selection and the previous preview.
- Coefficients may exceed 1. A zero entry is not immunity to every game mechanic. Negative values, expressions and values below supported precision remain read-only. Unknown rows/columns are not rebuilt. Physical and suppression families use the same editor; suppression coefficients are separate from ammunition SuppressDamages.
- **Shared distance rules:** select a step, inspect the full reference chain, edit DistanceGRU and AP, then add to drafts. This directly changes the shared definition for all references, potentially on both sides. Use Weapons/Ammunition for scoped changes.
- Family IDs, name registrations, Counts and matrix dimensions must agree. An unsupported matrix does not disable independent steps. Rules-only projects do not require unit files.

Existing matrix/distance drafts retain **schema 4**; new AP linkage and omitted-reference drafts use **schema 8** as described in section 7.5. A copy is preserved before upgrade, and incompatible older releases reject the new format. Switching to Basic mode retains Professional drafts for inspection, undo and application. Applying rechecks the combined result and references; changes after preview require a new preview, and failed commits roll back while retaining drafts.

This release does not add/delete/reorder families or indices, edit suppression mappings, global penetration algorithms or complete fire chains, or automatically preserve long-range penetration. File operations and UI were verified; official generation and in-game verification were not run.

<a id="professional"></a>

## 11. Professional tools and reference inspection

### Locate source from business tables (2.11.3)

In Professional mode, select an object and click **Show in workspace**, or right-click a business-list row. The `</>` button locates a parameter assignment. **View mount source** opens the mount block; ammunition parameters open the shared ammunition object. Batch views target the current object; aggregate or ambiguous sources require a choice.

The workspace reuses an existing tab, unfolds and selects the code. **Return to source page** brings you back to the business page. Navigation uses current workspace text; it never merges or applies form drafts automatically. Shared source edits affect the shared object, unlike a weapon form scoped to the current unit.

Unapplied new objects may have no source yet. Deleted, renamed or changed structures show a reason when their location cannot be confirmed. If an inline strategic group has changed beyond recognition, use the owning object entry to inspect its source.

### Developer workspace (2.11.3)

Enable Professional mode and open **Developer workspace**. Select the Mod root; source editing also works without recognized unit or weapon modules. The tree recursively includes every `.ndf` (case-insensitive) and accompanying CSV in the root, hidden folders and arbitrary custom subfolders. There is no GameData or known-filename whitelist.

1. Double-click a file to open a tab. Edits automatically save as source drafts; Ctrl+S saves immediately, including incomplete syntax. ● means unsaved input; ◇ means a pending source draft. Closing a tab preserves its draft.
2. Ctrl+F searches the current editor; Ctrl+Shift+F / Ctrl+H focuses project search/replace. Search uses open buffers and saved drafts. Select matches before replacing; changed text invalidates stale search positions.
3. **New NDF** takes a project-relative path. Ctrl+G goes to a line, F12 looks for definitions, and Ctrl+Space offers words observed in this project. The outline and references are partial indexes. Navigation remains in **More actions** at narrow widths. Ctrl+mouse wheel adjusts code font size.
4. **Review and apply source** includes **all source drafts in this project**. Review each original/result and the unverified scope, then acknowledge before backing up and applying. NDF output is UTF-8 without BOM; conversion from other encodings requires confirmation.
5. For external edits, use **More actions → Three-way review** to compare the original, disk and editable merged result. **Source backups and recovery** restores source transactions and handles interrupted commits. Resolve existing drafts before restoring a completed transaction.

Search returns all matches in pages of up to 500; Ctrl+A selects the current page. Replacements show a before/after preview and save drafts only. **More actions → Undo last replacement** reverses the entire batch unless later edits require resolution first.

The diff supports change navigation and a single-column view. Reopening restores tab order, the active tab, positions, font sizes and panel dimensions, loading inactive tabs on demand. The status bar distinguishes unchanged, unsaved, saving, saved draft, disk conflict and applied-but-cleanup-pending states, with line-ending information.

**More actions → Backup overview** lists business backups, source transactions and cross-version restores, routing each to its recovery flow. Three-way review navigates disk/merged differences and can copy either the disk or local version into the editable result.

Source and form drafts cannot overlap a file or read dependency. Unrelated drafts may coexist; select business drafts alone in the draft overview to apply them separately. Mixed selections prompt for the review scope. Source drafts still commit as a full group. Basic mode retains the source-draft entry. Existing reference/field tools remain under **More actions**. Direct source edits change shared objects without automatic per-unit isolation.

Check and apply use the same pending source candidate. Validation covers limited lexical structure, some known fields/rules, dictionary tokens and recognized aviation height/linked-speed combinations. Existing errors do not exempt newly identifiable errors in other objects. Unmapped rules, unknown semantics, complete references, other cross-file constraints and game behavior remain unverified. Large files remain editable but use reduced highlighting/indexing and may consume substantial memory. Keep `.warno-editor/source-transactions` in the selected Mod for recovery. Generation is explicit and uses formal files only; double-click recognizable file/line entries in the output to navigate.

Source drafts use schema6, which older versions refuse to read. Finish or explicitly discard source drafts with this version before returning to an older release. Clean-Windows deployment, actual cross-monitor DPI, IME composition and in-game checks remain unverified in this preview.

Enable **Professional mode** for additional raw values, field paths, file locations and source information, and access to the reference workbench.

1. Search for objects and fields in the object index or workbench.
2. Follow references to see who uses an object. Default object order is source file, line number and then character position; click column headers to change sorting.
3. Edit supported controlled numerical fields and inspect drafts and paginated before/after source text.
4. Apply through the common workflow. Source previews, identities, reference indices and unsupported fields may be read-only; this is not an unrestricted text editor.

English mode translates the editor's interface. User-created names, internal identifiers, external tool output and unmapped diagnostics may remain in their original language.

<a id="mod-tools"></a>

## 12. Creation, generation, development launch and upload

| Action | Entry point | Purpose and prerequisites |
| --- | --- | --- |
| Create a Mod | Welcome page / Mod Tools | Runs official creation scripts; select the parent Mods directory, as in the [creation steps](#open-mod) |
| Generate / compile | Top bar | Processes the current Mod's formal source files; unapplied drafts are excluded |
| Launch development mode | Mod Tools | Runs the available official development workflow for the current project |
| Upload Mod | Mod Tools | Runs the project's official upload workflow; read the confirmation and full output |

The editor itself requires no external Python installation. Creation and generation check their own scripts and interpreters. New kits may require Python 3 on PATH. Older kits can use bundled tools. Standard modern generation requires matching project and ModData archives. Editing remains available when generation is unavailable.

Before generation, confirm the project path and apply the drafts you want included. Afterward, inspect the exit result and output. Upload may also invoke an official backup; a backup message alone is not proof that upload completed. Editor transaction backups and official workflow backups serve different purposes.

Game updates may change official scripts or file structures; follow the workflow provided by the installed game. This guide has not run creation, generation, the game or upload on your behalf, and successful file writing is not proof of correct in-game effects.

<a id="help"></a>

## 13. Settings, troubleshooting and feedback

### 13.1 Original names, images and division text

Open **Settings → General → Original game names**, choose the WARNO folder containing `Data/PC`, and refresh names if needed. Refresh runs after closing Settings and reloads the project; existing drafts are saved first.

The current Mod's CSV names take priority. Without dictionaries, internal identifiers and ordinary parameter editing remain available, but creating/renaming requires dictionary loading and collision checks. The name cache is `%LOCALAPPDATA%/WarnoLiteModdingTool/names/cache-v1.json`; official images are cached under `%LOCALAPPDATA%/WarnoLiteModdingTool/images/v1/`. These are separate from Mod drafts and are not substitutes for them.

Unit images prioritize custom PNGs in the current Mod; other official images come from the local game. Missing images generally do not prevent numerical editing. Extract/refresh division text separately on its own page.

### 13.2 Appearance, panels and loading cache

- Language choices are system default, Simplified Chinese and English. The default editing mode is under General.
- Appearance offers seven themes and a custom background. A fresh installation without a valid theme uses light blue. Background opacity and layout are adjustable.
- Detachable panels are disabled by default under General. Enable them and choose large panels or small expandable groups, then double-click a supported heading to detach it. Closing the floating window returns the panel. The emblem editor is already a separate window.
- Caching the last opened Mod is enabled by default. Disable or clear it under General; the setting affects the next open. Source changes, application updates or cache damage trigger reloading. The name cache is separate.
- Upgrading to 1.9.16 rebuilds the old cache once, so the first open can take longer than later opens. Caching speeds up browsing/loading; formal previews and commits still recheck files.
- New experience drafts created in 1.9.16 require this version or a later compatible version. Existing experience drafts can still be read and edited in their original format.

### 13.3 Troubleshooting

| Symptom | What to check |
| --- | --- |
| Mod not found | Manually select the root containing GameData; confirm it is not compiled output only |
| Module or action unavailable | Read its reason/tooltip and Problems; check the relevant source files or official scripts instead of borrowing unrelated files from another Mod |
| Internal names only, or renaming blocked | Select the WARNO folder and wait for names to load; the Mod's custom CSV names still take priority |
| Missing images or division text | Check the game folder, target reference and extraction status; refresh division text from its page |
| Entered value is absent from drafts | Check validation/save status; batches, SP, division text and dialog actions require Add to drafts or Save draft |
| Clicking one row still shows batch editing | Check for multiple checked objects; clear checkboxes and close manual batch editing |
| Other units changed too | Check for shared Ammo/SP/rule editing or all-reference scope; use previews and backups to resolve it |
| Preview reports a conflict | Inspect changed files, references or related drafts, resolve the issue and preview again |
| Commit succeeded but refresh failed | Reopen the same Mod and verify the result before applying again |
| Draft save failed | Keep the input, check folder permissions, disk space and error details, then retry |
| Generation failed | Read the specific error in the full official output and check paths/source data; this is a different stage from saving drafts |
| No change in the game | Confirm drafts were applied, generation succeeded, the correct Mod is enabled and the correct object/scenario is being checked |

### 13.4 Report a problem

Open Problems from the top bar. Mod Problems covers project data, parsing, drafts/transactions and official workflows. Tool Problems covers application exceptions. Copy the full diagnostic with its error ID or open the log directory. Ignoring a problem affects its display, not application validation.

For reports to **QQ group 285376840**, include the tool version, module, failing step, error ID/full diagnostic and reproduction steps. State the selected scope for shared edits, and include official output for generation issues. Screenshots help locate UI problems but do not replace diagnostic text.

<a id="limits"></a>

## 14. Current limits

- The editor targets structurally compatible Mods; it cannot safely write every unknown NDF structure. Missing, ambiguous or conflicting structures preserve original text and restrict the affected feature.
- Units and divisions can be created from templates. Deletion of units from any source and professional force deletion are supported. Blank unit creation, cross-Mod unit import and whole-division deletion are not supported.
- There is no separate default-deck editing page. Automatic registration during template creation does not mean unrestricted default-deck editing.
- Weapon slot changes require supported structures; in-game effects remain unverified. Model, animation and camouflage authoring are not provided. Image editing covers unit portraits and division-emblem PNGs.
- Army General edits existing battalion contents and pawn properties, not whole-battalion creation or campaign maps, events and stories.
- Unit-specific experience-route creation, higher level limits, automatic translation of custom text and automatic tooltip updates are not provided. Terrain height is read-only; terrain definitions and combinations cannot be added or removed.
- Cross-Mod batch presets are not saved. Drafts, backups and affected objects belong to their projects; another Mod is not a fallback source for missing data.
- Releases target self-contained Windows x64. Minimum Windows versions and real cross-monitor DPI behavior still need further validation. Generation/in-game checks remain incomplete for custom images, air layouts, weapon count and some newer rules; see the relevant [release notes](RELEASE_NOTES.md#english) for version-specific evidence.

[Back to contents](#contents) · [Home](README.md#english) · [中文教程](使用教程.md)

<a id="change-records"></a>

## 15. Change records and cross-version restore (2.10 preview)

Open Mod Tools → Change records and restore. A change file can be opened without an ordinary editing project. Capture reads formal files; unapplied drafts are excluded.

### Capture changes from an existing Mod

1. Under Capture existing files, select the old Mod root and a baseline Mod you confirm matches its original version. Its retained official base.zip is also supported, but only establishes the covered NDF baseline, not the prior absence of pictures or CSV files.
2. Select one policy for all eligible numeric values: Keep the ratio or Keep the difference. For 100→120 and a new base value of 150, the results are 180 and 170 respectively.
3. Analyze all changes. Inspect files, details, full text, and Coverage and issues. Filtering changes only the display. Unknown structures retain complete content; missing baseline evidence is explicitly shown as incomplete.
4. Export one `.wlmtchanges` file. It contains before/after bytes and resources and can be reopened without the original Mod directory. Existing exports are never overwritten.

Create a baseline Mod invokes the local official creator, filling the baseline on the capture tab or the target on the restore tab. It only creates the installed game version, not a lost historical version. A mismatched baseline mixes official updates with author changes; file timestamps alone cannot establish version compatibility.

### Open a record and restore

1. Open the change file. Its saved global numeric policy is selected. Changing it invalidates the preview and requires a clean target baseline.
2. Select a confirmed unmodified new-version Mod and preview. Review old baseline, old modification, new baseline and result. Recognized direct and indirect target references are listed under Coverage and issues.
3. The file table shows dependency groups. Select a file and use Defer selected group or Include selected group. Related files stay together. Groups can be separated only when every recorded change is a known quantity change; structural, identity, resource or unknown changes remain together.
4. With no unresolved issues in the selected groups, apply and review the target folder and selected/deferred counts. Deferred content stays in the complete original record; partial completion reports the remaining count.
5. Preview or reopen the same record to continue only the remaining groups. Applied groups are never recalculated. Another record or numeric policy requires recovering all previous batches or a clean baseline. External target changes block continuation against the previous baseline.
6. Recover batches from newest to oldest through Backups and recovery. Subsequent external changes block overwriting. Recover interrupted transactions before continuing.

### Objects renamed or moved in the new version

After previewing, select a recorded file and choose Map target objects. Candidates come from the current target Mod. Each changed object must map to a distinct object of the same type within one target file. Review all four values and shared effects in the new preview. Applied mappings are stored in receipts and loaded when reopening.

Mapping only supports files whose changes can be fully explained as known quantities on existing objects. New-version names, identities, references and unrelated fields stay intact. Selecting another name cannot resolve structural, reference, identity or additional text changes. Multiple recorded files cannot currently map to the same target file. Matching types alone do not establish equivalent meaning. Applied mappings require recovery before changing them; pending mappings can be saved as review progress.

### Adding and removing known quantity MAP entries

Supported vision, cost, ammunition accuracy and rule MAPs match entries by stable keys. Existing quantities follow the one global ratio/difference policy. New keys use their recorded value because no old quantity exists; a missing value is never treated as zero. Removed entries are deleted only if their target value and associated text remain unchanged. Matching existing additions or already absent removals are marked satisfied without duplication.

For example, a recorded standard-vision change of 100→120 with target 150 yields 180 under the ratio policy. A high-altitude entry added with value 300 remains 300. Other target keys, their order, unrelated fields and untouched text survive. Details show additions, removals and calculations; selecting a row shows its full field path and reason.

Added and removed entries must currently occupy standalone lines; the target closing bracket must also be on its own line for appending. Target line endings and indentation are retained, and trailing separators are handled. Unknown key semantics, expressions, duplicate keys, changed deletion targets, occupied keys and additional ordering/format changes remain conflicts. This does not adapt nested compound MAPs, ordinary lists or module additions/removals.

UnitIds and DivisionIds are registration identities. Cross-version changes remain review items, with no ratio/difference arithmetic or automatic reassignment. Records containing MAP additions/removals stay together for application; defer cannot split their dependencies. Object mapping remains limited to quantity-only changes.

### Adding and removing fields in existing objects

Existing named objects and their uniquely located constructors support standalone additions/removals of known numeric, Boolean and supported string/enum fields. For example, a recorded `IsFireAndForget = True` addition can be inserted into the same ammunition object in the new baseline. An added aiming time of 5 stays 5: a missing old value is neither zero nor a ratio baseline. Existing numeric edits still follow the global policy.

An added field already containing the same value is not inserted twice. A field is deleted only if its target line remains unchanged; an already absent field is satisfied. Unrelated target fields, comments and line endings survive. Insertions follow target indentation and comma style, with additions, removals and calculations listed separately.

Changed fields must occupy complete standalone lines, and insertion requires a standalone constructor closing bracket. Occupied fields, changed deletion lines, duplicates and unknown structures remain review items. Whole-module changes, references and registration identities are outside this addition. Original records remain complete and these structural changes stay in one group. Use preview.6 or a later supporting version to preview this capability; package, receipt and review formats are unchanged.

### Field and dictionary conflicts, and saved review

Matching TOKEN dictionaries merge by token and text column. An author edit to English and an upstream edit to French can both survive, along with target row order, line endings and encoding. When both sides change the same cell, select its CSV file and conflict row in Change details. Review all three values, then choose Keep target value or Use recorded value. Each conflict requires a choice; unresolved items still block the entire group.

Known NDF string/enum fields in existing named declarations also support individual decisions: MotherCountry, UnitRole, Coalition and FactoryType. The declaration, constructor and field must each be uniquely located. All three enum values must belong to the same family; strings must be complete quoted literals. Review the raw values and use the same buttons for each conflict, or Clear conflict choice to undo a decision. Other target fields, order, comments and line endings remain intact; quantities still follow the global policy. Valid Boolean equality or one-sided edits merge directly without artificial choices.

Keeping the target value means that recorded change is omitted. Its count and reason remain visible after processing and reopening; it is never reported as fully restored. Decisions are saved in receipts and require recovering the batch before changing them. This control does not resolve added, deleted or missing tokens, column or recorded encoding changes, NDF identities or unknown mechanisms. Numeric changes still use one global policy.

Under Review and progress, Save review progress records mappings, deferred groups and conflict choices inside the target without changing formal Mod files or the portable `.wlmtchanges` file. Reopen the same record, policy and target, then Load review progress to revalidate and resume. Each save retains older snapshots; loading uses the newest snapshot for that record. **Save explicitly before closing**; unsaved choices are temporary.

Changed target files or receipts invalidate saved progress. Preview and review again. If previous conflict choices no longer match the three values, use Clear selected file conflict choices before previewing again. Local progress lives in `.warno-editor/change-review/`; it is not a second required portable record. Review and progress also exports original or modified files for manual review.

Valid files on an identical baseline support exact restoration. Cross-version automatic merging covers uniquely located supported unit, ammunition and rule quantities, controlled object changes, and matching TOKEN dictionaries. Unknown structure, ambiguous references, unsupported list reordering and concurrently changed resources retain their content and block the affected group. NDF choices cannot override references, GUIDs, name tokens, registration IDs, missing/duplicate fields, unknown fields or additional structural/text edits, and cannot be combined with object mapping. These records still stay together for application. This version does not automatically repair changed game mechanisms or reassign identifiers, and never invokes official UpdateMod.

Change files, backups and receipts from preview.1 through preview.5 remain readable; the portable record stays at version 1. NDF conflict choices use version 4 receipts and version 2 review sessions. Other operations retain version 3 receipts and version 1 sessions. Preview.1–4 do not recognize the new receipt/session versions; manage these targets with this or a later compatible version. Preview.1/2 also cannot read version 3 receipts.

Read/write limits: 256 MiB per file, 1 GiB of total before/after payloads, 100000 entries. Exceeding a limit reports an error without truncating the record. Text preview displays up to 200000 characters; full content remains in the package. Scripts and executables may be recorded but are neither restored automatically nor executed.

Successful file restoration does not establish official generation or in-game success. Those remain separate workflows.


### Two-stage ammunition and weapon safeguards (2.11.4)

Scalar format, integer and established non-negative constraints are checked before saving a field. Invalid input remains visible as not saved and never overwrites a valid draft. Correct or undo it before applying. Related edits can be saved in steps; final combinations are checked at apply, including salvo counts, position-fire settings, shared ammo boxes, aircraft inventory arrays and deployment modules.

Definite errors prevent application and retain drafts and original files. Partial selections are checked as their actual final combination. Basic/professional, batch, weapon structure and recognized source edits share these rules. Saving source work does not mean applying it; professional source links remain available for navigation.

The 0.1 s tick, 0.001 per-shot supply threshold and missing position-salvo defaults remain unverified references and produce warnings only. Values are not rounded or repaired silently. Unit supply capacity is distinct from ammunition per-shot consumption.
