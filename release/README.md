# Windows release review

## Game versions and patch notes

The next game delivery after v0.1.2 is v0.1.3. MaxPower Games displays v0.1.N for sequence N. Keep the numeric tag vN and the Unity player unchanged. The manifest signs the patch number, public text and package hashes together.

Run `./release/New-PatchNotes.ps1 -Build 3 -Scope Playtest` in PowerShell 7.3 or later. The launcher publisher also calls this script automatically when staging without `-Notes`. For a full release use `-Scope Feature`.

1. Use a `Patch-Note: ...` trailer in a game commit for a player-facing line. Otherwise the generator suggests gameplay changes from commit subjects. It skips merges, documentation-only and release-only commits. Check the working files and actual player, especially for changes made outside Git or in another project.
2. Edit the **notes** array in `release/.patches/0.1.3.Playtest.json`. Keep the Playtest label for limited releases. List changes, fixes and known limitations in player language. Remove confidential or irrelevant details and set **reviewed** to true. Only the notes array is sent as public text. Existing drafts are preserved. Move a draft aside before regenerating it.
3. Rerun the launcher publisher with the same build and scope. A supplied `-Notes` string is an explicit replacement for draft text. Complete the existing review below and obtain Max’s approval for the exact candidate. To change signed text, stage a fresh candidate and repeat review.

The first comparison starts from the adoption revision `3f5dd6ff` in **patch-base.json**. It is a starting point for drafts and cannot establish which uncommitted files shipped. Successful publication saves the next comparison revision locally under **.patches**. Use `-Since <commit>` on a new draft to select another baseline on a different checkout. Keep the generator in sync with the launcher’s **tools/New-PatchNotes.ps1**.

If the adoption revision is absent in a fresh checkout, the generator starts at the commit that introduced **patch-base.json** on that branch. An explicit `-Since` or a publication receipt must resolve locally. Use full history for release work.

## Verification and approval

The MaxPower Games publisher runs **Check-Release.ps1** against a locally staged, signed build. **criteria.json** pins this game's public key, executable and minimum gameplay checks. Update those checks before staging when the release scope changes.

From this repository with PowerShell 7.3 or newer, substitute the publisher's stage directory and the original player path.

```powershell
./release/Check-Release.ps1 -Stage 'D:\Staging\v3' -Player 'D:\Player\WizardChess.exe'
```

The first run blocks and creates **Feature.review.json** next to the assets. For Beast Bowl pass **-ExtraAsset** with the launcher ZIP that will accompany the game. For a deliberately limited build labeled playtest in its signed notes, pass **-Scope Playtest** throughout. That report covers startup and limitations only and makes no claim of feature completeness.

1. Test the exact player. Record the reviewer, set each passed check to the JSON boolean true and add concrete evidence. Document any known blocking issues in blockers. Set blockers to an empty array only after triage and resolution. Keep reviews outside Git and uploads.
2. Run again. A missing result, changed archive, changed player, changed policy or outstanding blocker stops the release. Preserve stale review files separately and repeat the review when necessary.
3. Show Max the scope, evidence, notes and approval ID. **Ready for approval** leaves the build local. Only after Max approves this specific result may the publisher use **-Publish -Approve <ID>**. Editing the review changes its ID.

The checker runs synchronously on the publisher PC. It reads the signed manifest and parts, reassembles a temporary ZIP and compares every entry with the reviewed player. Leave space for one compressed copy. The checklist records human judgments and test results. It cannot independently prove gameplay quality or authenticate the reviewer. The ID prevents accidental release of different bytes. GitHub permissions govern direct uploads outside the publisher.
